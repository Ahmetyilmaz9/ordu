using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

// Ağdaki tek birim: bölük. Askerler ağda yok, istemcide BattalionView hesaplar.
// Simülasyon SADECE sunucuda; istemciler transform'u NetworkTransform ile alır.
[RequireComponent(typeof(NetworkObject))]
public class Battalion : NetworkBehaviour
{
    public const float OverlayY = 0.35f; // yerdeki çizgiler (bölge, menzil, emir yolu) zeminin biraz üstünde, tepeyi izler
    public const float MapHalfSize = 400f; // 800 m (Total War gibi): ordular birbirini gözcüyle arar; hat piyadesi uçtan uca ~9 dk
    public const int MinLineWidth = 4;

    public static readonly List<Battalion> All = new List<Battalion>();

    [SerializeField] UnitRoster roster;
    UnitDefinition definition; // roster[UnitIndex]; spawn'da iki tarafta da aynı asset'ten
    public UnitDefinition Definition => definition;
    // Sunucu saati. Denge testinde (-botvsbot) simülasyon gerçek zamandan hızlı koşar; NGO saati gerçek zamanla
    // ilerlediği için orada oyun saati kullanılır (istemci yok, karşılaştırma tutarlı).
    public static double Now => BalanceStats.Enabled ? Time.timeAsDouble : NetworkManager.Singleton.ServerTime.Time;
    public UnitRoster Roster => roster;

    public readonly NetworkVariable<byte> UnitIndex = new NetworkVariable<byte>();
    public readonly NetworkVariable<bool> HoldFire = new NetworkVariable<bool>();
    public readonly NetworkVariable<double> ReloadEndTime = new NetworkVariable<double>(); // sunucu zamanı
    // Kurulum (deployTime > 0): bu sunucu zamanından sonra kurulu. Hareket ederken NotDeployed.
    public const double NotDeployed = double.MaxValue;
    public readonly NetworkVariable<double> DeployReadyTime = new NetworkVariable<double>();

    // Spawn'dan önce sunucunun verdiği başlangıç değerleri.
    byte pendingTeam, pendingUnit;

    public readonly NetworkVariable<byte> Team = new NetworkVariable<byte>();
    public readonly NetworkVariable<FormationType> Type = new NetworkVariable<FormationType>();
    public readonly NetworkVariable<int> FormationWidth = new NetworkVariable<int>(); // hat genişliği
    public readonly NetworkVariable<int> SoldierCount = new NetworkVariable<int>();   // slot sayısı (ölüler dahil)
    public readonly NetworkVariable<AliveMask> Alive = new NetworkVariable<AliveMask>();
    public readonly NetworkVariable<double> TransitionEndTime = new NetworkVariable<double>(); // sunucu zamanı
    public readonly NetworkVariable<bool> Running = new NetworkVariable<bool>();
    public readonly NetworkVariable<byte> StaminaPercent = new NetworkVariable<byte>(100);
    public readonly NetworkVariable<bool> InCombat = new NetworkVariable<bool>();
    public readonly NetworkVariable<MoraleState> Status = new NetworkVariable<MoraleState>();
    public readonly NetworkVariable<byte> MoralePercent = new NetworkVariable<byte>(100);
    public readonly NetworkVariable<short> BannerSlot = new NetworkVariable<short>(); // sancaktar
    public readonly NetworkVariable<bool> Inspired = new NetworkVariable<bool>(); // bir auranın içinde (etikette gösterilir)
    public readonly NetworkVariable<bool> Loose = new NetworkVariable<bool>(); // açık düzen (M8d)
    public readonly NetworkVariable<bool> HoldGround = new NetworkVariable<bool>(); // yerini koru (M8d): kovalamaz, kendiliğinden koşmaz

    // Asker arası mesafe: açık düzende ×LooseSpacing. Bütün slot/dikdörtgen hesabı buradan okur.
    public float Spacing => definition.slotSpacing * (Loose.Value ? CombatMath.LooseSpacing : 1f);

    // Açık/sık düzen: geçiş sayılır (yavaş ve savunmasız) — zamanlaması oyuncunun kararı.
    [Rpc(SendTo.Server)]
    public void SetLooseRpc(bool loose, RpcParams rpcParams = default)
    {
        if (rpcParams.Receive.SenderClientId != OwnerClientId || IsRouting || definition.fixedFormation || Loose.Value == loose) return;
        Loose.Value = loose;
        StartTransition();
    }

    // Yerini koru: saldırı emrinde hedef kaçarsa kovalamaz (durur), yaklaşırken kendiliğinden koşuya geçmez.
    [Rpc(SendTo.Server)]
    public void SetHoldGroundRpc(bool hold, RpcParams rpcParams = default)
    {
        if (rpcParams.Receive.SenderClientId != OwnerClientId) return;
        HoldGround.Value = hold;
    }

    // Sunucu: bu karede etkiyen aura (CombatSystem her kare yazar; en güçlüsü geçerli, üst üste binmez).
    public float AuraAttack { get; private set; } = 1f;
    public float AuraMorale { get; private set; } = 1f;

    public void ServerSetAura(float attack, float moraleFactor)
    {
        AuraAttack = attack;
        AuraMorale = moraleFactor;
        bool on = attack > 1f || moraleFactor < 1f;
        if (Inspired.Value != on) Inspired.Value = on;
    }

    // Aura veriyor mu: komutan sadece kendisi çarpışırken (ve kaçmıyorken).
    public bool AuraActive => definition.auraRadius > 0f && !IsRouting && AliveCount > 0
                              && (!definition.auraOnlyInCombat || InCombat.Value);

    Vector3 destination;
    Quaternion finalFacing;
    bool moving, hasFinalFacing;

    // Sunucu: saldırı emrinin hedefi (takip edilir; atıcı menzilde durur ve önce buna ateş eder).
    public Battalion AttackTarget { get; private set; }

    public const float MeleePenetration = 3f;   // hatlar bu kadar iç içe geçebilir (kutu kenarında durmasın)
    public const float AutoChargeDistance = 35f; // saldırıda yakın dövüşçü hedefe bu kadar kala kendiliğinden koşar
    bool autoCharge;
    float currentSpeed; // sunucu: hızlanma/yavaşlama ile gerçek yürüyüş hızı
    float stamina = 1f;
    float morale = 100f, moraleCeiling = 100f;
    float recentLosses; // hızlı kayıp şoku için, zamanla söner
    bool bannerLost;

    // Sunucu: bu karedeki gerçek hız (şarj darbesi bundan hesaplanır).
    public float ServerSpeed { get; private set; }
    public float Stamina01 => IsServer ? stamina : StaminaPercent.Value / 100f;
    public int AliveCount => Alive.Value.Count;

    // Sunucu: Spawn'dan önce çağrılır.
    public void ServerInit(byte team, byte unitIndex)
    {
        pendingTeam = team;
        pendingUnit = unitIndex;
    }

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            Team.Value = pendingTeam;
            UnitIndex.Value = (byte)Mathf.Min(pendingUnit, roster.units.Length - 1);
        }
        definition = roster.units[UnitIndex.Value];
        All.Add(this);
        if (!IsServer) return;

        Type.Value = FormationType.Line;
        FormationWidth.Value = definition.defaultWidth;
        SoldierCount.Value = Mathf.Min(definition.soldierCount, AliveMask.Capacity);
        Alive.Value = AliveMask.Full(SoldierCount.Value);
        BannerSlot.Value = (short)FrontCenterAlive();
    }

    public bool IsRouting => Status.Value == MoraleState.Routing;

    // Ön safın ortasındaki hayattaki asker (sancaktar yeri).
    int FrontCenterAlive() =>
        CombatMath.PickCasualty(Type.Value, FormationWidth.Value, SoldierCount.Value, Spacing,
            Alive.Value, HitSide.Front, 0f);

    public override void OnNetworkDespawn() => All.Remove(this);

    // Geçiş sırasında bölük yavaş ve savunmasız.
    public bool IsTransitioning => NetworkManager != null && Now < TransitionEndTime.Value;

    public Vector2 HalfExtents(out float maxRadius) =>
        Formation.HalfExtents(Type.Value, FormationWidth.Value, SoldierCount.Value, Spacing, out maxRadius);

    public Vector3 SlotLocalOffset(int slot) =>
        Formation.SlotLocalOffset(Type.Value, slot, FormationWidth.Value, SoldierCount.Value, Spacing);

    public Vector3 SlotWorldPosition(int slot) => transform.TransformPoint(SlotLocalOffset(slot));

    // Yerdeki dikdörtgen: slot merkezleri + yarım asker payı.
    public Obb GetObb() => GetObb(transform.position);

    Obb GetObb(Vector3 position) =>
        new Obb(position, transform.right, transform.forward,
            HalfExtents(out _) + Vector2.one * (Spacing * 0.5f));

    // Dünya noktası bölüğün dikdörtgeni içinde mi (seçim için, bir slot payıyla).
    public bool Contains(Vector3 worldPoint)
    {
        Vector3 local = transform.InverseTransformPoint(worldPoint);
        Vector2 half = HalfExtents(out _) + Vector2.one * Spacing;
        return Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.z) <= half.y;
    }

    // facing sıfırsa varışta yön değişmez. lineWidth 0 ise genişlik değişmez.
    [Rpc(SendTo.Server)]
    public void MoveRpc(Vector3 target, Vector3 facing, int lineWidth, RpcParams rpcParams = default)
    {
        // Güven sınırı: sadece sahibi emir verebilir, değerler geçerli olmalı.
        if (rpcParams.Receive.SenderClientId != OwnerClientId || IsRouting) return;
        if (!IsFinite(target) || !IsFinite(facing)) return;
        ClearOrders(); // yeni emir sırayı siler
        StartMove(target, facing, lineWidth);
    }

    // Emir sırası (M8d, Shift + sağ tık): bölük boştaysa hemen, değilse mevcut hareket bitince sırayla.
    // Saldırı, dur, yeni (Shift'siz) emir ve kaçış sırayı siler.
    public const int MaxQueuedOrders = 8;
    readonly Queue<(Vector3 target, Vector3 facing, int width)> orders = new Queue<(Vector3, Vector3, int)>();

    [Rpc(SendTo.Server)]
    public void QueueMoveRpc(Vector3 target, Vector3 facing, int lineWidth, RpcParams rpcParams = default)
    {
        if (rpcParams.Receive.SenderClientId != OwnerClientId || IsRouting || MatchManager.Deploying) return;
        if (!IsFinite(target) || !IsFinite(facing) || orders.Count >= MaxQueuedOrders) return;
        if (!moving && AttackTarget == null) StartMove(target, facing, lineWidth);
        else orders.Enqueue((target, facing, lineWidth));
        QueuedOrders.Value = (byte)orders.Count;
    }

    // İstemci (sahibi) sıradaki noktaları çizmek için bekleyen emir sayısını bilir.
    public readonly NetworkVariable<byte> QueuedOrders = new NetworkVariable<byte>();

    void ClearOrders()
    {
        orders.Clear();
        if (QueuedOrders.Value != 0) QueuedOrders.Value = 0;
    }

    // Hareket bitti (ve saldırı yok): sıradaki emre geç.
    void NextOrder()
    {
        if (moving || AttackTarget != null || IsRouting || orders.Count == 0) return;
        var (target, facing, width) = orders.Dequeue();
        QueuedOrders.Value = (byte)orders.Count;
        StartMove(target, facing, width);
    }

    void StartMove(Vector3 target, Vector3 facing, int lineWidth)
    {
        AttackTarget = null; // yeni hareket emri saldırıyı bozar

        destination = new Vector3(
            Mathf.Clamp(target.x, -MapHalfSize, MapHalfSize), 0f,
            Mathf.Clamp(target.z, -MapHalfSize, MapHalfSize));
        moving = true;

        facing.y = 0f;
        hasFinalFacing = facing.sqrMagnitude > 0.01f;
        if (hasFinalFacing) finalFacing = Quaternion.LookRotation(facing);

        // Yerleştirme: yürümez, kendi bölgesi içinde anında yerine konur.
        if (MatchManager.Deploying)
        {
            transform.position = ArmyRules.ClampToZone(Team.Value, destination);
            if (hasFinalFacing) transform.rotation = finalFacing;
            moving = false;
        }

        if (lineWidth > 0 && Type.Value == FormationType.Line && !definition.fixedFormation)
        {
            // Genişlik yolda değişir, askerler yeni yerlerine akar; yavaşlatan geçiş sadece şekil değişiminde.
            FormationWidth.Value = Mathf.Clamp(lineWidth, MinLineWidth, SoldierCount.Value);
        }
    }

    [Rpc(SendTo.Server)]
    public void SetFormationRpc(FormationType type, RpcParams rpcParams = default)
    {
        if (rpcParams.Receive.SenderClientId != OwnerClientId || IsRouting || definition.fixedFormation) return;
        if (!System.Enum.IsDefined(typeof(FormationType), type) || type == Type.Value) return;

        Type.Value = type;
        StartTransition();
    }

    [Rpc(SendTo.Server)]
    public void SetRunRpc(bool run, RpcParams rpcParams = default)
    {
        if (rpcParams.Receive.SenderClientId != OwnerClientId || IsRouting) return;
        Running.Value = run;
    }

    // Ateşi tut / serbest bırak: salvoyu temasa saklamak oyunun merkez kararı.
    [Rpc(SendTo.Server)]
    public void SetHoldFireRpc(bool hold, RpcParams rpcParams = default)
    {
        if (rpcParams.Receive.SenderClientId != OwnerClientId || IsRouting) return;
        HoldFire.Value = hold;
    }

    public bool IsRanged => definition.range > 0f;
    public bool IsReloading => NetworkManager != null && Now < ReloadEndTime.Value;

    // Sunucu: salvo atıldı; doldurma başlar, istemciler kozmetik efekti çizer.
    public void ServerStartReload() => ReloadEndTime.Value = Now + definition.reloadTime;

    public void ServerFired(Battalion target)
    {
        ServerStartReload();

        // Efekt sadece atanı gören istemcilere: görmeyene gitse atanın yerini ele verir.
        var observers = new List<ulong>();
        foreach (ulong clientId in NetworkManager.ConnectedClientsIds)
            if (NetworkObject.IsNetworkVisibleTo(clientId)) observers.Add(clientId);
        if (observers.Count > 0)
            VolleyRpc(target.NetworkObject, target.transform.position, RpcTarget.Group(observers, RpcTargetUse.Temp));
    }

    // Kurulu mu: kurulum gerekmeyen birim hep kurulu.
    public bool IsDeployed => definition.deployTime <= 0f
                              || (NetworkManager != null && Now >= DeployReadyTime.Value);

    // Kurulum ilerlemesi (0–1), etiket için.
    public float Deploy01
    {
        get
        {
            if (IsDeployed) return 1f;
            if (DeployReadyTime.Value == NotDeployed) return 0f;
            return 1f - (float)((DeployReadyTime.Value - Now) / definition.deployTime);
        }
    }

    // Sunucu: duran bölük kurulmaya başlar, yürüyen kurulumu bozar. Yerleştirmede anında kurulu.
    void UpdateDeploy(bool walking)
    {
        if (definition.deployTime <= 0f) return;
        double next = DeployReadyTime.Value;
        if (MatchManager.Deploying) next = 0;
        else if (walking) next = NotDeployed;
        else if (next == NotDeployed) next = Now + definition.deployTime;
        if (next != DeployReadyTime.Value) DeployReadyTime.Value = next;
    }

    // Top g'nin bölük içindeki yeri: mürettebat slotlarının ortası (ölüler dahil, sabit).
    public Vector3 GunLocalCenter(int gun)
    {
        int count = SoldierCount.Value, width = Formation.EffectiveWidth(Type.Value, FormationWidth.Value, count);
        Vector3 sum = Vector3.zero;
        int n = 0;
        for (int i = 0; i < count; i++)
            if (CombatMath.GunOf(i, width, definition.filesPerGun) == gun) { sum += SlotLocalOffset(i); n++; }
        return n > 0 ? sum / n : Vector3.zero;
    }

    public int GunCount => CombatMath.GunCount(
        Formation.EffectiveWidth(Type.Value, FormationWidth.Value, SoldierCount.Value), definition.filesPerGun);

    // Sunucu: bir top ateşledi (gülle gerçek: atış anı, namlu, düşüş ve sekiş sonu görenlere gider).
    public void ServerFiredBall(int gun, Vector3 muzzle, Vector3 impact, Vector3 end, float flight)
    {
        var observers = new List<ulong>();
        foreach (ulong clientId in NetworkManager.ConnectedClientsIds)
            if (NetworkObject.IsNetworkVisibleTo(clientId)) observers.Add(clientId);
        if (observers.Count > 0)
            BallRpc((byte)gun, muzzle, impact, end, flight, RpcTarget.Group(observers, RpcTargetUse.Temp));
    }

    [Rpc(SendTo.SpecifiedInParams)]
    void BallRpc(byte gun, Vector3 muzzle, Vector3 impact, Vector3 end, float flight, RpcParams rpcParams) =>
        GetComponent<BattalionView>().ShowBall(gun, muzzle, impact, end, flight);

    // Hedef istemcide görünmüyorsa (sis) mermiler sadece konuma gider.
    [Rpc(SendTo.SpecifiedInParams)]
    void VolleyRpc(NetworkObjectReference target, Vector3 targetPosition, RpcParams rpcParams)
    {
        target.TryGet(out NetworkObject obj);
        GetComponent<BattalionView>().ShowVolley(obj != null ? obj.GetComponent<BattalionView>() : null, targetPosition);
    }

    // Sunucu: savaş sistemi bir askeri öldürür (bölüğün ağdan kalkmasını CombatSystem yapar).
    // moraleMultiplier: barut kuralı — tüfekle ölen asker daha çok moral kırar.
    public void ServerKill(int slot, float moraleMultiplier = 1f)
    {
        var mask = Alive.Value;
        mask.Set(slot, false);
        Alive.Value = mask;

        ServerMoraleHit(Morale.CasualtyLoss(SoldierCount.Value) * Morale.LossShock(recentLosses, SoldierCount.Value) * moraleMultiplier);
        recentLosses += 1f;
        if (slot == BannerSlot.Value)
        {
            // Sancak düştü: tek seferlik şok, ön saftan biri devralır.
            if (!bannerLost) ServerMoraleHit(Morale.BannerShock);
            bannerLost = true;
            BannerSlot.Value = (short)FrontCenterAlive();
        }
    }

    // Sunucu: moral kaybı (disiplin böler).
    // Aura moral kayıplarını hafifletir (toparlanmaya dokunmaz).
    public void ServerMoraleHit(float amount) => morale -= amount * AuraMorale / Mathf.Max(0.1f, definition.discipline);

    // Sunucu: bölük sahadan çıkıyor (hepsi öldü ya da kaçıp kenardan çıktı). Komutansa bütün ordu ceza yer.
    public void ServerLeaveField()
    {
        if (definition.lossArmyShock > 0f || definition.lossArmyCeilingDrop > 0f)
        {
            foreach (var other in All)
                if (other != this && other.Team.Value == Team.Value)
                    other.ServerArmyBlow(definition.lossArmyShock, definition.lossArmyCeilingDrop);
            MatchManager.ServerLeaderLost(Team.Value);
        }
        NetworkObject.Despawn();
    }

    // Ordu geneli darbe: tek seferlik şok (aura hafifletmez, komutan zaten yok) + kalıcı tavan düşüşü.
    void ServerArmyBlow(float shock, float ceilingDrop)
    {
        moraleCeiling = Mathf.Max(0f, moraleCeiling - ceilingDrop);
        morale = Mathf.Min(morale, moraleCeiling) - shock / Mathf.Max(0.1f, definition.discipline);
    }

    void UpdateMorale(float dt)
    {
        recentLosses = Morale.DecayRecentLosses(recentLosses, dt);
        if (IsRouting)
        {
            if (!EnemyWithin(Morale.EnemyNearRadius))
                morale += (Morale.RallyPerSec + (SteadyFriendWithin(Morale.FriendRadius) ? Morale.RallySupportPerSec : 0f)) * dt;
        }
        else if (!InCombat.Value) morale += Morale.RecoveryPerSec * dt;
        else if (stamina < 0.25f) ServerMoraleHit(Morale.FatiguePerSec * dt);

        morale = Mathf.Clamp(morale, 0f, moraleCeiling);
        byte percent = (byte)Mathf.RoundToInt(morale);
        if (percent != MoralePercent.Value) MoralePercent.Value = percent;

        var next = Morale.Evaluate(Status.Value, morale);
        if (next == Status.Value) return;

        if (next == MoraleState.Routing) StartRout();
        else if (IsRouting) Rally();
        Status.Value = next;
    }

    // Saldır: düşman bölüğe git ve savaş; hareket ederse takip et.
    [Rpc(SendTo.Server)]
    public void AttackRpc(NetworkObjectReference targetRef, RpcParams rpcParams = default)
    {
        if (rpcParams.Receive.SenderClientId != OwnerClientId || IsRouting || MatchManager.Deploying) return;
        // Güven sınırı: hedef var olmalı, düşman olmalı ve takım onu görüyor olmalı (sisli hedefe emir yok).
        if (!targetRef.TryGet(out NetworkObject obj) || !obj.TryGetComponent(out Battalion target)) return;
        if (target.Team.Value == Team.Value || !FogSystem.TeamSees(Team.Value, target)) return;
        AttackTarget = target;
        ClearOrders();
        hasFinalFacing = false;
    }

    [Rpc(SendTo.Server)]
    public void HaltRpc(RpcParams rpcParams = default)
    {
        if (rpcParams.Receive.SenderClientId != OwnerClientId || IsRouting) return;
        AttackTarget = null;
        moving = false;
        ClearOrders();
    }

    // Saldırı hedefini takip: hedef kaybolursa (öldü, kaçıp sise girdi) dur.
    void FollowAttackTarget(float dt)
    {
        var target = AttackTarget;
        if (target == null) return;
        if (!target.IsSpawned || !FogSystem.TeamSees(Team.Value, target) || HoldGround.Value && target.IsRouting)
        {
            AttackTarget = null;
            moving = false;
            return;
        }

        Vector3 to = target.transform.position - transform.position;
        to.y = 0f;
        if (IsRanged && to.magnitude <= RangeAgainst(target) * 0.85f)
        {
            // Menzilde: dur, hedefe dön (ateşi CombatSystem açar).
            moving = false;
            HalfExtents(out float maxRadius);
            float maxTurnDeg = Formation.MaxTurnRate(definition.runSpeed, maxRadius) * Mathf.Rad2Deg * dt;
            if (to.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), maxTurnDeg);
            return;
        }
        destination = new Vector3(target.transform.position.x, 0f, target.transform.position.z);
        autoCharge = !IsRanged && !HoldGround.Value && to.magnitude < AutoChargeDistance;
        moving = true;
    }

    void StartRout()
    {
        AttackTarget = null;
        ClearOrders();
        // Kontrol oyuncudan çıkar, kendi tarafının kenarına koşar (düşmanın arkasına değil). Yakındaki dostlar sarsılır.
        // Her kaçış moral tavanını düşürür: 75, 50, 25 → üçüncü kaçıştan toparlanılamaz (25 < RallyAbove).
        moraleCeiling -= Morale.CeilingDropPerRout;
        Vector3 p = transform.position;
        destination = Morale.FleePoint(Team.Value, p, MapHalfSize);
        moving = true;
        hasFinalFacing = false;

        foreach (var other in All)
            if (other != this && other.Team.Value == Team.Value && !other.IsRouting
                && (other.transform.position - p).sqrMagnitude < Morale.FriendRadius * Morale.FriendRadius)
                other.ServerMoraleHit(Morale.FriendRoutShock);
    }

    void Rally()
    {
        moving = false;
        Running.Value = false;
    }

    bool EnemyWithin(float radius)
    {
        foreach (var other in All)
            if (other.Team.Value != Team.Value && (other.transform.position - transform.position).sqrMagnitude < radius * radius)
                return true;
        return false;
    }

    bool SteadyFriendWithin(float radius)
    {
        foreach (var other in All)
            if (other != this && other.Team.Value == Team.Value && other.Status.Value == MoraleState.Steady
                && (other.transform.position - transform.position).sqrMagnitude < radius * radius)
                return true;
        return false;
    }

    // Yerleştirmede dizilim anında değişir; savaşta süre ister.
    void StartTransition()
    {
        if (!MatchManager.Deploying)
            TransitionEndTime.Value = Now + definition.formationChangeTime;
    }

    void Update()
    {
        if (!IsServer) return;

        float dt = Time.deltaTime;
        ServerSpeed = 0f;
        UpdateMorale(dt);
        autoCharge &= AttackTarget != null;
        bool runningNow = IsRouting || ((Running.Value || autoCharge) && moving && stamina > 0f); // kaçan yorgunluğa bakmaz
        stamina = Mathf.Clamp01(stamina + (runningNow ? -definition.staminaDrainPerSec : definition.staminaRegenPerSec) * dt);
        byte percent = (byte)Mathf.RoundToInt(stamina * 100f);
        if (percent != StaminaPercent.Value) StaminaPercent.Value = percent;

        if (!IsRouting) FollowAttackTarget(dt);
        if (moving) Move(runningNow, dt);
        else currentSpeed = 0f;
        NextOrder();
        UpdateDeploy(moving);

        // Kaçan bölük harita kenarına varınca sahadan çıkar (zaferde yok sayılır).
        Vector3 p = transform.position;
        if (IsRouting && Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.z)) >= MapHalfSize - 1f)
            ServerLeaveField();
    }

    void Move(bool running, float dt)
    {
        // Düz çizgi + yerel kaçınma: dost bölüğün içinden geçmez, yana sapar (AvoidFriends). Düşmana çarpınca durur.
        Vector2 half = HalfExtents(out float maxRadius);

        Vector3 toTarget = destination - transform.position;
        toTarget.y = 0f;
        float distance = toTarget.magnitude;

        // Total War gibi: bölük yerinde dönüp beklemez, emri aldığı an hedefe yürür. Yön (varış yönü
        // ya da yürüyüş yönü) yolda, dönüş hızı sınırıyla çevrilir; askerler yeni slotlarına akarak geçer.
        Quaternion wanted = hasFinalFacing ? finalFacing
            : distance > 0.3f ? Quaternion.LookRotation(toTarget) : transform.rotation;
        // Yürürken yön değiştiren hat kapı gibi iç kanadının etrafında döner (dış kanat yayı yürür → dönüş yarı hızda).
        // Dururken (varış yönüne dönerken) merkez etrafında döner.
        bool wheel = distance > 2f && Type.Value == FormationType.Line && !IsRouting && !InCombat.Value && half.x > 3f;
        float maxTurnDeg = Formation.MaxTurnRate(definition.runSpeed, wheel ? half.x * 2f : maxRadius) * Mathf.Rad2Deg * dt;
        Quaternion before = transform.rotation;
        transform.rotation = Quaternion.RotateTowards(before, wanted, maxTurnDeg);
        if (wheel)
        {
            float turned = Mathf.DeltaAngle(before.eulerAngles.y, transform.rotation.eulerAngles.y);
            if (Mathf.Abs(turned) > 1e-3f)
            {
                Vector3 pivot = transform.position + before * Vector3.right * (Mathf.Sign(turned) * half.x);
                Vector3 swung = pivot + Quaternion.Euler(0f, turned, 0f) * (transform.position - pivot);
                if (!BlockedByEnemy(swung, swung - transform.position)) transform.position = swung;
            }
        }

        if (distance < 0.3f)
        {
            // Vardı; varış yönüne dönmesi bitince dur.
            if (Quaternion.Angle(transform.rotation, wanted) <= 0.5f) moving = false;
            return;
        }

        // Geçişte (formasyon değişimi) yavaş.
        float targetSpeed = (running ? definition.runSpeed : definition.walkSpeed)
                            * (IsTransitioning ? definition.transitionSpeedFactor : 1f)
                            * (IsRouting ? 1f : DirectionSpeedFactor(Vector3.Dot(transform.forward, toTarget / distance))) // kaçan dönerken yavaşlamaz
                            * TerrainSpeedFactor(toTarget);
        // Hızlanma ve varışta yavaşlama (kütle hissi). Saldırıda hedefe frenlemeden girer (şarj).
        float accel = Mathf.Max(0.1f, definition.acceleration), brake = accel * 1.5f;
        if (AttackTarget == null) targetSpeed = Mathf.Min(targetSpeed, Mathf.Sqrt(2f * brake * distance) + 0.3f);
        currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, (targetSpeed > currentSpeed ? accel : brake) * dt);
        Vector3 dir = toTarget / distance;
        if (!IsRouting && !MatchManager.Deploying && !AvoidFriends(ref dir))
            currentSpeed = Mathf.Min(currentSpeed, targetSpeed * FriendSqueezeSpeed); // yol yok: arasından sıkışarak geçer
        Vector3 step = dir * Mathf.Min(currentSpeed * dt, distance);

        if (BlockedByEnemy(transform.position + step, step)) { currentSpeed = 0f; return; } // temas: içine giremez
        transform.position += step;
        ServerSpeed = step.magnitude / dt;
    }

    // Sunucu: itişme/çarpma bölüğü kaydırır (harita içinde). moralePerMeter: geri itilmenin moral bedeli.
    public void ServerDisplace(Vector3 delta, float moralePerMeter = 0f)
    {
        delta.y = 0f;
        Vector3 p = transform.position + delta;
        p.x = Mathf.Clamp(p.x, -MapHalfSize, MapHalfSize);
        p.z = Mathf.Clamp(p.z, -MapHalfSize, MapHalfSize);
        transform.position = p;
        if (moralePerMeter > 0f) ServerMoraleHit(moralePerMeter * delta.magnitude);
    }

    // Sunucu: çarpma görseli (savrulan ön saf, şaha kalkan atlar) bu bölüğü gören istemcilere.
    public void ServerShowImpact(Battalion attacker, float knock, float rebound)
    {
        var observers = new List<ulong>();
        foreach (ulong clientId in NetworkManager.ConnectedClientsIds)
            if (NetworkObject.IsNetworkVisibleTo(clientId)) observers.Add(clientId);
        if (observers.Count > 0)
            ImpactRpc(attacker.NetworkObject, knock, rebound, RpcTarget.Group(observers, RpcTargetUse.Temp));
    }

    [Rpc(SendTo.SpecifiedInParams)]
    void ImpactRpc(NetworkObjectReference attackerRef, float knock, float rebound, RpcParams rpcParams)
    {
        attackerRef.TryGet(out NetworkObject obj);
        var attackerView = obj != null ? obj.GetComponent<BattalionView>() : null;
        GetComponent<BattalionView>().ShowImpact(attackerView, knock, rebound);
    }

    // Sunucu: çarpmada hız söner (atlı kargıda durur; şarj eden hızını çarpmaya harcar).
    public void ServerAbsorbImpact(float keep) => currentSpeed *= Mathf.Clamp01(keep);

    // Arazi: ormanda yavaş (atlı çok), yokuş yukarı yavaş, aşağı biraz hızlı.
    float TerrainSpeedFactor(Vector3 direction) =>
        (Battlefield.InForest(transform.position) ? (definition.mounted ? Battlefield.ForestMountedSpeed : Battlefield.ForestSpeed) : 1f)
        * Battlefield.SlopeSpeedFactor(Battlefield.Grade(transform.position, direction));

    // Atıcının bu hedefe göre menzili: yüksekten uzağa, aşağıdan kısa.
    public float RangeAgainst(Battalion target) => definition.range
        * Battlefield.RangeFactor(Battlefield.Height(transform.position) - Battlefield.Height(target.transform.position));

    // Cepheye göre yürüyüş: ileri tam hız, yana ×0,75, geri ×0,5 (yönü koruyarak çekilmek yavaş ve pahalı).
    public static float DirectionSpeedFactor(float forwardDot) => Mathf.Lerp(0.5f, 1f, (Mathf.Clamp(forwardDot, -1f, 1f) + 1f) * 0.5f);

    // Dost bölük önünü kapatıyorsa yana sap (±25°, ±50°, ±75°; hedef tarafı önce). Kaçan, ölü ve hedefi kendi
    // içinde olan dost (oraya varmak istiyoruz) yok sayılır; zaten iç içe olduğumuz dosttan çıkmaya izin var.
    // Yol bulunamazsa false: çağıran yavaşlar ve sıkışarak geçer (kilitlenme olmasın).
    public const float FriendSqueezeSpeed = 0.35f;
    static readonly float[] AvoidAngles = { 25f, -25f, 50f, -50f, 75f, -75f };
    readonly List<Battalion> blockers = new List<Battalion>();

    bool AvoidFriends(ref Vector3 dir)
    {
        blockers.Clear();
        Obb now = GetObb(), atGoal = GetObb(destination);
        foreach (var other in All)
        {
            if (other == this || other.Team.Value != Team.Value || other.AliveCount == 0 || other.IsRouting) continue;
            Obb o = other.GetObb();
            if (CombatMath.Overlaps(now, o, -0.5f) || CombatMath.Overlaps(atGoal, o, -0.5f)) continue;
            blockers.Add(other);
        }
        if (blockers.Count == 0) return true;

        float look = Mathf.Max(3f, currentSpeed * 1.5f);
        if (PathFree(dir, look)) return true;
        float side = Vector3.Dot(Vector3.Cross(dir, destination - transform.position), Vector3.up) >= 0f ? 1f : -1f;
        foreach (float a in AvoidAngles)
        {
            Vector3 d = Quaternion.Euler(0f, a * side, 0f) * dir;
            if (PathFree(d, look)) { dir = d; return true; }
        }
        return false;
    }

    bool PathFree(Vector3 dir, float look)
    {
        for (float k = look * 0.5f; k <= look + 1e-3f; k += look * 0.5f)
        {
            Obb probe = GetObb(transform.position + dir * k);
            foreach (var b in blockers)
                if (CombatMath.Overlaps(probe, b.GetObb(), -0.5f)) return false;
        }
        return true;
    }

    // Yeni konum bir düşmanla çakışıyor ve adım ona doğruysa hareket yok.
    bool BlockedByEnemy(Vector3 next, Vector3 step)
    {
        if (IsRouting) return false; // kaçan kimseye takılmaz, düşmanın içinden geçip kaçar
        Obb self = GetObb(next);
        foreach (var other in All)
        {
            if (other == this || other.Team.Value == Team.Value) continue;
            Vector3 toOther = other.transform.position - next;
            if (Vector3.Dot(step, toOther) > 0f && CombatMath.Overlaps(self, other.GetObb(), -MeleePenetration))
                return true;
        }
        return false;
    }

    static bool IsFinite(Vector3 v) => float.IsFinite(v.x) && float.IsFinite(v.y) && float.IsFinite(v.z);
}
