using Unity.Netcode;
using UnityEngine;

// Sunucu: sunucuya ait (bot) bölükleri yönetir. Oyuncuyla aynı emir yolunu (RPC) kullanır.
// Kural: gördüğü en yakın düşmana saldır; yakın dövüşçü yaklaşınca koşar (şarj).
// Kimseyi görmezse arar: son gördüğü yere, yoksa rakip yarıda bir noktaya gider; vardığında yeni nokta seçer.
[RequireComponent(typeof(NetworkManager))]
public class BotCommander : MonoBehaviour
{
    [SerializeField] float thinkInterval = 1f;
    [SerializeField] float chargeDistance = 35f;

    NetworkManager nm;
    float nextThink;
    readonly Vector3?[] lastSeen = new Vector3?[2];
    readonly Vector3?[] searchPoint = new Vector3?[2];
    readonly System.Random rnd = new System.Random();

    void Awake() => nm = GetComponent<NetworkManager>();

    void Update()
    {
        if (!nm.IsServer || !MatchManager.BattleRunning || Time.time < nextThink) return;
        nextThink = Time.time + thinkInterval;

        for (int team = 0; team < 2; team++) ThinkTeam(team);
    }

    void ThinkTeam(int team)
    {
        // Takımın gördüğü düşmanların ortası = son görülen yer (görüş kesilince oraya gidilir).
        Vector3 seenSum = Vector3.zero, ownSum = Vector3.zero;
        int seen = 0, own = 0;
        foreach (var b in Battalion.All)
        {
            if (b.Team.Value == team) { ownSum += b.transform.position; own++; }
            else if (FogSystem.TeamSees(team, b)) { seenSum += b.transform.position; seen++; }
        }
        if (own == 0) return;
        if (seen > 0) lastSeen[team] = seenSum / seen;
        Vector3 armyCenter = ownSum / own;

        foreach (var bot in Battalion.All)
        {
            if (bot.Team.Value != team || bot.OwnerClientId != NetworkManager.ServerClientId || bot.InCombat.Value || bot.IsRouting) continue;

            Battalion target = null;
            float best = float.MaxValue;
            foreach (var other in Battalion.All)
            {
                if (other.Team.Value == team || !FogSystem.TeamSees(team, other)) continue; // bot da sise uyar
                float d = (other.transform.position - bot.transform.position).sqrMagnitude;
                if (d < best) { best = d; target = other; }
            }
            if (target == null)
            {
                Vector3 goal = SearchGoal(team, armyCenter);
                // Ordu dağılmasın: her bölük ordunun ortasına göre yanal yerini korur.
                Vector3 to = goal + new Vector3(bot.transform.position.x - armyCenter.x, 0f, 0f);
                to.x = Mathf.Clamp(to.x, -Battalion.MapHalfSize + 10f, Battalion.MapHalfSize - 10f);
                if ((bot.transform.position - to).sqrMagnitude > 25f) bot.MoveRpc(to, to - bot.transform.position, 0);
                continue;
            }

            // Saldırı emri: takip eder; atıcı menzilde kendisi durup ateş eder.
            if (bot.AttackTarget != target) bot.AttackRpc(target.NetworkObject);
            float distance = Vector3.Distance(target.transform.position, bot.transform.position);
            bool charge = !bot.IsRanged && distance < chargeDistance;
            if (bot.Running.Value != charge) bot.SetRunRpc(charge);
        }
    }

    Vector3 SearchGoal(int team, Vector3 armyCenter)
    {
        if (lastSeen[team] is Vector3 last)
        {
            if (Flat(armyCenter - last) > 30f) return last;
            lastSeen[team] = null; // vardık, kimse yok: aramaya devam
        }
        float enemySide = team == 0 ? 1f : -1f;
        if (searchPoint[team] is not Vector3 p || Flat(armyCenter - p) < 30f)
        {
            // İlk hedef rakibin yerleşme bölgesinin önü; sonra rakip yarıda rastgele noktalar.
            float h = Battalion.MapHalfSize - 40f;
            p = searchPoint[team] == null
                ? new Vector3(0f, 0f, enemySide * (ArmyRules.DeployFront + 40f))
                : new Vector3((float)(rnd.NextDouble() * 2 - 1) * h, 0f, enemySide * (40f + (float)rnd.NextDouble() * (h - 40f)));
            searchPoint[team] = p;
        }
        return p;
    }

    static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
}
