using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Teslim edilen modelleri VAT'a pişirir ve birim tanımına bağlar: Ordu → Modeller → VAT Pişir.
// Silahsız gelen modellere (piyade, kargılı, okçu) ayrı silah FBX'leri el kemiğine takılır; hepsi tek mesh olur
// (materyal başına alt mesh). Klipler sabit adlara (Idle, Walk, Run, Attack, Fire, Die) eşlenir.
public static class VatBaker
{
    const string ModelsDir = "Assets/Art/Models/";
    const string OutDir = "Assets/Art/VAT/";
    const string UnitsDir = "Assets/Data/Units/";
    const float Fps = 20f;
    const int MaxFramesPerClip = 100; // uzun ölüm kliplerini kısalt (5 sn)

    // Silah: el kemiğine takılır. Yön dinlenme pozunda dünya uzayında verilir: uzun eksen (mesh +Y) ve yüz (mesh +Z).
    // grip: uzun eksen boyunca tutulan nokta (0 = mesh'in alt ucu, 1 = üst ucu).
    struct Weapon
    {
        public string fbx, bone;
        public float length, grip;
        public Vector3 along, face, offset; // offset: tutma noktasından kayma (dünya, m)
        public string refClip; public float refTime; // yön bu pozda verilir (boşsa dinlenme pozu)
        public string toward;                        // doluysa uzun eksen el kemiğinden bu kemiğe (iki elle tutulan silah)
        public bool hand; public Vector3 handPos, handTip, handPalm; // el kemiğinin yerel uzayında sabit bağlama (yardımcının tablosu)
        public string[] onlyIn; // doluysa silah yalnız bu kliplerde görünür (öbürlerinde sıfır ölçek): aynı silahın iki tutuşu
    }

    struct Unit
    {
        public string asset, model;
        public (string canon, string source)[] clips;
        public Weapon[] weapons;
        public Dictionary<string, string> textures; // kaynak materyal adı -> doku yolu (gömülü doku bağlanmazsa)
    }

    static Weapon W(string name, string bone, float length, float grip, Vector3 along, Vector3 face, Vector3 offset = default) =>
        new Weapon { fbx = name.EndsWith(".prefab") ? ModelsDir + name : name.Contains("/") ? $"{ModelsDir}{name}.fbx" : $"{ModelsDir}Weapons/{name}/{name}.fbx", bone = bone, length = length, grip = grip, along = along, face = face, offset = offset };

    // Yardımcının silahları (origin = sağ elin tuttuğu nokta) için sağ el bağlaması: Docs/Teslim/Milletler_NOTLAR.md
    // "Silahı ele bağlama" tablosu, Blender ekseninden Unity'ye çevrilmiş (x işareti döner).
    static Weapon HandW(string name, float length) => new Weapon
    {
        fbx = $"{ModelsDir}Weapons/{name}/{name}.fbx", bone = "mixamorig:RightHand", length = length, grip = -1f, hand = true,
        handPos = new Vector3(0.0297f, 0.0650f, 0.0039f),
        handTip = new Vector3(-0.1297f, 0f, 0.9916f),
        handPalm = new Vector3(0.9916f, 0f, 0.1297f),
    };

    // Sol el bağlaması (yalnız uzun yay): aynı notlardaki sol el tablosu, x işareti dönmüş.
    static Weapon HandWL(string name, float length) => new Weapon
    {
        fbx = $"{ModelsDir}Weapons/{name}/{name}.fbx", bone = "mixamorig:LeftHand", length = length, grip = -1f, hand = true,
        handPos = new Vector3(-0.0290f, 0.0650f, 0.0076f),
        handTip = new Vector3(0.2523f, 0f, 0.9677f),
        handPalm = new Vector3(0.9677f, 0f, -0.2523f),
    };

    // Kalkan (yardımcının, 7. parti): sol elde, tutamak boyunca +Z (başparmak), yüzü +X (parmak yönü). Sol el tablosu
    // HandWL ile aynı nokta; yüz yönü silah X'i (Unity'de (0,1,0)).
    static Weapon KalkanW => new Weapon
    {
        fbx = $"{ModelsDir}Weapons/Kalkan/Kalkan.fbx", bone = "mixamorig:LeftHand", length = 0.53f, grip = -1f, hand = true,
        handPos = new Vector3(-0.0290f, 0.0650f, 0.0076f),
        handTip = new Vector3(0.2523f, 0f, 0.9677f),
        handPalm = new Vector3(0f, 1f, 0f),
    };

    // Süvari mızrağı (Cavalry_Rig): hand.R'ye dönüşsüz, tutma noktası kemik boyunca 0,0397 m, ölçek 0,72 (3,5 m → 2,52 m).
    static Weapon LanceW => new Weapon
    {
        fbx = $"{ModelsDir}Weapons/Suvari_Mizragi/Suvari_Mizragi.fbx", bone = "hand.R", length = 3.5f * 0.72f, grip = -1f, hand = true,
        handPos = new Vector3(0f, 0.0397f, 0f), handTip = new Vector3(0f, 0f, 1f), handPalm = new Vector3(0f, 1f, 0f),
    };

    // İki elle tutulan silah: uzun eksen sağ elden sol ele (verilen pozda), origin sağ elde.
    static Weapon TwoHandW(string name, float length, float grip, string clip, float t, Vector3 face) =>
        Ref(new Weapon { fbx = name.EndsWith(".prefab") ? ModelsDir + name : $"{ModelsDir}Weapons/{name}/{name}.fbx", bone = "mixamorig:RightHand", length = length, grip = grip, face = face, toward = "mixamorig:LeftHand" }, clip, t);

    static Weapon Ref(Weapon w, string clip, float t) { w.refClip = clip; w.refTime = t; return w; }

    // Klip kaynağı: "Klip" modelin kendi FBX'inden; "Yol.fbx>Klip" başka bir FBX'ten (Assets/Art/'a göre), kemik
    // adlarıyla aktarılır (Retarget). Bütün piyadeler aynı Mixamo kemik adlarını kullanır.
    const int MaxTexWidth = 16384, FoldWidth = 8192; // GPU doku sınırı; aşan model katlanır
    const string ArtDir = "Assets/Art/";
    const string Temel = "Animations/Klipler_Temel.fbx>";
    const string UltraClip = "Models/SoldierUltra/SoldierUltra.fbx>";

    // Teslim edilen tek dokulu modeller: her materyale aynı doku (yanında _TeamMask.png).
    static Dictionary<string, string> Tex(string pathNoExt) => new() { { "*", ModelsDir + pathNoExt + ".png" } };

    static IEnumerable<Unit> All => Units.Concat(HabsburgUnits).Concat(FransaUnits).Concat(IngiltereUnits).Concat(LancerUnits);

    // Mızraklı ağır süvariler (yardımcının 7. partisi): kendi modelleri, sipahiyle aynı iskelet (Cavalry_Rig). Klipler
    // mızrak şarjı setinden; ölüm sipahiden (mızrak o klipte kılıç pozunda kalır); çarpışma klipleri ortak.
    const string MizrakSarji = "Animations/Klipler_MizrakSarji.fbx>", SipahiClip = "Models/Sipahi/Sipahi.fbx>";
    static (string, string)[] LanceClips => new[]
    {
        ("Idle", MizrakSarji + "Lance_Idle"), ("Walk", MizrakSarji + "Lance_Walk"), ("Run", MizrakSarji + "Lance_Gallop"),
        ("Attack", MizrakSarji + "Lance_Charge_Hit"), ("Die", SipahiClip + "Cavalry_Die"),
        (VatModel.Stagger, SuvariCarp + "AtSendele"), (VatModel.Rear, SuvariCarp + "SahaKalk"),
        (VatModel.Back, SuvariCarp + "AtGeriAdim"), (VatModel.Flee, SuvariCarp + "AtPanik"),
    };
    static Unit Lancer(string name) => new Unit
    {
        asset = name, model = $"{name}/{name}.fbx", clips = LanceClips, weapons = new[] { LanceW }, textures = Tex($"{name}/{name}"),
    };
    static readonly Unit[] LancerUnits = { Lancer("Fransa_Gendarme"), Lancer("Habsburg_AgirSuvari"), Lancer("Ingiltere_DemiLancer"),
        Rider("Osmanli_Akinci"), Rider("Ingiltere_BorderReiver"), Rider("Fransa_Argoulet") };

    // Hafif süvariler (kılıçlı): sipahinin klipleri (kılıç savuruşu) ve aynı dönüşsüz el kuralı; kılıç atlı ölçeğinde.
    // shortcut: akıncının yayı modelde yok ve atlı okçu klibi gelmedi; ok atarken kılıçla durur.
    static Weapon RiderSwordW => new Weapon
    {
        fbx = $"{ModelsDir}Weapons/Sword/Sword.fbx", bone = "hand.R", length = 0.9f * 0.72f, grip = 0.08f, hand = true,
        handPos = new Vector3(0f, 0.0397f, 0f), handTip = new Vector3(0f, 0f, 1f), handPalm = new Vector3(0f, 1f, 0f),
    };
    static (string, string)[] RiderClips => new[]
    {
        ("Idle", SipahiClip + "Cavalry_Idle"), ("Walk", SipahiClip + "Cavalry_Walk"), ("Run", SipahiClip + "Cavalry_Gallop"),
        ("Attack", SipahiClip + "Cavalry_Gallop_SwordSwing"), ("Die", SipahiClip + "Cavalry_Die"),
        (VatModel.Stagger, SuvariCarp + "AtSendele"), (VatModel.Rear, SuvariCarp + "SahaKalk"),
        (VatModel.Back, SuvariCarp + "AtGeriAdim"), (VatModel.Flee, SuvariCarp + "AtPanik"),
    };
    static Unit Rider(string name) => new Unit
    {
        asset = name, model = $"{name}/{name}.fbx", clips = RiderClips, weapons = new[] { RiderSwordW }, textures = Tex($"{name}/{name}"),
    };

    static readonly Unit[] Units =
    {
        new Unit
        {
            // Osmanlı azap (kılıç + kalkan). Temel klipler ortak dosyadan, saldırı eski askerin kılıç kombosundan.
            asset = "Test_Piyade", model = "Osmanli_Azap/Osmanli_Azap.fbx",
            clips = new[] { ("Idle", Temel + "Idle"), ("Walk", Temel + "Walk"), ("Run", Temel + "Run"), ("Attack", "Models/Soldier/Soldier.fbx>Attack"), ("Die", Temel + "Die") }
                .Gait(KilicClip + "SwordShield_Walk", KilicClip + "SwordShield_Run").With(Fight()),
            weapons = new[]
            {
                W("Sword", "mixamorig:RightHand", 0.9f, 0.08f, Vector3.forward, Vector3.right),
                // Kalkan iki tutuşla: yardımcının kliplerinde (yürüme, koşu, savaş klipleri) yeni kalkan sol elde; eski
                // bekleme/saldırı/ölüm kliplerinde eski kalkan ön kolda (el bağlamasıyla orada yatay kalıyordu).
                WithOnly(KalkanW, VatModel.Walk, VatModel.Run, VatModel.Stagger, VatModel.FallRise, VatModel.Guard, VatModel.Back, VatModel.Push, VatModel.Flee),
                WithOnly(W("Shield", "mixamorig:LeftForeArm", 0.6f, 0.5f, Vector3.forward, Vector3.up, new Vector3(0f, 0.06f, 0f)), VatModel.Idle, VatModel.Attack, VatModel.Die),
            },
            textures = Tex("Osmanli_Azap/Osmanli_Azap"),
        },
        new Unit
        {
            // Osmanlı azap mızraklı: aynı azap modeli + kısa mızrak (3 m, dipten 1 m'den tutulur).
            asset = "Kargili", model = "Osmanli_Azap/Osmanli_Azap.fbx",
            clips = PikeClips.With(Fight(pike: true)),
            weapons = new[] { HandW("Mizrak_Kisa", MizrakBoy) },
            textures = Tex("Osmanli_Azap/Osmanli_Azap"),
        },
        new Unit
        {
            asset = "Okcu", model = "Okcu/Okcu.fbx",
            clips = new[] { ("Idle", "Idle_9"), ("Walk", "Walking"), ("Run", "Running"), ("Attack", "Weapon_Combo_2"), ("Fire", "Archery_Shot"), ("Die", "dying_backwards") }.With(Fight()),
            weapons = new[] { Ref(W("Bow", "mixamorig:LeftHand", 1.3f, 0.5f, Vector3.up, Vector3.right), "Archery_Shot", 0.7f) },
        },
        new Unit
        {
            asset = "Tufekli", model = "Musketeer/Musketeer.fbx",
            clips = new[] { ("Idle", "Idle"), ("Walk", "Walk"), ("Run", "Run"), ("Attack", "Attack"), ("Fire", "Fire"), ("Die", "Die") }.With(Fight()),
            weapons = new Weapon[0],
        },
        new Unit
        {
            asset = "Sipahi", model = "Sipahi/Sipahi.fbx",
            clips = new[] { ("Idle", "Cavalry_Idle"), ("Walk", "Cavalry_Walk"), ("Run", "Cavalry_Gallop"), ("Attack", "Cavalry_Gallop_SwordSwing"), ("Die", "Cavalry_Die"),
                            (VatModel.Stagger, SuvariCarp + "AtSendele"), (VatModel.Rear, SuvariCarp + "SahaKalk"),
                            (VatModel.Back, SuvariCarp + "AtGeriAdim"), (VatModel.Flee, SuvariCarp + "AtPanik") },
            weapons = new Weapon[0],
            textures = new Dictionary<string, string>
            {
                { "Horse_Mat", ModelsDir + "Sipahi/Textures/Horse_baseColor.png" },
                { "Rider_Mat", ModelsDir + "Sipahi/Textures/Rider_baseColor.png" },
            },
        },
        // Topçu neferi (yardımcının Blender teslimi): yürürken topu iter, doldururken tokmakla sıkıştırır.
        // Tokmak sağ elde, alt ucundan 0,35 m'den tutulur (Docs/Teslim/Topcu_NOTLAR.md).
        new Unit
        {
            asset = "Topcu", model = "Topcu/Topcu.fbx",
            clips = new[] { ("Idle", "Idle"), ("Walk", "Pushing"), ("Run", "Running"), ("Attack", "Loading"), ("Fire", "Firing"), ("Reload", "Loading"), ("Die", "Dying") },
            weapons = new[] { Ref(W("Props/Tokmak/Tokmak","mixamorig:RightHand", 2.7f, 0.13f, Vector3.forward, Vector3.up), "Loading", 0.3f) },
        },
    };

    const string IkiElli = "Animations/Klipler_IkiElliKilic.fbx>", Arbalet = "Animations/Klipler_Arbalet.fbx>";
    const string Carp = "Animations/Klipler_Carpisma.fbx>", Itis = "Animations/Klipler_Itisme.fbx>", KargiClip = "Animations/Klipler_Kargi.fbx>";
    const string ArkebuzClip = "Animations/Klipler_Arkebuz.fbx>", SuvariCarp = "Animations/Klipler_SuvariCarpisma.fbx>";

    // Gerçekçi savaş klipleri (yardımcının 6. partisi). Kargılı uzun silahla itişme ve panik kaçışı oynatmaz (kargı
    // yere/yan askere girer): itişte hazır duruş kalır, kaçışta koşu.
    static (string, string)[] Fight(bool pike = false) => pike
        ? new[] { (VatModel.Stagger, Carp + "Sendele"), (VatModel.FallRise, Carp + "DusKalk"), (VatModel.Guard, KargiClip + "Pike_Ready"),
                  (VatModel.Back, KargiClip + "Pike_Back") }
        : new[] { (VatModel.Stagger, Carp + "Sendele"), (VatModel.FallRise, Carp + "DusKalk"), (VatModel.Guard, Itis + "SavasDurusu"),
                  (VatModel.Back, Itis + "GeriYuru"), (VatModel.Push, Itis + "Itis"), (VatModel.Flee, Itis + "PanikKos") };
    static (string, string)[] With(this (string, string)[] a, (string, string)[] b) => a.Concat(b).ToArray();
    // Silahla yürüme ve koşma (yardımcının 7. partisi): temel silahsız yürüyüşün yerine, silah taşınarak.
    static (string, string)[] Gait(this (string, string)[] a, string walk, string run) =>
        a.Select(c => c.Item1 == VatModel.Walk ? (c.Item1, walk) : c.Item1 == VatModel.Run ? (c.Item1, run) : c).ToArray();
    const string KilicClip = "Animations/Klipler_Kilic.fbx>";

    // Görsel boy (savaş menzilini etkilemez). Gerçek kargı 5 m, ama 1,70 m'lik iri kafalı askerin yanında çok uzun
    // duruyordu (kullanıcı, 2026-12-10). Yardımcı bu boyda yeni model yaptı (sap ve uç aynı kalınlıkta, ölçek 1).
    const float KargiBoy = 3.5f, MizrakBoy = 2.3f;

    // Kargı seti: hazır duruş (iki elle alçak) ve itme; silah yardımcının sağ el bağlamasıyla (origin dipten 0,75 m).
    static (string, string)[] PikeClips => new[] { ("Idle", KargiClip + "Pike_Idle"), ("Walk", KargiClip + "Pike_Walk"), ("Run", KargiClip + "Pike_Run"),
        ("Attack", KargiClip + "Pike_Attack"), ("Die", Temel + "Die") };
    // Arkebüz iki tutuşla: nişan ve ateşte iki elle (ateş pozunda sağ elden sol ele, namlu hedefe); öbür kliplerde
    // yardımcının sağ el bağlamasıyla (beklemede dik, namlu yukarı). Her klipte yalnız biri görünür.
    static readonly string[] MusketPose = { VatModel.Attack, VatModel.Fire };
    static Weapon[] ArkebuzWeapons => new[]
    {
        WithOnly(HandW("Arkebuz", 1.35f), VatModel.Idle, VatModel.Walk, VatModel.Run, VatModel.Die, VatModel.Stagger, VatModel.FallRise, VatModel.Guard, VatModel.Back, VatModel.Push, VatModel.Flee),
        WithOnly(TwoHandW("Arkebuz", 1.35f, -1f, MusketClip + "Fire", 0.3f, Vector3.up), MusketPose),
    };
    static Weapon WithOnly(Weapon w, params string[] clips) { w.onlyIn = clips; return w; }
    // Arkebüz: bekleme yardımcının (namlu yukarı), yürüyüş/nişan/ateş tüfeklinin.
    static (string, string)[] ArkebuzClips => new[] { ("Idle", ArkebuzClip + "Arquebus_Idle"), ("Walk", ArkebuzClip + "Arquebus_Walk"), ("Run", ArkebuzClip + "Arquebus_Run"),
        ("Attack", MusketClip + "Attack"), ("Fire", MusketClip + "Fire"), ("Die", Temel + "Die") };
    const string SoldierClip = "Models/Soldier/Soldier.fbx>", MusketClip = "Models/Musketeer/Musketeer.fbx>";

    // Habsburg (v2). Temel klipler ortak; rol klipleri yardımcının setlerinden; arkebüzcü tüfeklinin kliplerini kullanır.
    static readonly Unit[] HabsburgUnits =
    {
        new Unit
        {
            asset = "Habsburg_Landsknecht", model = "Habsburg_Landsknecht/Habsburg_Landsknecht.fbx",
            clips = new[] { ("Idle", Temel + "Idle"), ("Walk", Temel + "Walk"), ("Run", Temel + "Run"), ("Attack", SoldierClip + "Attack"), ("Die", Temel + "Die") }
                .Gait(KilicClip + "Sword_Walk", KilicClip + "Sword_Run").With(Fight()),
            weapons = new[] { W("Katzbalger", "mixamorig:RightHand", 0.83f, 0.12f, Vector3.forward, Vector3.right) },
            textures = Tex("Habsburg_Landsknecht/Habsburg_Landsknecht"),
        },
        new Unit
        {
            asset = "Habsburg_LandsknechtKargili", model = "Habsburg_Landsknecht/Habsburg_Landsknecht.fbx",
            clips = PikeClips.With(Fight(pike: true)),
            weapons = new[] { HandW("Kargi_Uzun", KargiBoy) },
            textures = Tex("Habsburg_Landsknecht/Habsburg_Landsknecht"),
        },
        new Unit
        {
            asset = "Habsburg_Doppelsoldner", model = "Habsburg_Doppelsoldner/Habsburg_Doppelsoldner.fbx",
            clips = new[] { ("Idle", IkiElli + "TwoHand_Idle"), ("Walk", Temel + "Walk"), ("Run", Temel + "Run"), ("Attack", IkiElli + "TwoHand_Attack"), ("Die", Temel + "Die") }
                .Gait(IkiElli + "TwoHand_Walk", IkiElli + "TwoHand_Run").With(Fight()),
            weapons = new[] { HandW("Zweihander", 1.71f) },
            textures = Tex("Habsburg_Doppelsoldner/Habsburg_Doppelsoldner"),
        },
        new Unit
        {
            asset = "Habsburg_Arbaletci", model = "Habsburg_Arbaletci/Habsburg_Arbaletci.fbx",
            clips = new[] { ("Idle", Arbalet + "Crossbow_Idle"), ("Walk", Temel + "Walk"), ("Run", Temel + "Run"), ("Attack", UltraClip + "Weapon_Combo_2"),
                            ("Fire", Arbalet + "Crossbow_Aim_Fire"), ("Reload", Arbalet + "Crossbow_Reload"), ("Die", Temel + "Die") }
                .Gait(Arbalet + "Crossbow_Walk", Arbalet + "Crossbow_Run").With(Fight()),
            weapons = new[] { HandW("Arbalet", 1.04f) },
            textures = Tex("Habsburg_Arbaletci/Habsburg_Arbaletci"),
        },
        new Unit
        {
            asset = "Habsburg_IspanyolArkebuzcu", model = "Habsburg_IspanyolArkebuzcu/Habsburg_IspanyolArkebuzcu.fbx",
            clips = ArkebuzClips.With(Fight()),
            weapons = ArkebuzWeapons,
            textures = Tex("Habsburg_IspanyolArkebuzcu/Habsburg_IspanyolArkebuzcu"),
        },
    };

    // Fransa (v2). Gaskon modeli 19.971 vertex: doku katlanır (MaxTexWidth). Gendarme modeli yok (Shared: sipahi).
    static readonly Unit[] FransaUnits =
    {
        new Unit
        {
            asset = "Fransa_Aventurier", model = "Fransa_Aventurier/Fransa_Aventurier.fbx",
            clips = new[] { ("Idle", Temel + "Idle"), ("Walk", Temel + "Walk"), ("Run", Temel + "Run"), ("Attack", SoldierClip + "Attack"), ("Die", Temel + "Die") }
                .Gait(KilicClip + "Sword_Walk", KilicClip + "Sword_Run").With(Fight()),
            weapons = new[] { W("Sword", "mixamorig:RightHand", 0.9f, 0.08f, Vector3.forward, Vector3.right) }, // kalkansız: ucuz
            textures = Tex("Fransa_Aventurier/Fransa_Aventurier"),
        },
        new Unit
        {
            asset = "Fransa_IsvicreliKargili", model = "Fransa_IsvicreliKargili/Fransa_IsvicreliKargili.fbx",
            clips = PikeClips.With(Fight(pike: true)),
            weapons = new[] { HandW("Kargi_Uzun", KargiBoy) },
            textures = Tex("Fransa_IsvicreliKargili/Fransa_IsvicreliKargili"),
        },
        new Unit
        {
            asset = "Fransa_Arbaletci", model = "Fransa_Arbaletci/Fransa_Arbaletci.fbx",
            clips = new[] { ("Idle", Arbalet + "Crossbow_Idle"), ("Walk", Temel + "Walk"), ("Run", Temel + "Run"), ("Attack", UltraClip + "Weapon_Combo_2"),
                            ("Fire", Arbalet + "Crossbow_Aim_Fire"), ("Reload", Arbalet + "Crossbow_Reload"), ("Die", Temel + "Die") }
                .Gait(Arbalet + "Crossbow_Walk", Arbalet + "Crossbow_Run").With(Fight()),
            weapons = new[] { HandW("Arbalet", 1.04f) },
            textures = Tex("Fransa_Arbaletci/Fransa_Arbaletci"),
        },
        new Unit
        {
            asset = "Fransa_GaskonArkebuzcu", model = "Fransa_GaskonArkebuzcu/Fransa_GaskonArkebuzcu.fbx",
            clips = ArkebuzClips.With(Fight()),
            weapons = ArkebuzWeapons,
            textures = Tex("Fransa_GaskonArkebuzcu/Fransa_GaskonArkebuzcu"),
        },
    };

    const string TeberClip = "Animations/Klipler_Teber.fbx>", UzunYay = "Animations/Klipler_UzunYay.fbx>";

    // İngiltere (v2). Billman teber klipleriyle, okçu uzun yay klipleriyle (yay sol elde, HandWL). Kargılının kendi
    // modeli var; arkebüzcü billman gövdesini kullanır. Demi-lancer modeli yok (Shared: sipahi).
    static readonly Unit[] IngiltereUnits =
    {
        new Unit
        {
            asset = "Ingiltere_Billman", model = "Ingiltere_Billman/Ingiltere_Billman.fbx",
            clips = new[] { ("Idle", TeberClip + "Halberd_Idle"), ("Walk", Temel + "Walk"), ("Run", Temel + "Run"), ("Attack", TeberClip + "Halberd_Attack"), ("Die", Temel + "Die") }
                .Gait(TeberClip + "Halberd_Walk", TeberClip + "Halberd_Run").With(Fight()),
            weapons = new[] { HandW("Teber", 2.27f) },
            textures = Tex("Ingiltere_Billman/Ingiltere_Billman"),
        },
        new Unit
        {
            asset = "Ingiltere_Kargili", model = "Ingiltere_Kargili/Ingiltere_Kargili.fbx",
            clips = PikeClips.With(Fight(pike: true)),
            weapons = new[] { HandW("Kargi_Uzun", KargiBoy) },
            textures = Tex("Ingiltere_Kargili/Ingiltere_Kargili"),
        },
        new Unit
        {
            asset = "Ingiltere_UzunYayOkcusu", model = "Ingiltere_UzunYayOkcusu/Ingiltere_UzunYayOkcusu.fbx",
            clips = new[] { ("Idle", UzunYay + "Longbow_Idle"), ("Walk", Temel + "Walk"), ("Run", Temel + "Run"), ("Attack", UltraClip + "Weapon_Combo_2"),
                            ("Fire", UzunYay + "Longbow_Draw_Fire"), ("Die", Temel + "Die") }
                .Gait(UzunYay + "Longbow_Walk", UzunYay + "Longbow_Run").With(Fight()),
            weapons = new[] { HandWL("Uzun_Yay", 1.93f) },
            textures = Tex("Ingiltere_UzunYayOkcusu/Ingiltere_UzunYayOkcusu"),
        },
        new Unit
        {
            asset = "Ingiltere_Arkebuzcu", model = "Ingiltere_Billman/Ingiltere_Billman.fbx",
            clips = ArkebuzClips.With(Fight()),
            weapons = ArkebuzWeapons,
            textures = Tex("Ingiltere_Billman/Ingiltere_Billman"),
        },
    };

    // Top modeli: bataryanın istemci görseli (UnitDefinition.gunPrefab).
    static readonly (string unit, string model)[] Guns = { ("Topcu", "Top/Top.fbx") };

    [MenuItem("Ordu/Modeller/VAT Pişir (tüm birimler)")]
    public static void BakeAll()
    {
        ModelImport.SetupMusketeer();
        ModelImport.SetupTemel();
        PrepareTextures();
        Directory.CreateDirectory(OutDir);
        foreach (var u in All) Bake(u);
        AssetDatabase.SaveAssets();
        LinkShared();
        GenerateLods();
        TeamVisuals.Apply();
        Debug.Log("[VAT] bitti");
    }

    // LOD: Unity Mesh LOD aynı vertex'leri kullanıp sadece üçgenleri seyreltir → vertex numarası (VAT sütunu)
    // değişmez, aynı dokular her seviyede çalışır. Seviye BattalionView'da bölüğün kameraya uzaklığından seçilir.
    public const int LodLevels = 3;

    [MenuItem("Ordu/Modeller/VAT LOD Üret")]
    public static void GenerateLods()
    {
        foreach (var path in AssetDatabase.FindAssets("t:VatModel", new[] { OutDir.TrimEnd('/') }).Select(AssetDatabase.GUIDToAssetPath))
        {
            var vat = AssetDatabase.LoadAssetAtPath<VatModel>(path);
            if (vat == null || vat.mesh == null) continue;
            MeshLodUtility.GenerateMeshLods(vat.mesh, LodLevels);
            EditorUtility.SetDirty(vat.mesh);
            var counts = Enumerable.Range(0, vat.mesh.lodCount)
                .Select(l => Enumerable.Range(0, vat.mesh.subMeshCount).Sum(s => (long)vat.mesh.GetLod(s, l).indexCount) / 3);
            Debug.Log($"[VAT] {vat.name}: {vat.mesh.lodCount} LOD, üçgen: {string.Join(" → ", counts)}");
        }
        AssetDatabase.SaveAssets();
    }

    // Kendi modeli olmayan birimler başka birimin VAT'ını kullanır (komutan = sipahi modeli, büyük bayrakla ayrışır).
    static readonly (string unit, string vatOf)[] Shared = { ("Komutan", "Sipahi") }; // shortcut: komutan modelleri yok

    public static void LinkShared()
    {
        foreach (var (unit, vatOf) in Shared)
        {
            var def = AssetDatabase.LoadAssetAtPath<UnitDefinition>(UnitsDir + unit + ".asset");
            var vat = AssetDatabase.LoadAssetAtPath<VatModel>(OutDir + vatOf + "_VAT.asset");
            if (def == null || vat == null) continue;
            def.vat = vat;
            EditorUtility.SetDirty(def);
        }
        foreach (var (unit, model) in Guns)
        {
            var def = AssetDatabase.LoadAssetAtPath<UnitDefinition>(UnitsDir + unit + ".asset");
            var gun = AssetDatabase.LoadAssetAtPath<GameObject>(ModelsDir + model);
            if (def == null || gun == null) continue;
            def.gunPrefab = gun;
            EditorUtility.SetDirty(def);
        }
    }

    // Gömülü dokuları model klasörüne çıkar; materyaller onlara bağlansın.
    static void PrepareTextures()
    {
        foreach (var path in All.Select(u => ModelsDir + u.model).Concat(Guns.Select(g => ModelsDir + g.model)).Distinct())
        {
            var imp = (ModelImporter)AssetImporter.GetAtPath(path);
            string dir = Path.GetDirectoryName(path).Replace('\\', '/') + "/Textures";
            bool ownTextures = All.Any(u => ModelsDir + u.model == path && u.textures != null && u.textures.ContainsKey("*"));
            if (!ownTextures && (!Directory.Exists(dir) || !Directory.GetFiles(dir, "*.png").Any()))
            {
                Directory.CreateDirectory(dir);
                imp.ExtractTextures(dir);
                AssetDatabase.Refresh();
            }
            bool animated = imp.defaultClipAnimations.Length > 0;
            if (animated) imp.animationType = ModelImporterAnimationType.Generic;
            imp.materialSearch = ModelImporterMaterialSearch.Local;
            imp.SaveAndReimport();
        }
    }

    static void Bake(Unit u)
    {
        string path = ModelsDir + u.model;
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var all = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview")).ToArray();
        var inst = Object.Instantiate(src);
        inst.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

        var sources = new ClipSources(inst, all);
        var followers = u.weapons.Select(w => Attach(inst, w, sources)).ToList();

        // Çizilecek parçalar: deri mesh'ler + takılı silahlar. Namlu alevi gibi gizli parçalar da dahil (ölçekle gizleniyor).
        var parts = inst.GetComponentsInChildren<Renderer>().ToList();
        var srcMeshes = parts.Select(r => r is SkinnedMeshRenderer s ? s.sharedMesh : r.GetComponent<MeshFilter>().sharedMesh).ToList();
        int vertexCount = srcMeshes.Sum(m => m.vertexCount);

        // Ölçek kontrolü: bazı dışa aktarımlar (Blender, cm birimi) modeli 100 kat küçük/büyük getirir. Dinlenme
        // pozunun boyu insan/at aralığında değilse model 1,75 m'ye ölçeklenir (uyarıyla). Normaller değişmez.
        float unitScale = 1f;
        {
            var rest = Snapshot(parts, vertexCount).p;
            float height = rest.Max(v => v.y) - rest.Min(v => v.y);
            if (height < 0.3f || height > 5f)
            {
                unitScale = 1.75f / Mathf.Max(height, 1e-5f);
                Debug.LogWarning($"[VAT] {u.asset}: model boyu {height:F3} m (ölçek hatası, muhtemelen cm) → ×{unitScale:F1} ile 1,75 m'ye ölçeklendi");
            }
        }

        // Klipler
        var clips = new List<VatModel.Clip>();
        var frames = new List<(Vector3[] p, Vector3[] n)>();
        foreach (var (canon, source) in u.clips)
        {
            var clip = sources.Find(source);
            if (clip == null) { Debug.LogError($"[VAT] {u.asset}: klip yok '{source}'"); continue; }
            bool loop = !VatModel.IsOneShot(canon);
            int n = Mathf.Min(MaxFramesPerClip, Mathf.Max(2, Mathf.RoundToInt(clip.length * Fps) + (loop ? 0 : 1)));
            int start = frames.Count;
            for (int f = 0; f < n; f++)
            {
                float t = loop ? clip.length * f / n : Mathf.Min(clip.length, f / Fps);
                sources.Sample(clip, t);
                Follow(followers, canon);
                var snap = Snapshot(parts, vertexCount);
                if (unitScale != 1f) for (int v = 0; v < snap.p.Length; v++) snap.p[v] *= unitScale;
                frames.Add(snap);
            }
            if (loop) RemoveDrift(frames, start, n, canon);
            clips.Add(new VatModel.Clip { name = canon, start = start, frames = n, loop = loop });
        }

        // Dokular: satır = kare, sütun = vertex
        // Doku genişliği en fazla MaxTexWidth: daha çok vertex'li modelde her kare birkaç satıra katlanır
        // (sütun = vertex % fold, satır = kare × rows + vertex / fold; shader _VatFold/_VatRows ile okur).
        int fold = vertexCount > MaxTexWidth ? FoldWidth : 0;
        int rows = fold > 0 ? (vertexCount + fold - 1) / fold : 1;
        int texW = fold > 0 ? fold : vertexCount;
        var pos = new Texture2D(texW, frames.Count * rows, TextureFormat.RGBAHalf, false, true) { name = u.asset + "_Pos", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        var nrm = new Texture2D(texW, frames.Count * rows, TextureFormat.RGBAHalf, false, true) { name = u.asset + "_Nrm", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        var pc = new Color[texW * frames.Count * rows];
        var nc = new Color[pc.Length];
        for (int f = 0; f < frames.Count; f++)
            for (int v = 0; v < vertexCount; v++)
            {
                var p = frames[f].p[v]; var nn = frames[f].n[v];
                int px = (f * rows + v / texW) * texW + v % texW; // katlanmamışta = f * vertexCount + v
                pc[px] = new Color(p.x, p.y, p.z, 1f);
                nc[px] = new Color(nn.x, nn.y, nn.z, 0f);
            }
        pos.SetPixels(pc); pos.Apply(false, false);
        nrm.SetPixels(nc); nrm.Apply(false, false);

        // Birleşik mesh: konum ilk karenin, uv kaynağın; materyal başına alt mesh.
        var mesh = new Mesh { name = u.asset + "_VAT", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        var uvs = new List<Vector2>();
        var subs = new List<(Material src, List<int> idx)>();
        int baseV = 0;
        for (int r = 0; r < parts.Count; r++)
        {
            var m = srcMeshes[r];
            var uv = new List<Vector2>(); m.GetUVs(0, uv);
            uvs.AddRange(uv.Count == m.vertexCount ? uv : Enumerable.Repeat(Vector2.zero, m.vertexCount));
            var mats = parts[r].sharedMaterials;
            for (int s = 0; s < m.subMeshCount; s++)
            {
                var mat = mats[Mathf.Min(s, mats.Length - 1)];
                var entry = subs.FirstOrDefault(e => e.src == mat);
                if (entry.idx == null) { entry = (mat, new List<int>()); subs.Add(entry); }
                entry.idx.AddRange(m.GetTriangles(s).Select(i => i + baseV));
            }
            baseV += m.vertexCount;
        }
        mesh.SetVertices(frames[clips[0].start].p);
        mesh.SetNormals(frames[clips[0].start].n);
        mesh.SetUVs(0, uvs);
        mesh.subMeshCount = subs.Count;
        for (int s = 0; s < subs.Count; s++) mesh.SetTriangles(subs[s].idx, s, false);
        mesh.bounds = new Bounds(Vector3.up, Vector3.one * 6f); // animasyon taşar; kaba ama güvenli
        var modelMats = new HashSet<Material>(inst.GetComponentsInChildren<SkinnedMeshRenderer>().SelectMany(r => r.sharedMaterials)); // "*" dokusu silahlara gitmesin
        Object.DestroyImmediate(inst);
        sources.Dispose();

        // Asset
        string assetPath = OutDir + u.asset + "_VAT.asset";
        AssetDatabase.DeleteAsset(assetPath);
        var vat = ScriptableObject.CreateInstance<VatModel>();
        vat.fps = Fps;
        vat.clips = clips.ToArray();
        AssetDatabase.CreateAsset(vat, assetPath);
        AssetDatabase.AddObjectToAsset(mesh, vat);
        AssetDatabase.AddObjectToAsset(pos, vat);
        AssetDatabase.AddObjectToAsset(nrm, vat);
        var shader = Shader.Find("Ordu/VAT");
        vat.materials = subs.Select((s, i) =>
        {
            var m = new Material(shader) { name = $"{u.asset}_{s.src.name}", enableInstancing = true };
            m.SetTexture("_PosTex", pos);
            m.SetTexture("_NrmTex", nrm);
            m.SetFloat("_VatFold", fold);
            m.SetFloat("_VatRows", rows);
            Texture tex = s.src.HasProperty("_BaseMap") ? s.src.GetTexture("_BaseMap") : s.src.mainTexture;
            if (u.textures != null && (u.textures.TryGetValue(s.src.name, out var tp) || (modelMats.Contains(s.src) && u.textures.TryGetValue("*", out tp))))
                tex = AssetDatabase.LoadAssetAtPath<Texture2D>(tp);
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", tex != null ? Color.white : (s.src.HasProperty("_BaseColor") ? s.src.GetColor("_BaseColor") : s.src.color));
            AssetDatabase.AddObjectToAsset(m, vat);
            return m;
        }).ToArray();
        vat.mesh = mesh;
        vat.positions = pos;
        vat.normals = nrm;
        EditorUtility.SetDirty(vat);

        var def = AssetDatabase.LoadAssetAtPath<UnitDefinition>(UnitsDir + u.asset + ".asset");
        if (def != null) { def.vat = vat; EditorUtility.SetDirty(def); }
        Debug.Log($"[VAT] {u.asset}: {vertexCount} vertex, {mesh.triangles.Length / 3} üçgen, {frames.Count} kare, " +
                  $"{subs.Count} materyal ({string.Join(", ", vat.materials.Select(m => m.name + (m.GetTexture("_BaseMap") ? "" : " DOKUSUZ")))}), " +
                  $"klipler: {string.Join(", ", clips.Select(c => $"{c.name}:{c.frames}"))}");
    }

    static (Vector3[] p, Vector3[] n) Snapshot(List<Renderer> parts, int count)
    {
        var p = new Vector3[count]; var n = new Vector3[count];
        int o = 0;
        var tmp = new Mesh();
        foreach (var r in parts)
        {
            Mesh m;
            if (r is SkinnedMeshRenderer s) { s.BakeMesh(tmp, true); m = tmp; }
            else m = r.GetComponent<MeshFilter>().sharedMesh;
            // BakeMesh(useScale) ölçeği zaten uygular; dönüş + konum yeter.
            var M = r is SkinnedMeshRenderer ? Matrix4x4.TRS(r.transform.position, r.transform.rotation, Vector3.one) : r.transform.localToWorldMatrix;
            var vs = m.vertices; var ns = m.normals;
            for (int i = 0; i < vs.Length; i++)
            {
                p[o + i] = M.MultiplyPoint3x4(vs[i]);
                n[o + i] = ns.Length == vs.Length ? M.MultiplyVector(ns[i]).normalized : Vector3.up;
            }
            o += vs.Length;
        }
        Object.DestroyImmediate(tmp);
        return (p, n);
    }

    // Döngü klipleri yerinde oynamalı (bölük hareketi kodda): kare kare ortalama yatay kaymayı geri al.
    static void RemoveDrift(List<(Vector3[] p, Vector3[] n)> frames, int start, int n, string name)
    {
        Vector3 Center(int f) { var s = Vector3.zero; foreach (var v in frames[f].p) s += v; return s / frames[f].p.Length; }
        Vector3 c0 = Center(start);
        float maxDrift = 0f;
        for (int f = start; f < start + n; f++)
        {
            Vector3 d = Center(f) - c0; d.y = 0f;
            maxDrift = Mathf.Max(maxDrift, d.magnitude);
        }
        if (maxDrift < 0.25f) return;
        for (int f = start; f < start + n; f++)
        {
            Vector3 d = Center(f) - c0; d.y = 0f;
            var p = frames[f].p;
            for (int i = 0; i < p.Length; i++) p[i] -= d;
        }
        Debug.Log($"[VAT] {name}: yerinde değil ({maxDrift:F2} m kayma), kayma geri alındı");
    }

    // Silah kemiği takip eder ama ölçeğini almaz (Mixamo kemiklerinde cm/m ölçeği var).
    struct Follower { public Transform root, bone; public Vector3 pos; public Quaternion rot; public Vector3 size; public string[] onlyIn; }

    static void Follow(List<Follower> fs, string canon = null)
    {
        foreach (var f in fs)
        {
            f.root.SetPositionAndRotation(f.bone.position + f.bone.rotation * f.pos, f.bone.rotation * f.rot);
            f.root.localScale = f.onlyIn == null || canon == null || f.onlyIn.Contains(canon) ? f.size : Vector3.zero;
        }
    }

    // Silahı dinlenme pozunda ele yerleştir; kemiğe göre yerini sakla.
    static Follower Attach(GameObject inst, Weapon w, ClipSources sources)
    {
        var refClip = w.refClip == null ? null : sources.Find(w.refClip);
        if (refClip != null) sources.Sample(refClip, refClip.length * w.refTime);
        var bone = inst.GetComponentsInChildren<Transform>().First(t => t.name == w.bone);
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(w.fbx);
        var go = Object.Instantiate(src);
        go.name = Path.GetFileNameWithoutExtension(w.fbx);
        var mf = go.GetComponentInChildren<MeshFilter>();
        var b = mf.sharedMesh.bounds; // mesh uzayı (Blender'dan Z-yukarı gelebilir): en uzun ve en ince ekseni bul
        int L = b.size.x >= b.size.y && b.size.x >= b.size.z ? 0 : b.size.y >= b.size.z ? 1 : 2;
        int T = Enumerable.Range(0, 3).Where(i => i != L).OrderBy(i => b.size[i]).First();
        Vector3 axL = Vector3.zero, axT = Vector3.zero; axL[L] = 1f; axT[T] = 1f;
        var meshRot = Quaternion.Inverse(Quaternion.LookRotation(axT, axL)); // mesh uzun → +Y, ince → +Z
        float scale = w.length / b.size[L];

        // Tutma noktası: el kemiği + avuç (parmaklara doğru biraz ileri)
        var child = bone.childCount > 0 ? bone.GetChild(0) : null;
        Vector3 grip = bone.position;
        if (child != null && w.bone.EndsWith("Hand")) grip += (child.position - bone.position) * 0.6f;
        if (w.bone.EndsWith("ForeArm") && child != null) grip = Vector3.Lerp(bone.position, child.position, 0.6f);
        grip += w.offset;

        Vector3 along = w.along, face = w.face;
        if (w.hand)
        {
            grip = bone.position + bone.rotation * w.handPos;
            along = bone.rotation * w.handTip;
            face = bone.rotation * w.handPalm;
        }
        else if (w.toward != null)
        {
            var other = inst.GetComponentsInChildren<Transform>().First(t => t.name == w.toward);
            along = (other.position - bone.position).normalized;
        }
        var rot = Quaternion.LookRotation(Vector3.ProjectOnPlane(face, along), along);
        // grip < 0: silahın kendi origin'i tutma noktası (yardımcının silahları ve geçici arkebüz)
        Vector3 gripMesh = b.center; gripMesh[L] = Mathf.Lerp(b.min[L], b.max[L], w.grip);
        if (w.grip < 0f) gripMesh = Vector3.zero;
        Vector3 gripLocal = meshRot * gripMesh * scale;
        // mesh objesinin kendi dönüşü/ölçeği (FBX ayarı) olabilir: düzeltilmiş kök kur
        var root = new GameObject(go.name + "_Root").transform;
        root.SetPositionAndRotation(grip, rot);
        mf.transform.SetParent(root, false);
        mf.transform.localPosition = -gripLocal;
        mf.transform.localRotation = meshRot;
        mf.transform.localScale = Vector3.one * scale;
        root.SetParent(inst.transform, true);
        if (go != mf.gameObject) Object.DestroyImmediate(go);
        var inv = Quaternion.Inverse(bone.rotation);
        return new Follower { root = root, bone = bone, pos = inv * (root.position - bone.position), rot = inv * root.rotation, size = root.localScale, onlyIn = w.onlyIn };
    }

    // shortcut: İspanyol arkebüzcünün tüfeği. Eski tüfek tüfeklinin gövdesine gömülü, ayrı silah yok; yardımcı
    // gerçek arkebüzü yapana kadar kodla kurulan basit model: dipçik (ahşap) + namlu (demir). Origin sağ elin yeri,
    // namlu +Y. Yardımcıya iş: Weapons/Arkebuz/Arkebuz.fbx (dikey, origin tetik/kabza).
    // Kontrol için: silahlı modelin birkaç karesini PNG'ye çek.
    public static void Preview()
    {
        string outDir = System.Environment.GetEnvironmentVariable("PROBE_OUT");
        string only = System.Environment.GetEnvironmentVariable("PROBE_UNITS"); // virgüllü birim listesi (boş = hepsi)
        PrepareTextures();
        foreach (var u in All.Where(x => string.IsNullOrEmpty(only) || only.Split(',').Contains(x.asset)))
        {
            string path = ModelsDir + u.model;
            var inst = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            var all = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview")).ToArray();
            var sources = new ClipSources(inst, all);
            var followers = u.weapons.Select(w => Attach(inst, w, sources)).ToList();
            foreach (var (canon, source) in u.clips)
            {
                var clip = sources.Find(source);
                if (clip == null) continue;
                foreach (float k in canon == "Idle" ? new[] { 0.35f } : new[] { 0.2f, 0.4f, 0.6f, 0.8f })
                {
                    sources.Sample(clip, clip.length * k);
                    Follow(followers, canon);
                    Render(inst, Path.Combine(outDir, $"{u.asset}_{canon}_{k * 100:00}.png"));
                }
            }
            Object.DestroyImmediate(inst);
            sources.Dispose();
        }
    }

    static void Render(GameObject inst, string file)
    {
        var b = new Bounds(inst.transform.position, Vector3.zero);
        foreach (var r in inst.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
        var light = new GameObject("L").AddComponent<Light>(); light.type = LightType.Directional; light.transform.rotation = Quaternion.Euler(40, 150, 0);
        var cam = new GameObject("C").AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.35f, 0.4f, 0.45f);
        float size = Mathf.Max(b.size.x, b.size.y, b.size.z);
        var rt = new RenderTexture(1024, 512, 24);
        cam.targetTexture = rt; cam.aspect = 2f;
        var shots = new Texture2D(1024, 512, TextureFormat.RGB24, false);
        // iki açı: önden 3/4 ve yandan
        var tex = new Texture2D(2048, 512, TextureFormat.RGB24, false);
        for (int v = 0; v < 2; v++)
        {
            Vector3 dir = v == 0 ? new Vector3(0.6f, 0.25f, 1f).normalized : new Vector3(1f, 0.15f, 0f).normalized;
            cam.transform.position = b.center + dir * size * 1.6f; cam.transform.LookAt(b.center);
            cam.fieldOfView = 40; cam.Render();
            RenderTexture.active = rt; shots.ReadPixels(new Rect(0, 0, 1024, 512), 0, 0); shots.Apply();
            tex.SetPixels(v * 1024, 0, 1024, 512, shots.GetPixels());
        }
        RenderTexture.active = null;
        File.WriteAllBytes(file, tex.EncodeToPNG());
        Object.DestroyImmediate(cam.gameObject); Object.DestroyImmediate(light.gameObject); rt.Release();
        
    }

    // Bir birimin klipleri: kendi FBX'inden ya da başka FBX'ten aktarılarak.
    // Aktarma: kaynak FBX ayrı bir kopyada oynatılır, kemiklerin yerel dönüşleri ada göre hedefe kopyalanır.
    // Kemik konumları (boylar) hedefin kalır; sadece kalça hareket eder (kalça yükseklikleri oranında ölçeklenerek).
    sealed class ClipSources
    {
        readonly GameObject target;
        readonly AnimationClip[] own;
        readonly Dictionary<string, Retarget> foreign = new();
        readonly Dictionary<AnimationClip, Retarget> owner = new();

        public ClipSources(GameObject target, AnimationClip[] own) { this.target = target; this.own = own; }

        static AnimationClip Match(IEnumerable<AnimationClip> clips, string name) =>
            clips.FirstOrDefault(c => c.name == name || c.name.EndsWith("|" + name) || c.name.EndsWith(name + "|BaseLayer"));

        public AnimationClip Find(string spec)
        {
            int k = spec.IndexOf('>');
            if (k < 0) return Match(own, spec);
            string path = ArtDir + spec.Substring(0, k), name = spec.Substring(k + 1);
            if (!foreign.TryGetValue(path, out var rt)) foreign[path] = rt = new Retarget(path, target);
            var clip = Match(rt.clips, name);
            if (clip != null) owner[clip] = rt;
            else Debug.LogError($"[VAT] {path}: klip yok '{name}' (var: {string.Join(", ", rt.clips.Select(c => c.name))})");
            return clip;
        }

        public void Sample(AnimationClip clip, float t)
        {
            if (owner.TryGetValue(clip, out var rt)) rt.Apply(clip, t);
            else clip.SampleAnimation(target, t);
        }

        public void Dispose() { foreach (var rt in foreign.Values) rt.Dispose(); }
    }

    sealed class Retarget
    {
        const string HipsName = "mixamorig:Hips";
        public readonly AnimationClip[] clips;
        readonly GameObject src;
        readonly List<(Transform tgt, Transform src)> pairs = new();
        readonly Transform srcHips, tgtHips;
        readonly Vector3 srcRestPos, tgtRestPos;
        readonly Quaternion srcRestRot, tgtRestRot;
        readonly bool sameRig;

        public Retarget(string path, GameObject target)
        {
            clips = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview")).ToArray();
            src = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            src.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var srcBones = src.GetComponentsInChildren<Transform>().GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
            // Süvari (Cavalry_Rig): Mixamo değil, aynı iskelet. Aynı adlı kemiklerin yerel konum ve dönüşü aynen kopyalanır.
            sameRig = !srcBones.ContainsKey(HipsName);
            if (sameRig)
            {
                // Yalnız kemikler (mesh nesneleri ve armatür kökü kendi dışa aktarım dönüşünü korur).
                var bones = new HashSet<Transform>(target.GetComponentsInChildren<SkinnedMeshRenderer>().SelectMany(r => r.bones).Where(b => b != null));
                foreach (var t in bones)
                    if (srcBones.TryGetValue(t.name, out var s)) pairs.Add((t, s));
                foreach (var r in src.GetComponentsInChildren<Renderer>()) r.enabled = false;
                return;
            }
            foreach (var t in target.GetComponentsInChildren<Transform>())
                if (t.name.StartsWith("mixamorig:") && t.name != HipsName && srcBones.TryGetValue(t.name, out var s)) pairs.Add((t, s));
            srcHips = srcBones[HipsName];
            tgtHips = target.GetComponentsInChildren<Transform>().First(t => t.name == HipsName);
            (srcRestPos, srcRestRot) = Rest(src, srcHips);
            (tgtRestPos, tgtRestRot) = Rest(target, tgtHips);
            // kaynak kopya çizilmesin (önizleme görüntülerine girmesin)
            foreach (var r in src.GetComponentsInChildren<Renderer>()) r.enabled = false;
        }

        // Dinlenme pozu bind pose'tan (FBX'in varsayılan pozu bir klip karesi olabilir).
        static (Vector3, Quaternion) Rest(GameObject root, Transform bone)
        {
            foreach (var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                int i = System.Array.IndexOf(smr.bones, bone);
                if (i < 0) continue;
                var m = smr.transform.localToWorldMatrix * smr.sharedMesh.bindposes[i].inverse;
                return (m.GetColumn(3), Quaternion.LookRotation(m.GetColumn(2), m.GetColumn(1)));
            }
            return (bone.position, bone.rotation);
        }

        public void Apply(AnimationClip clip, float t)
        {
            clip.SampleAnimation(src, t);
            if (sameRig)
            {
                foreach (var (tgt, s) in pairs) { tgt.localPosition = s.localPosition; tgt.localRotation = s.localRotation; }
                return;
            }
            foreach (var (tgt, s) in pairs) tgt.localRotation = s.localRotation;
            float k = tgtRestPos.y / Mathf.Max(0.01f, srcRestPos.y); // kalça yüksekliği oranı
            tgtHips.position = tgtRestPos + (srcHips.position - srcRestPos) * k;
            tgtHips.rotation = srcHips.rotation * Quaternion.Inverse(srcRestRot) * tgtRestRot;
        }

        public void Dispose() => Object.DestroyImmediate(src);
    }
}
