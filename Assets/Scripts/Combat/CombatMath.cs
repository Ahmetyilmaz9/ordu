using UnityEngine;

public enum HitSide : byte { Front, Rear, Left, Right }

// Bölüğün yerdeki dikdörtgeni (XZ düzlemi). Right/Forward birim vektör, Half = yarım genişlik/derinlik.
public struct Obb
{
    public Vector2 Center, Right, Forward, Half;

    public Obb(Vector3 center, Vector3 right, Vector3 forward, Vector2 half)
    {
        Center = new Vector2(center.x, center.z);
        Right = new Vector2(right.x, right.z).normalized;
        Forward = new Vector2(forward.x, forward.z).normalized;
        Half = half;
    }

    // Bu dikdörtgenin bir eksen üzerindeki izdüşüm yarıçapı.
    public float Radius(Vector2 axis) =>
        Half.x * Mathf.Abs(Vector2.Dot(Right, axis)) + Half.y * Mathf.Abs(Vector2.Dot(Forward, axis));
}

// Savaşın saf matematiği: Unity/ağ bağımlılığı yok, menüden test edilir.
public static class CombatMath
{
    // Ayırma ekseni testi (SAT): iki dikdörtgen arası boşluk margin'den küçükse temas var.
    public static bool Overlaps(in Obb a, in Obb b, float margin)
    {
        Vector2 d = b.Center - a.Center;
        return !Separated(a, b, d, a.Right, margin) && !Separated(a, b, d, a.Forward, margin)
            && !Separated(a, b, d, b.Right, margin) && !Separated(a, b, d, b.Forward, margin);
    }

    static bool Separated(in Obb a, in Obb b, Vector2 d, Vector2 axis, float margin) =>
        Mathf.Abs(Vector2.Dot(d, axis)) > a.Radius(axis) + b.Radius(axis) + margin;

    // Noktanın dikdörtgene uzaklığı (içindeyse 0). İstemci yakın dövüşte kimin dövüşeceğini seçerken kullanır.
    public static float DistanceToObb(in Obb o, Vector2 point)
    {
        Vector2 d = point - o.Center;
        float x = Mathf.Max(0f, Mathf.Abs(Vector2.Dot(d, o.Right)) - o.Half.x);
        float z = Mathf.Max(0f, Mathf.Abs(Vector2.Dot(d, o.Forward)) - o.Half.y);
        return Mathf.Sqrt(x * x + z * z);
    }

    // Askere sabit, küçük bir dizilim sapması (her istemcide aynı): kutu gibi kusursuz sıralar olmasın.
    public static Vector2 SoldierJitter(int slot, float amount)
    {
        uint h = (uint)slot * 2654435761u;
        float a = (h & 0xFFFF) / 65535f, b = (h >> 16) / 65535f;
        return new Vector2(a - 0.5f, b - 0.5f) * (2f * amount);
    }

    // Saldıran, savunanın hangi kenarına geliyor? Yerel yön yarım boyutlara göre normalize edilir,
    // böylece geniş bir hattın ucuna yakın gelen saldırı da doğru kenara düşer.
    public static HitSide SideOf(in Obb defender, Vector2 attackerCenter)
    {
        Vector2 d = attackerCenter - defender.Center;
        float x = Vector2.Dot(d, defender.Right) / Mathf.Max(defender.Half.x, 0.01f);
        float z = Vector2.Dot(d, defender.Forward) / Mathf.Max(defender.Half.y, 0.01f);
        if (Mathf.Abs(z) >= Mathf.Abs(x)) return z >= 0f ? HitSide.Front : HitSide.Rear;
        return x >= 0f ? HitSide.Right : HitSide.Left;
    }

    public static Vector2 EdgeAxis(in Obb o, HitSide side) =>
        side == HitSide.Front || side == HitSide.Rear ? o.Right : o.Forward;

    // Saldıranın, savunanın vurulan kenarı boyunca kapladığı uzunluk (temas cephesi) ve
    // bu temasın kenar üzerindeki orta noktası (savunanın yerel koordinatında).
    public static float ContactLength(in Obb defender, in Obb attacker, HitSide side, out float contactCenter)
    {
        Vector2 axis = EdgeAxis(defender, side);
        float edgeHalf = side == HitSide.Front || side == HitSide.Rear ? defender.Half.x : defender.Half.y;
        float c = Vector2.Dot(attacker.Center - defender.Center, axis);
        float r = attacker.Radius(axis);
        float lo = Mathf.Max(-edgeHalf, c - r), hi = Mathf.Min(edgeHalf, c + r);
        contactCenter = Mathf.Clamp(c, -edgeHalf, edgeHalf);
        return Mathf.Max(0f, hi - lo);
    }

    public static float SideMultiplier(HitSide side, FormationType defenderType)
    {
        if (defenderType == FormationType.Square) return 1f; // kare: her yön cephe
        return side switch { HitSide.Front => 1f, HitSide.Rear => 2.2f, _ => 1.6f };
    }

    // Ateş eden asker sayısı: ön saflar (tüfek) ya da hepsi (okçu, tepeden atar).
    public const float FireArcDegrees = 60f; // atıcı önündeki bu açıya (her iki yana) ateş eder

    public static int Shooters(int alive, int width, int shootingRanks) =>
        shootingRanks <= 0 ? alive : Mathf.Min(alive, width * shootingRanks);

    // ---- Açık / sık düzen (M8d) ----
    public const float LooseSpacing = 1.6f;      // asker arası mesafe çarpanı
    public const float LooseMissileTaken = 0.6f; // ok/kurşun kaybı ×
    public const float LooseMeleeTaken = 1.3f;   // yakın dövüş kaybı ×
    public const float LooseChargeTaken = 1.5f;  // şarj darbesi ×; kargı da önden şarjı karşılayamaz

    // ---- Topçu (M9) ----

    // Toplu bölük: her top bir sıra (file) grubunun mürettebatı (bütün saflar). Top sayısı = genişlik / grup.
    public static int GunCount(int width, int filesPerGun) => filesPerGun > 0 ? Mathf.Max(1, width / filesPerGun) : 0;
    public static int GunOf(int slot, int width, int filesPerGun) => (slot % width) / filesPerGun;

    // Gülle düşüş saçılması (yarıçap, m): mesafeyle büyür, isabet (missileAccuracy) küçültür.
    public static float Scatter(float distance, float accuracy) => 1f + distance * (1f - Mathf.Clamp01(accuracy)) * 0.1f;

    // Gülle hattı: XZ düzleminde noktanın [a, b] doğru parçasına uzaklığı; along = a'dan parça boyunca mesafe.
    public static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b, out float along)
    {
        Vector2 ab = b - a;
        float len = ab.magnitude;
        if (len < 1e-4f) { along = 0f; return (p - a).magnitude; }
        Vector2 dir = ab / len;
        along = Mathf.Clamp(Vector2.Dot(p - a, dir), 0f, len);
        return (p - (a + dir * along)).magnitude;
    }

    public const float BallKillRadius = 0.8f; // gülle hattına bu kadar yakın asker ölür

    // ---- Total War tarzı vuruş modeli ----

    public const float MeleeAttacksPerSec = 0.6f; // dövüşen asker başına saniyede vuruş denemesi

    // İsabet: %35 + (saldırı − savunma)/100, %8–%90 arasında.
    public static float HitChance(float attack, float defense) =>
        Mathf.Clamp(0.35f + (attack - defense) / 100f, 0.08f, 0.9f);

    // Vuruş hasarı: zırh temel hasarın ortalama %75'i oranında (zırh %) azaltır, delici kısım hep geçer.
    public static float DamagePerHit(float baseDamage, float armorPiercing, float armor) =>
        baseDamage * (1f - 0.75f * Mathf.Clamp01(armor / 100f)) + armorPiercing;

    // Yakın dövüşte saniyede öldürülen asker (çarpanlardan önce).
    public static float MeleeKillsPerSec(int fighters, UnitDefinition attacker, UnitDefinition defender)
    {
        float bonus = defender.mounted ? attacker.bonusVsMounted : 0f; // kargı atlıya karşı
        float chance = HitChance(attacker.meleeAttack + bonus, defender.meleeDefense);
        float damage = DamagePerHit(attacker.weaponDamage + bonus, attacker.armorPiercing, defender.armor);
        return fighters * MeleeAttacksPerSec * chance * damage / Mathf.Max(1f, defender.hitPoints);
    }

    // Salvoda öldürülen asker: isabet menzil sonunda %40'a düşer; okçunun düşük delmesi zırhta erir.
    public static float VolleyKills(int shooters, UnitDefinition shooter, UnitDefinition target, float distance)
    {
        float falloff = Mathf.Lerp(1f, 0.4f, Mathf.Clamp01(distance / Mathf.Max(shooter.range, 0.01f)));
        float damage = DamagePerHit(shooter.missileDamage, shooter.missileArmorPiercing, target.armor);
        return shooters * shooter.missileAccuracy * falloff * damage / Mathf.Max(1f, target.hitPoints);
    }

    // Yöne göre ölüm: vurulan kenara en yakın safta, temas noktasına en yakın hayattaki asker ölür.
    // Saf önceliği (×100) yanal mesafeden her zaman baskın. -1 = ölecek kimse yok.
    public static int PickCasualty(FormationType type, int lineWidth, int count, float spacing,
        in AliveMask alive, HitSide side, float contactCenter)
    {
        Vector2 n = side switch
        {
            HitSide.Front => new Vector2(0f, 1f),
            HitSide.Rear => new Vector2(0f, -1f),
            HitSide.Left => new Vector2(-1f, 0f),
            _ => new Vector2(1f, 0f),
        };
        bool alongX = side == HitSide.Front || side == HitSide.Rear;

        int best = -1;
        float bestScore = float.NegativeInfinity;
        for (int i = 0; i < count; i++)
        {
            if (!alive.Get(i)) continue;
            Vector3 o = Formation.SlotLocalOffset(type, i, lineWidth, count, spacing);
            float depth = o.x * n.x + o.z * n.y;
            float lateral = Mathf.Abs((alongX ? o.x : o.z) - contactCenter);
            float score = depth * 100f - lateral;
            if (score > bestScore) { bestScore = score; best = i; }
        }
        return best;
    }

    // ---- İtişme ve çarpma (M10) ----
    public const float PushSpeed = 0.6f;          // m/sn: en baskın taraf karşı hattı bu hızla geri iter
    public const float PushDeadband = 0.1f;       // güçler bu orandan yakınsa cephe yerinde kalır
    public const float PushMoralePerMeter = 2f;   // geri itilen her metre moral kırar
    public const float FlankPushFactor = 0.3f;    // kanattan/arkadan sıkışan taraf geri itemez

    // İtme gücü: dövüşen asker × (saldırı + savunma) × saf derinliği (kök, 8'de doyar) × kütle (atlı 2) × yorgunluk × moral.
    public static float PushPower(int fighters, float attack, float defense, int ranks, bool mounted,
        float stamina01, float moraleFactor, bool loose)
    {
        float depth = Mathf.Sqrt(Mathf.Clamp(ranks, 1, 8));
        return fighters * (attack + defense) * depth * (mounted ? 2f : 1f) * (0.5f + 0.5f * Mathf.Clamp01(stamina01))
               * moraleFactor * (loose ? 0.6f : 1f);
    }

    // İki gücün farkından itme hızı (m/sn, + ise a b'yi iter). Ölü bölgede 0.
    public static float PushVelocity(float a, float b)
    {
        float sum = a + b;
        if (sum <= 0f) return 0f;
        float net = (a - b) / sum;
        float mag = Mathf.Max(0f, Mathf.Abs(net) - PushDeadband) / (1f - PushDeadband);
        return Mathf.Sign(net) * mag * PushSpeed;
    }

    // Şarj çarpması: savunanı geri savurma mesafesi (m). Hız × kütle; kargı duvarı (brace) emer.
    public const float MaxKnockback = 3f;
    public static float ChargeKnockback(float speed, bool mounted, float brace) =>
        Mathf.Min(MaxKnockback, speed * (mounted ? 2f : 1f) * 0.2f * (1f - Mathf.Clamp01(brace)));

    // Kargı duvarına çarpan geri seker (m).
    public static float ChargeRebound(float brace) => 1.5f * Mathf.Clamp01(brace);
}
