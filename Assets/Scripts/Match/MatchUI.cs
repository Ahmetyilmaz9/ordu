using UnityEngine;

// İstemci: maç fazı arayüzü. Ordu kurma paneli, yerleştirme bölgesi + hazır düğmesi, saat ve sonuç.
// shortcut: IMGUI; gerçek arayüz M8'de.
[RequireComponent(typeof(MatchManager))]
public class MatchUI : MonoBehaviour
{
    MatchManager match;
    byte[] counts;
    int faction = -1;
    bool autoSubmitted;
    LineRenderer zone;
    GUIStyle center;

    void Awake()
    {
        match = GetComponent<MatchManager>();
        enabled = !Application.isBatchMode;
    }

    void Update()
    {
        // Yerleştirmede kendi bölgeni yerde çiz.
        bool show = match.IsSpawned && match.Phase.Value == MatchPhase.Deploy && match.LocalTeam >= 0;
        if (show && zone == null) zone = CreateZone((byte)match.LocalTeam);
        if (zone != null) zone.enabled = show;
    }

    LineRenderer CreateZone(byte team)
    {
        var lr = new GameObject("DeployZone").AddComponent<LineRenderer>();
        lr.widthMultiplier = 0.8f;
        lr.loop = true;
        lr.material = match.Roster.units[0].soldierMaterial;
        float e = Battalion.MapHalfSize - 5f, near = ArmyRules.DeployFront, s = team == 0 ? -1f : 1f;
        // Köşeler arası her ~4 m bir nokta: çizgi tepeleri izler.
        var corners = new[] { new Vector3(-e, 0f, s * near), new Vector3(e, 0f, s * near), new Vector3(e, 0f, s * e), new Vector3(-e, 0f, s * e) };
        var points = new System.Collections.Generic.List<Vector3>();
        for (int c = 0; c < 4; c++)
        {
            Vector3 a = corners[c], b = corners[(c + 1) % 4];
            int n = Mathf.CeilToInt(Vector3.Distance(a, b) / 4f);
            for (int j = 0; j < n; j++) points.Add(Battlefield.OnGround(Vector3.Lerp(a, b, j / (float)n)) + Vector3.up * Battalion.OverlayY);
        }
        lr.positionCount = points.Count;
        lr.SetPositions(points.ToArray());
        return lr;
    }

    void OnGUI()
    {
        if (!match.IsSpawned) return;
        center ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter, fontSize = 18, fontStyle = FontStyle.Bold };

        var phase = match.Phase.Value;
        double left = System.Math.Max(0, match.PhaseEndTime.Value - match.NetworkManager.ServerTime.Time);
        string clock = $"{(int)left / 60:00}:{(int)left % 60:00}";
        int team = match.LocalTeam;
        bool ready = team >= 0 && (match.ReadyMask.Value & (1 << team)) != 0;

        string title = phase switch
        {
            MatchPhase.Waiting => "Rakip bekleniyor…",
            MatchPhase.ArmySelect => $"Ordu kur — {clock}",
            MatchPhase.Deploy => $"Yerleştir — {clock}  (sağ tık / sürükle, sadece kendi bölgen)",
            MatchPhase.Battle => clock,
            _ => match.Winner.Value == MatchManager.Draw ? "BERABERE" : $"{MatchManager.TeamNames[match.Winner.Value]} KAZANDI",
        };
        if (team >= 0 && phase < MatchPhase.Battle) title += $"\nSen: {MatchManager.TeamNames[team]}";
        GUI.Label(new Rect(Screen.width * 0.5f - 300f, 10f, 600f, 60f), title, center);
        LeaderLostBanner(team);

        if (team < 0 || ready && phase <= MatchPhase.Deploy)
        {
            if (ready) GUI.Label(new Rect(Screen.width * 0.5f - 150f, 70f, 300f, 30f), "Hazırsın — rakip bekleniyor");
            return;
        }

        if (phase == MatchPhase.ArmySelect) ArmyPanel();
        else if (phase == MatchPhase.Deploy &&
                 GUI.Button(new Rect(Screen.width * 0.5f - 60f, 70f, 120f, 30f), "Hazır"))
            match.DeployReadyRpc();
    }

    // Komutan düştü duyurusu: maske değişince 6 sn ekranda (kendi komutanın kırmızı, rakibinki yeşil).
    byte seenLeaderLost;
    float leaderLostUntil;
    string leaderLostText;
    Color leaderLostColor;

    void LeaderLostBanner(int team)
    {
        byte mask = match.LeaderLostMask.Value;
        byte fresh = (byte)(mask & ~seenLeaderLost);
        if (fresh != 0)
        {
            seenLeaderLost = mask;
            int lost = (fresh & 1) != 0 ? 0 : 1;
            bool mine = lost == team;
            leaderLostText = team < 0 ? $"{MatchManager.TeamNames[lost]} KOMUTANI DÜŞTÜ!"
                : mine ? "KOMUTANIN DÜŞTÜ! Ordunun morali çöküyor" : "DÜŞMAN KOMUTANI DÜŞTÜ!";
            leaderLostColor = mine ? new Color(1f, 0.35f, 0.3f) : new Color(0.4f, 1f, 0.4f);
            leaderLostUntil = Time.time + 6f;
        }
        if (Time.time > leaderLostUntil) return;
        var style = new GUIStyle(center) { fontSize = 28 };
        GUI.color = leaderLostColor;
        GUI.Label(new Rect(Screen.width * 0.5f - 400f, Screen.height * 0.22f, 800f, 50f), leaderLostText, style);
        GUI.color = Color.white;
    }

    // Test: istemci "-faction <id>" ile açılırsa o milleti seçer ve varsayılan orduyu hemen gönderir.
    static string ArgFaction()
    {
        var args = System.Environment.GetCommandLineArgs();
        int a = System.Array.IndexOf(args, "-faction");
        return a >= 0 && a + 1 < args.Length ? args[a + 1] : null;
    }

    void ArmyPanel()
    {
        var roster = match.Roster;
        if (faction < 0)
        {
            faction = 0;
            string arg = ArgFaction();
            for (int f = 0; arg != null && roster.factions != null && f < roster.factions.Length; f++)
                if (roster.factions[f].factionId == arg) faction = f;
        }
        var units = roster.UnitsOf(faction);
        int[] max = match.MaxSlots(faction), min = match.MinSlots(faction);
        counts ??= ArmyRules.Default(max, min);
        if (!autoSubmitted && ArgFaction() != null)
        {
            autoSubmitted = true;
            match.SubmitArmyRpc((byte)faction, counts);
        }

        int total = 0;
        foreach (byte c in counts) total += c;

        GUILayout.BeginArea(new Rect(20f, 80f, 340f, 90f + units.Length * 30f), GUI.skin.box);
        if (roster.FactionCount > 1)
        {
            var names = new string[roster.FactionCount];
            for (int f = 0; f < names.Length; f++) names[f] = roster.FactionName(f);
            int picked = GUILayout.Toolbar(faction, names);
            if (picked != faction) { faction = picked; counts = null; GUILayout.EndArea(); return; } // yeni millet: varsayılan ordu
        }
        GUILayout.Label($"Slot: {total}/{ArmyRules.Slots}");
        for (int i = 0; i < units.Length; i++)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label($"{units[i].displayName} ({units[i].soldierCount})", GUILayout.Width(150f));
            if (GUILayout.Button("−", GUILayout.Width(30f)) && counts[i] > min[i]) counts[i]--;
            GUILayout.Label(min[i] > 0 ? $"{counts[i]} (zorunlu)" : $"{counts[i]} / {max[i]}", GUILayout.Width(70f));
            if (GUILayout.Button("+", GUILayout.Width(30f)) && counts[i] < max[i] && total < ArmyRules.Slots) counts[i]++;
            GUILayout.EndHorizontal();
        }
        GUI.enabled = ArmyRules.IsValid(counts, max, min);
        if (GUILayout.Button("Hazır")) match.SubmitArmyRpc((byte)faction, counts);
        GUI.enabled = true;
        GUILayout.EndArea();
    }

    void OnDestroy()
    {
        if (zone != null) Destroy(zone.gameObject);
    }
}
