using System.Linq;
using Unity.Netcode;
using Unity.Netcode.Components;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

// Editörde elle kurulum yerine menüden: Ordu/...
public static class OrduMenu
{
    const string ScenePath = "Assets/Scenes/Battle.unity";
    const string UnitsFolder = "Assets/Data/Units/";
    const string RosterPath = "Assets/Data/Units/Roster.asset";
    const string MaterialPath = "Assets/Art/Materials/Soldier.mat";
    const string SmokeMaterialPath = "Assets/Art/Materials/Smoke.mat";
    const string SmokeTexturePath = "Assets/Art/Textures/SmokePuff.png";
    const string PrefabPath = "Assets/Prefabs/Battalion.prefab";
    const string PrefabListPath = "Assets/DefaultNetworkPrefabs.asset";

    [MenuItem("Ordu/Savaş Sahnesini Kur")]
    static void BuildBattleScene()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        var prefab = BuildBattalionPrefab();

        // Önce kaydet: sahne asset'i olmadan NetworkManager ayarı ve sahne kimlikleri oturmaz.
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        EditorSceneManager.SaveScene(scene, ScenePath);

        Camera.main.gameObject.AddComponent<RtsCamera>(); // konumu kendisi yönetir

        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Ground";
        ground.transform.localScale = Vector3.one * (Battalion.MapHalfSize * 2f / 10f); // Plane 10 m

        var nmGo = new GameObject("NetworkManager");
        var nm = nmGo.AddComponent<NetworkManager>();
        var transport = nmGo.AddComponent<UnityTransport>();
        nm.NetworkConfig ??= new NetworkConfig();
        nm.NetworkConfig.NetworkTransport = transport;
        var prefabList = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>(PrefabListPath);
        if (!nm.NetworkConfig.Prefabs.NetworkPrefabsLists.Contains(prefabList))
            nm.NetworkConfig.Prefabs.NetworkPrefabsLists.Add(prefabList);

        nmGo.AddComponent<NetworkBootstrap>();
        var spawner = nmGo.AddComponent<BattalionSpawner>();
        Set(spawner, "battalionPrefab", prefab.GetComponent<Battalion>());
        Set(spawner, "roster", AssetDatabase.LoadAssetAtPath<UnitRoster>(RosterPath));
        nmGo.AddComponent<CommandInput>();
        nmGo.AddComponent<UnitCards>();
        nmGo.AddComponent<CombatSystem>();
        nmGo.AddComponent<BotCommander>();
        nmGo.AddComponent<FogSystem>();

        // Maç saati ve zafer: sahneye yerleşik NetworkObject (NetworkManager objesine konamaz).
        var match = new GameObject("Match");
        match.AddComponent<NetworkObject>();
        Set(match.AddComponent<MatchManager>(), "roster", AssetDatabase.LoadAssetAtPath<UnitRoster>(RosterPath));
        match.AddComponent<MatchUI>();

        EditorSceneManager.SaveScene(scene);
        // Yeniden açınca sahne içi NetworkObject kimliği (GlobalObjectIdHash) kesin üretilir.
        EditorSceneManager.OpenScene(ScenePath);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        Debug.Log("[Ordu] Savaş sahnesi kuruldu: " + ScenePath);
    }

    static GameObject BuildBattalionPrefab()
    {
        var material = LoadOrCreate(MaterialPath, () =>
            new Material(Shader.Find("Universal Render Pipeline/Lit")) { enableInstancing = true });

        var roster = LoadOrCreate(RosterPath, ScriptableObject.CreateInstance<UnitRoster>);
        roster.units = new UnitDefinition[UnitSpecs.Length];
        for (int i = 0; i < UnitSpecs.Length; i++)
            roster.units[i] = Unit(UnitSpecs[i].asset, material, UnitSpecs[i].configure);
        roster.smokeMaterial = SmokeMaterial();
        SetupFactions(roster);
        EditorUtility.SetDirty(roster);

        var go = new GameObject("Battalion");
        go.AddComponent<NetworkObject>();
        var nt = go.AddComponent<NetworkTransform>();
        nt.AuthorityMode = NetworkTransform.AuthorityModes.Server;
        nt.SyncScaleX = nt.SyncScaleY = nt.SyncScaleZ = false;
        Set(go.AddComponent<Battalion>(), "roster", roster);
        go.AddComponent<BattalionView>();

        EnsureFolder(PrefabPath);
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabPath);
        Object.DestroyImmediate(go);

        // NGO yeni prefab'ı çoğu zaman kendisi ekler; eklemediyse biz ekleyelim (çift kayıt hata verir).
        var list = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>(PrefabListPath);
        if (!list.Contains(prefab))
        {
            list.Add(new NetworkPrefab { Prefab = prefab });
            EditorUtility.SetDirty(list);
        }
        AssetDatabase.SaveAssets();
        return prefab;
    }

    const string VsBotMenu = "Ordu/Bota Karşı Oyna";

    [MenuItem(VsBotMenu)]
    static void ToggleVsBot()
    {
        bool on = !EditorPrefs.GetBool(BattalionSpawner.VsBotPref, false);
        EditorPrefs.SetBool(BattalionSpawner.VsBotPref, on);
        Debug.Log(on ? "[Ordu] Bot modu AÇIK: oyuncular takım 0, takım 1 bot." : "[Ordu] Bot modu KAPALI.");
    }

    [MenuItem(VsBotMenu, true)]
    static bool ToggleVsBotValidate()
    {
        Menu.SetChecked(VsBotMenu, EditorPrefs.GetBool(BattalionSpawner.VsBotPref, false));
        return true;
    }

    [MenuItem("Ordu/Test/Savaş Matematiği")]
    static void TestCombat()
    {
        // Hayatta maskesi
        var mask = AliveMask.Full(200);
        Check(mask.Count == 200 && mask.Get(199) && !mask.Get(200), "maske: 200 asker hayatta, 201. yok");
        mask.Set(64, false);
        Check(mask.Count == 199 && !mask.Get(64) && mask.Get(63) && mask.Get(65), "maske: kelime sınırında tek ölüm");

        // Dikdörtgenler: A merkezde kuzeye bakıyor (30×6), B önünde 5 m'de
        var a = new Obb(Vector3.zero, Vector3.right, Vector3.forward, new Vector2(15f, 3f));
        var bFront = new Obb(new Vector3(0f, 0f, 6.5f), Vector3.right, Vector3.back, new Vector2(15f, 3f));
        var bFar = new Obb(new Vector3(0f, 0f, 20f), Vector3.right, Vector3.back, new Vector2(15f, 3f));
        Check(CombatMath.Overlaps(a, bFront, 1f), "0,5 m boşluk: temas var");
        Check(!CombatMath.Overlaps(a, bFar, 1f), "14 m boşluk: temas yok");

        Check(CombatMath.SideOf(a, new Vector2(0f, 10f)) == HitSide.Front, "önden gelen: cephe");
        Check(CombatMath.SideOf(a, new Vector2(0f, -10f)) == HitSide.Rear, "arkadan gelen: arka");
        Check(CombatMath.SideOf(a, new Vector2(-20f, 0f)) == HitSide.Left, "soldan gelen: sol kanat");
        Check(CombatMath.SideOf(a, new Vector2(14f, 5f)) == HitSide.Front, "geniş hattın ucuna önden gelen: cephe");

        // Temas cephesi: 10 m genişliğinde düşman 30 m'lik hattın önünde -> ~10 m temas
        var narrow = new Obb(new Vector3(5f, 0f, 6.5f), Vector3.right, Vector3.back, new Vector2(5f, 3f));
        float len = CombatMath.ContactLength(a, narrow, HitSide.Front, out float center);
        Check(Mathf.Abs(len - 10f) < 0.01f && Mathf.Abs(center - 5f) < 0.01f, $"dar düşman: temas 10 m, merkez x=5 ({len:F1}, {center:F1})");

        // Yöne göre ölüm (hat 20×5, 1.5 m): cepheden vurulursa ön saf, temas noktasına en yakın
        var full = AliveMask.Full(100);
        int front = CombatMath.PickCasualty(FormationType.Line, 20, 100, 1.5f, full, HitSide.Front, 14.25f);
        Check(front == 19, $"cephe, sağ uçta temas: ön safın sağ ucu ölür ({front})");
        int left = CombatMath.PickCasualty(FormationType.Line, 20, 100, 1.5f, full, HitSide.Left, 0f);
        Check(left % 20 == 0, $"sol kanat: sol sıradan biri ölür ({left})");
        int rear = CombatMath.PickCasualty(FormationType.Line, 20, 100, 1.5f, full, HitSide.Rear, 0f);
        Check(rear >= 80, $"arka: arka saftan biri ölür ({rear})");

        var onlyOne = new AliveMask();
        onlyOne.Set(57, true);
        Check(CombatMath.PickCasualty(FormationType.Line, 20, 100, 1.5f, onlyOne, HitSide.Front, 0f) == 57, "tek hayatta kalan seçilir");
        Check(CombatMath.PickCasualty(FormationType.Line, 20, 100, 1.5f, new AliveMask(), HitSide.Front, 0f) == -1, "kimse yoksa -1");

        Check(CombatMath.SideMultiplier(HitSide.Rear, FormationType.Line) > CombatMath.SideMultiplier(HitSide.Left, FormationType.Line)
              && CombatMath.SideMultiplier(HitSide.Left, FormationType.Line) > 1f, "arka > kanat > cephe");
        Check(CombatMath.SideMultiplier(HitSide.Rear, FormationType.Square) == 1f, "karenin arkası yok");

        // Moral
        Check(Morale.Evaluate(MoraleState.Steady, 50f) == MoraleState.Steady, "moral 50: sağlam");
        Check(Morale.Evaluate(MoraleState.Steady, 30f) == MoraleState.Shaken, "moral 30: sarsıldı");
        Check(Morale.Evaluate(MoraleState.Shaken, 5f) == MoraleState.Routing, "moral 5: kaçış");
        Check(Morale.Evaluate(MoraleState.Routing, 30f) == MoraleState.Routing, "kaçan, 30'da hâlâ kaçıyor (eşik 45)");
        Check(Morale.Evaluate(MoraleState.Routing, 50f) == MoraleState.Shaken, "kaçan, 45 üstünde toparlanır");
        Check(100f - 3 * Morale.CeilingDropPerRout < Morale.RallyAbove
              && 100f - 2 * Morale.CeilingDropPerRout >= Morale.RallyAbove, "ikinci kaçıştan dönülür, üçüncüden dönülmez");
        Check(Mathf.Abs(Morale.CasualtyLoss(100) * 100 - Morale.CasualtyWeight) < 0.01f, "bölüğün tamamı = CasualtyWeight moral");
        Check(Morale.SidePressurePerSec(HitSide.Rear, FormationType.Line) > Morale.SidePressurePerSec(HitSide.Left, FormationType.Line)
              && Morale.SidePressurePerSec(HitSide.Front, FormationType.Line) == 0f
              && Morale.SidePressurePerSec(HitSide.Rear, FormationType.Square) == 0f, "moral baskısı: arka > kanat, cephe/kare 0");
        Check(Morale.AttackFactor(MoraleState.Routing) == 0f, "kaçan dövüşmez");
        Check(Morale.FleePoint(0, new Vector3(30f, 0f, 60f), 100f) == new Vector3(30f, 0f, -100f), "mavi kaçan kendi (güney) kenarına koşar");
        Check(Morale.FleePoint(1, new Vector3(-20f, 0f, -70f), 100f) == new Vector3(-20f, 0f, 100f), "kırmızı kaçan kendi (kuzey) kenarına koşar");

        // Zafer
        Check(MatchRules.Decide(true, true, 100, 50, false) == MatchManager.NoWinner, "süre varken iki taraf da sahada: devam");
        Check(MatchRules.Decide(true, false, 10, 0, false) == 0, "kırmızının bölüğü kalmadı: mavi kazanır");
        Check(MatchRules.Decide(false, true, 0, 10, false) == 1, "mavinin bölüğü kalmadı: kırmızı kazanır");
        Check(MatchRules.Decide(true, true, 80, 120, true) == 1, "süre doldu: çok askeri kalan kazanır");
        Check(MatchRules.Decide(true, true, 50, 50, true) == MatchManager.Draw, "süre doldu, eşit: berabere");

        // Vuruş modeli (Total War)
        Check(Mathf.Abs(CombatMath.HitChance(30f, 30f) - 0.35f) < 1e-4f, "eşit saldırı/savunma: %35 isabet");
        Check(CombatMath.HitChance(100f, 0f) == 0.9f && CombatMath.HitChance(0f, 100f) == 0.08f, "isabet %8–%90 arası");
        Check(Mathf.Abs(CombatMath.DamagePerHit(40f, 0f, 100f) - 10f) < 1e-4f, "tam zırh temel hasarın %75'ini keser");
        Check(Mathf.Abs(CombatMath.DamagePerHit(40f, 60f, 100f) - 70f) < 1e-4f, "zırh delici kısım hep geçer");

        var spear = ScriptableObject.CreateInstance<UnitDefinition>();
        spear.meleeAttack = 25f; spear.weaponDamage = 28f; spear.armorPiercing = 8f; spear.bonusVsMounted = 25f;
        var archer = ScriptableObject.CreateInstance<UnitDefinition>();
        archer.meleeDefense = 10f; archer.armor = 10f;
        float spearOnArcher = CombatMath.MeleeKillsPerSec(24, spear, archer);
        Check(spearOnArcher > 2f && spearOnArcher < 3f, $"kargılı okçuya önden: ~2,4 ölü/sn ({spearOnArcher:F2})");
        var horse = ScriptableObject.CreateInstance<UnitDefinition>();
        horse.meleeDefense = 30f; horse.armor = 45f;
        float vsFoot = CombatMath.MeleeKillsPerSec(10, spear, horse);
        horse.mounted = true;
        Check(CombatMath.MeleeKillsPerSec(10, spear, horse) > vsFoot * 1.5f, "kargı atlıya karşı çok daha etkili");
        Object.DestroyImmediate(spear); Object.DestroyImmediate(archer); Object.DestroyImmediate(horse);

        // Hızlı kayıp şoku
        Check(Mathf.Abs(Morale.LossShock(0f, 100) - 1f) < 1e-4f && Mathf.Abs(Morale.LossShock(10f, 100) - 1.4f) < 1e-4f,
            "son 5 sn'de %10 kayıp: her yeni kayıp ×1,4 moral");
        Check(Mathf.Abs(Morale.DecayRecentLosses(10f, Morale.RecentLossHalfLife) - 5f) < 1e-3f, "son kayıplar yarı ömürde yarıya iner");

        // Menzilli
        Check(CombatMath.Shooters(100, 25, 2) == 50, "tüfek: 2 saf × 25 = 50 atıcı");
        Check(CombatMath.Shooters(30, 25, 2) == 30, "atıcı sayısı hayattakileri aşmaz");
        Check(CombatMath.Shooters(120, 24, 0) == 120, "okçu: hepsi atar");
        var musket = ScriptableObject.CreateInstance<UnitDefinition>();
        musket.range = 50f; musket.missileAccuracy = 0.3f; musket.missileDamage = 40f; musket.missileArmorPiercing = 60f;
        var foot = ScriptableObject.CreateInstance<UnitDefinition>();
        foot.armor = 20f;
        float point = CombatMath.VolleyKills(50, musket, foot, 0f);
        Check(Mathf.Abs(point - 14.1f) < 0.01f, $"tüfek salvosu dibinden piyadeye ~14 ölü ({point:F2})");
        Check(Mathf.Abs(CombatMath.VolleyKills(50, musket, foot, 50f) - point * 0.4f) < 0.01f, "menzil sonunda %40");
        Object.DestroyImmediate(musket); Object.DestroyImmediate(foot);

        // Yönü koruyarak yürü (M8d)
        Check(Battalion.DirectionSpeedFactor(1f) == 1f && Mathf.Abs(Battalion.DirectionSpeedFactor(0f) - 0.75f) < 1e-4f
              && Mathf.Abs(Battalion.DirectionSpeedFactor(-1f) - 0.5f) < 1e-4f, "ileri tam, yana ×0,75, geri ×0,5");

        // Açık / sık düzen (M8d)
        Check(CombatMath.LooseSpacing > 1f && CombatMath.LooseMissileTaken < 1f && CombatMath.LooseMeleeTaken > 1f
              && CombatMath.LooseChargeTaken > 1f, "açık düzen: seyrek, mermiye az, yakın dövüş ve şarja çok kayıp");

        // Topçu (M9)
        Check(CombatMath.GunCount(10, 2) == 5 && CombatMath.GunCount(10, 0) == 0, "batarya: 10 sıra / 2 = 5 top; topsuz 0");
        Check(CombatMath.GunOf(0, 10, 2) == 0 && CombatMath.GunOf(3, 10, 2) == 1 && CombatMath.GunOf(13, 10, 2) == 1
              && CombatMath.GunOf(19, 10, 2) == 4, "ikinci saftaki nefer de aynı topun mürettebatı");
        Check(Mathf.Abs(CombatMath.DistanceToSegment(new Vector2(5f, 1f), Vector2.zero, new Vector2(10f, 0f), out float along) - 1f) < 1e-4f
              && Mathf.Abs(along - 5f) < 1e-4f, "gülle hattı: hattın 1 m yanındaki asker, 5 m ilerde");
        Check(CombatMath.DistanceToSegment(new Vector2(-3f, 0f), Vector2.zero, new Vector2(10f, 0f), out along) > 2.9f && along == 0f,
            "düşüş noktasının gerisindeki asker hatta değil");
        Check(CombatMath.Scatter(150f, 0.6f) > CombatMath.Scatter(60f, 0.6f) && CombatMath.Scatter(100f, 1f) == 1f,
            "saçılma mesafeyle büyür, tam isabette en az 1 m");

        // Ordu kurma ve yerleştirme
        int[] max = { 3, 3, 3, 3, 3 };
        Check(ArmyRules.IsValid(new byte[] { 3, 3, 2, 1, 1 }, max), "10 slot, limitler içinde: geçerli");
        Check(!ArmyRules.IsValid(new byte[] { 3, 3, 3, 1, 1 }, max), "11 slot: geçersiz");
        Check(!ArmyRules.IsValid(new byte[] { 4, 0, 0, 0, 0 }, max), "tip limiti aşıldı: geçersiz");
        Check(!ArmyRules.IsValid(new byte[] { 0, 0, 0, 0, 0 }, max), "boş ordu: geçersiz");
        Check(!ArmyRules.IsValid(new byte[] { 1, 1 }, max) && !ArmyRules.IsValid(null, max), "yanlış uzunluk/null: geçersiz");
        int[] min = { 0, 0, 0, 0, 1 };
        Check(!ArmyRules.IsValid(new byte[] { 3, 3, 2, 1, 0 }, max, min), "zorunlu birim (komutan) yoksa: geçersiz");
        Check(ArmyRules.IsValid(new byte[] { 3, 3, 2, 1, 1 }, max, min), "zorunlu birim varsa: geçerli");
        var withMin = ArmyRules.Default(new[] { 3, 3, 3, 3, 1 }, min);
        Check(withMin[4] == 1 && ArmyRules.IsValid(withMin, new[] { 3, 3, 3, 3, 1 }, min), "varsayılan ordu zorunluyu içerir");
        var def = ArmyRules.Default(max);
        Check(ArmyRules.IsValid(def, max) && def[0] + def[1] + def[2] + def[3] + def[4] == 10, "varsayılan ordu 10 slot ve geçerli");
        Check(ArmyRules.Default(new[] { 1, 1 }).Length == 2 && ArmyRules.Default(new[] { 1, 1 })[0] == 1, "limit yetmezse olduğu kadar");

        Check(ArmyRules.ClampToZone(0, new Vector3(0f, 0f, 30f)).z <= -ArmyRules.DeployFront, "mavi rakip yarıya konamaz");
        Check(ArmyRules.ClampToZone(1, new Vector3(0f, 0f, -30f)).z >= ArmyRules.DeployFront, "kırmızı rakip yarıya konamaz");
        Check(Mathf.Abs(ArmyRules.ClampToZone(0, new Vector3(500f, 0f, -70f)).x) < Battalion.MapHalfSize, "harita dışına konamaz");

        var layout = ArmyRules.Layout(new[] { 30f, 30f, 30f }, 190f);
        Check(layout[0].y == 0 && layout[2].y == 0 && Mathf.Abs(layout[1].x) < 0.01f, "üç bölük tek sırada, ortadaki merkezde");
        var rows = ArmyRules.Layout(new[] { 100f, 100f }, 150f);
        Check(rows[0].y == 0 && rows[1].y == 1 && Mathf.Abs(rows[1].x) < 0.01f, "sığmayan bir sıra geriye, ortalı");

        // Sunucu adresi (istemcinin IP kutusu)
        Check(NetworkBootstrap.TryParseEndpoint("192.168.1.20", 7777, out var ip, out var port) && ip == "192.168.1.20" && port == 7777, "IP, varsayılan port");
        Check(NetworkBootstrap.TryParseEndpoint(" 85.10.1.2:9000 ", 7777, out ip, out port) && ip == "85.10.1.2" && port == 9000, "IP:port, boşluklar kırpılır");
        Check(!NetworkBootstrap.TryParseEndpoint("oyun.example.com", 7777, out _, out _), "alan adı reddedilir (transport çözmez)");
        Check(!NetworkBootstrap.TryParseEndpoint("1.2.3", 7777, out _, out _), "eksik IP reddedilir");
        Check(!NetworkBootstrap.TryParseEndpoint("1.2.3.4:0", 7777, out _, out _) && !NetworkBootstrap.TryParseEndpoint("1.2.3.4:99999", 7777, out _, out _), "geçersiz port reddedilir");
        Check(!NetworkBootstrap.TryParseEndpoint("", 7777, out _, out _) && !NetworkBootstrap.TryParseEndpoint("::1", 7777, out _, out _), "boş ve IPv6 reddedilir");

        // Yakın dövüş görseli yardımcıları
        Check(Mathf.Abs(CombatMath.DistanceToObb(a, new Vector2(0f, 8f)) - 5f) < 0.001f, "dikdörtgenin 5 m önündeki nokta: 5 m");
        Check(CombatMath.DistanceToObb(a, new Vector2(3f, 1f)) == 0f, "içerideki nokta: 0");
        Check(Mathf.Abs(CombatMath.DistanceToObb(a, new Vector2(18f, 7f)) - 5f) < 0.001f, "köşeden çapraz: 3-4-5");
        bool jitterOk = true;
        for (int i = 0; i < 200; i++)
        {
            var j = CombatMath.SoldierJitter(i, 0.3f);
            jitterOk &= Mathf.Abs(j.x) <= 0.3f && Mathf.Abs(j.y) <= 0.3f && j == CombatMath.SoldierJitter(i, 0.3f);
        }
        Check(jitterOk, "asker sapması sınır içinde ve her seferinde aynı");

        // Savaş sisi
        Check(FogRules.Sees(59f, 60f, false) && !FogRules.Sees(61f, 60f, false), "görüş sınırı: 60 m içi görünür, dışı değil");
        Check(FogRules.Sees(65f, 60f, true) && !FogRules.Sees(65f, 60f, false), "görünen bölük sınırı biraz aşınca hemen kaybolmaz");
        Check(!FogRules.Sees(60f + FogRules.Hysteresis + 1f, 60f, true), "payı da aşınca gizlenir");

        // İtişme ve çarpma
        float shallow = CombatMath.PushPower(30, 30f, 30f, 2, false, 1f, 1f, false);
        float deep = CombatMath.PushPower(30, 30f, 30f, 8, false, 1f, 1f, false);
        Check(deep > shallow * 1.5f, "derin hat sığ hattı iter");
        Check(CombatMath.PushVelocity(105f, 100f) == 0f, "denk güçte cephe yerinde kalır");
        Check(CombatMath.PushVelocity(300f, 100f) > 0f && CombatMath.PushVelocity(100f, 300f) < 0f, "güçlü taraf iter");
        Check(CombatMath.PushVelocity(1000f, 0f) <= CombatMath.PushSpeed + 1e-4f, "itme hızı sınırlı");
        Check(CombatMath.PushPower(10, 45f, 30f, 5, true, 1f, 1f, false) > CombatMath.PushPower(10, 45f, 30f, 5, false, 1f, 1f, false), "atlı ağır basar");
        Check(CombatMath.ChargeKnockback(8.5f, true, 0f) > CombatMath.ChargeKnockback(4f, false, 0f), "atlı çarpması piyadeden sert");
        Check(CombatMath.ChargeKnockback(8.5f, true, 0.8f) < CombatMath.ChargeKnockback(8.5f, true, 0f) * 0.3f, "kargı duvarı savrulmayı emer");
        Check(CombatMath.ChargeKnockback(20f, true, 0f) <= CombatMath.MaxKnockback, "savrulma sınırlı");
        Check(CombatMath.ChargeRebound(0.8f) > 1f && CombatMath.ChargeRebound(0f) == 0f, "kargıya çarpan geri seker");

        // Taktik arazi
        bool fair = true;
        for (int k = 0; k < 200; k++)
        {
            float x = Random.Range(-400f, 400f), z = Random.Range(-400f, 400f);
            fair &= Mathf.Abs(Battlefield.Height(x, z) - Battlefield.Height(-x, -z)) < 1e-3f
                    && Battlefield.InForest(x, z, 0f) == Battlefield.InForest(-x, -z, 0f);
        }
        Check(fair, "arazi iki takım için ayna (tepe ve orman)");
        Check(Battlefield.Height(0f, 0f) > 5f && Battlefield.Height(0f, 120f) < 0.01f, "orta tepe var, dışı düz");
        Check(Battlefield.RangeFactor(10f) > 1.1f && Battlefield.RangeFactor(-10f) < 1f, "yüksekten uzağa, aşağıdan kısa atar");
        Check(Battlefield.AttackFactor(20f) <= 1.15f + 1e-4f, "yükseklik bonusu sınırlı");
        Check(Battlefield.InForest(new Vector3(-110f, 0f, 75f)) && !Battlefield.InForest(new Vector3(0f, 0f, -200f)), "orman içi / dışı");
        Check(Battlefield.SlopeSpeedFactor(0.1f) < 1f && Battlefield.SlopeSpeedFactor(-0.05f) > 1f, "yokuş yukarı yavaş, aşağı hızlı");
        Check(Battlefield.Raycast(new Ray(new Vector3(0f, 100f, -100f), new Vector3(0f, -1f, 1f).normalized), out var hill)
              && hill.y > 3f && Mathf.Abs(hill.y - Battlefield.Height(hill)) < 0.05f, "tıklama ışını tepenin üstüne oturur");

        // Milletler: her milletin varsayılan ordusu geçerli, düz listeye doğru çevriliyor
        var roster = AssetDatabase.LoadAssetAtPath<UnitRoster>(RosterPath);
        for (int f = 0; f < roster.FactionCount; f++)
        {
            var own = roster.UnitsOf(f);
            var fMax = own.Select(u => u.maxSlots).ToArray(); var fMin = own.Select(u => u.minSlots).ToArray();
            var army = ArmyRules.Default(fMax, fMin);
            var global = roster.ToGlobal(f, army);
            Check(ArmyRules.IsValid(army, fMax, fMin) && global.Sum(c => c) == army.Sum(c => c) && own.All(u => u.vat != null),
                $"millet {roster.FactionName(f)}: varsayılan ordu geçerli ({army.Sum(c => c)} bölük), bütün birimlerin modeli var");
        }

        Debug.Log("[Ordu] Savaş matematiği testleri bitti.");
    }

    // Birimler. Değerler sadece ilk oluşturmada yazılır; sonra Inspector'dan dengelenir, menü ezmez.
    // "Ordu → Denge → Önerilen Birim Değerlerini Uygula" bunları mevcut dosyalara bilerek yeniden yazar.
    // Yakın dövüş: 0–100 ölçeği, asker canı 100. Kontrol: kargılı okçuya önden ~2,4 ölü/sn (okçu ~15 sn'de kırılır).
    static readonly (string asset, System.Action<UnitDefinition> configure)[] UnitSpecs =
    {
        ("Test_Piyade", d =>
        {
            d.unitId = "piyade"; d.displayName = "Piyade";
            d.walkSpeed = 1.5f; d.runSpeed = 4f; d.acceleration = 1.5f; // düzenli yürüyüş temposu
            d.meleeAttack = 30f; d.meleeDefense = 30f; d.weaponDamage = 25f; d.armorPiercing = 5f; d.armor = 20f;
            d.discipline = 0.9f; d.chargeImpact = 0.05f;
        }),
        ("Okcu", d =>
        {
            d.unitId = "okcu"; d.displayName = "Okçu";
            d.soldierCount = 120; d.defaultWidth = 24;
            d.walkSpeed = 1.6f; d.runSpeed = 4.2f; d.acceleration = 1.6f; // hafif
            d.meleeAttack = 15f; d.meleeDefense = 10f; d.weaponDamage = 15f; d.armorPiercing = 0f; d.armor = 10f; // yakında çaresiz
            d.discipline = 0.7f; d.chargeImpact = 0.03f;
            d.range = 78f; d.reloadTime = 3f; d.shootingRanks = 0; d.missileSpeed = 40f;   // kompozit yay: uzun yayın (85) altında; sürekli, ok ~2 sn uçar
            d.missileAccuracy = 0.12f; d.missileDamage = 22f; d.missileArmorPiercing = 0f; // zayıf, zırhta erir
        }),
        ("Tufekli", d =>
        {
            d.unitId = "tufekli"; d.displayName = "Tüfekli";
            d.soldierCount = 100; d.defaultWidth = 25;
            d.walkSpeed = 1.4f; d.runSpeed = 3.8f; d.acceleration = 1.4f;
            d.meleeAttack = 20f; d.meleeDefense = 15f; d.weaponDamage = 20f; d.armorPiercing = 5f; d.armor = 25f; // yakında çöker
            d.discipline = 1.3f; d.chargeImpact = 0.03f;
            d.range = 50f; d.reloadTime = 18f; d.shootingRanks = 2;                         // aralıklı
            d.missileAccuracy = 0.3f; d.missileDamage = 40f; d.missileArmorPiercing = 60f; // yıkıcı, zırh deler
            d.firearmMoraleMultiplier = 2f; // barut kuralı
            d.missileSpeed = 350f;          // kurşun: neredeyse anında
        }),
        ("Sipahi", d =>
        {
            d.unitId = "sipahi"; d.displayName = "Sipahi";
            d.soldierCount = 50; d.defaultWidth = 10; d.slotSpacing = 2f; // atlı, seyrek
            d.walkSpeed = 3f; d.runSpeed = 8.5f; d.acceleration = 3f; d.staminaDrainPerSec = 1f / 30f; // yürüyüş = tırıs
            d.meleeAttack = 45f; d.meleeDefense = 30f; d.weaponDamage = 32f; d.armorPiercing = 10f; d.armor = 45f;
            d.mounted = true; d.discipline = 1.1f;
            d.chargeImpact = 0.15f; // 10 cephe × 9 m/sn × 0,15 ≈ 13 ölü tek darbede
            d.soldierScale = 1.1f;
            d.sightRange = 90f; // keşif birimi
        }),
        ("Kargili", d =>
        {
            d.unitId = "kargili"; d.displayName = "Kargılı";
            d.soldierCount = 180; d.defaultWidth = 30;
            d.walkSpeed = 1.3f; d.runSpeed = 3.4f; d.acceleration = 1.2f; // ağır blok, yavaş
            d.meleeAttack = 25f; d.meleeDefense = 40f; d.weaponDamage = 28f; d.armorPiercing = 8f; d.armor = 35f;
            d.bonusVsMounted = 25f;   // atlıya karşı saldırı ve hasar bonusu
            d.chargeImpact = 0.02f;
            d.antiChargeFront = 0.7f; // önden şarjın %70'i saldırana döner: süvariye duvar
        }),
        // M8c: zorunlu, tek. Küçük ağır süvari muhafızı; savaşırken yakındakilere aura, düşerse bütün ordu ceza yer.
        ("Komutan", d =>
        {
            d.unitId = "komutan"; d.displayName = "Komutan";
            d.minSlots = 1; d.maxSlots = 1;
            d.soldierCount = 30; d.defaultWidth = 10; d.slotSpacing = 2f;
            d.walkSpeed = 3f; d.runSpeed = 8f; d.acceleration = 3f; d.staminaDrainPerSec = 1f / 35f;
            d.meleeAttack = 50f; d.meleeDefense = 40f; d.weaponDamage = 34f; d.armorPiercing = 12f; d.armor = 60f;
            d.hitPoints = 130f; d.mounted = true; d.discipline = 1.6f;
            d.chargeImpact = 0.15f;
            d.soldierScale = 1.1f; d.sightRange = 80f;
            d.auraRadius = 40f; d.auraOnlyInCombat = true;
            d.auraAttackMultiplier = 1.15f; d.auraMoraleFactor = 0.7f;
            d.lossArmyShock = 30f; d.lossArmyCeilingDrop = 15f;
            d.bannerScale = 1.5f;
        }),
        // M9: batarya = bölük. 5 top × 4 nefer (2 sıra × 2 saf, top ortada). Durunca 18 sn kurulur, gülle hat boyunca
        // öldürür (sık blok savunmasız), en kısa menzil 40 m, süvariye karşı çaresiz. Barut kuralının en serti.
        ("Topcu", d =>
        {
            d.unitId = "topcu"; d.displayName = "Topçu";
            d.maxSlots = 2;
            d.soldierCount = 20; d.defaultWidth = 10; d.slotSpacing = 4f;
            d.filesPerGun = 2; d.fixedFormation = true;
            d.walkSpeed = 1f; d.runSpeed = 1f; d.acceleration = 0.5f; d.staminaDrainPerSec = 0f; // koşamaz, yorulmaz
            d.meleeAttack = 10f; d.meleeDefense = 10f; d.weaponDamage = 15f; d.armorPiercing = 0f; d.armor = 10f; // yakında çaresiz
            d.discipline = 0.8f; d.chargeImpact = 0.01f;
            d.range = 160f; d.minRange = 40f; d.reloadTime = 22f; d.deployTime = 18f;
            d.missileAccuracy = 0.6f; d.missileSpeed = 120f;        // 150 m'de ~6 m saçılma, ~1,3 sn uçuş
            d.missileLineLength = 35f; d.missileLineMaxKills = 5; // 8'de bot maçında ~5 ölü/gülle → çok güçlü
            d.firearmMoraleMultiplier = 3f;
        }),

        // ---- Habsburg (v2, ilk değerler; bot testiyle oturacak). Kimlik: kargı + tüfek bloğu, yavaş. ----
        ("Habsburg_Landsknecht", d =>
        {
            d.unitId = "landsknecht"; d.displayName = "Landsknecht"; d.factionId = "habsburg";
            d.walkSpeed = 1.5f; d.runSpeed = 4f; d.acceleration = 1.5f;
            d.meleeAttack = 32f; d.meleeDefense = 34f; d.weaponDamage = 25f; d.armorPiercing = 6f; d.armor = 30f; // zırhlı paralı asker: oka dayanıklı (800 m haritada yaklaşma ateş altında)
            d.discipline = 0.9f; d.chargeImpact = 0.05f;
        }),
        ("Habsburg_LandsknechtKargili", d =>
        {
            d.unitId = "landsknecht_kargili"; d.displayName = "Landsknecht Kargılı"; d.factionId = "habsburg";
            d.soldierCount = 180; d.defaultWidth = 30;
            d.walkSpeed = 1.4f; d.runSpeed = 3.5f; d.acceleration = 1.2f;
            d.meleeAttack = 25f; d.meleeDefense = 40f; d.weaponDamage = 28f; d.armorPiercing = 8f; d.armor = 35f;
            d.bonusVsMounted = 28f; d.chargeImpact = 0.02f;
            d.antiChargeFront = 0.8f; // oyundaki en iyi kargı (azap mızraklı 0,7)
            d.discipline = 1.0f;
        }),
        ("Habsburg_Arbaletci", d =>
        {
            d.unitId = "arbaletci"; d.displayName = "Arbaletçi"; d.factionId = "habsburg";
            d.soldierCount = 100; d.defaultWidth = 24;
            d.walkSpeed = 1.4f; d.runSpeed = 3.9f; d.acceleration = 1.4f;
            d.meleeAttack = 18f; d.meleeDefense = 15f; d.weaponDamage = 18f; d.armorPiercing = 2f; d.armor = 20f;
            d.discipline = 0.9f; d.chargeImpact = 0.03f;
            d.range = 65f; d.reloadTime = 5f; d.shootingRanks = 0; d.missileSpeed = 55f; // yavaş doldurur (okçu 3 sn)
            d.missileAccuracy = 0.15f; d.missileDamage = 24f; d.missileArmorPiercing = 20f;  // zırh deler
        }),
        ("Habsburg_IspanyolArkebuzcu", d =>
        {
            d.unitId = "arkebuzcu"; d.displayName = "İspanyol Arkebüzcü"; d.factionId = "habsburg";
            d.soldierCount = 110; d.defaultWidth = 25;               // yeniçeriden biraz kalabalık; cephe aynı (ateşleyen 2 saf)
            d.walkSpeed = 1.4f; d.runSpeed = 3.8f; d.acceleration = 1.4f;
            d.meleeAttack = 20f; d.meleeDefense = 15f; d.weaponDamage = 20f; d.armorPiercing = 5f; d.armor = 22f;
            d.discipline = 1.1f; d.chargeImpact = 0.03f;
            d.range = 50f; d.reloadTime = 18f; d.shootingRanks = 2;
            d.missileAccuracy = 0.30f; d.missileDamage = 36f; d.missileArmorPiercing = 55f; // salvosu yeniçeriden zayıf
            d.firearmMoraleMultiplier = 2f; d.missileSpeed = 350f;
        }),
        ("Habsburg_AgirSuvari", d =>
        {
            d.unitId = "agir_suvari"; d.displayName = "Ağır Süvari"; d.factionId = "habsburg";
            d.soldierCount = 50; d.defaultWidth = 10; d.slotSpacing = 2f;
            d.walkSpeed = 2.8f; d.runSpeed = 8.0f; d.acceleration = 2.6f; d.staminaDrainPerSec = 1f / 28f; // sipahiden biraz yavaş
            d.meleeAttack = 44f; d.meleeDefense = 34f; d.weaponDamage = 33f; d.armorPiercing = 11f; d.armor = 48f;
            d.mounted = true; d.discipline = 1.1f;
            d.chargeImpact = 0.16f; // şarj darbesi (hız × etki) sipahiyle eşit; zırhı daha ağır
            d.soldierScale = 1.1f; d.sightRange = 70f;
        }),
        ("Habsburg_Doppelsoldner", d =>
        {
            d.unitId = "doppelsoldner"; d.displayName = "Doppelsöldner"; d.factionId = "habsburg";
            d.maxSlots = 1; d.soldierCount = 60; d.defaultWidth = 15;    // imza: az sayıda
            d.walkSpeed = 1.5f; d.runSpeed = 4f; d.acceleration = 1.5f;
            d.meleeAttack = 45f; d.meleeDefense = 30f; d.weaponDamage = 36f; d.armorPiercing = 16f; d.armor = 40f;
            d.hitPoints = 110f; d.discipline = 1.3f; d.chargeImpact = 0.06f;
        }),

        // ---- Fransa (v2, ilk değerler). Kimlik: şarj gücü, ateş zayıf. ----
        ("Fransa_Aventurier", d =>
        {
            d.unitId = "aventurier"; d.displayName = "Aventurier"; d.factionId = "fransa";
            d.soldierCount = 120; d.defaultWidth = 24;                   // zayıf ama kalabalık
            d.walkSpeed = 1.5f; d.runSpeed = 4.1f; d.acceleration = 1.5f;
            d.meleeAttack = 25f; d.meleeDefense = 23f; d.weaponDamage = 23f; d.armorPiercing = 4f; d.armor = 20f;
            d.discipline = 0.8f; d.chargeImpact = 0.05f;
        }),
        ("Fransa_IsvicreliKargili", d =>
        {
            d.unitId = "isvicreli_kargili"; d.displayName = "İsviçreli Kargılı"; d.factionId = "fransa";
            d.soldierCount = 180; d.defaultWidth = 30;
            d.walkSpeed = 1.4f; d.runSpeed = 3.7f; d.acceleration = 1.3f;   // saldırgan: kargılıların en hızlısı
            d.meleeAttack = 29f; d.meleeDefense = 36f; d.weaponDamage = 28f; d.armorPiercing = 8f; d.armor = 30f;
            d.bonusVsMounted = 25f; d.chargeImpact = 0.04f;
            d.antiChargeFront = 0.7f;
            d.discipline = 1.4f;                                             // oyundaki en yüksek moral (komutan hariç)
        }),
        ("Fransa_Arbaletci", d =>
        {
            d.unitId = "fransiz_arbaletci"; d.displayName = "Arbaletçi"; d.factionId = "fransa";
            d.soldierCount = 100; d.defaultWidth = 24;
            d.walkSpeed = 1.4f; d.runSpeed = 3.9f; d.acceleration = 1.4f;
            d.meleeAttack = 18f; d.meleeDefense = 15f; d.weaponDamage = 18f; d.armorPiercing = 2f; d.armor = 20f;
            d.discipline = 0.9f; d.chargeImpact = 0.03f;
            d.range = 65f; d.reloadTime = 6f; d.shootingRanks = 0; d.missileSpeed = 55f;
            d.missileAccuracy = 0.15f; d.missileDamage = 22f; d.missileArmorPiercing = 20f;
        }),
        ("Fransa_GaskonArkebuzcu", d =>
        {
            d.unitId = "gaskon_arkebuzcu"; d.displayName = "Gaskon Arkebüzcü"; d.factionId = "fransa";
            d.maxSlots = 2; d.soldierCount = 100; d.defaultWidth = 25;      // zayıf, az
            d.walkSpeed = 1.5f; d.runSpeed = 4f; d.acceleration = 1.5f;
            d.meleeAttack = 20f; d.meleeDefense = 15f; d.weaponDamage = 20f; d.armorPiercing = 5f; d.armor = 18f;
            d.discipline = 1.0f; d.chargeImpact = 0.03f;
            d.range = 50f; d.reloadTime = 18f; d.shootingRanks = 2;
            d.missileAccuracy = 0.26f; d.missileDamage = 34f; d.missileArmorPiercing = 50f;
            d.firearmMoraleMultiplier = 2f; d.missileSpeed = 350f;
        }),
        ("Fransa_Gendarme", d =>
        {
            d.unitId = "gendarme"; d.displayName = "Gendarme"; d.factionId = "fransa";
            d.maxSlots = 2; d.soldierCount = 40; d.defaultWidth = 10; d.slotSpacing = 2f;
            d.walkSpeed = 2.8f; d.runSpeed = 7.8f; d.acceleration = 2.6f; d.staminaDrainPerSec = 1f / 26f;
            d.meleeAttack = 50f; d.meleeDefense = 36f; d.weaponDamage = 36f; d.armorPiercing = 14f; d.armor = 60f;
            d.mounted = true; d.discipline = 1.3f;
            d.chargeImpact = 0.22f;                                          // oyundaki en sert şarj (imza: törpüleme)
            d.soldierScale = 1.15f; d.sightRange = 70f;
        }),

        // ---- İngiltere (v2, ilk değerler). Kimlik: ok yağmuru, süvari zayıf, kargı az. ----
        ("Ingiltere_Billman", d =>
        {
            d.unitId = "billman"; d.displayName = "Billman"; d.factionId = "ingiltere";
            d.walkSpeed = 1.5f; d.runSpeed = 4f; d.acceleration = 1.5f;
            d.meleeAttack = 24f; d.meleeDefense = 25f; d.weaponDamage = 25f; d.armorPiercing = 12f; d.armor = 20f; // teber zırh deler; hat okçuların arkasında zayıf
            d.bonusVsMounted = 12f;                                          // kanca atlıyı indirir
            d.discipline = 1.0f; d.chargeImpact = 0.05f;
        }),
        ("Ingiltere_Kargili", d =>
        {
            d.unitId = "ingiliz_kargili"; d.displayName = "Kargılı"; d.factionId = "ingiltere";
            d.maxSlots = 1; d.soldierCount = 160; d.defaultWidth = 30;      // zayıf, az (kargıyı geç aldılar)
            d.walkSpeed = 1.3f; d.runSpeed = 3.4f; d.acceleration = 1.2f;
            d.meleeAttack = 23f; d.meleeDefense = 36f; d.weaponDamage = 26f; d.armorPiercing = 7f; d.armor = 30f;
            d.bonusVsMounted = 22f; d.chargeImpact = 0.02f;
            d.antiChargeFront = 0.6f;
            d.discipline = 0.9f;
        }),
        ("Ingiltere_UzunYayOkcusu", d =>
        {
            d.unitId = "uzun_yay"; d.displayName = "Uzun Yay Okçusu"; d.factionId = "ingiltere";
            d.soldierCount = 120; d.defaultWidth = 24;
            d.walkSpeed = 1.6f; d.runSpeed = 4.2f; d.acceleration = 1.6f;
            d.meleeAttack = 20f; d.meleeDefense = 14f; d.weaponDamage = 18f; d.armorPiercing = 2f; d.armor = 12f; // okçudan sağlam
            d.discipline = 0.9f; d.chargeImpact = 0.03f;
            d.range = 85f; d.reloadTime = 3.2f; d.shootingRanks = 0; d.missileSpeed = 45f;   // menzil okçudan +%20 (imza: törpüleme)
            d.missileAccuracy = 0.12f; d.missileDamage = 23f; d.missileArmorPiercing = 10f;  // zırh delme orta
        }),
        ("Ingiltere_Arkebuzcu", d =>
        {
            d.unitId = "ingiliz_arkebuzcu"; d.displayName = "Arkebüzcü"; d.factionId = "ingiltere";
            d.maxSlots = 1; d.soldierCount = 100; d.defaultWidth = 25;      // ateşli silah az
            d.walkSpeed = 1.4f; d.runSpeed = 3.8f; d.acceleration = 1.4f;
            d.meleeAttack = 20f; d.meleeDefense = 15f; d.weaponDamage = 20f; d.armorPiercing = 5f; d.armor = 20f;
            d.discipline = 1.0f; d.chargeImpact = 0.03f;
            d.range = 50f; d.reloadTime = 18f; d.shootingRanks = 2;
            d.missileAccuracy = 0.23f; d.missileDamage = 34f; d.missileArmorPiercing = 50f;
            d.firearmMoraleMultiplier = 2f; d.missileSpeed = 350f;
        }),
        ("Ingiltere_DemiLancer", d =>
        {
            d.unitId = "demi_lancer"; d.displayName = "Demi-lancer"; d.factionId = "ingiltere";
            d.soldierCount = 50; d.defaultWidth = 10; d.slotSpacing = 2f;
            d.walkSpeed = 3f; d.runSpeed = 8f; d.acceleration = 2.8f; d.staminaDrainPerSec = 1f / 30f;
            d.meleeAttack = 33f; d.meleeDefense = 25f; d.weaponDamage = 30f; d.armorPiercing = 9f; d.armor = 34f; // orta, zayıf
            d.mounted = true; d.discipline = 1.0f;
            d.chargeImpact = 0.13f;
            d.soldierScale = 1.1f; d.sightRange = 80f;
        }),

        // ---- Hafif süvariler (2026-12-12, modeller yardımcının 7. partisi; ilk değerler, oyuncu geri bildirimiyle oturacak).
        // Ortak: az kişi, hızlı, zırhı ince, geniş görüş (keşif ve kanat). Ağır süvarinin şarjı yok; kargıya çarparsa erir.
        ("Osmanli_Akinci", d =>
        {
            d.unitId = "akinci"; d.displayName = "Akıncı"; d.factionId = "osmanli";
            d.maxSlots = 2; d.soldierCount = 40; d.defaultWidth = 10; d.slotSpacing = 2f;
            d.walkSpeed = 3.2f; d.runSpeed = 9.5f; d.acceleration = 3.2f; d.staminaDrainPerSec = 1f / 40f; // oyundaki en hızlı ve dayanıklı at
            d.meleeAttack = 30f; d.meleeDefense = 20f; d.weaponDamage = 24f; d.armorPiercing = 4f; d.armor = 15f;
            d.mounted = true; d.discipline = 0.9f; d.chargeImpact = 0.07f;
            d.range = 55f; d.reloadTime = 3.5f; d.shootingRanks = 0; d.missileSpeed = 40f; // imza: atlı okçu (dururken atar)
            d.missileAccuracy = 0.1f; d.missileDamage = 18f; d.missileArmorPiercing = 0f;
            d.soldierScale = 1.05f; d.sightRange = 110f;                                    // en iyi keşif
        }),
        ("Ingiltere_BorderReiver", d =>
        {
            d.unitId = "border_reiver"; d.displayName = "Border Reiver"; d.factionId = "ingiltere";
            d.maxSlots = 2; d.soldierCount = 40; d.defaultWidth = 10; d.slotSpacing = 2f;
            d.walkSpeed = 3.1f; d.runSpeed = 8.8f; d.acceleration = 3f; d.staminaDrainPerSec = 1f / 40f; // dayanıklı midilli
            d.meleeAttack = 34f; d.meleeDefense = 22f; d.weaponDamage = 26f; d.armorPiercing = 6f; d.armor = 20f;
            d.mounted = true; d.discipline = 0.8f; d.chargeImpact = 0.08f;                  // akıncı, sınır baskıncısı; disiplinsiz
            d.soldierScale = 1.05f; d.sightRange = 100f;
        }),
        ("Fransa_Argoulet", d =>
        {
            d.unitId = "argoulet"; d.displayName = "Argoulet"; d.factionId = "fransa";
            d.maxSlots = 2; d.soldierCount = 45; d.defaultWidth = 10; d.slotSpacing = 2f;
            d.walkSpeed = 3f; d.runSpeed = 9f; d.acceleration = 3f; d.staminaDrainPerSec = 1f / 34f;
            d.meleeAttack = 38f; d.meleeDefense = 26f; d.weaponDamage = 28f; d.armorPiercing = 8f; d.armor = 25f;
            d.mounted = true; d.discipline = 1.0f; d.chargeImpact = 0.11f;                  // Fransa: hafifi bile şarj eder
            d.soldierScale = 1.05f; d.sightRange = 95f;
        }),
    };

    // Milletler: birim listeleri (asset adları). Ortak birimler birden çok millette olabilir.
    // shortcut: Habsburg komutan ve topçu Osmanlı'nınkiyle aynı tanım (model + değer), ağır süvari sipahi modelini kullanır.
    static readonly (string id, string name, string[] units)[] FactionSpecs =
    {
        ("osmanli", "Osmanlı", new[] { "Test_Piyade", "Okcu", "Tufekli", "Sipahi", "Kargili", "Komutan", "Topcu", "Osmanli_Akinci" }),
        // Sıra = varsayılan ordunun dolma sırası (ArmyRules.Default sırayla birer ekler): rol sırası Osmanlı'yla aynı.
        ("habsburg", "Habsburg", new[] { "Habsburg_Landsknecht", "Habsburg_Arbaletci", "Habsburg_IspanyolArkebuzcu",
            "Habsburg_AgirSuvari", "Habsburg_LandsknechtKargili", "Habsburg_Doppelsoldner", "Komutan", "Topcu" }),
        ("fransa", "Fransa", new[] { "Fransa_Aventurier", "Fransa_Arbaletci", "Fransa_GaskonArkebuzcu", "Fransa_Gendarme",
            "Fransa_IsvicreliKargili", "Komutan", "Topcu", "Fransa_Argoulet" }),
        // shortcut: arkebüzcü billman gövdesini kullanır.
        ("ingiltere", "İngiltere", new[] { "Ingiltere_Billman", "Ingiltere_UzunYayOkcusu", "Ingiltere_Arkebuzcu", "Ingiltere_DemiLancer",
            "Ingiltere_Kargili", "Komutan", "Topcu", "Ingiltere_BorderReiver" }),
    };
    const string FactionsFolder = "Assets/Data/Factions/";

    public static void SetupFactions(UnitRoster roster)
    {
        EnsureFolder(FactionsFolder + "x");
        roster.factions = new FactionDefinition[FactionSpecs.Length];
        for (int i = 0; i < FactionSpecs.Length; i++)
        {
            var (id, name, units) = FactionSpecs[i];
            var f = LoadOrCreate(FactionsFolder + id + ".asset", ScriptableObject.CreateInstance<FactionDefinition>);
            f.factionId = id;
            f.displayName = name;
            f.units = units.Select(u => roster.units.First(r => r != null && r.name == u)).ToArray();
            // Amblem: Art/Flags/<Millet>.png (dosya adı id'nin ilk harfi büyük: osmanli → Osmanli).
            string flag = "Assets/Art/Flags/" + char.ToUpperInvariant(id[0]) + id.Substring(1) + ".png";
            if (AssetImporter.GetAtPath(flag) is TextureImporter ti && ti.wrapMode != TextureWrapMode.Clamp)
            {
                ti.wrapMode = TextureWrapMode.Clamp; // bez kenarında karşı kenar sızmasın
                ti.SaveAndReimport();
            }
            f.flagEmblem = AssetDatabase.LoadAssetAtPath<Texture2D>(flag);
            EditorUtility.SetDirty(f);
            roster.factions[i] = f;
        }
        EditorUtility.SetDirty(roster);
    }

    // Roster'a eksik birimleri ekle (sahneyi yeniden kurmadan). Sıra UnitSpecs sırası; mevcut indeksler değişmez.
    [MenuItem("Ordu/Denge/Eksik Birimleri Roster'a Ekle")]
    public static void AddMissingUnits()
    {
        var roster = AssetDatabase.LoadAssetAtPath<UnitRoster>(RosterPath);
        var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        var list = new System.Collections.Generic.List<UnitDefinition>(roster.units);
        foreach (var (asset, configure) in UnitSpecs)
        {
            if (list.Exists(u => u != null && u.name == asset)) continue;
            list.Add(Unit(asset, material, configure));
            Debug.Log("[Ordu] birim eklendi: " + asset);
        }
        roster.units = list.ToArray();
        EditorUtility.SetDirty(roster);
        SetupFactions(roster);
        VatBaker.LinkShared();
        AssetDatabase.SaveAssets();
    }

    // Yumuşak kenarlı duman kartı: kod üretir, PNG olarak kaydeder; materyal Sprites/Default (saydam, her pipeline'da).
    static Material SmokeMaterial()
    {
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(SmokeTexturePath);
        if (texture == null)
        {
            const int size = 64;
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(size - 1, size - 1) * 0.5f) / (size * 0.5f);
                float a = Mathf.Clamp01(1f - d);
                t.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
            EnsureFolder(SmokeTexturePath);
            System.IO.File.WriteAllBytes(SmokeTexturePath, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(SmokeTexturePath);
            var importer = (TextureImporter)AssetImporter.GetAtPath(SmokeTexturePath);
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
            texture = AssetDatabase.LoadAssetAtPath<Texture2D>(SmokeTexturePath);
        }
        var material = LoadOrCreate(SmokeMaterialPath, () => new Material(Shader.Find("Sprites/Default")));
        material.mainTexture = texture;
        EditorUtility.SetDirty(material);
        return material;
    }

    [MenuItem("Ordu/Denge/Önerilen Birim Değerlerini Uygula")]
    static void ApplyUnitSpecs()
    {
        if (!EditorUtility.DisplayDialog("Birim değerleri", "Birim dosyalarındaki savaş değerleri önerilen değerlerle değiştirilecek. Inspector'da yaptığın ayarlar kaybolur.", "Uygula", "Vazgeç"))
            return;
        ApplyUnitSpecsBatch();
    }

    // Batch (denge testi): -executeMethod OrduMenu.ApplyUnitSpecsBatch
    public static void ApplyUnitSpecsBatch()
    {
        foreach (var (asset, configure) in UnitSpecs)
        {
            var def = AssetDatabase.LoadAssetAtPath<UnitDefinition>(UnitsFolder + asset + ".asset");
            if (def == null) continue;
            configure(def);
            EditorUtility.SetDirty(def);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[Ordu] Önerilen birim değerleri uygulandı.");
    }

    // Siluet (görsel, her kurulumda yazılır): uzaktan tip okunsun. Ölçüler metre (kargı uzun ve ince,
    // okçu ince, sipahi uzun gövdeli, tüfekli tıknaz). Takım rengi gövdede kalır.
    static readonly System.Collections.Generic.Dictionary<string, (PrimitiveType mesh, Vector3 size)> Silhouettes =
        new System.Collections.Generic.Dictionary<string, (PrimitiveType, Vector3)>
        {
            { "Test_Piyade", (PrimitiveType.Capsule, new Vector3(0.6f, 1.0f, 0.6f)) },
            { "Okcu",        (PrimitiveType.Capsule, new Vector3(0.4f, 1.0f, 0.4f)) },
            { "Tufekli",     (PrimitiveType.Cylinder, new Vector3(0.65f, 0.9f, 0.65f)) },
            { "Sipahi",      (PrimitiveType.Cube, new Vector3(0.7f, 1.3f, 1.8f)) },
            { "Kargili",     (PrimitiveType.Cube, new Vector3(0.45f, 1.7f, 0.45f)) },
            { "Komutan",     (PrimitiveType.Cube, new Vector3(0.8f, 1.5f, 2.0f)) },
            { "Topcu",       (PrimitiveType.Capsule, new Vector3(0.6f, 0.9f, 0.6f)) },
            { "Habsburg_Landsknecht",        (PrimitiveType.Capsule, new Vector3(0.7f, 1.0f, 0.7f)) },
            { "Habsburg_LandsknechtKargili", (PrimitiveType.Cube, new Vector3(0.5f, 1.9f, 0.5f)) },
            { "Habsburg_Arbaletci",          (PrimitiveType.Capsule, new Vector3(0.5f, 1.0f, 0.5f)) },
            { "Habsburg_IspanyolArkebuzcu",  (PrimitiveType.Cylinder, new Vector3(0.65f, 0.9f, 0.65f)) },
            { "Habsburg_AgirSuvari",         (PrimitiveType.Cube, new Vector3(0.8f, 1.4f, 1.9f)) },
            { "Habsburg_Doppelsoldner",      (PrimitiveType.Capsule, new Vector3(0.8f, 1.1f, 0.8f)) },
            { "Fransa_Aventurier",           (PrimitiveType.Capsule, new Vector3(0.55f, 0.95f, 0.55f)) },
            { "Fransa_IsvicreliKargili",     (PrimitiveType.Cube, new Vector3(0.5f, 1.9f, 0.5f)) },
            { "Fransa_Arbaletci",            (PrimitiveType.Capsule, new Vector3(0.5f, 1.0f, 0.5f)) },
            { "Fransa_GaskonArkebuzcu",      (PrimitiveType.Cylinder, new Vector3(0.6f, 0.9f, 0.6f)) },
            { "Fransa_Gendarme",             (PrimitiveType.Cube, new Vector3(0.9f, 1.5f, 2.0f)) },
            { "Ingiltere_Billman",           (PrimitiveType.Capsule, new Vector3(0.6f, 1.05f, 0.6f)) },
            { "Ingiltere_Kargili",           (PrimitiveType.Cube, new Vector3(0.5f, 1.9f, 0.5f)) },
            { "Ingiltere_UzunYayOkcusu",     (PrimitiveType.Capsule, new Vector3(0.4f, 1.05f, 0.4f)) },
            { "Ingiltere_Arkebuzcu",         (PrimitiveType.Cylinder, new Vector3(0.6f, 0.9f, 0.6f)) },
            { "Ingiltere_DemiLancer",        (PrimitiveType.Cube, new Vector3(0.8f, 1.4f, 1.8f)) },
        };

    static UnitDefinition Unit(string name, Material material, System.Action<UnitDefinition> configure)
    {
        var def = LoadOrCreate(UnitsFolder + name + ".asset", () =>
        {
            var d = ScriptableObject.CreateInstance<UnitDefinition>();
            configure(d);
            return d;
        });
        var (primitive, size) = Silhouettes.TryGetValue(name, out var s) ? s : (PrimitiveType.Sphere, Vector3.one);
        var temp = GameObject.CreatePrimitive(primitive);
        def.soldierMesh = temp.GetComponent<MeshFilter>().sharedMesh; // yerleşik mesh
        Object.DestroyImmediate(temp);
        // Hedef boyuta göre oran (yerleşik mesh boyutu: küp 1, kapsül/silindir 1×2×1), soldierScale'e bölünmüş.
        Vector3 meshSize = def.soldierMesh.bounds.size;
        def.soldierShape = new Vector3(size.x / meshSize.x, size.y / meshSize.y, size.z / meshSize.z) / def.soldierScale;
        def.soldierMaterial = material;
        EditorUtility.SetDirty(def);
        return def;
    }

    [MenuItem("Ordu/Test/Slot Matematiği")]
    static void TestFormation()
    {
        const FormationType Line = FormationType.Line;
        // Hat: 20 genişlik × 5 saf, 1.5 m aralık
        Check(Formation.RankCount(100, 20) == 5, "100 asker / 20 genişlik = 5 saf");
        Check(Formation.RankCount(101, 20) == 6, "yarım son saf da sayılır");
        Check(Approx(Formation.SlotLocalOffset(Line, 0, 20, 100, 1.5f), new Vector3(-14.25f, 0f, 3f)), "slot 0 = ön saf, sol kanat");
        Check(Approx(Formation.SlotLocalOffset(Line, 99, 20, 100, 1.5f), new Vector3(14.25f, 0f, -3f)), "slot 99 = arka saf, sağ kanat");

        Vector3 sum = Vector3.zero;
        for (int i = 0; i < 100; i++) sum += Formation.SlotLocalOffset(Line, i, 20, 100, 1.5f);
        Check(sum.magnitude < 0.01f, "dolu hat merkezlenmiş");

        // Uçtaki askerin hızı = ω × r_max = koşu hızı
        Formation.HalfExtents(Line, 20, 100, 1.5f, out float r20);
        Formation.HalfExtents(Line, 40, 200, 1.5f, out float r40);
        float omega = Formation.MaxTurnRate(4.5f, r20);
        Check(Mathf.Abs(omega * r20 - 4.5f) < 0.001f, $"uçtaki asker koşu hızında döner ({omega * r20:F3})");
        Check(Formation.MaxTurnRate(4.5f, r40) < omega, "geniş hat daha yavaş döner");

        // Diğer tipler
        Check(Formation.EffectiveWidth(FormationType.Column, 20, 100) == Formation.ColumnWidth, "kolon dar");
        Check(Formation.EffectiveWidth(FormationType.Square, 20, 100) == 10, "100 askerlik kare 10×10");
        Check(Mathf.Abs(Formation.SlotLocalOffset(FormationType.Wedge, 0, 20, 100, 1.5f).x) < 1e-4f, "kamanın ucu ortada");
        Check(Formation.SlotLocalOffset(FormationType.Wedge, 0, 20, 100, 1.5f).z >
              Formation.SlotLocalOffset(FormationType.Wedge, 1, 20, 100, 1.5f).z, "kamanın ucu önde");

        // Hiçbir tipte iki asker aynı slota düşmesin
        foreach (FormationType type in System.Enum.GetValues(typeof(FormationType)))
        foreach (int count in new[] { 50, 100, 101, 200 })
        {
            var seen = new System.Collections.Generic.HashSet<Vector2Int>();
            for (int i = 0; i < count; i++)
            {
                Vector3 o = Formation.SlotLocalOffset(type, i, 20, count, 1f) * 2f; // yarım-slot ofsetleri tamsayıya
                seen.Add(new Vector2Int(Mathf.RoundToInt(o.x), Mathf.RoundToInt(o.z)));
            }
            Check(seen.Count == count, $"{type} {count}: slotlar benzersiz");
        }

        Debug.Log("[Ordu] Slot matematiği testleri bitti.");
    }

    [MenuItem("Ordu/Build/Dedicated Server (Windows)")]
    static void BuildServer() =>
        Build("Builds/Server/OrduServer.exe", (int)StandaloneBuildSubtarget.Server);

    [MenuItem("Ordu/Build/Client (Windows)")]
    static void BuildClient() =>
        Build("Builds/Client/Ordu.exe", (int)StandaloneBuildSubtarget.Player);

    // VPS ve Edgegap Linux istiyor. Unity Hub: "Linux Dedicated Server Build Support" modülü.
    [MenuItem("Ordu/Build/Dedicated Server (Linux)")]
    static void BuildLinuxServer() =>
        Build("Builds/LinuxServer/OrduServer.x86_64", (int)StandaloneBuildSubtarget.Server, BuildTarget.StandaloneLinux64);

    static void Build(string path, int subtarget, BuildTarget target = BuildTarget.StandaloneWindows64)
    {
        // BuildPlayer editörün aktif platformunu değiştirir; geri almazsak MPPM sanal oyuncuları
        // sunucu platformunda açılır. Build bitince eski platforma dön.
        var previousTarget = EditorUserBuildSettings.activeBuildTarget;
        var previousSubtarget = EditorUserBuildSettings.standaloneBuildSubtarget;

        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = path,
            target = target,
            subtarget = subtarget,
        });

        EditorUserBuildSettings.standaloneBuildSubtarget = previousSubtarget;
        if (EditorUserBuildSettings.activeBuildTarget != previousTarget)
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildPipeline.GetBuildTargetGroup(previousTarget), previousTarget);

        if (report.summary.result == BuildResult.Succeeded)
            Debug.Log($"[Ordu] Build hazır: {path}");
        else
            Debug.LogError($"[Ordu] Build başarısız ({report.summary.result}). " +
                           "Server için Unity Hub'da ilgili 'Dedicated Server Build Support' modülü kurulu olmalı.");
    }

    static void Check(bool ok, string what)
    {
        if (ok) Debug.Log("[Ordu] OK   " + what);
        else Debug.LogError("[Ordu] FAIL " + what);
    }

    static bool Approx(Vector3 a, Vector3 b) => (a - b).sqrMagnitude < 1e-6f;

    static void Set(Object target, string field, Object value)
    {
        var so = new SerializedObject(target);
        so.FindProperty(field).objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static T LoadOrCreate<T>(string path, System.Func<T> create) where T : Object
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset != null) return asset;
        EnsureFolder(path);
        asset = create();
        AssetDatabase.CreateAsset(asset, path);
        return asset;
    }

    static void EnsureFolder(string assetPath) =>
        EnsureFolderExists(System.IO.Path.GetDirectoryName(assetPath).Replace('\\', '/'));

    static void EnsureFolderExists(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;
        string parent = System.IO.Path.GetDirectoryName(folder).Replace('\\', '/');
        EnsureFolderExists(parent);
        AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(folder));
    }
}
