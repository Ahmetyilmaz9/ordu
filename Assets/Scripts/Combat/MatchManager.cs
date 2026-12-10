using Unity.Netcode;
using UnityEngine;

public enum MatchPhase : byte { Waiting, ArmySelect, Deploy, Battle, Ended }

// Maç akışı (sunucu): iki takım → ordu kurma (90 sn) → gizli yerleştirme (60 sn) → savaş (25 dk) → sonuç.
// İki taraf da hazırsa süre beklenmez. Zafer: rakibin sahada bölüğü kalmayınca (imha olan ya da
// kenardan kaçan gitmiş sayılır); süre dolunca kaçmayan bölüklerdeki asker sayısı çok olan kazanır.
public class MatchManager : NetworkBehaviour
{
    public const sbyte NoWinner = -1, Draw = 2;
    public static readonly string[] TeamNames = { "Mavi", "Kırmızı" };

    public static MatchManager Current { get; private set; }

    // Match objesi yoksa (eski sahne) savaş hep açık sayılır.
    public static bool BattleRunning => Current == null || Current.Phase.Value == MatchPhase.Battle;
    public static bool Deploying => Current != null && Current.Phase.Value == MatchPhase.Deploy;

    [SerializeField] UnitRoster roster;
    [SerializeField] float armySelectSeconds = 90f;
    [SerializeField] float deploySeconds = 60f;
    [SerializeField] float matchDurationSeconds = 25f * 60f; // büyük harita: önce keşif, sonra savaş

    public readonly NetworkVariable<MatchPhase> Phase = new NetworkVariable<MatchPhase>();
    public readonly NetworkVariable<double> PhaseEndTime = new NetworkVariable<double>(); // sunucu zamanı
    public readonly NetworkVariable<sbyte> Winner = new NetworkVariable<sbyte>(NoWinner);
    public readonly NetworkVariable<byte> ReadyMask = new NetworkVariable<byte>();       // bit t = takım t hazır
    public readonly NetworkVariable<ulong> Owner0 = new NetworkVariable<ulong>(ulong.MaxValue);
    public readonly NetworkVariable<ulong> Owner1 = new NetworkVariable<ulong>(ulong.MaxValue);
    public readonly NetworkVariable<byte> LeaderLostMask = new NetworkVariable<byte>(); // bit t = takım t'nin komutanı düştü

    // Takımların milleti, savaş başlarken açılır (bayrak amblemi için): alt 4 bit takım 0, üst 4 bit takım 1; 0xF = yok.
    public readonly NetworkVariable<byte> TeamFactions = new NetworkVariable<byte>(0xFF);

    public FactionDefinition FactionOf(int team)
    {
        int f = (TeamFactions.Value >> (team * 4)) & 0xF;
        return roster.factions != null && f < roster.factions.Length ? roster.factions[f] : null;
    }

    public UnitRoster Roster => roster;

    readonly byte[][] armies = new byte[2][];
    readonly byte[] factions = new byte[2];
    BattalionSpawner spawner;

    public override void OnNetworkSpawn()
    {
        Current = this;
        if (IsServer) spawner = NetworkManager.GetComponent<BattalionSpawner>();
    }

    public override void OnNetworkDespawn()
    {
        if (Current == this) Current = null;
    }

    public int LocalTeam
    {
        get
        {
            if (IsServer) return -1; // sunucu (editördeki ana pencere) izleyicidir; bot sunucuya ait olsa da
            ulong id = NetworkManager.LocalClientId;
            return Owner0.Value == id ? 0 : Owner1.Value == id ? 1 : -1;
        }
    }

    public int[] MaxSlots(int faction)
    {
        var units = roster.UnitsOf(faction);
        var max = new int[units.Length];
        for (int i = 0; i < max.Length; i++) max[i] = units[i].maxSlots;
        return max;
    }

    public int[] MinSlots(int faction)
    {
        var units = roster.UnitsOf(faction);
        var min = new int[units.Length];
        for (int i = 0; i < min.Length; i++) min[i] = units[i].minSlots;
        return min;
    }

    byte[] DefaultArmy(int faction) => ArmyRules.Default(MaxSlots(faction), MinSlots(faction));

    // Botun milleti: sunucuda "-botfaction <id>" (örn. habsburg) ya da takım başına "-botfaction osmanli,habsburg";
    // yoksa rastgele.
    byte BotFaction(int team)
    {
        var args = System.Environment.GetCommandLineArgs();
        int a = System.Array.IndexOf(args, "-botfaction");
        if (a >= 0 && a + 1 < args.Length && roster.factions != null)
        {
            var ids = args[a + 1].Split(',');
            string id = ids[Mathf.Min(team, ids.Length - 1)];
            for (int f = 0; f < roster.factions.Length; f++)
                if (roster.factions[f].factionId == id) return (byte)f;
        }
        return (byte)Random.Range(0, roster.FactionCount);
    }

    // Sunucu: orduya ceza veren bir bölük (komutan) sahadan çıktı; iki istemci de duyurur.
    public static void ServerLeaderLost(byte team)
    {
        Debug.Log($"[Maç] {TeamNames[team]} komutanı düştü: bütün orduya moral cezası");
        if (Current != null) Current.LeaderLostMask.Value |= (byte)(1 << team);
    }

    [Rpc(SendTo.Server)]
    public void SubmitArmyRpc(byte faction, byte[] counts, RpcParams rpcParams = default)
    {
        int team = spawner.TeamOf(rpcParams.Receive.SenderClientId);
        // Güven sınırı: istemciden gelen ordu kurallara uymalı.
        if (Phase.Value != MatchPhase.ArmySelect || team < 0 || faction >= roster.FactionCount ||
            !ArmyRules.IsValid(counts, MaxSlots(faction), MinSlots(faction))) return;
        armies[team] = counts;
        factions[team] = faction;
        ReadyMask.Value |= (byte)(1 << team);
    }

    [Rpc(SendTo.Server)]
    public void DeployReadyRpc(RpcParams rpcParams = default)
    {
        int team = spawner.TeamOf(rpcParams.Receive.SenderClientId);
        if (Phase.Value != MatchPhase.Deploy || team < 0) return;
        ReadyMask.Value |= (byte)(1 << team);
    }

    void Update()
    {
        if (!IsServer) return;

        if (Owner0.Value != spawner.OwnerOf(0)) Owner0.Value = spawner.OwnerOf(0);
        if (Owner1.Value != spawner.OwnerOf(1)) Owner1.Value = spawner.OwnerOf(1);

        bool timeUp = Battalion.Now >= PhaseEndTime.Value;
        bool bothReady = ReadyMask.Value == 3;

        switch (Phase.Value)
        {
            case MatchPhase.Waiting:
                if (!spawner.HasTeam(0) || !spawner.HasTeam(1)) return;
                for (int t = 0; t < 2; t++)
                    if (spawner.IsBot(t))
                    {
                        factions[t] = BotFaction(t);
                        armies[t] = DefaultArmy(factions[t]);
                        Debug.Log($"[Maç] bot ({TeamNames[t]}): {roster.FactionName(factions[t])}");
                    }
                Enter(MatchPhase.ArmySelect, armySelectSeconds);
                break;

            case MatchPhase.ArmySelect:
                if (!bothReady && !timeUp) return;
                TeamFactions.Value = (byte)((factions[0] & 0xF) | (factions[1] << 4));
                for (int t = 0; t < 2; t++)
                    spawner.SpawnArmy((byte)t, BalanceStats.ArmyOverride(t, roster) ??
                        roster.ToGlobal(factions[t], armies[t] ?? DefaultArmy(factions[t]))); // süre bittiyse varsayılan
                Enter(MatchPhase.Deploy, deploySeconds);
                break;

            case MatchPhase.Deploy:
                if (!bothReady && !timeUp) return;
                // Gizli bölükler artık FogSystem'e kalır: sadece görüş mesafesindekiler gösterilir.
                Enter(MatchPhase.Battle, matchDurationSeconds);
                BalanceStats.Begin();
                break;

            case MatchPhase.Battle:
                CheckVictory(timeUp);
                break;
        }
    }

    void Enter(MatchPhase phase, float seconds)
    {
        Phase.Value = phase;
        PhaseEndTime.Value = Battalion.Now + seconds;
        // Bot her fazda hemen hazır.
        byte ready = 0;
        for (int t = 0; t < 2; t++)
            if (spawner.IsBot(t)) ready |= (byte)(1 << t);
        ReadyMask.Value = ready;
    }

    void CheckVictory(bool timeUp)
    {
        var (present0, present1) = (false, false);
        int soldiers0 = 0, soldiers1 = 0;
        foreach (var b in Battalion.All)
        {
            int standing = b.IsRouting ? 0 : b.AliveCount;
            if (b.Team.Value == 0) { present0 = true; soldiers0 += standing; }
            else { present1 = true; soldiers1 += standing; }
        }

        sbyte result = MatchRules.Decide(present0, present1, soldiers0, soldiers1, timeUp);
        if (result == NoWinner) return;
        Winner.Value = result;
        Phase.Value = MatchPhase.Ended;
        BalanceStats.End(result, roster.FactionName(factions[0]), roster.FactionName(factions[1]));
    }
}

// Zafer kararı: saf, menüden test edilir.
public static class MatchRules
{
    public static sbyte Decide(bool present0, bool present1, int soldiers0, int soldiers1, bool timeUp)
    {
        if (!present0 && !present1) return MatchManager.Draw;
        if (!present1) return 0;
        if (!present0) return 1;
        if (!timeUp) return MatchManager.NoWinner;
        return soldiers0 == soldiers1 ? MatchManager.Draw : soldiers0 > soldiers1 ? (sbyte)0 : (sbyte)1;
    }
}
