using UnityEngine;

// İstemci görseli: askerler GameObject değil, pozisyon dizisi + bölük başına tek instanced çizim.
// M8'de sadece mesh/materyal değişir (VAT); dizi ve slot takibi aynı kalır.
[RequireComponent(typeof(Battalion))]
public class BattalionView : MonoBehaviour
{
    public static readonly Color[] TeamColors = { new Color(0.2f, 0.45f, 1f), new Color(1f, 0.3f, 0.25f) };
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor"), BaseMapId = Shader.PropertyToID("_BaseMap");
    static GUIStyle labelStyle;

    public bool Selected { get; set; }

    // Yakın dövüş görseli (sadece istemci; kaybı sunucu bölük seviyesinde zaten çözdü).
    const float EngageDepth = 7f;     // düşman dikdörtgenine bu kadar yakın asker birebir dövüşe girer
    const float DuelDistance = 1.1f;  // iki asker arası dövüş mesafesi
    const float PressForward = 2f;    // arka saflar öne yüklenir
    const float FightSpeed = 2.5f;

    static readonly System.Collections.Generic.List<BattalionView> Views = new System.Collections.Generic.List<BattalionView>();

    Battalion battalion;
    Vector3[] positions;
    Vector3[] velocities;   // asker başına hız: kalkış ve duruş yumuşak (ışınlanma/kayma yok)
    Vector3 groupVelocity;  // bölüğün görünen hızı (ağdan gelen konumdan, yumuşatılmış)
    Vector2[] jitter;
    float[] speedFactor, phase;
    Matrix4x4[] matrices;
    MaterialPropertyBlock props;
    // Model (VAT) durumu: asker başına bakış, ölüm anı; bölük başına son salvo.
    const float CorpseSeconds = 30f;
    static readonly int AnimId = Shader.PropertyToID("_Anim"), TeamColorId = Shader.PropertyToID("_TeamColor");
    Quaternion[] looks;
    float[] deathTime;
    bool[] wasAlive;
    Vector4[] anim;
    float lastFire = -999f;
    int clipIdle, clipWalk, clipRun, clipAttack, clipFire, clipDie, clipReload;
    // Gerçekçi savaş klipleri (yoksa -1: eğim ya da temel klip kullanılır).
    int clipStagger = -1, clipFallRise = -1, clipRear = -1, clipGuard = -1, clipBack = -1, clipPush = -1, clipFlee = -1;
    Quaternion[] crewFacing; // toplu bölükte dururken asker topuna (namlu hattına) döner
    LineRenderer rangeArc; // seçiliyken menzil yayı
    Vector3[] arcBase, arcPoints; // yay noktaları (yerel, y = 0) ve araziye oturtulmuşu
    Vector3 lastCenter;
    // Çarpma: asker başına sendeleme/düşme (başlangıç, süre, eğim derecesi; eksi = geriye).
    float[] staggerStart, staggerLen, staggerTilt;
    int[] staggerClip; // sendeleme klibi (varsa eğim yerine oynar)
    // Adım saati: yürüme/koşu klibi askerin gerçek hızıyla oynar (ayak kaymaz). Klip hızları yardımcının notundan:
    // yürüme 0,9 m/sn, koşu 2,4 m/sn, geri adım ~0,6 m/sn. Süvari kliplerinin hızı bilinmiyor: normal hızda.
    const float WalkClipSpeed = 0.9f, RunClipSpeed = 2.4f, BackClipSpeed = 0.6f;
    float[] gait;
    // Boşluk doldurma: askerin görsel slotu (ölen ön saf askerinin yerine arkadaki geçer).
    int[] vslot;
    int remapAlive = -1, remapWidth = -1;
    FormationType remapType;
    readonly System.Collections.Generic.List<Vector3> nearFoes = new System.Collections.Generic.List<Vector3>();

    Color TeamColor => TeamColors[battalion.Team.Value % TeamColors.Length];

    void Awake()
    {
        battalion = GetComponent<Battalion>();
        enabled = !Application.isBatchMode; // headless sunucu çizmez
    }

    void OnEnable() => Views.Add(this);
    void OnDisable() => Views.Remove(this);

    void LateUpdate()
    {
        if (!battalion.IsSpawned) return;
        int count = battalion.SoldierCount.Value;
        if (count == 0) return;

        var def = battalion.Definition;
        if (positions == null || positions.Length != count) Allocate(count, def);

        float dt = Time.deltaTime, t = Time.time;
        bool marching = (transform.position - lastCenter).sqrMagnitude > 0.0004f;
        if (dt > 0f) groupVelocity = Vector3.Lerp(groupVelocity, (transform.position - lastCenter) / dt, Mathf.Min(1f, dt * 5f));
        lastCenter = transform.position;
        var alive = battalion.Alive.Value;
        var obb = battalion.GetObb();
        bool routing = battalion.IsRouting;
        bool fighting = battalion.InCombat.Value && !routing && CollectNearFoes(obb, alive); // kaçan düello yapmaz
        float spread = routing ? 4f : Battlefield.InForest(transform.position) ? 2.2f : 1f; // kaçarken dağılırlar, ormanda ağaç arası gevşer
        RemapSlots(alive, count);

        var vat = def.vat;
        // Siluet: mesh + oran; yere oturt (mesh'in yarı yüksekliği × ölçek). Model: ayak 0'da, ölçek 1.
        Vector3 scale = vat != null ? Vector3.one : def.soldierShape * def.soldierScale;
        Vector3 up = vat != null ? Vector3.zero : Vector3.up * def.soldierMesh.bounds.extents.y * scale.y;
        Quaternion facing = transform.rotation;
        int banner = battalion.BannerSlot.Value;
        int drawn = 0;
        int frontRank = Formation.EffectiveWidth(battalion.Type.Value, battalion.FormationWidth.Value, count); // ilk saf (görsel slot)
        bool reloading = battalion.IsReloading;
        if (def.gunPrefab != null) UpdateGuns(def, dt);
        for (int i = 0; i < count; i++)
        {
            if (!alive.Get(i))
            {
                if (wasAlive[i])
                {
                    wasAlive[i] = false;
                    deathTime[i] = t;
                    DeathDust(positions[i], def.mounted);
                }
                if (vat == null) continue; // siluet: ölen kaybolur
                float dead = t - deathTime[i];
                if (clipDie < 0 || dead > CorpseSeconds) continue;
                anim[drawn] = vat.Sample(clipDie, dead);
                matrices[drawn++] = Matrix4x4.TRS(positions[i], looks[i], scale);
                continue;
            }

            // Kendi yeri: slot + sabit küçük sapma (kusursuz kutu olmasın).
            Vector3 home = transform.TransformPoint(battalion.SlotLocalOffset(vslot[i])) + transform.rotation * new Vector3(jitter[i].x, 0f, jitter[i].y) * spread;
            Vector3 target = home;
            float speed = def.runSpeed * 1.15f * speedFactor[i]; // yerine yetişmek için koşudan biraz fazlası
            bool engaged = false, breathing = false;
            Quaternion look = crewFacing != null ? facing * crewFacing[i] : facing;

            if (fighting)
            {
                Vector2 me = new Vector2(positions[i].x, positions[i].z);
                if (CombatMath.DistanceToObb(Foe(), me) < EngageDepth && NearestFoe(positions[i], out Vector3 foe))
                {
                    // Birebir: rakibine dövüş mesafesinde dur, ileri geri hamle yap.
                    Vector3 away = positions[i] - foe;
                    away.y = 0f;
                    away = away.sqrMagnitude > 0.0001f ? away.normalized : -transform.forward;
                    // Aynı rakibe yığılmasınlar: yana biraz dağıl.
                    Vector3 side = Vector3.Cross(away, Vector3.up) * ((i % 3) - 1) * 0.6f;
                    // Nefeslenme: her asker döngünün ~%20'sinde bir iki adım geri çekilir, sonra yeniden girer.
                    breathing = Mathf.Repeat(t * 0.12f + phase[i] * 0.37f, 1f) < 0.2f;
                    target = foe + away * (DuelDistance + (breathing ? 1.7f : Mathf.Sin(t * 6f + phase[i]) * 0.3f)) + side;
                    speed = FightSpeed;
                    engaged = !breathing;
                    look = Quaternion.LookRotation(-away); // rakibine dön
                }
                else target = home + transform.forward * PressForward; // arka saf öne yüklenir
            }

            // Asker kendi yerini yay gibi takip eder: bölükle aynı hızda yürür + aradaki farkı kapatır;
            // hız ve ivme sınırlı → kalkışta saflar dalga dalga hareketlenir, dururken kayarak değil yavaşlayarak durur.
            Vector3 before = positions[i];
            Vector3 desired = (engaged ? Vector3.zero : groupVelocity) + (target - positions[i]) * (FollowGain * speedFactor[i]);
            desired.y = 0f; // yatayda takip; yükseklik araziden
            desired = Vector3.ClampMagnitude(desired, speed);
            float agility = engaged ? 12f : def.acceleration * SoldierAgility; // dövüşte hamleler çevik
            velocities[i] = Vector3.MoveTowards(velocities[i], desired, agility * dt);
            positions[i] += velocities[i] * dt;
            positions[i].y = Battlefield.Height(positions[i].x, positions[i].z); // tepeye otur
            if (vat != null)
            {
                float moved = velocities[i].magnitude;
                Vector3 step = positions[i] - before; step.y = 0f;
                // Yürürken gittiği yöne, dururken bölüğün/rakibin yönüne bakar. Bölük yönünü koruyarak yana/geri
                // yürüyorsa (adım cepheden 60°'den fazla sapıyor) cepheye bakmaya devam eder.
                if (!engaged && moved > 0.3f && step.sqrMagnitude > 1e-6f && Vector3.Angle(step, transform.forward) < 60f)
                    look = Quaternion.LookRotation(step);
                looks[i] = Quaternion.Slerp(looks[i], look, Mathf.Min(1f, dt * 8f));
                float since = t - lastFire, hit = t - staggerStart[i];
                bool backward = moved > 0.3f && Vector3.Dot(velocities[i], looks[i] * Vector3.forward) < -0.5f * moved;
                bool pushing = engaged && groupVelocity.sqrMagnitude > 0.04f; // dövüşürken hat kayıyor: iten ya da itilen
                bool runClip = routing || battalion.Running.Value || moved > def.walkSpeed * 1.3f;
                float clipSpeed = backward ? BackClipSpeed : runClip ? RunClipSpeed : WalkClipSpeed;
                gait[i] += dt * (def.mounted ? 1f : Mathf.Clamp(moved / clipSpeed, 0.5f, 2.2f));
                float g = gait[i] + phase[i];
                anim[drawn] = staggerClip[i] >= 0 && hit >= 0f && hit < staggerLen[i] ? vat.Sample(staggerClip[i], hit)
                    : engaged ? vat.Sample(pushing && clipPush >= 0 ? clipPush : clipAttack, t + phase[i])
                    : clipFire >= 0 && since < vat.clips[clipFire].Length(vat.fps) ? vat.Sample(clipFire, since)
                    : clipReload >= 0 && reloading && moved <= 0.3f && vslot[i] < frontRank ? vat.Sample(clipReload, t + phase[i])
                    : routing && moved > 0.3f && clipFlee >= 0 ? vat.Sample(clipFlee, g)
                    : backward && clipBack >= 0 ? vat.Sample(clipBack, g)
                    : moved > 0.3f ? vat.Sample(runClip ? clipRun : clipWalk, g)
                    : breathing && clipGuard >= 0 ? vat.Sample(clipGuard, t + phase[i])
                    : vat.Sample(clipIdle, t + phase[i]);
                matrices[drawn++] = Matrix4x4.TRS(positions[i], looks[i] * Tilt(i, t), i == banner ? scale * 1.15f : scale);
                continue;
            }
            float bob = marching || engaged || routing ? Mathf.Abs(Mathf.Sin(t * (engaged ? 10f : 8f) + phase[i])) * 0.12f : 0f;
            // Sancaktar büyük çizilir (bayrak modeli M8b'de).
            Vector3 s = i == banner ? scale * 1.8f : scale;
            matrices[drawn++] = Matrix4x4.TRS(positions[i] + up + Vector3.up * bob, look * Tilt(i, t), s);
        }
        UpdateRangeArc();
        if (drawn == 0) return;

        // Sıkı sınır kutusu (askerlerin gerçek yeri): ekran dışındaki bölük ve gölgesi çizilmez.
        Vector3 lo = matrices[0].GetPosition(), hi = lo;
        for (int k = 1; k < drawn; k++)
        {
            Vector3 p = matrices[k].GetPosition();
            lo = Vector3.Min(lo, p);
            hi = Vector3.Max(hi, p);
        }
        var bounds = new Bounds((lo + hi) * 0.5f, hi - lo + new Vector3(4f, 6f, 4f)); // asker boyu, kargı, at
        bounds.center += Vector3.up * 2f;

        Color team = Selected ? Color.Lerp(TeamColor, Color.white, 0.45f) : TeamColor;
        if (banner >= 0 && banner < count && alive.Get(banner))
            DrawFlag(positions[banner], vat != null ? looks[banner] : facing, team);
        if (vat != null)
        {
            props.SetColor(TeamColorId, team);
            props.SetVectorArray(AnimId, anim);
            // LOD: bölüğün kameraya en yakın noktasının uzaklığı. Yakın tam model + gölge; uzak seyrek üçgen, gölgesiz.
            var cam = Camera.main;
            float distance = cam != null ? Mathf.Sqrt(bounds.SqrDistance(cam.transform.position)) : 0f;
            int lod = Mathf.Min(distance < LodNear ? 0 : distance < LodMid ? 1 : distance < LodFar ? 2 : 3, Mathf.Max(0, vat.mesh.lodCount - 1));
            bool shadows = distance < ShadowRange;
            for (int sub = 0; sub < vat.materials.Length; sub++)
            {
                var vrp = new RenderParams(vat.materials[sub])
                {
                    matProps = props,
                    worldBounds = bounds,
                    shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off,
                    receiveShadows = true,
                    forceMeshLod = lod,
                };
                Graphics.RenderMeshInstanced(vrp, vat.mesh, sub, matrices, drawn);
            }
            return;
        }
        props.SetColor(BaseColorId, team);
        var rp = new RenderParams(def.soldierMaterial)
        {
            matProps = props,
            worldBounds = bounds,
        };
        // shortcut: RenderMeshInstanced çağrı başına 1023 instance sınırlı; 200'lük bölükler için yeterli.
        Graphics.RenderMeshInstanced(rp, def.soldierMesh, 0, matrices, drawn);
    }

    void Allocate(int count, UnitDefinition def)
    {
        positions = new Vector3[count];
        velocities = new Vector3[count];
        matrices = new Matrix4x4[count];
        jitter = new Vector2[count];
        speedFactor = new float[count];
        phase = new float[count];
        for (int i = 0; i < count; i++)
        {
            jitter[i] = CombatMath.SoldierJitter(i, def.slotSpacing * 0.18f);
            speedFactor[i] = 0.9f + 0.2f * ((i * 37 % 101) / 100f);
            phase[i] = i * 1.7f;
            positions[i] = Battlefield.OnGround(battalion.SlotWorldPosition(i));
        }
        props = new MaterialPropertyBlock();
        staggerStart = new float[count];
        staggerLen = new float[count];
        staggerTilt = new float[count];
        staggerClip = new int[count];
        gait = new float[count];
        vslot = new int[count];
        for (int i = 0; i < count; i++) { vslot[i] = i; staggerStart[i] = -99f; }
        remapAlive = -1;

        looks = new Quaternion[count];
        deathTime = new float[count];
        wasAlive = new bool[count];
        anim = new Vector4[1023]; // instancing dizisi sabit boyutlu olmalı
        var alive = battalion.Alive.Value;
        for (int i = 0; i < count; i++)
        {
            looks[i] = transform.rotation;
            wasAlive[i] = alive.Get(i);     // baştan ölü olan slotlar ölüm animasyonu oynamaz
            deathTime[i] = -CorpseSeconds * 2f;
        }
        var vat = def.vat;
        if (vat != null)
        {
            clipIdle = vat.IndexOf(VatModel.Idle);
            clipWalk = Fallback(vat.IndexOf(VatModel.Walk), clipIdle);
            clipRun = Fallback(vat.IndexOf(VatModel.Run), clipWalk);
            clipAttack = Fallback(vat.IndexOf(VatModel.Attack), clipIdle);
            clipFire = vat.IndexOf(VatModel.Fire);
            clipDie = vat.IndexOf(VatModel.Die);
            clipReload = vat.IndexOf(VatModel.Reload);
            clipStagger = vat.IndexOf(VatModel.Stagger);
            clipFallRise = vat.IndexOf(VatModel.FallRise);
            clipRear = vat.IndexOf(VatModel.Rear);
            clipGuard = vat.IndexOf(VatModel.Guard);
            clipBack = vat.IndexOf(VatModel.Back);
            clipPush = vat.IndexOf(VatModel.Push);
            clipFlee = vat.IndexOf(VatModel.Flee);
        }
        crewFacing = null;
        if (def.filesPerGun > 0)
        {
            // Mürettebat topun iki yanında: dururken içeri, namlu hattına bakar (tam ortadaki öne).
            crewFacing = new Quaternion[count];
            for (int i = 0; i < count; i++)
            {
                int width = Formation.EffectiveWidth(battalion.Type.Value, battalion.FormationWidth.Value, count);
                float dx = battalion.GunLocalCenter(CombatMath.GunOf(i, width, def.filesPerGun)).x - battalion.SlotLocalOffset(i).x;
                crewFacing[i] = Mathf.Abs(dx) < 0.1f ? Quaternion.identity : Quaternion.LookRotation(new Vector3(Mathf.Sign(dx), 0f, 0f));
            }
        }
    }

    // ---- Toplar (M9): bölüğün çocuğu, sabit mesh. Atışta geri teper, yürürken tekerlek döner. ----
    Transform[] guns;
    Transform[,] wheels;
    float[] recoilStart;
    float wheelAngle;
    Vector3 lastGunCenter;
    const float WheelRadius = 0.61f, RecoilDistance = 0.9f;

    void UpdateGuns(UnitDefinition def, float dt)
    {
        int n = battalion.GunCount;
        if (guns == null || guns.Length != n)
        {
            if (guns != null) foreach (var g in guns) Destroy(g.gameObject);
            guns = new Transform[n];
            wheels = new Transform[n, 2];
            recoilStart = new float[n];
            for (int g = 0; g < n; g++)
            {
                guns[g] = Instantiate(def.gunPrefab, transform).transform;
                wheels[g, 0] = guns[g].Find("Wheel_L");
                wheels[g, 1] = guns[g].Find("Wheel_R");
                recoilStart[g] = -99f;
            }
            lastGunCenter = transform.position;
        }
        // Yürüme: ileri gidilen mesafe kadar tekerlek döner.
        wheelAngle += Vector3.Dot(transform.position - lastGunCenter, transform.forward) / WheelRadius * Mathf.Rad2Deg;
        lastGunCenter = transform.position;
        var spin = Quaternion.Euler(wheelAngle, 0f, 0f);
        for (int g = 0; g < n; g++)
        {
            // Geri tepme: anında geri, ~1,2 sn'de mürettebat yerine iter.
            float since = Time.time - recoilStart[g];
            float k = since < 0f ? 0f : since < 0.08f ? since / 0.08f : Mathf.Max(0f, 1f - (since - 0.08f) / 1.2f);
            Vector3 local = battalion.GunLocalCenter(g) + Vector3.back * (RecoilDistance * k);
            local.y = Battlefield.Height(transform.TransformPoint(local)) - transform.position.y;
            guns[g].localPosition = local;
            guns[g].localRotation = Quaternion.identity;
            if (wheels[g, 0] != null) wheels[g, 0].localRotation = spin;
            if (wheels[g, 1] != null) wheels[g, 1].localRotation = spin;
        }
    }

    // Boşluk doldurma (hat/kolon/kare): her filede hayattakiler öne kayar; ölünün yerini arkadaki alır. Kama sabit.
    void RemapSlots(AliveMask alive, int count)
    {
        var type = battalion.Type.Value;
        int width = Formation.EffectiveWidth(type, battalion.FormationWidth.Value, count);
        if (alive.Count == remapAlive && width == remapWidth && type == remapType) return;
        remapAlive = alive.Count; remapWidth = width; remapType = type;
        if (type == FormationType.Wedge || width <= 0) { for (int i = 0; i < count; i++) vslot[i] = i; return; }
        for (int f = 0; f < width; f++)
        {
            int rank = 0;
            for (int i = f; i < count; i += width)
            {
                if (!alive.Get(i)) { vslot[i] = i; continue; } // ölü: cesedi yerinde
                vslot[i] = rank * width + f;
                rank++;
            }
        }
    }

    // Sendeleme eğimi: geriye yaslanıp toparlanma (sinüs) ya da düşüp kalkma (hızlı düşer, yatar, kalkar).
    Quaternion Tilt(int i, float t)
    {
        float u = (t - staggerStart[i]) / Mathf.Max(0.01f, staggerLen[i]);
        if (u < 0f || u > 1f || staggerClip[i] >= 0) return Quaternion.identity;
        float e = Mathf.Abs(staggerTilt[i]) > 60f ? (u < 0.15f ? u / 0.15f : u > 0.75f ? (1f - u) / 0.25f : 1f)
                                                 : Mathf.Sin(Mathf.PI * u);
        return Quaternion.Euler(staggerTilt[i] * e, 0f, 0f);
    }

    // Klip varsa (sendeleme, düşüp kalkma, şaha kalkma) onu oynatır; yoksa gövdeyi eğer.
    void Stagger(int i, float tilt, float seconds, int clip = -1)
    {
        if (Time.time - staggerStart[i] < staggerLen[i]) return; // zaten sendeliyor
        var vat = battalion.Definition.vat;
        staggerClip[i] = vat != null ? clip : -1;
        staggerStart[i] = Time.time;
        staggerLen[i] = staggerClip[i] >= 0 ? vat.clips[clip].Length(vat.fps) : seconds;
        staggerTilt[i] = tilt;
    }

    // Çarpma (sunucudan): bu bölüğün temas eden askerleri savrulur, bir kısmı düşer; kargıya çarpan atlılar şaha kalkar.
    public void ShowImpact(BattalionView attacker, float knock, float rebound)
    {
        if (!enabled || positions == null || attacker == null || attacker.positions == null) return;
        Vector3 dir = attacker.transform.forward; dir.y = 0f; dir.Normalize();
        var alive = battalion.Alive.Value;
        var attackerObb = attacker.battalion.GetObb();
        if (knock > 0.05f)
            for (int i = 0; i < positions.Length; i++)
            {
                if (!alive.Get(i)) continue;
                float d = CombatMath.DistanceToObb(attackerObb, new Vector2(positions[i].x, positions[i].z));
                float reach = 3f + knock * 2f;
                if (d > reach) continue;
                float k = 1f - d / reach;
                velocities[i] += dir * (knock * 3f * k) + Vector3.Cross(Vector3.up, dir) * Random.Range(-1f, 1f) * knock * k;
                if (knock > 1.2f && Random.value < 0.35f * k && !battalion.Definition.mounted)
                    Stagger(i, -80f, Random.Range(1.4f, 2.2f), clipFallRise); // yere düşer
                else Stagger(i, -25f * k, 0.7f, clipStagger);
            }
        if (rebound > 0.05f)
        {
            var defenderObb = battalion.GetObb();
            var aAlive = attacker.battalion.Alive.Value;
            bool mounted = attacker.battalion.Definition.mounted;
            for (int i = 0; i < attacker.positions.Length; i++)
            {
                if (!aAlive.Get(i)) continue;
                float d = CombatMath.DistanceToObb(defenderObb, new Vector2(attacker.positions[i].x, attacker.positions[i].z));
                if (d > 5f) continue;
                attacker.velocities[i] -= dir * rebound * 2.5f;
                attacker.Stagger(i, mounted ? -32f : -20f, mounted ? 1.0f : 0.6f, mounted ? attacker.clipRear : attacker.clipStagger); // at şaha kalkar
            }
        }
    }

    // Gülle: sunucudan gerçek atış (top, namlu, düşüş, sekiş sonu). Ölümler AliveMask ile ayrıca gelir.
    public void ShowBall(int gun, Vector3 muzzle, Vector3 impact, Vector3 end, float flight)
    {
        if (!enabled) return;
        lastFire = Time.time;
        if (recoilStart != null && gun < recoilStart.Length) recoilStart[gun] = Time.time;
        Smoke();
        Projectiles.FireBall(battalion.Definition.soldierMaterial, muzzle, impact, end, flight);
    }

    // Asker takibi: fark başına hız (1/sn) ve askerin bölüğe göre ne kadar çevik olduğu (ivme çarpanı).
    const float FollowGain = 1.6f, SoldierAgility = 3f;

    // LOD eşikleri (m, kamera → bölüğün en yakın noktası). Gölge zaten URP'de 50 m'de biter; ötesine hiç göndermeyiz.
    const float LodNear = 35f, LodMid = 70f, LodFar = 130f, ShadowRange = 55f;

    static int Fallback(int clip, int other) => clip >= 0 ? clip : other;

    // Bölük bayrağı: sancaktarın sağ elinde direk, tepesinde takım renginde bez. Rüzgâr bütün haritada tek
    // yönden eser (bayraklar aynı yöne dalgalansın); bez dalgası shader'da.
    const float PoleHeight = 5f, FlagLength = 1.7f, FlagHeight = 1.1f;
    static readonly Vector3 Wind = new Vector3(0.8f, 0f, 0.6f);
    static Mesh flagMesh, poleMesh;
    MaterialPropertyBlock flagProps;

    void DrawFlag(Vector3 bearer, Quaternion look, Color team)
    {
        var roster = battalion.Roster;
        if (roster.flagMaterial == null || roster.poleMaterial == null) return;
        flagMesh ??= BuildFlagMesh();
        poleMesh ??= Resources.GetBuiltinResource<Mesh>("Cylinder.fbx"); // 2 m boy, 1 m çap, merkezde
        flagProps ??= new MaterialPropertyBlock();
        flagProps.SetColor(TeamColorId, team);
        var emblem = MatchManager.Current != null ? MatchManager.Current.FactionOf(battalion.Team.Value)?.flagEmblem : null;
        flagProps.SetTexture(BaseMapId, emblem != null ? emblem : Texture2D.whiteTexture);

        float k = battalion.Definition.bannerScale; // komutan bayrağı büyük
        Vector3 hand = bearer + look * new Vector3(0.35f, 0f, 0.15f);
        var bounds = new Bounds(hand + Vector3.up * (PoleHeight * k * 0.5f), Vector3.one * (PoleHeight + FlagLength) * k * 2f);
        Graphics.RenderMesh(new RenderParams(roster.poleMaterial) { worldBounds = bounds },
            poleMesh, 0, Matrix4x4.TRS(hand + Vector3.up * (PoleHeight * k * 0.5f), Quaternion.identity, new Vector3(0.06f * k, PoleHeight * k * 0.5f, 0.06f * k)));
        var top = hand + Vector3.up * (PoleHeight * k - 0.1f);
        Graphics.RenderMesh(new RenderParams(roster.flagMaterial) { worldBounds = bounds, matProps = flagProps },
            flagMesh, 0, Matrix4x4.TRS(top, Quaternion.FromToRotation(Vector3.right, Wind.normalized), Vector3.one * k));
    }

    // Bez: x = direkten uzaklık (0..FlagLength), y = tepeden aşağı (0..−FlagHeight). Dalga için ızgara.
    static Mesh BuildFlagMesh()
    {
        const int nx = 12, ny = 4;
        var v = new Vector3[(nx + 1) * (ny + 1)];
        var uv = new Vector2[v.Length];
        var n = new Vector3[v.Length];
        for (int y = 0; y <= ny; y++)
            for (int x = 0; x <= nx; x++)
            {
                int i = y * (nx + 1) + x;
                v[i] = new Vector3(FlagLength * x / nx, -FlagHeight * y / ny, 0f);
                uv[i] = new Vector2((float)x / nx, 1f - (float)y / ny);
                n[i] = Vector3.forward;
            }
        var tris = new int[nx * ny * 6];
        int t = 0;
        for (int y = 0; y < ny; y++)
            for (int x = 0; x < nx; x++)
            {
                int a = y * (nx + 1) + x, b = a + 1, c = a + nx + 1, d = c + 1;
                tris[t++] = a; tris[t++] = b; tris[t++] = c;
                tris[t++] = b; tris[t++] = d; tris[t++] = c;
            }
        var mesh = new Mesh { name = "Flag", vertices = v, uv = uv, normals = n, triangles = tris };
        mesh.bounds = new Bounds(new Vector3(FlagLength * 0.5f, -FlagHeight * 0.5f, 0f), new Vector3(FlagLength + 1f, FlagHeight + 1f, 1f));
        return mesh;
    }

    // Temastaki düşman bölüklerin, bizim dikdörtgene yakın hayattaki askerleri (kare başına bir kez).
    Obb foeObb;
    Obb Foe() => foeObb;

    bool CollectNearFoes(in Obb mine, AliveMask myAlive)
    {
        nearFoes.Clear();
        bool any = false;
        foreach (var v in Views)
        {
            var other = v.battalion;
            if (v == this || v.positions == null || !other.IsSpawned || other.Team.Value == battalion.Team.Value) continue;
            var theirs = other.GetObb();
            if (!CombatMath.Overlaps(mine, theirs, 2f)) continue;
            if (!any) foeObb = theirs; // shortcut: birden çok düşmanla temasta ilk düşmanın kenarına göre seçer
            any = true;
            var theirAlive = other.Alive.Value;
            for (int j = 0; j < v.positions.Length; j++)
            {
                if (!theirAlive.Get(j)) continue;
                Vector3 p = v.positions[j];
                if (CombatMath.DistanceToObb(mine, new Vector2(p.x, p.z)) < EngageDepth) nearFoes.Add(p);
            }
        }
        return any && nearFoes.Count > 0;
    }

    bool NearestFoe(Vector3 from, out Vector3 foe)
    {
        foe = default;
        float best = float.MaxValue;
        foreach (var p in nearFoes)
        {
            float d = (p - from).sqrMagnitude;
            if (d < best) { best = d; foe = p; }
        }
        return best < float.MaxValue;
    }

    // Salvo efekti: tamamen kozmetik, sunucu kaybı zaten çözdü (mermi varınca). Atan askerlerden (tüfekte ön
    // saflar) hedef bölüğün askerlerine mermiler; isabet dağınıklığı mesafeyle büyür. Sayı görsel için sınırlı.
    const int MaxVisualShots = 80;

    public void ShowVolley(BattalionView targetView, Vector3 targetPosition)
    {
        if (!enabled || positions == null) return;
        lastFire = Time.time;
        var def = battalion.Definition;
        bool firearm = def.firearmMoraleMultiplier > 1f;
        if (firearm) Smoke();

        var alive = battalion.Alive.Value;
        int count = battalion.SoldierCount.Value;
        int width = Formation.EffectiveWidth(battalion.Type.Value, battalion.FormationWidth.Value, count);
        int firing = def.shootingRanks > 0 ? Mathf.Min(count, width * def.shootingRanks) : count; // ön saflar
        int shots = Mathf.Min(MaxVisualShots, CombatMath.Shooters(battalion.AliveCount, width, def.shootingRanks));
        var material = def.soldierMaterial;
        for (int k = 0; k < shots; k++)
        {
            int slot = Random.Range(0, count);
            for (int tries = 0; tries < 12 && (!alive.Get(slot) || vslot[slot] >= firing); tries++) slot = Random.Range(0, count);
            if (!alive.Get(slot)) continue;
            Vector3 from = positions[slot] + Vector3.up * 1.4f + transform.forward * 0.4f;
            Vector3 aim = targetView != null && targetView.RandomSoldier(out Vector3 p) ? p : Battlefield.OnGround(targetPosition);
            float distance = Vector3.Distance(from, aim);
            Vector2 miss = Random.insideUnitCircle * (0.8f + distance * 0.04f);
            Vector3 to = aim + new Vector3(miss.x, firearm ? 1.1f : 0f, miss.y); // kurşun göğüs hizası, ok yere
            Projectiles.Fire(material, from, to, def.FlightTime(distance) * Random.Range(0.92f, 1.08f), firearm);
        }
    }

    // Rastgele hayattaki bir askerin (istemcideki) yeri: mermiler bölüğün geneline dağılsın.
    public bool RandomSoldier(out Vector3 position)
    {
        position = default;
        if (positions == null || !battalion.IsSpawned) return false;
        var alive = battalion.Alive.Value;
        for (int tries = 0; tries < 8; tries++)
        {
            int i = Random.Range(0, positions.Length);
            if (!alive.Get(i)) continue;
            position = positions[i];
            return true;
        }
        return false;
    }

    // Menzil yayı: sadece seçili atıcıda. Bölüğe bağlı (yerel koordinat) → bölükle birlikte döner/kayar.
    // Merkezden menzil yarıçapında, önde ±FireArcDegrees; iki kenar çizgisiyle kapalı yelpaze.
    void UpdateRangeArc()
    {
        bool show = Selected && battalion.IsRanged && !battalion.IsRouting;
        if (!show)
        {
            if (rangeArc != null) rangeArc.enabled = false;
            return;
        }
        if (rangeArc == null)
        {
            rangeArc = new GameObject("RangeArc").AddComponent<LineRenderer>();
            rangeArc.transform.SetParent(transform, false);
            rangeArc.useWorldSpace = false;
            rangeArc.loop = true;
            rangeArc.widthMultiplier = 0.35f;
            rangeArc.material = new Material(battalion.Roster.smokeMaterial) { mainTexture = Texture2D.whiteTexture };
            rangeArc.startColor = rangeArc.endColor = new Color(1f, 0.9f, 0.4f, 0.55f);
            float range = battalion.Definition.range, min = battalion.Definition.minRange;
            const int steps = 40;
            // Dış yay (menzil) soldan sağa, iç yay (en kısa menzil; topçu) sağdan sola; iç yay yoksa merkez noktası.
            int inner = min > 0f ? steps + 1 : 1;
            var points = new Vector3[steps + 1 + inner];
            for (int k = 0; k <= steps; k++)
            {
                float a = Mathf.Lerp(-CombatMath.FireArcDegrees, CombatMath.FireArcDegrees, k / (float)steps) * Mathf.Deg2Rad;
                points[k] = new Vector3(Mathf.Sin(a) * range, Battalion.OverlayY, Mathf.Cos(a) * range);
                if (min > 0f) points[steps + 1 + (steps - k)] = new Vector3(Mathf.Sin(a) * min, Battalion.OverlayY, Mathf.Cos(a) * min);
            }
            if (min <= 0f) points[steps + 1] = Vector3.up * Battalion.OverlayY;
            rangeArc.positionCount = points.Length;
            arcBase = points;
            arcPoints = new Vector3[points.Length];
        }
        // Tepelerde yay yerin içinde kalmasın: her karede noktaları araziye oturt.
        for (int k = 0; k < arcBase.Length; k++)
        {
            Vector3 b = arcBase[k]; b.y = 0f;
            b.y = Battalion.OverlayY + Battlefield.Height(transform.TransformPoint(b)) - transform.position.y;
            arcPoints[k] = b;
        }
        rangeArc.SetPositions(arcPoints);
        rangeArc.enabled = true;
    }

    // Ölüm efekti: düşen askerin ayağından küçük toz bulutu (atlıda büyük). Bütün bölükler TEK parçacık
    // sistemini paylaşır (Emit), asker başına obje yok. Kozmetik; sunucu kaybı zaten çözdü.
    static ParticleSystem dust;
    public static int DustParticles => dust != null ? dust.particleCount : 0; // ölçüm için

    static Material dustMaterial;

    void DeathDust(Vector3 at, bool mounted)
    {
        dustMaterial ??= battalion.Roster.smokeMaterial;
        if (mounted) EmitDust(at, 2.6f, 5);
        else EmitDust(at, 1.6f, 3);
    }

    // Paylaşılan toz (ölüm, ok/kurşun düşmesi). Materyal ilk görünen bölüğün roster'ından.
    public static void EmitDust(Vector3 at, float size, int n)
    {
        if (dustMaterial == null && Views.Count > 0) dustMaterial = Views[0].battalion.Roster.smokeMaterial;
        if (dustMaterial == null) return;
        if (dust == null) dust = CreateDust(dustMaterial);
        var p = new ParticleSystem.EmitParams
        {
            position = at + Vector3.up * 0.3f,
            applyShapeToPosition = true,
        };
        for (int k = 0; k < n; k++)
        {
            p.startSize = size * Random.Range(0.7f, 1.3f);
            p.velocity = new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(0.3f, 0.9f), Random.Range(-0.6f, 0.6f));
            dust.Emit(p, 1);
        }
    }

    static ParticleSystem CreateDust(Material material)
    {
        var ps = new GameObject("DeathDust").AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = true; // hep çalışır, kendisi yaymaz (emission kapalı); parçacıklar sadece Emit ile gelir
        main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.5f, 2.5f);
        main.startColor = new Color(0.45f, 0.36f, 0.25f, 1f); // toprak rengi (gri zeminde seçilsin)
        main.gravityModifier = 0.05f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 600;
        var emission = ps.emission;
        emission.enabled = false;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.4f;
        var fade = ps.colorOverLifetime;
        fade.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0.7f, 0.4f), new GradientAlphaKey(0f, 1f) });
        fade.color = gradient;
        var grow = ps.sizeOverLifetime;
        grow.enabled = true;
        grow.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.6f));
        var drag = ps.limitVelocityOverLifetime;
        drag.enabled = true;
        drag.drag = 1.5f;
        ps.GetComponent<ParticleSystemRenderer>().material = material;
        ps.Play();
        return ps;
    }

    // Barut dumanı: asker başına değil, bölüğün önünde TEK bulut (seyrek, büyük kartlar → az overdraw).
    // shortcut: duman görüşü kapatmıyor; sis mekaniği (dumanın ardını görememe) sonraki iş.
    ParticleSystem smoke;

    void Smoke()
    {
        var material = battalion.Roster.smokeMaterial;
        if (material == null) return;
        if (smoke == null) smoke = CreateSmoke(material);

        var half = battalion.HalfExtents(out _);
        smoke.transform.SetPositionAndRotation(Battlefield.OnGround(transform.position) + transform.forward * (half.y + 2f) + Vector3.up, transform.rotation);
        var shape = smoke.shape;
        shape.scale = new Vector3(half.x * 2f, 1f, 2f);
        smoke.Play();
    }

    static ParticleSystem CreateSmoke(Material material)
    {
        var ps = new GameObject("VolleySmoke").AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = false;
        main.playOnAwake = false;
        main.duration = 0.2f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 9f);
        main.startSize = new ParticleSystem.MinMaxCurve(5f, 9f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 1.2f);
        main.startColor = new Color(0.85f, 0.85f, 0.82f, 0.8f);
        main.gravityModifier = -0.02f; // hafifçe yükselir
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 16;

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 12) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;

        var fade = ps.colorOverLifetime;
        fade.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0.6f, 0.5f), new GradientAlphaKey(0f, 1f) });
        fade.color = gradient;

        var grow = ps.sizeOverLifetime;
        grow.enabled = true;
        grow.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.7f, 1f, 1.4f));

        ps.GetComponent<ParticleSystemRenderer>().material = material;
        return ps;
    }

    void OnDestroy()
    {
        if (smoke != null) Destroy(smoke.gameObject, 9f); // bulut dağılsın
    }

    // Etiket: tip + sayı, formasyon, durum, moral çubuğu. Takım rengi; kaçarken yanıp söner.
    void OnGUI()
    {
        var cam = Camera.main;
        if (cam == null || !battalion.IsSpawned) return;

        Vector3 screen = cam.WorldToScreenPoint(Battlefield.OnGround(transform.position) + Vector3.up * 4f);
        if (screen.z < 0f) return;

        labelStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        bool routing = battalion.IsRouting;
        if (routing && Mathf.Repeat(Time.time, 0.6f) < 0.3f) return;
        GUI.color = Selected ? Color.white : TeamColor;
        string formation = Formation.DisplayName(battalion.Type.Value) + (battalion.Loose.Value ? " · açık düzen" : "") + (battalion.HoldGround.Value ? " · yerini koru" : "") + (battalion.IsTransitioning ? " (diziliyor…)" : "");
        string state = Morale.DisplayName(battalion.Status.Value) + " · "
                       + (battalion.InCombat.Value ? "⚔ " : "") + (battalion.Running.Value ? "koşu " : "")
                       + $"yorgunluk %{100 - battalion.StaminaPercent.Value}";
        if (battalion.IsRanged) state += battalion.HoldFire.Value ? " · ATEŞİ TUT" : " · ateş serbest";
        if (battalion.Inspired.Value) state += " · ★ komutan";
        string text = $"{(Selected ? "▶ " : "")}{battalion.Definition.displayName} {battalion.AliveCount}\n{formation}\n{state}";
        float top = Screen.height - screen.y - 30f;
        GUI.Label(new Rect(screen.x - 100f, top, 200f, 60f), text, labelStyle);

        // Moral çubuğu: yeşil > sarı > kırmızı
        float morale = battalion.MoralePercent.Value / 100f;
        var bar = new Rect(screen.x - 40f, top + 60f, 80f, 6f);
        GUI.color = Color.black;
        GUI.DrawTexture(bar, Texture2D.whiteTexture);
        GUI.color = morale >= Morale.ShakenBelow / 100f ? Color.green : routing ? Color.red : Color.yellow;
        GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * morale, bar.height), Texture2D.whiteTexture);

        // Doldurma çubuğu: rakibin atıcısında da görünür — "ateş etti, şimdi süvari gönder" buradan okunur.
        // shortcut: halka yerine çubuk; etiket UI'ı M8'de.
        if (battalion.IsRanged)
        {
            double left = battalion.ReloadEndTime.Value - battalion.NetworkManager.ServerTime.Time;
            float ready = left <= 0 ? 1f : 1f - (float)(left / battalion.Definition.reloadTime);
            var reload = new Rect(bar.x, bar.y + 9f, bar.width, bar.height);
            GUI.color = Color.black;
            GUI.DrawTexture(reload, Texture2D.whiteTexture);
            GUI.color = ready >= 1f ? Color.cyan : new Color(0.2f, 0.4f, 0.6f);
            GUI.DrawTexture(new Rect(reload.x, reload.y, reload.width * ready, reload.height), Texture2D.whiteTexture);
            if (ready < 1f) GUI.Label(new Rect(screen.x - 60f, reload.y + 4f, 120f, 20f), "DOLDURUYOR", labelStyle);
            // Kurulum (topçu): kurulmadan ateş yok; rakip de görür ("şimdi yürüyor, vurulabilir").
            else if (!battalion.IsDeployed)
                GUI.Label(new Rect(screen.x - 70f, reload.y + 4f, 140f, 20f), $"KURULUYOR %{Mathf.RoundToInt(battalion.Deploy01 * 100f)}", labelStyle);
        }
        GUI.color = Color.white;
    }
}
