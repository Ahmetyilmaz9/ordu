using UnityEngine;

// Taktik arazi: tepeler ve ormanlar. Sunucu, istemci ve harita kurucu (MapBuilder) aynı tanımı kullanır.
// Simülasyon düzlemde (y = 0) kalır; yükseklik askerlerin çizildiği yer ve savaş çarpanlarıdır.
// Harita adil: her özellik merkeze göre aynası (-x, -z) ile birlikte var (takım 0 güneyde, takım 1 kuzeyde).
public static class Battlefield
{
    public struct Hill { public Vector2 c; public float r, h; }
    public struct Wood { public Vector2 c; public float rx, rz, angle; } // elips, açı derece

    // Yarısı yazılır, aynası otomatik eklenir.
    static readonly Hill[] HalfHills =
    {
        new Hill { c = new Vector2(0f, 0f), r = 85f, h = 4.5f },       // orta tepe (aynasıyla 9 m)
        new Hill { c = new Vector2(-230f, -40f), r = 95f, h = 14f },   // kanat sırtı
        new Hill { c = new Vector2(160f, -255f), r = 75f, h = 12f },   // yerleşme bölgesinde tepe
        new Hill { c = new Vector2(-95f, -170f), r = 45f, h = 6f },    // küçük tümsek
    };
    static readonly Wood[] HalfWoods =
    {
        new Wood { c = new Vector2(-110f, 75f), rx = 60f, rz = 38f, angle = 20f },  // ortada, tepenin yanı
        new Wood { c = new Vector2(330f, -170f), rx = 45f, rz = 85f, angle = 0f },  // doğu kanat
        new Wood { c = new Vector2(40f, -330f), rx = 48f, rz = 30f, angle = -15f }, // yerleşme bölgesinde pusu yeri
        new Wood { c = new Vector2(-300f, -290f), rx = 55f, rz = 45f, angle = 35f },
    };

    public static readonly Hill[] Hills = Mirror(HalfHills, h => new Hill { c = -h.c, r = h.r, h = h.h });
    public static readonly Wood[] Woods = Mirror(HalfWoods, w => new Wood { c = -w.c, rx = w.rx, rz = w.rz, angle = w.angle });

    static T[] Mirror<T>(T[] half, System.Func<T, T> flip)
    {
        var all = new T[half.Length * 2];
        for (int i = 0; i < half.Length; i++) { all[2 * i] = half[i]; all[2 * i + 1] = flip(half[i]); }
        return all;
    }

    // ---- Kurallar ----
    public const float ForestSpeed = 0.75f, ForestMountedSpeed = 0.55f; // ağaçlar arasında yavaş, atlı çok yavaş
    public const float ForestChargeFactor = 0.3f;    // ormanda şarj (içinde ya da içine) dağılır
    public const float ForestMissileTaken = 0.5f;    // ormandaki hedefe ok/kurşun yarı etkili (ağaçlar siper)
    public const float ForestHiddenRange = 35f;      // ormandaki bölük en fazla bu mesafeden görülür (pusu)
    public const float HeightStep = 0.015f;          // yükseklik farkı metresi başına bonus

    // Yüksekten atan daha uzağa atar (+%25'e kadar), aşağıdan atan kısa düşer (−%15'e kadar).
    public static float RangeFactor(float heightAdvantage) => 1f + Mathf.Clamp(heightAdvantage * HeightStep, -0.15f, 0.25f);
    // Yukarıdan saldıran yakın dövüşte ve şarjda üstün (±%15).
    public static float AttackFactor(float heightAdvantage) => 1f + Mathf.Clamp(heightAdvantage * HeightStep, -0.15f, 0.15f);
    // Tepeden daha uzağı görür (metre başına 2 m, en fazla +40 m).
    public static float SightBonus(float heightAdvantage) => Mathf.Clamp(heightAdvantage * 2f, -20f, 40f);
    // Yokuş yukarı yavaş (eğim %10 → ×0,8), aşağı biraz hızlı.
    public static float SlopeSpeedFactor(float grade) => Mathf.Clamp(1f - grade * 2f, 0.65f, 1.1f);

    // ---- Sorgular ----
    public static float Height(float x, float z)
    {
        float y = 0f;
        foreach (var hill in Hills)
        {
            float dx = x - hill.c.x, dz = z - hill.c.y, d2 = dx * dx + dz * dz;
            if (d2 >= hill.r * hill.r) continue;
            float t = 1f - Mathf.Sqrt(d2) / hill.r;
            y += hill.h * t * t * (3f - 2f * t);
        }
        return y;
    }

    public static float Height(Vector3 p) => Height(p.x, p.z);
    public static Vector3 OnGround(Vector3 p) => new Vector3(p.x, Height(p.x, p.z), p.z);

    // Yürüme yönündeki eğim (yükselme / yatay mesafe).
    public static float Grade(Vector3 p, Vector3 dir)
    {
        dir.y = 0f;
        if (dir.sqrMagnitude < 1e-6f) return 0f;
        dir.Normalize();
        return (Height(p + dir * 2f) - Height(p - dir * 2f)) / 4f;
    }

    public static bool InForest(Vector3 p) => InForest(p.x, p.z, 0f);

    // pad > 0: kenarı içeri çeker (görsel ağaçlar biraz içeride kalsın).
    public static bool InForest(float x, float z, float pad)
    {
        foreach (var w in Woods)
            if (WoodDistance(w, x, z, pad) < 1f) return true;
        return false;
    }

    public static float WoodDistance(Wood w, float x, float z, float pad = 0f)
    {
        float a = w.angle * Mathf.Deg2Rad, ca = Mathf.Cos(a), sa = Mathf.Sin(a);
        float dx = x - w.c.x, dz = z - w.c.y;
        float u = dx * ca - dz * sa, v = dx * sa + dz * ca;
        float rx = Mathf.Max(1f, w.rx - pad), rz = Mathf.Max(1f, w.rz - pad);
        return Mathf.Sqrt(u * u / (rx * rx) + v * v / (rz * rz));
    }

    // Ekran ışınını tepelere oturt (düzlem kesişiminden başlayıp ışın boyunca yürür).
    public static bool Raycast(Ray ray, out Vector3 hit)
    {
        hit = default;
        if (ray.direction.y >= -1e-4f) return false;
        // En yüksek tepe ~16 m: 25 m üstünü atla.
        float t = Mathf.Max(0f, (ray.origin.y - 25f) / -ray.direction.y), step = 2f, max = ray.origin.y / -ray.direction.y + 50f;
        for (int k = 0; k < 4000 && t <= max; k++)
        {
            Vector3 p = ray.GetPoint(t);
            if (p.y <= Height(p.x, p.z))
            {
                // İkiye bölerek incelt.
                float lo = Mathf.Max(0f, t - step), hi = t;
                for (int b = 0; b < 12; b++)
                {
                    float mid = (lo + hi) * 0.5f;
                    Vector3 m = ray.GetPoint(mid);
                    if (m.y <= Height(m.x, m.z)) hi = mid; else lo = mid;
                }
                hit = ray.GetPoint(hi);
                return true;
            }
            t += step;
        }
        return false;
    }
}
