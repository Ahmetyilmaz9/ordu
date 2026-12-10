using System.Collections.Generic;
using UnityEngine;

// İstemci: salvo görseli. Oklar yay çizerek uçar ve yere saplanır (birkaç saniye kalır), kurşunlar kısa bir
// iz olarak çakar. Tamamen kozmetik: kaybı sunucu çözer ve mermi uçuş süresi kadar geciktirir (aynı formül:
// UnitDefinition.FlightTime), böylece adamlar ok düştüğü anda ölür. Mermiler ağda yok.
// Bütün bölükler tek yöneticiyi paylaşır; çizim instanced (mermi başına obje yok).
public class Projectiles : MonoBehaviour
{
    struct Shot
    {
        public Vector3 from, to;
        public float start, duration, arc;
        public bool bullet;
    }

    const float StuckSeconds = 8f;
    const int MaxStuck = 1500;
    static readonly Color ArrowColor = new Color(0.25f, 0.18f, 0.1f), BulletColor = new Color(1f, 0.85f, 0.45f);
    static readonly Vector3 ArrowSize = new Vector3(0.04f, 0.04f, 0.9f), BulletSize = new Vector3(0.05f, 0.05f, 2.5f);
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    static Projectiles instance;

    readonly List<Shot> flying = new List<Shot>();
    readonly Queue<(Matrix4x4 m, float until)> stuck = new Queue<(Matrix4x4, float)>();
    readonly List<Matrix4x4> arrows = new List<Matrix4x4>(), bullets = new List<Matrix4x4>();
    Material material;
    Mesh mesh;
    MaterialPropertyBlock arrowProps, bulletProps;

    public static void Fire(Material material, Vector3 from, Vector3 to, float duration, bool bullet)
    {
        Ensure(material);
        float distance = Vector3.Distance(from, to);
        instance.flying.Add(new Shot
        {
            from = from, to = to, start = Time.time, bullet = bullet,
            duration = Mathf.Max(bullet ? 0.12f : 0.3f, duration), // kurşun izi birkaç kare görünsün
            arc = bullet ? 0f : distance * 0.22f,                    // ok: yüksek yay
        });
    }

    // Gülle (M9): sunucudan gelen gerçek atış. Namludan düşüş noktasına alçak yayla uçar, sonra atış yönünde iki
    // sekişle hattın sonuna gider; her yere çarpışta toz. Az sayıda (batarya × top), ayrı liste.
    struct Ball { public Vector3 from, impact, end; public float start, flight; public int dust; }
    const float BounceSeconds = 0.9f;
    static readonly Vector3 BallSize = Vector3.one * 0.35f;
    readonly List<Ball> cannonballs = new List<Ball>();
    readonly List<Matrix4x4> ballMatrices = new List<Matrix4x4>();
    Mesh sphere;
    MaterialPropertyBlock ballProps;

    public static void FireBall(Material material, Vector3 muzzle, Vector3 impact, Vector3 end, float flight)
    {
        Ensure(material);
        instance.cannonballs.Add(new Ball { from = muzzle, impact = impact, end = end, start = Time.time, flight = Mathf.Max(0.2f, flight) });
    }

    static void Ensure(Material material)
    {
        if (instance != null) return;
        instance = new GameObject("Projectiles").AddComponent<Projectiles>();
        instance.material = material;
        instance.mesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        instance.sphere = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
        instance.arrowProps = new MaterialPropertyBlock();
        instance.arrowProps.SetColor(BaseColorId, ArrowColor);
        instance.bulletProps = new MaterialPropertyBlock();
        instance.bulletProps.SetColor(BaseColorId, BulletColor);
        instance.ballProps = new MaterialPropertyBlock();
        instance.ballProps.SetColor(BaseColorId, new Color(0.12f, 0.12f, 0.12f));
    }

    void UpdateBalls(float now)
    {
        ballMatrices.Clear();
        for (int i = cannonballs.Count - 1; i >= 0; i--)
        {
            var b = cannonballs[i];
            float u = (now - b.start) / b.flight;
            Vector3 p;
            if (u < 1f)
            {
                float arc = Vector3.Distance(b.from, b.impact) * 0.05f; // düz atış, hafif yay
                p = Vector3.Lerp(b.from, b.impact, u) + Vector3.up * (arc * 4f * u * (1f - u));
            }
            else
            {
                float v = (now - b.start - b.flight) / BounceSeconds;
                // Toz: düşüşte büyük, sekişte orta, sonda küçük.
                if (b.dust == 0) { BattalionView.EmitDust(b.impact, 3f, 5); b.dust = 1; }
                if (b.dust == 1 && v >= 0.6f) { BattalionView.EmitDust(Vector3.Lerp(b.impact, b.end, 0.6f), 2f, 3); b.dust = 2; }
                if (v >= 1f)
                {
                    BattalionView.EmitDust(b.end, 1.2f, 2);
                    cannonballs.RemoveAt(i);
                    continue;
                }
                float h = v < 0.6f ? 1.2f * Mathf.Sin(Mathf.PI * v / 0.6f) : 0.4f * Mathf.Sin(Mathf.PI * (v - 0.6f) / 0.4f);
                p = Battlefield.OnGround(Vector3.Lerp(b.impact, b.end, v)) + Vector3.up * (0.18f + h); // sekerken tepeyi izler
            }
            cannonballs[i] = b;
            ballMatrices.Add(Matrix4x4.TRS(p, Quaternion.identity, BallSize));
        }
        if (ballMatrices.Count == 0) return;
        var rp = new RenderParams(material)
        {
            matProps = ballProps,
            worldBounds = new Bounds(Vector3.zero, Vector3.one * (Battalion.MapHalfSize * 2f + 50f)),
        };
        Graphics.RenderMeshInstanced(rp, sphere, 0, ballMatrices);
    }

    void LateUpdate()
    {
        float now = Time.time;
        UpdateBalls(now);
        arrows.Clear();
        bullets.Clear();
        for (int i = flying.Count - 1; i >= 0; i--)
        {
            var s = flying[i];
            float u = (now - s.start) / s.duration;
            if (u >= 1f)
            {
                flying.RemoveAt(i);
                Land(s);
                continue;
            }
            Vector3 p = Position(s, u);
            Vector3 dir = Position(s, Mathf.Min(1f, u + 0.02f)) - p;
            if (dir.sqrMagnitude < 1e-8f) dir = s.to - s.from;
            var m = Matrix4x4.TRS(p, Quaternion.LookRotation(dir), s.bullet ? BulletSize : ArrowSize);
            (s.bullet ? bullets : arrows).Add(m);
        }
        while (stuck.Count > 0 && stuck.Peek().until < now) stuck.Dequeue();
        foreach (var (m, _) in stuck) arrows.Add(m);

        Draw(arrows, arrowProps);
        Draw(bullets, bulletProps);
    }

    static Vector3 Position(in Shot s, float u) =>
        Vector3.Lerp(s.from, s.to, u) + Vector3.up * (s.arc * 4f * u * (1f - u));

    void Land(in Shot s)
    {
        if (s.bullet)
        {
            if (Random.value < 0.3f) BattalionView.EmitDust(s.to, 0.5f, 1);
            return;
        }
        // Ok yere saplanır: uçuş yönünde, yarısı toprağa gömülü.
        Vector3 dir = Position(s, 1f) - Position(s, 0.97f);
        var rot = Quaternion.LookRotation(dir.sqrMagnitude > 1e-8f ? dir : Vector3.down);
        if (stuck.Count >= MaxStuck) stuck.Dequeue();
        stuck.Enqueue((Matrix4x4.TRS(s.to - dir.normalized * 0.3f, rot, ArrowSize), Time.time + StuckSeconds));
        if (Random.value < 0.25f) BattalionView.EmitDust(s.to, 0.6f, 1);
    }

    void Draw(List<Matrix4x4> list, MaterialPropertyBlock props)
    {
        if (list.Count == 0) return;
        var rp = new RenderParams(material)
        {
            matProps = props,
            worldBounds = new Bounds(Vector3.zero, Vector3.one * (Battalion.MapHalfSize * 2f + 50f)),
            shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off,
        };
        for (int start = 0; start < list.Count; start += 1023)
            Graphics.RenderMeshInstanced(rp, mesh, 0, list, Mathf.Min(1023, list.Count - start), start);
    }
}
