using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

// Grafiksiz bot-vs-bot denge testi (sunucu "-botvsbot"): savaş başında her bölüğü kaydeder, öldürmeleri
// saldırana yazar, maç bitince tek satır JSON ("-statsout <dosya>" sonuna eklenir) yazıp çıkar.
// Simülasyon "-simdt <sn>" sabit adımla gerçek zamandan hızlı koşar (captureDeltaTime: Unity ve NGO saati birlikte).
public static class BalanceStats
{
    public static readonly bool Enabled = Array.IndexOf(Environment.GetCommandLineArgs(), "-botvsbot") >= 0;

    class Row { public int team; public string unit; public int battalions, men, standing, routed, kills; }

    static readonly Dictionary<ulong, Row> byBattalion = new Dictionary<ulong, Row>();
    static readonly Dictionary<string, Row> rows = new Dictionary<string, Row>();
    static float startTime;

    // Düello/deneme ordusu: "-army0 piyade,piyade,okcu" (unitId listesi, her biri bir bölük). Kurallar uygulanmaz.
    public static byte[] ArmyOverride(int team, UnitRoster roster)
    {
        if (!Enabled) return null;
        var args = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(args, "-army" + team);
        if (i < 0 || i + 1 >= args.Length) return null;
        var counts = new byte[roster.units.Length];
        foreach (var id in args[i + 1].Split(','))
        {
            int u = Array.FindIndex(roster.units, d => d.unitId == id);
            if (u < 0) { Debug.LogError("[Denge] bilinmeyen birim: " + id); Application.Quit(1); return null; }
            counts[u]++;
        }
        return counts;
    }

    public static void Begin()
    {
        if (!Enabled) return;
        startTime = Time.time;
        foreach (var b in Battalion.All)
        {
            string key = b.Team.Value + ":" + b.Definition.unitId;
            if (!rows.TryGetValue(key, out var row))
                rows[key] = row = new Row { team = b.Team.Value, unit = b.Definition.unitId };
            row.battalions++;
            row.men += b.AliveCount;
            byBattalion[b.NetworkObjectId] = row;
        }
    }

    public static void Credit(ulong attackerId)
    {
        if (Enabled && byBattalion.TryGetValue(attackerId, out var row)) row.kills++;
    }

    public static void End(sbyte winner, string faction0, string faction1)
    {
        if (!Enabled) return;
        foreach (var b in Battalion.All)
            if (byBattalion.TryGetValue(b.NetworkObjectId, out var row))
            {
                if (b.IsRouting) row.routed += b.AliveCount; else row.standing += b.AliveCount;
            }

        string units = string.Join(",", rows.Values.OrderBy(r => r.team).ThenBy(r => r.unit).Select(r =>
            $"{{\"team\":{r.team},\"unit\":\"{r.unit}\",\"bat\":{r.battalions},\"men\":{r.men}," +
            $"\"standing\":{r.standing},\"routed\":{r.routed},\"kills\":{r.kills}}}"));
        string line = $"{{\"f0\":\"{faction0}\",\"f1\":\"{faction1}\",\"winner\":{winner}," +
                      $"\"seconds\":{(Time.time - startTime):0},\"units\":[{units}]}}";
        Debug.Log("[Denge] " + line);

        var args = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(args, "-statsout");
        // Paralel maçlar aynı dosyaya yazar: dosya meşgulse kısa aralıklarla yeniden dene, her durumda çık.
        for (int tries = 0; i >= 0 && i + 1 < args.Length && tries < 50; tries++)
        {
            try { File.AppendAllText(args[i + 1], line + "\n"); break; }
            catch (IOException) { System.Threading.Thread.Sleep(20 + tries * 10); }
        }
        Application.Quit();
    }
}
