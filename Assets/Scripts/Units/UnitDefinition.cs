using UnityEngine;

// Birim istatistikleri burada; bölük kodu asla birim tipine göre if yazmaz, buradan okur.
[CreateAssetMenu(menuName = "Ordu/Unit Definition")]
public class UnitDefinition : ScriptableObject
{
    public string unitId = "piyade";
    public string displayName = "Piyade";
    public string factionId = "Faction_Default";

    [Header("Ordu kurma")]
    public int maxSlots = 3; // tip başına slot limiti (puan bütçesi yerine)
    public int minSlots = 0; // zorunlu adet (komutan: 1)

    [Header("Bölük")]
    public int soldierCount = 100;
    public int defaultWidth = 20;
    public float slotSpacing = 1.5f;

    [Header("Hareket (m/sn)")]
    public float walkSpeed = 2.5f;
    public float runSpeed = 4.5f;
    public float acceleration = 1.5f; // m/sn²; kalkışta hızlanma (frenleme ×1,5). Şarj için mesafe gerekir.

    [Header("Formasyon")]
    public float formationChangeTime = 4.5f;   // geçiş süresi (sn)
    public float transitionSpeedFactor = 0.4f; // geçiş sırasında hız çarpanı

    // Total War modeli: isabet = %35 + (saldırı − savunma)/100, %8–%90 arası. Vuruş hasarı: temel hasarın
    // zırhın ortalama %75'i kadarı engellenir, zırh delici kısım her zaman geçer. Asker canı bitince ölür.
    [Header("Yakın dövüş (0–100 ölçeği)")]
    public float meleeAttack = 30f;
    public float meleeDefense = 30f;
    public float weaponDamage = 25f;        // vuruş başına temel hasar (zırh azaltır)
    public float armorPiercing = 5f;        // vuruş başına zırhı delen hasar
    public float armor = 20f;
    public float hitPoints = 100f;          // asker başına can
    public bool mounted;                    // atlı mı (kargının bonusu buna)
    public float bonusVsMounted;            // atlıya karşı saldırı ve hasar bonusu (kargı)

    [Header("Şarj ve moral")]
    public float chargeImpact = 0.05f;   // temas anında: cephedeki asker × hız (m/sn) × bu = öldürme
    [Range(0f, 1f)]
    public float antiChargeFront = 0f;   // önden şarjın bu oranı saldırana geri döner (kargı)
    public float discipline = 1f;        // moral kayıpları buna bölünür (yeniçeri > azap)

    [Header("Görüş")]
    public float sightRange = 60f; // m; savaş sisinde bu bölüğün gördüğü mesafe

    [Header("Menzilli (range 0 = sadece yakın dövüş)")]
    public float range = 0f;                 // m
    public float reloadTime = 0f;            // sn; okçu kısa (sürekli), tüfek uzun (doldurma penceresi)
    public float missileAccuracy = 0f;       // atıcı başına isabet olasılığı (dibinden)
    public float missileDamage = 0f;         // isabet başına temel hasar (zırh azaltır: okçu zırha karşı zayıf)
    public float missileArmorPiercing = 0f;  // isabet başına zırh delen hasar (tüfek yüksek)
    public int shootingRanks = 0;            // ateş eden saf sayısı; 0 = hepsi (okçu tepeden atar)
    public float firearmMoraleMultiplier = 1f; // barut kuralı: tüfek kaybı 2 kat moral kırar
    public float missileSpeed = 40f;         // m/sn; kayıp mermi varınca düşer (ok ~2 sn uçar, kurşun anında)

    // Mermi uçuş süresi: sunucu kaybı bu kadar geciktirir, istemci mermiyi bu sürede uçurur (ikisi aynı formül).
    public float FlightTime(float distance) => distance / Mathf.Max(1f, missileSpeed);

    // Topçu (M9) gibi ağır atıcılar: genel alanlar, birime özel if yok.
    [Header("Ağır atış (topçu)")]
    public float minRange = 0f;              // m; bunun altındaki hedefe ateş edemez
    public float deployTime = 0f;            // sn; durduktan sonra kurulmadan ateş edemez, hareket kurulumu bozar
    public float missileLineLength = 0f;     // m; >0: her mermi (gülle) düştüğü yerden bu kadar sekerek hattaki askerleri öldürür
    public int missileLineMaxKills = 8;      // gülle başına en çok ölü
    public int filesPerGun = 0;              // >0: bölük toplardan oluşur; her topun mürettebatı bu kadar sıra (file), tüm saflar
    public bool fixedFormation;              // formasyon ve genişlik değiştirilemez
    public GameObject gunPrefab;             // top modeli (istemci, sabit mesh; Barrel/Wheel_L/Wheel_R parçaları)

    // Komutan (ileride mehter): yakındaki dost bölüklere bonus; bu bölük sahadan çıkınca bütün ordu ceza yer.
    [Header("Aura (auraRadius 0 = yok)")]
    public float auraRadius = 0f;                  // m; dost bölük merkezine uzaklık
    public bool auraOnlyInCombat = true;           // sadece bu bölük çarpışırken (komutan); false = hep (mehter)
    public float auraAttackMultiplier = 1f;        // yakın dövüş ve salvo kayıpları ×
    public float auraMoraleFactor = 1f;            // moral kayıpları ×
    [Header("Sahadan çıkınca bütün orduya (0 = yok)")]
    public float lossArmyShock = 0f;               // tek seferlik moral kaybı (disiplin böler)
    public float lossArmyCeilingDrop = 0f;         // kalıcı moral tavanı düşüşü

    [Header("Yorgunluk (0-1 / sn)")]
    public float staminaDrainPerSec = 1f / 40f; // tam yorgunluğa 40 sn koşu
    public float staminaRegenPerSec = 1f / 60f;

    [Header("Görsel")]
    public Mesh soldierMesh;
    public Material soldierMaterial; // GPU instancing açık olmalı
    public float soldierScale = 0.8f;
    public Vector3 soldierShape = Vector3.one; // siluet: uzaktan tipi okutan oran (kargı uzun, süvari uzun gövde)
    public VatModel vat;                       // varsa asker modeli (animasyonlu); yoksa siluet çizilir
    public float bannerScale = 1f;             // bayrak boyu (komutan büyük: rakip tanıyıp avlayabilsin)
}
