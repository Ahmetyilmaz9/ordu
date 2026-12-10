using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

// Sunucu: bölük-vs-bölük savaş çözümü. Tek tek düello yok; temas cephesi, kanat/arka çarpanı,
// yorgunluk ve şarj darbesi ile bölük başına kayıp hesaplanır, ölen asker yöne göre seçilir.
[RequireComponent(typeof(NetworkManager))]
public class CombatSystem : MonoBehaviour
{
    [SerializeField] float contactMargin = 1f;   // bu kadar yakın dikdörtgenler temasta sayılır
    [SerializeField] float transitionVulnerability = 1.5f; // formasyon değiştiren bölük daha çok kayıp verir
    [SerializeField] float pursuitMultiplier = 1.5f; // kaçan bölüğü kovalayan daha çok öldürür  // menzilli bölük ancak önündeki bu açıya ateş eder

    // Savaş şansı: her bölüğün yakın dövüş etkinliği birkaç saniyede bir ±meleeFortune aralığında yeniden çekilir.
    // Rastgelelik olmadan savaş deterministikti: en küçük fark moral çöküşüyle hep aynı tarafa kartopu oluyordu.
    [SerializeField] float meleeFortune = 0.3f;
    [SerializeField] float fortuneInterval = 3f;

    NetworkManager nm;
    readonly Dictionary<ulong, (float factor, float until)> fortune = new Dictionary<ulong, (float, float)>();
    readonly Dictionary<(ulong, ulong), float> pendingKills = new Dictionary<(ulong, ulong), float>();
    readonly HashSet<(ulong, ulong)> contacts = new HashSet<(ulong, ulong)>();
    readonly HashSet<(ulong, ulong)> contactsThisFrame = new HashSet<(ulong, ulong)>();
    readonly List<Battalion> dead = new List<Battalion>();
    readonly HashSet<Battalion> fighting = new HashSet<Battalion>();

    // Havadaki salvolar: kayıp mermi hedefe varınca uygulanır (ok ~2 sn; oyuncu oku görür, sonra adam düşer).
    struct Volley
    {
        public Battalion victim; public (ulong, ulong) key; public float kills, center, moraleMultiplier, at;
        public HitSide side;
    }
    readonly List<Volley> inFlight = new List<Volley>();

    void Awake() => nm = GetComponent<NetworkManager>();

    void Update()
    {
        if (!nm.IsServer || !MatchManager.BattleRunning) return;

        float dt = Time.deltaTime;
        var all = Battalion.All;
        contactsThisFrame.Clear();
        fighting.Clear();
        UpdateAuras(all);

        for (int i = 0; i < all.Count; i++)
        for (int j = i + 1; j < all.Count; j++)
        {
            Battalion a = all[i], b = all[j];
            if (a.Team.Value == b.Team.Value || a.AliveCount == 0 || b.AliveCount == 0) continue;

            Obb oa = a.GetObb(), ob = b.GetObb();
            if (!CombatMath.Overlaps(oa, ob, contactMargin)) continue;

            var key = (a.NetworkObjectId, b.NetworkObjectId);
            contactsThisFrame.Add(key);
            fighting.Add(a);
            fighting.Add(b);

            HitSide sideOnB = CombatMath.SideOf(ob, oa.Center);
            HitSide sideOnA = CombatMath.SideOf(oa, ob.Center);
            int fightersA = Fighters(a, oa, ob, sideOnA, out float centerOnA);
            int fightersB = Fighters(b, ob, oa, sideOnB, out float centerOnB);

            float killsOnB = MeleeKills(a, fightersA, b, sideOnB) * dt;
            float killsOnA = MeleeKills(b, fightersB, a, sideOnA) * dt;

            // Kanattan/arkadan yenen saldırı moral eritir (kaçan saldıran baskı kurmaz).
            if (!a.IsRouting) b.ServerMoraleHit(Morale.SidePressurePerSec(sideOnB, b.Type.Value) * dt);
            if (!b.IsRouting) a.ServerMoraleHit(Morale.SidePressurePerSec(sideOnA, a.Type.Value) * dt);

            // Şarj: sadece temasın ilk karesinde, o andaki hıza göre.
            if (!contacts.Contains(key))
            {
                Charge(a, fightersA, b, sideOnB, ref killsOnB, ref killsOnA);
                Charge(b, fightersB, a, sideOnA, ref killsOnA, ref killsOnB);
            }

            Push(a, fightersA, sideOnA, b, fightersB, sideOnB, dt);

            ApplyKills(b, (b.NetworkObjectId, a.NetworkObjectId), killsOnB, sideOnB, centerOnB);
            ApplyKills(a, (a.NetworkObjectId, b.NetworkObjectId), killsOnA, sideOnA, centerOnA);
        }

        // Menzilli: yakın dövüşte olmayan atıcılar salvo atar (oklar/kurşunlar replike edilmez).
        foreach (var shooter in all)
            if (shooter.IsRanged && !fighting.Contains(shooter)) TryFire(shooter, all);
        LandVolleys();
        LandBalls();

        contacts.Clear();
        contacts.UnionWith(contactsThisFrame);

        foreach (var b in all)
        {
            bool inCombat = fighting.Contains(b);
            if (b.InCombat.Value != inCombat) b.InCombat.Value = inCombat;
            if (b.AliveCount == 0) dead.Add(b);
        }
        foreach (var b in dead) { fortune.Remove(b.NetworkObjectId); b.ServerLeaveField(); }
        dead.Clear();
    }

    // Aura: aktif kaynağın yarıçapındaki dost bölükler (kaynak dahil) bonus alır; en güçlüsü geçerli.
    // InCombat bir önceki karenin sonucu — bir kare gecikme önemsiz.
    static void UpdateAuras(List<Battalion> all)
    {
        foreach (var b in all)
        {
            float attack = 1f, morale = 1f;
            foreach (var source in all)
            {
                if (source.Team.Value != b.Team.Value || !source.AuraActive) continue;
                float r = source.Definition.auraRadius;
                if ((source.transform.position - b.transform.position).sqrMagnitude > r * r) continue;
                attack = Mathf.Max(attack, source.Definition.auraAttackMultiplier);
                morale = Mathf.Min(morale, source.Definition.auraMoraleFactor);
            }
            b.ServerSetAura(attack, morale);
        }
    }

    // Temas cephesi: kenar boyunca çakışan uzunluk kaç askerin gerçekten dövüştüğünü belirler.
    static int Fighters(Battalion self, in Obb selfObb, in Obb enemyObb, HitSide side, out float contactCenter)
    {
        float length = CombatMath.ContactLength(selfObb, enemyObb, side, out contactCenter);
        var def = self.Definition;
        int edgeCapacity = side == HitSide.Front || side == HitSide.Rear
            ? Formation.EffectiveWidth(self.Type.Value, self.FormationWidth.Value, self.SoldierCount.Value)
            : Formation.RankCount(self.SoldierCount.Value,
                Formation.EffectiveWidth(self.Type.Value, self.FormationWidth.Value, self.SoldierCount.Value));
        int fighters = Mathf.FloorToInt(length / self.Spacing) + 1;
        return Mathf.Min(fighters, edgeCapacity, self.AliveCount);
    }

    float MeleeKills(Battalion attacker, int fighters, Battalion defender, HitSide sideOnDefender)
    {
        float fatigue = (0.5f + 0.5f * attacker.Stamina01) * Morale.AttackFactor(attacker.Status.Value);
        float vulnerable = (defender.IsTransitioning ? transitionVulnerability : 1f)
                           * (defender.IsRouting ? pursuitMultiplier : 1f)
                           * (defender.Loose.Value ? CombatMath.LooseMeleeTaken : 1f); // açık düzen yakında dağınık
        return CombatMath.MeleeKillsPerSec(fighters, attacker.Definition, defender.Definition) * fatigue * attacker.AuraAttack
               * CombatMath.SideMultiplier(sideOnDefender, defender.Type.Value) * vulnerable * Fortune(attacker)
               * Battlefield.AttackFactor(Battlefield.Height(attacker.transform.position) - Battlefield.Height(defender.transform.position)); // yukarıdan
    }

    float Fortune(Battalion b)
    {
        ulong id = b.NetworkObjectId;
        if (!fortune.TryGetValue(id, out var f) || Time.time >= f.until)
        {
            f = (1f + Random.Range(-meleeFortune, meleeFortune), Time.time + fortuneInterval);
            fortune[id] = f;
        }
        return f.factor;
    }

    // İtişme: güçlü (kalabalık, derin, dinç, atlı, yukarıdan) taraf zayıfı kendi cephesi yönünde geri iter. Kanattan/
    // arkadan sıkışan geri itemez. İten, hedefi buysa takip eder (baskı); savunmada durur, itilen moral kaybeder.
    static void Push(Battalion a, int fightersA, HitSide sideOnA, Battalion b, int fightersB, HitSide sideOnB, float dt)
    {
        float pa = PushPower(a, fightersA, sideOnA), pb = PushPower(b, fightersB, sideOnB);
        float dh = Battlefield.Height(a.transform.position) - Battlefield.Height(b.transform.position);
        pa *= Battlefield.AttackFactor(dh);
        pb *= Battlefield.AttackFactor(-dh);
        float v = CombatMath.PushVelocity(pa, pb);
        if (v == 0f) return;
        Battalion winner = v > 0f ? a : b, loser = v > 0f ? b : a;
        Vector3 dir = winner.transform.forward;
        dir.y = 0f;
        Vector3 delta = dir.normalized * (Mathf.Abs(v) * dt);
        loser.ServerDisplace(delta, CombatMath.PushMoralePerMeter);
        if (winner.AttackTarget == loser && !winner.HoldGround.Value) winner.ServerDisplace(delta);
    }

    static float PushPower(Battalion x, int fighters, HitSide sideOnX)
    {
        if (x.IsRouting) return 0f;
        var d = x.Definition;
        int width = Formation.EffectiveWidth(x.Type.Value, x.FormationWidth.Value, x.SoldierCount.Value);
        int ranks = Formation.RankCount(x.AliveCount, Mathf.Max(1, width));
        float p = CombatMath.PushPower(fighters, d.meleeAttack, d.meleeDefense, ranks, d.mounted, x.Stamina01,
            Morale.AttackFactor(x.Status.Value), x.Loose.Value);
        if (sideOnX != HitSide.Front && x.Type.Value != FormationType.Square) p *= CombatMath.FlankPushFactor; // kare her yöne cephe
        if (x.IsTransitioning) p *= 0.7f;
        return p;
    }

    // Şarj darbesi = cephedeki asker × hız × chargeImpact. Toparlanmış (geçişte olmayan) bir
    // kargı hattına önden çarpan, darbenin antiChargeFront kadarını kendisi yer.
    static void Charge(Battalion attacker, int fighters, Battalion defender, HitSide sideOnDefender,
        ref float killsOnDefender, ref float killsOnAttacker)
    {
        // Yürüyen ya da kaçan şarj etmez.
        if (attacker.IsRouting || attacker.ServerSpeed <= attacker.Definition.walkSpeed + 0.1f) return;

        float impact = fighters * attacker.ServerSpeed * attacker.Definition.chargeImpact
                       * (0.5f + 0.5f * attacker.Stamina01)
                       * CombatMath.SideMultiplier(sideOnDefender, defender.Type.Value)
                       * (defender.Loose.Value ? CombatMath.LooseChargeTaken : 1f)
                       * Battlefield.AttackFactor(Battlefield.Height(attacker.transform.position) - Battlefield.Height(defender.transform.position))
                       * (Battlefield.InForest(attacker.transform.position) || Battlefield.InForest(defender.transform.position)
                           ? Battlefield.ForestChargeFactor : 1f); // ağaçlar arasında şarj dağılır

        // Açık düzendeki kargı hattı duvar olamaz.
        float brace = sideOnDefender == HitSide.Front && !defender.IsTransitioning && !defender.Loose.Value
            ? defender.Definition.antiChargeFront : 0f;
        killsOnDefender += impact * (1f - brace);
        killsOnAttacker += impact * brace;

        // Çarpma: savunan geri savrulur (kargı duvarı emer), kargıya çarpan geri seker ve durur. Moral bedeli.
        Vector3 dir = attacker.transform.forward; dir.y = 0f; dir.Normalize();
        float speed = attacker.ServerSpeed;
        float knock = CombatMath.ChargeKnockback(speed, attacker.Definition.mounted, brace)
                      * (Battlefield.InForest(attacker.transform.position) || Battlefield.InForest(defender.transform.position)
                          ? Battlefield.ForestChargeFactor : 1f);
        float rebound = CombatMath.ChargeRebound(brace);
        if (knock > 0.05f) defender.ServerDisplace(dir * knock, CombatMath.PushMoralePerMeter * 2f);
        if (rebound > 0.05f) attacker.ServerDisplace(-dir * rebound, CombatMath.PushMoralePerMeter);
        attacker.ServerAbsorbImpact(brace > 0f ? 0f : 0.3f);
        defender.ServerShowImpact(attacker, knock, rebound);
    }

    // Duran, ateşi serbest, dolu bir atıcı önündeki açıda menzildeki, takımının gördüğü en yakın düşmana salvo atar.
    void TryFire(Battalion shooter, List<Battalion> all)
    {
        if (shooter.HoldFire.Value || shooter.IsRouting || shooter.IsReloading || shooter.IsTransitioning
            || shooter.ServerSpeed > 0.01f || shooter.AliveCount == 0 || !shooter.IsDeployed) return;

        var def = shooter.Definition;
        Battalion target = null;
        float distance = float.MaxValue;
        // Odak ateşi: saldırı hedefi menzil ve açı içindeyse ona, değilse en yakına.
        var focus = shooter.AttackTarget;
        if (focus != null && focus.IsSpawned && focus.AliveCount > 0 && FogSystem.TeamSees(shooter.Team.Value, focus))
        {
            Vector3 toFocus = focus.transform.position - shooter.transform.position;
            toFocus.y = 0f;
            if (toFocus.magnitude <= shooter.RangeAgainst(focus) && toFocus.magnitude >= def.minRange && Vector3.Angle(shooter.transform.forward, toFocus) <= CombatMath.FireArcDegrees)
            {
                target = focus;
                distance = toFocus.magnitude;
            }
        }
        if (target == null)
        foreach (var t in all)
        {
            if (t.Team.Value == shooter.Team.Value || t.AliveCount == 0 || !FogSystem.TeamSees(shooter.Team.Value, t)) continue;
            Vector3 to = t.transform.position - shooter.transform.position;
            to.y = 0f;
            float d = to.magnitude;
            if (d > distance || d > shooter.RangeAgainst(t) || d < def.minRange || Vector3.Angle(shooter.transform.forward, to) > CombatMath.FireArcDegrees) continue;
            distance = d;
            target = t;
        }
        if (target == null) return;
        if (def.missileLineLength > 0f) { FireBalls(shooter, target); return; }

        Obb targetObb = target.GetObb(), shooterObb = shooter.GetObb();
        HitSide side = CombatMath.SideOf(targetObb, shooterObb.Center);
        CombatMath.ContactLength(targetObb, shooterObb, side, out float center);

        int width = Formation.EffectiveWidth(shooter.Type.Value, shooter.FormationWidth.Value, shooter.SoldierCount.Value);
        int shooters = CombatMath.Shooters(shooter.AliveCount, width, def.shootingRanks);
        float rangeFactor = shooter.RangeAgainst(target) / Mathf.Max(def.range, 0.01f);
        float kills = CombatMath.VolleyKills(shooters, def, target.Definition, distance / rangeFactor) // isabet düşüşü etkin menzile göre
                      * Morale.AttackFactor(shooter.Status.Value) * shooter.AuraAttack
                      * CombatMath.SideMultiplier(side, target.Type.Value)
                      * (target.IsTransitioning ? transitionVulnerability : 1f)
                      * (target.Loose.Value ? CombatMath.LooseMissileTaken : 1f) // gülle ayrıca: seyrek hatta az asker
                      * (Battlefield.InForest(target.transform.position) ? Battlefield.ForestMissileTaken : 1f); // ağaç siper

        inFlight.Add(new Volley
        {
            victim = target, key = (target.NetworkObjectId, shooter.NetworkObjectId), kills = kills, side = side,
            center = center, moraleMultiplier = def.firearmMoraleMultiplier, at = Time.time + def.FlightTime(distance),
        });
        shooter.ServerFired(target);
    }

    // Gülle: her mürettebatlı top bir gülle atar. Düşüş noktası hedefin o anki yerinin etrafına saçılır (hareketli
    // hedef kaçabilir); gülle oradan atış yönünde missileLineLength kadar seker. Varınca hattın yakınındaki
    // bütün askerler (dost dahil — dost ateşi) gülle yolundaki sırayla ölür, gülle başına üst sınırla.
    struct Ball
    {
        public Battalion shooter; public Vector2 from, to; public int maxKills; public float moraleMultiplier, at;
    }
    readonly List<Ball> balls = new List<Ball>();
    readonly List<(Battalion b, int slot, float along)> hits = new List<(Battalion, int, float)>();

    void FireBalls(Battalion shooter, Battalion target)
    {
        var def = shooter.Definition;
        int count = shooter.SoldierCount.Value;
        int width = Formation.EffectiveWidth(shooter.Type.Value, shooter.FormationWidth.Value, count);
        var alive = shooter.Alive.Value;
        bool fired = false;
        for (int g = 0; g < shooter.GunCount; g++)
        {
            bool manned = false;
            for (int i = 0; i < count && !manned; i++) manned = CombatMath.GunOf(i, width, def.filesPerGun) == g && alive.Get(i);
            if (!manned) continue;

            Vector3 gun = shooter.transform.TransformPoint(shooter.GunLocalCenter(g));
            Vector3 muzzle = Battlefield.OnGround(gun) + shooter.transform.forward * 2f + Vector3.up * 1.2f;
            // Nişan: hedef bölüğün rastgele bir askeri (bölüğün geneline dağılsın) + mesafeyle büyüyen saçılma.
            Vector3 aim = target.SlotWorldPosition(Random.Range(0, target.SoldierCount.Value));
            float distance = Vector3.Distance(gun, aim);
            Vector2 miss = Random.insideUnitCircle * CombatMath.Scatter(distance, def.missileAccuracy);
            Vector3 impact = new Vector3(aim.x + miss.x, 0f, aim.z + miss.y);
            Vector3 dir = impact - gun; dir.y = 0f;
            Vector3 end = impact + dir.normalized * def.missileLineLength;
            float flight = def.FlightTime(distance);

            balls.Add(new Ball
            {
                shooter = shooter, from = new Vector2(impact.x, impact.z), to = new Vector2(end.x, end.z),
                maxKills = def.missileLineMaxKills, moraleMultiplier = def.firearmMoraleMultiplier, at = Time.time + flight,
            });
            shooter.ServerFiredBall(g, muzzle, Battlefield.OnGround(impact), Battlefield.OnGround(end), flight);
            fired = true;
        }
        if (fired) shooter.ServerStartReload();
    }

    void LandBalls()
    {
        for (int k = balls.Count - 1; k >= 0; k--)
        {
            var ball = balls[k];
            if (Time.time < ball.at) continue;
            balls.RemoveAt(k);
            hits.Clear();
            foreach (var b in Battalion.All)
            {
                if (b == ball.shooter || b.AliveCount == 0) continue;
                var alive = b.Alive.Value;
                for (int i = 0; i < b.SoldierCount.Value; i++)
                {
                    if (!alive.Get(i)) continue;
                    Vector3 p = b.SlotWorldPosition(i);
                    if (CombatMath.DistanceToSegment(new Vector2(p.x, p.z), ball.from, ball.to, out float along) < CombatMath.BallKillRadius)
                        hits.Add((b, i, along));
                }
            }
            hits.Sort((x, y) => x.along.CompareTo(y.along)); // gülle yolundaki sırayla
            for (int h = 0; h < hits.Count && h < ball.maxKills; h++)
                {
                hits[h].b.ServerKill(hits[h].slot, ball.moraleMultiplier);
                BalanceStats.Credit(ball.shooter.NetworkObjectId);
            }
        }
    }

    void LandVolleys()
    {
        for (int i = inFlight.Count - 1; i >= 0; i--)
        {
            var v = inFlight[i];
            if (Time.time < v.at) continue;
            inFlight.RemoveAt(i);
            // shortcut: hedef bu sürede yer değiştirmiş olsa da salvo isabet eder (bölük ~2 sn'de 3–8 m gider).
            if (v.victim != null && v.victim.IsSpawned && v.victim.AliveCount > 0)
                ApplyKills(v.victim, v.key, v.kills, v.side, v.center, v.moraleMultiplier);
        }
    }

    void ApplyKills(Battalion victim, (ulong, ulong) key, float kills, HitSide side, float contactCenter,
        float moraleMultiplier = 1f)
    {
        pendingKills.TryGetValue(key, out float pending);
        pending += kills;
        var def = victim.Definition;
        while (pending >= 1f)
        {
            int slot = CombatMath.PickCasualty(victim.Type.Value, victim.FormationWidth.Value,
                victim.SoldierCount.Value, victim.Spacing, victim.Alive.Value, side, contactCenter);
            if (slot < 0) break;
            victim.ServerKill(slot, moraleMultiplier);
            BalanceStats.Credit(key.Item2);
            pending -= 1f;
        }
        pendingKills[key] = pending;
    }
}
