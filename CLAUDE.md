# Ordu — Online Bölük Savaşı Oyunu

> Bu dosya projenin tasarım ve mimari hafızasıdır. Claude Code bunu okuyarak
> projeye sıfırdan dahil olabilmeli. Kararlar değiştikçe bu dosya güncellenmeli.

**Motor:** Unity 6 LTS · **Render:** URP · **Dil:** C#
**Durum (2026-12-10):** v1 milestone'ları (M0–M9) tamam. v2: dört millet (Osmanlı, Habsburg, Fransa, İngiltere) asimetrik dengede, bot testinde %47–52. Özet: Claude Docs "Ordu — Durum Raporu".

---

## 1. Oyun Nedir

İki oyuncunun eşleşip ordularıyla gerçek zamanlı savaştığı online strateji oyunu.
Total War tarzı muharebe hissi, ama kampanya yok — sadece sahra savaşı.

**Dönem:** Osmanlı, 1500–1550 (Çaldıran / Mohaç penceresi).
Bu pencere mekanik olarak seçildi: ok ve tüfek aynı anda sahada, süvari hâlâ
belirleyici ama ölümlü, topçu sahra savaşına girmiş durumda. Daha erken dönem
sıradan bir ortaçağ oyunu olur, daha geç dönemde süvari anlamsızlaşır.

**Kritik kural:** Oyuncu tek tek askere komut vermez. Komut birimi **bölüktür**.
Bölük bir bütün olarak hareket eder, döner, formasyon değiştirir ve savaşır.
Bu kural tüm mimarinin temelidir — değişirse her şey yeniden tasarlanır.

---

## 2. Kesinleşmiş Tasarım Kararları

### Ordu kurma
- Oyuncu başına **10 slot**, maç öncesi doldurulur
- Her slot = **tek birim tipi**, sabit asker sayısı (karışık bölük yok)
- Tip başına slot limiti ile denge (puan bütçesi değil — v1 için basitlik)
- İki oyuncu da **aynı havuzdan** seçer (simetrik). Fraksiyonlar v2'de (tasarım: bkz. "v2 — Fraksiyonlar").
- **Ordu gizli:** rakip senin ordunu sadece görüş alanına giren bölükler kadar bilir.
  Keşif (hızlı sipahiyle öne çıkmak) gerçek bir hamle olur. Sis sistemi bunu bedavaya sağlar.

### Maç akışı ve zafer
- **Hazırlık ~2,5 dk** (savaş süresinden ayrı): ordu kurma ~90 sn + yerleştirme ~60 sn.
  İki oyuncu da hazırsa süre beklenmeden geçilir.
- **Yerleştirme fazı:** her oyuncu sadece kendi bölgesine dizer, rakibin dizilişini görmez.
- **Savaş 25 dk** (büyük harita: önce keşif; 2026-12-10, önce 15 dk).
- **Zafer:** rakibin sahada savaşabilir bölüğü kalmayınca kazanırsın. İmha olan ya da
  kaçarken harita kenarından çıkan bölük sayılmaz. Kaçan ama hâlâ haritada olan bölük
  sayılır (toparlanma şansı var).
- **Süre dolarsa:** sahada kalan (kaçmayan) asker sayısı çok olan kazanır.
- **Harita boyutu (karar 2026-12-10, kullanıcı): Total War gibi büyük, oyuncuya manevra ve taktik özgürlüğü.**
  **800 × 800 m** (`Battalion.MapHalfSize = 400`; hat piyadesi uçtan uca ~9 dk). Ordular birbirini **gözcüyle bulur**:
  yerleştirme bölgesi ortadan 150 m'de başlar (ordular ≥ 300 m arayla, görüş 60–90 m → başta kimse kimseyi görmez),
  bölge kenara (395) kadar derin ve tam genişlik. Başlangıç sırası en fazla 190 m (`ArmyRules.MaxRowWidth`). Sol altta
  mini harita (`Minimap`, kendi bölüklerin + gördüğün düşman + kamera çerçevesi, tıkla kamerayı götür). Kamera en fazla
  420 m uzaklaşır. Bot görmediği düşmanı arar: son gördüğü yer, yoksa rakip bölgenin önü, sonra rakip yarıda rastgele.
  (Ara adım aynı gün 270 m'ydi.) **Denge bu boyutta ölçülmedi.**
- **Gerçekçi savaş ve hareket (M10, 2026-12-10, kullanıcı dördünü de istedi):**
  - *Bölük hareketi:* dost bölüğün içinden geçmez; önü doluysa ±25/50/75° sapar (`Battalion.AvoidFriends`), yol yoksa
    ×0,35 hızla sıkışarak geçer (kilitlenme yok). Kaçan, yerleşme ve hedefi dostun içinde olan yok sayılır. Yürürken yön
    değiştiren hat iç kanadı etrafında döner (dönüş yarı hızda); dururken merkez etrafında.
  - *Hat itişmesi:* temasta her kare `CombatMath.PushPower` (asker × (saldırı+savunma) × √saf (8'de doyar) × atlı 2 ×
    yorgunluk × moral; açık düzen ×0,6, geçişte ×0,7, kanat/arkada ×0,3, tepe ±%15). Fark %10'dan büyükse zayıf taraf
    güçlünün cephesi yönünde en fazla 0,6 m/sn geri itilir, metre başına 2 moral kaybeder; iten hedefi buysa takip eder.
  - *Hücum çarpması:* ilk temasta savunan `ChargeKnockback` = hız × kütle × 0,2 (en fazla 3 m; kargı duvarı emer, ormanda
    ×0,3) geri savrulur (metre başına 4 moral); kargıya çarpan `ChargeRebound` = 1,5 × brace m geri seker, hızı sıfırlanır;
    savrulmayan şarj hızının %30'unu korur. Görsel `ImpactRpc` → `BattalionView.ShowImpact`: ön saf itilir, sendeler,
    sert çarpmada bir kısmı yere düşüp kalkar; kargıya çarpan atlılar şaha kalkar.
  - *Klipler (yardımcının 6. partisi, 2026-12-10):* `VatModel` isteğe bağlı klipleri Stagger, FallRise, Rear (tek sefer) ve
    Guard, Back, Push, Flee (döngü). Piyade: `Klipler_Carpisma` (Sendele, DusKalk), `Klipler_Itisme` (SavasDurusu,
    GeriYuru, Itis, PanikKos); kargılılar `Klipler_Kargi` (Pike_Idle bekleme, Pike_Attack saldırı, Pike_Ready savaş
    duruşu; itişme ve panik kaçışı yok, kargı yere girer). Süvari (sipahi VAT'ı, gendarme vb. paylaşır):
    `Klipler_SuvariCarpisma` (AtSendele, SahaKalk, AtGeriAdim, AtPanik); `Cavalry_Rig` Mixamo olmadığı için `Retarget`
    aynı adlı kemiklerin yerel konum/dönüşünü kopyalar. Oyunda: çarpmada klip (yoksa eğim), nefeslenirken savaş duruşu,
    cepheye dönük geri adımda geri yürüme, hat kayarken dövüşenler itişme, kaçarken panik koşusu. Arkebüz gerçek modeli
    iki tutuşla (`Weapon.onlyIn`): nişan/ateşte iki elle, öbür kliplerde sağ el bağlamasıyla dik (`Klipler_Arkebuz`
    bekleme). Kargı/mızrak origin'i dipten 0,75 m (yardımcı değiştirdi), sağ el bağlaması. Görsel boy `VatBaker.KargiBoy` 3,5 m / `MizrakBoy` 2,3 m (5 m chibi askerin yanında çok uzundu, kullanıcı); yardımcının
    7. partisinde bu boyda yeni modeller geldi (ölçek 1).
  - *7. parti (2026-12-11):* silahla yürüme/koşma (`.Gait(...)`: kargı, arkebüz, teber, iki elli kılıç, arbalet, kılıç,
    kılıç-kalkan, uzun yay; kargılı geri yürüme `Pike_Back`). Azap kalkanı iki tutuşla: yeni `Kalkan` sol elde (yardımcı
    klipleri), eski kalkan ön kolda (bekleme/saldırı/ölüm). Gendarme, Habsburg ağır süvari, demi-lancer kendi modelleriyle
    (`LancerUnits`: mızrak şarjı klipleri, `LanceW` = `Suvari_Mizragi` hand.R dönüşsüz ×0,72); `Shared`'da yalnız komutan
    kaldı. Hafif süvariler (2026-12-12): akıncı (Osmanlı, atlı okçu 55 m, en hızlı, keşif 110 m), border reiver
    (İngiltere, kılıçlı baskıncı), argoulet (Fransa, hafif şarjlı); hepsi 40–45 kişi, maxSlots 2, millet listesinin
    sonunda (`OrduMenu.UnitSpecs`, `VatBaker.Rider`: sipahi klipleri + atlı ölçeğinde kılıç). shortcut: akıncının yayı
    modelde yok, atlı okçu klibi gelene kadar kılıçla duruyor. Adım saati: piyade yürüme/koşu klibi askerin hızıyla oynar (`BattalionView.gait`, klip hızı yürüme
    0,9, koşu 2,4, geri 0,6 m/sn; ×0,5–2,2), süvari normal hızda. Bilinen: Habsburg ağır süvarisinde zırh baskın, takım
    rengi neredeyse yalnız tüyde. Komutan modelleri ve atlı okçu klibi gelmedi. Yardımcının sıradaki listesi: `Docs/Yardimci_Gorevler_Suvari_Yuruyus.md` (süvari modelleri, silahla yürüme/koşma, kısa kargı). Gaskon, Tudor okçu ve Fransız
    arbaletçi sadeleşti (Gaskon VAT 181 → 59 MB). Toplam VAT 722 → 936 MB (git dışı). Not: `VatBaker.Preview` batch
    modda süvari kliplerini görüntüde göstermiyor (pişen mesh doğru: ölçüldü).
  - *Asker davranışı (yalnız görsel):* ölen askerin yerini aynı filede arkadaki alır (`RemapSlots`; kama hariç; atıcılar
    görsel ön saftan ateş eder); dövüşte her asker döngünün ~%20'sinde 1,7 m geri çekilip nefeslenir; kaçışta dağılma ×4,
    ormanda diziliş ×2,2 gevşek. Testler 100/100. Denge bu mekaniklerle ölçülmedi (kullanıcı oyun geri bildirimiyle ayarlayacak).
- **Taktik arazi (2026-12-10, kullanıcı):** `Match/Battlefield.cs` tek tanım (sunucu, istemci, MapBuilder, mini harita).
  Merkeze göre **ayna** (adil 1v1): 8 tepe (orta tepe 9 m, kanat sırtları 14 m, yerleşme bölgelerinde 12 m) ve 8 orman
  (elips). Simülasyon **düzlemde kalır** (bölük y = 0, mesafeler 2B); yükseklik yalnız çizimde (asker, top, bayrak,
  etiket, çizgiler, kamera, tıklama ışını `Battlefield.Raycast`) ve çarpanlarda. Kurallar: yüksekten atan menzil
  +%1,5/m (+%25 / −%15 sınır, `Battalion.RangeAgainst`), yakın dövüş ve şarj ±%1,5/m (±%15), görüş +2 m/m (+40 / −20);
  yokuş yukarı yavaş (`SlopeSpeedFactor`). Orman: yürüme ×0,75 (atlı ×0,55), şarj ×0,3 (içinde ya da içine), ormandaki
  hedefe ok/kurşun ×0,5, ormandaki bölük en fazla 35 m'den görülür (pusu). Gülleye orman etkisi yok. Ağaçlar görsel,
  askerler içinden geçer. Bot araziyi bilmez ve bilmeyecek (aşağıdaki bot kararı).
  **Denge, 800 m + arazi (2026-12-10, 240 maç, `Tools/Denge/hepsi.sh arazi`):** İngiltere %73, Osmanlı %49, Fransa %48,
  Habsburg %29 (eski haritada 47–52). İng–Hab 33–7, İng–Fr 28–12, Osm–İng 13–27. Taraf eşit (121/119), medyan maç 402 sn.
  Muhtemel sebep: uzun yürüyüşte uzun yay (85 m) çok salvo atıyor; Habsburg'un kısa menzilli ateşi geride kalıyor.
  **Ayar (3 tur, son hâli 3. tur):** Habsburg landsknecht zırh 21 → 30, savunma 32 → 34; Habsburg kargılı yürüme 1,3 → 1,4;
  Habsburg arbaletçi doldurma 6 → 5 sn; İngiliz billman 27/28 → 24/25; demi-lancer saldırı 36 → 33, savunma 26 → 25;
  Osmanlı okçu menzili 70 → 78 (kompozit yay, uzun yayın altında); Fransız aventurier zırh 15 → 20. Uzun yaya dokunulmadı.
  Sonuç: **İngiltere %56, Osmanlı %54, Fransa %50, Habsburg %40** (Hab–İng 11–29 hâlâ açık). Kullanıcı kararı: bot
  testiyle ayar burada durdu; bundan sonra arkadaşlarıyla gerçek oyundan gelen geri bildirimle ayarlanacak. Mini harita tepe (açık) ve ormanı (koyu) gösterir.

### Birim seti

| Tip | Slot başı | Rol |
|---|---|---|
| Azap / piyade | 200 | Ucuz hat tutucu, dayanıklı, vurucu gücü düşük |
| Kargılı | 180 | Süvariye duvar, tüfekliyi korur |
| Tüfekli yeniçeri | 100 | Yıkıcı salvo, uzun doldurma, yakın dövüşte çöker |
| Okçu | 120 | Sürekli ateş, doldurma boşluğu yok, zırha karşı zayıf |
| Sipahi (süvari) | 50 | Şarj darbesi + manevra, kargıya karşı intihar |
| Topçu | 8–10 top | Uzun menzil, sabit, kurulum gerektirir |

Sayılar başlangıç değeri, dengelemeye açık. **Worst case: 10 × 200 × 2 = 4000 asker.**
Render bütçesi bu sayı üzerine kurulacak.

Kapalı karşı-taş döngüsü: kargı → süvari → okçu/topçu → piyade → kargı.
Her birimin hem bir avı hem bir avcısı var. Bu döngü bozulmamalı.

### Ana savaş ritmi: doldurma penceresi
Tüfekli bölük ateş ettikten sonra **15–20 saniye savunmasızdır**. Oyunun merkezi
kararı bu: salvoyu erken mi kullanırsın, temasa kadar mı beklersin? Rakip ateş
ettiği anda süvari gönderilir. Bu yüzden oyuncular bölüklerini kademeli ateşe
geçirmek zorunda kalır.

Bu mekanik "şarj butonu"nun yerine geçiyor — Total War'dan kasıtlı ayrışma noktası.

### Şarj = hızın sonucu (ayrı buton yok)
- Bölüğe "koş" emri verilir. **İlk temas hasarı ve moral etkisi temas anındaki hıza göre**
  ölçeklenir. Sipahi en hızlısı olduğu için en sert vuranı.
- Koşmak **yorgunluk** harcar (bölük başına tek float; yürürken/dururken dolar).
  Yorgun bölük zayıf çarpar. Doğru oyun: yürüyerek yaklaş, son 30–40 m koş.
- Kargı hattına **önden** çarpan süvari şarj hasarını kendisi yer → döngü kendiliğinden çıkar.
- Yeni kaynak/UI yok; sunucu temas hızını zaten biliyor.

Okçu/tüfekli ayrımı: okçu **sürekli ama zayıf**, tüfekli **aralıklı ama yıkıcı**.
Aynı rolün iki risk profili.

### Moral sistemi
Total War hissinin asıl kaynağı kayıp değil, bölüklerin kırılıp kaçmasıdır.

Moral kaynakları: alınan kayıp oranı · kanattan/arkadan saldırı · yakındaki dost
bölüğün kaçması · **sancaktarın ölmesi** · yorgunluk · tüfek salvosu (barut kuralı).

**Hızlı kayıp şoku:** son saniyelerde çok adam kaybeden bölük her yeni kayıpta daha çok sarsılır
(son kayıp oranı × 4 ek çarpan, 5 sn yarı ömür; %10 kayıp → ×1,4). Okçu disiplini 0,7.

Akış: normal → sarsılma (daha zayıf dövüşür) → **rout** (bölük kontrolden çıkar,
**kendi tarafının** harita kenarına kaçar, düşmanlara takılmadan içlerinden geçer) → toparlanma şansı.
Kaçan hiç vurmaz; temas sürdükçe kovalayan onu arkadan vurur ve ×1,5 kovalama cezası uygulanır
(`pursuitMultiplier`). Kaçan askerler görselde dağılır, düello yapmaz.

**Toparlanma:**
- Peşinde kimse yoksa moral yavaş yavaş dolar
- Yakında morali yüksek, savaşan dost bölük varsa daha hızlı dolar
- Eşik geçilince bölük durur, toparlanır, kontrol oyuncuya döner
- **Her toparlanmadan sonra moral tavanı düşer** → ikinci kaçış birinciden kolay,
  sonsuz kaç-dön döngüsü olmaz

**Sancaktar (komutan yerine):** her bölükte ön safın ortasındaki slot. Ölürse bölük
moral şoku yer, ön saftan biri sancağı devralır (şok tek seferlik). Bit maskesinde
sadece özel anlamlı bir indeks — ek sistem yok. Ordu seviyesinde komutan: bkz. M8c.

**Barut kuralı:** Ateşli silahlar orantısız moral hasarı verir. Tüfek salvosu 30
kayıp verir ama 60 kayıp kadar moral kırar. Tüfek, kayıp tablosunda değil kaçan
bölüklerde kazanır.

### Formasyon
- Hat / kolon / kare / kama — oyuncu komutu
- **Geçiş anlık değil, 4–5 saniye sürer.** Bu süre boyunca bölük yavaş ve savunmasız.
  "Yanlış zamanda formasyon değiştirdim" bir hata olarak var olmalı.
- **Dönüş hızı formasyondan türetilir:**
  `maks dönüş (rad/sn) = asker koşu hızı ÷ merkezden en uzak slotun mesafesi`.
  Uçtaki asker asla koşu hızını aşmaz. Geniş hat yavaş döner (kanattan yakalanma riski),
  kolon çeviktir. Değer elle girilmez; formasyon genişliği + `UnitDefinition` hızından gelir.
- **Hareket (2026-10-28 değişti):** bölük yerinde dönüp beklemez, emri aldığı an hedefe dümdüz
  yürür; yön yolda (dönüş hızı sınırıyla) çevrilir, askerler yeni slotlarına akar. Genişlik değişimi
  geçiş sayılmaz; yavaşlatan 4–5 sn'lik geçiş sadece şekil değişiminde (Z/X/C/V).
- Askerler slota ışınlanmaz, sınırlı hızla **takip eder** (sadece istemci görseli).
- **Hareket doğallığı (2026-12-01):** bölük hızlanarak kalkar, varışta yavaşlar (`UnitDefinition.acceleration`,
  frenleme ×1,5); saldırıda frenlemez → şarj için mesafe gerekir. Hızlar düşürüldü (yürüyüş: piyade 1,5,
  okçu 1,6, tüfekli 1,4, kargılı 1,3, atlı 3 [tırıs] m/sn; koşu 3,4–4,2, atlı 8–8,5). İstemcide asker yerini
  yay gibi takip eder (bölük hızı + fark × 1,6/sn, hız ve ivme sınırlı; dövüşte çevik) → saflar dalga dalga
  kalkar, kayarak değil yavaşlayarak durur. Değerler oyuncu denemesiyle oturacak.

### Savaş çözümü (bölük seviyesinde)
Tek tek düello simüle edilmez. Sunucu bölük-vs-bölük çözer:
- **Temas cephesi:** çakışan genişlik kaç askerin gerçekten dövüştüğünü belirler.
  30 genişliğindeki bölük, 10 genişliğindekiyle temas ederse sadece ~10 asker savaşır.
- **Kayıp oranı** = f(saldırı, savunma, temas cephesi, arazi, kuşatma açısı)
- **Kanat/arka çarpanı:** saldıranın, savunanın yön vektörüne göre açısı.
  Taktik derinliğin yarısı burada.
- **Vuruş modeli (2026-10-28, Total War tarzı):** dövüşen asker saniyede 0,6 vuruş dener;
  isabet = %35 + (yakın saldırı − yakın savunma)/100 (%8–%90); vuruş hasarı = temel hasar ×
  (1 − 0,75 × zırh%) + zırh delici; asker canı 100. Kargının `bonusVsMounted`'i atlıya karşı saldırı ve
  hasara eklenir. Ok/kurşun aynı formül: atıcı × `missileAccuracy` × mesafe düşüşü × hasar / can —
  okçunun delmesi 0 (zırhta erir), tüfeğin delmesi yüksek. Değerler `OrduMenu.UnitSpecs`'te;
  **Ordu → Denge → Önerilen Birim Değerlerini Uygula** dosyalara yazar. Ölçü: kargılı okçuya önden
  ~2,4 ölü/sn (eski formülle 1,4; okçu ~46 sn'de kırılıyordu).

### Savaş sisi
Var. **Sunucu, oyuncunun göremediği bölüklerin verisini o istemciye hiç göndermemeli.**
Paketi gönderip istemcide gizlemek = paket sniffer ile maphack. Bu tür oyunlarda
en yaygın hile budur.

### Tekil asker ölümü
Rastgele asker öldürme YOK. Sunucu her bölük için bir **"hayatta" bit maskesi**
tutar (200 asker ≈ 25 byte). Ölen asker indeksi **hasarın geldiği yöne göre** seçilir:
cepheden dövüşüyorsa ön saflardan, kanattan saldırı yiyorsa o kanattaki slotlardan.

Ağdan sadece indeks geçer (2 byte/ölüm). Bu detay oyunun **okunabilirliğini** belirler:
ön saf eriyorsa "cephem çöküyor", kanat eriyorsa "kuşatılıyorum". Rastgele ölümde
hiçbir şey anlaşılmaz.

Sis notu: bölük görüş alanına geri girdiğinde sunucu bit maskesini bir kez tam
gönderir, sonra tekrar delta.

### Görsel yön
**Minyon tarzı stilize askerler** — gerçekçi değil, çocuksu/blob. Gerekçeler:
- Düşük kemik sayısı (15–20 vs 60–80); skinning maliyeti doğrudan buna bağlı
- **Ragdoll yok** — 4000 ragdoll motoru öldürür. Canned düşme / "poof" ölüm.
- Kan/decal yok → decal maliyeti + yaş derecelendirmesi birden çözülür
- Flat/toon shading, PBR yok
- Üretim maliyeti: gerçekçi asker + zırh varyantları + mocap aylar alır

**En önemli gerekçe:** stratejik kamera mesafesinden gerçekçi askerler gri lapaya
dönüşür. Basit siluet + güçlü renk kodu uzaktan *okunur*. Kargılı mavi ve dikdörtgen,
okçu sarı ve ince, süvari kırmızı ve uzun. Stilize burada sadece ucuz değil, **daha iyi**.

Uyarı: stilize ≠ otomatik ucuz. Pürüzsüz blob yüzeyler fazlalaşmayı önlemek için
beklenenden çok üçgen ister; outline shader bedava değil.

### Barut dumanı
En büyük görsel fırsat ve tek ciddi perf riski. 100 tüfeklinin aynı anda ateşlemesi,
dikkatsiz yapılırsa 4000 askerin tamamından pahalıya patlar (particle overdraw).

**Kural: asker başına duman YOK. Bölük seviyesinde tek bir duman hacmi.**
Gerçek bir salvo da zaten tek bulut üretir. Düşük çözünürlüklü, seyrek, opak-ish
kartlar — yüzlerce yarı saydam katman değil.

Yan fayda: duman ateş eden bölüğün kendi görüşünü kapatır (mekanik) ve arkasındaki
askerleri çizmeye gerek kalmaz (optimizasyon). Doğru yazılırsa duman perf *kazandırır*.

---

## 3. Mimari (Unity)

### Replikasyon sınırı — projenin temel fikri

```
SUNUCU (ağda replike edilen)          İSTEMCİ (replike EDİLMEYEN)
─────────────────────────────         ──────────────────────────
Bölük entity × 20                     4000 asker
  pozisyon, yön                         slot pozisyonu (hesaplanır)
  formasyon tipi/genişliği               animasyon, LOD
  kalan asker, moral                     ölüm efekti
  durum, hedef                           yerel çarpışma/kaçınma
  hayatta bit maskesi
```

**Askerler ağda var olmaz.** Pozisyonları her istemcide bölüğün transform'u +
formasyon parametrelerinden *hesaplanır*. Bu yüzden 100 asker de 500 asker de
ağ maliyeti açısından aynıdır. ~20 networked entity, ~50 byte × 20 Hz.

Bu sayede deterministic lockstep yazma zorunluluğu yok — normal sunucu-otoriter
model yeterli.

### Netcode seçimi

**Netcode for GameObjects (NGO) 2.x + Unity Transport.**
Kurulu: NGO 2.13.3, Transport 2.7.4, Multiplayer Play Mode 2.0.2. (NGO 3.x Unity 6.7 istiyor, 6.3 LTS ile çalışmaz.)

Gerekçe: UE'nin replikasyon modeline en yakın paradigma (`NetworkBehaviour`,
`NetworkVariable`, `ServerRpc`/`ClientRpc`), Unity resmi, Relay/Lobby ile aynı
ekosistemde. 20 entity için fazlasıyla yeterli.

Savaş sisi için kritik: `NetworkObject.CheckObjectVisibility` ve
`NetworkShow`/`NetworkHide` ile per-client görünürlük. Maphack koruması buradan gelir.

Alternatifler ve neden seçilmedi:
- **Mirror** — olgun ve ücretsiz, NGO'ya çok yakın. Geçerli bir B planı.
- **Photon Quantum** — deterministic ECS, RTS için teknik olarak mükemmel, ama
  ücretli ve tamamen farklı paradigma. v1 için aşırı.

> Unity'de UE'nin yerleşik replikasyonu yok. UE'de bedava gelen şey (bReplicates,
> otomatik transform senkronu) burada paket kurularak elde edilir. M0'ın varlık
> sebebi bu.

### Sunucu modeli: dedicated, host modu YOK

**Karar:** M0'dan itibaren sunucu ayrı bir süreç (Dedicated Server build, geliştirmede
lokal headless). İki istemci ona bağlanır. `StartHost()` hiç kullanılmaz.

Neden: Relay+host modelinde oyunculardan biri sunucudur — düşmanın tüm verisi onun
RAM'inde, sis o oyuncuyu hiç korumaz (bellekten maphack). Üstüne host'un emirleri 0 ms,
misafirinki ping kadar gecikir; 1v1 rekabette adaletsiz.

**Barındırma kararı (2026-10-28):** Unity'nin Multiplay barındırması **Mart 2026'da kapandı**
(Lobby/Relay/Matchmaker/NGO çalışmaya devam ediyor). Şimdilik **IP ile bağlanma** (oyun içi
kutu, `-ip`); genel teste geçerken **Edgegap** (yönetilen, kullandıkça öde; Linux + Docker,
NGO rehberi var; eşleştirme ~22 $/ay ya da UGS Matchmaker). B planı: kendi VPS (Hetzner ~4–5 €/ay)
+ maç başına sunucu süreci açan küçük başlatıcı. Bir maç sunucusu ~%6 çekirdek, ~1 KB/sn/istemci.
Dedicated sunucuda Relay gereksiz.

### Render stratejisi
- **URP** (HDRP değil) — stilize tarza uygun, düşük sistem gereksinimi hedefiyle uyumlu
- Askerler: **VAT (Vertex Animation Texture)** + `Graphics.RenderMeshIndirect` /
  `RenderMeshInstanced`. 4000 animasyonlu asker için pratikte tek yol.
  Animasyon çeşitliliği sınırlı olacak (yürü, koş, saldır, öl, ateş et — 6-8 klip).
- **Askerler GameObject DEĞİL — M1'den itibaren.** Her bölük askerlerinin pozisyonunu
  bir dizide tutar (slot matematiği doldurur), çizim bölük başına tek
  `Graphics.RenderMeshInstanced` çağrısı. M1'de mesh küre; M8'de sadece mesh+shader
  değişir (VAT), dizi/slot/ölüm mantığı aynen kalır.
- LOD: yakın plandaki ~30 asker gerçek SkinnedMeshRenderer olabilir, gerisi VAT

### Bölük etiketi (okunabilirlik)
Her bölüğün üstünde kameraya dönük etiket, milestone'larla büyür:
- **M1:** tip ikonu + asker sayısı, takım rengi
- **M4:** moral çubuğu + durum (normal / sarsılmış / kaçıyor — kaçarken yanıp söner)
- **M5:** doldurma halkası — **rakibin tüfeklisinde de görünür** (görüş alanındaysa).
  "Ateş etti, şimdi süvari gönder" kararı buradan okunur.

Etiket sadece istemcinin zaten aldığı veriyi gösterir; görünmeyen bölüğün etiketi yok.
- DOTS/Entities **gerekli değil** — bölük seviyesinde zaten 20 entity var, asker
  tarafı saf instancing. Gerekirse sonra eklenir.

### Pathfinding
Bölük başına **tek yol**, asker başına değil. Unity NavMesh + `NavMeshAgent`
(bölük merkezi için) yeterli. Flow field gerekmiyor. Askerler sadece kendi slot
pozisyonlarını takip eder + minimal yerel kaçınma.

### Slot matematiği (projenin kalbi)

Hiçbir asker pozisyonu ağdan gelmez, hepsi buradan çıkar:

```csharp
public Vector3 GetSlotLocalOffset(int slotIndex)
{
    int rank = slotIndex / formationWidth;   // 0 = ön saf
    int file = slotIndex % formationWidth;   // 0 = sol kanat
    int rankCount = Mathf.CeilToInt((float)soldierCount / formationWidth);

    // Unity'de +Z ileri, +X sağa
    float z = -(rank - (rankCount - 1) * 0.5f) * slotSpacing;
    float x =  (file - (formationWidth - 1) * 0.5f) * slotSpacing;
    return new Vector3(x, 0f, z);
}

public Vector3 GetSlotWorldPosition(int slotIndex)
    => transform.TransformPoint(GetSlotLocalOffset(slotIndex));
```

> UE'den taşınırken dikkat: UE'de ileri +X, Unity'de +Z.

### Veri yapısı
Birim istatistikleri **hardcode edilmeyecek.** ScriptableObject (`UnitDefinition`)
olarak tutulacak: `unitId`, `factionId`, asker sayısı, saldırı, savunma, moral,
menzil, doldurma süresi, hız, mesh, animasyon seti.

Bölük kodu asla `if (unitType == Sipahi)` yazmamalı — hep tanımdan okumalı.

**Fraksiyon kavramı baştan var olsun**, şimdilik iki oyuncu da `Faction_Default`'a
işaret etsin. Maliyeti bugün bir gün, sonra bir ay.

---

## 4. Henüz Karar Verilmedi

- Kuşatma savaşı olacak mı, yoksa sadece sahra mı
- Tip başına slot limitlerinin tam değerleri
- **Tabur cengi** — *M4 playtest'inden sonra karar.* v1 hali: yerleştirme fazında
  konan hareketsiz engel hattı, süvari şarjını durdurur, arkasındaki tüfekliyi korur.
  Topçu sistemi gerektirmez. Risk: fazla güçlüyse herkes saklanır, oyun pasifleşir.
- **Mehter** — *M4 sonrası.* 10 slottan birini yiyen destek birimi: savaşmaz, moral
  aurası verir, toparlanmayı hızlandırır; düşerse tüm ordu moral kaybeder.

### v1'e GİRMEYECEKLER
Replay/izleyici (mimari sayesinde sonra kolay) · ranked/ELO · hava durumu/gün-gece ·
2v2 ve üstü · topçu (M9+) · *(ordu seviyesinde general → M8c "Komutan" olarak v1'e alındı)*

---

## 5. Yol Haritası

**Altın kural 1: networking'i sonraya bırakma.** Singleplayer yapıp sonra multiplayer
eklemek, bu tür oyunlarda "baştan yazmak" demektir.

**Altın kural 2: görselle başlama.** İlk milestone'larda askerler küre/kapsül,
bölükler renkli dikdörtgen. Asker modeli aramaya başlamak en yaygın tuzak.

### M0 — Ağ boru hattı ✅
Unity 6 + URP projesi, NGO kurulumu, Dedicated Server build target,
**Multiplayer Play Mode** paketi (editörde 1 sunucu + 2 istemci tek Play ile).
İki istemci **dedicated sunucuya** bağlanıyor ve sunucudaki bir küpün hareketini görüyor.
Host modu yok. Başka hiçbir şey yok.

> **Yapıldı:** `NetworkBootstrap` rolü kendisi seçer (dedicated build / `-server` → sunucu;
> editörde MPPM ana editör = sunucu, sanal oyuncular `-name Player2..4` → istemci).
> Sahne ve build'ler elle değil menüden: **Ordu → Savaş Sahnesini Kur**, **Ordu → Build → ...**
> M0 test küpü M1'de kaldırıldı.
> **Gerçek build testi (2026-10-28):** `OrduServer.exe -bot` + `Ordu.exe` ile tam maç oynandı.
> Sunucu headless'ta 60 FPS ile sınırlı (sınırsızken bir çekirdeği yer; böyle ~%6).
> İstemci başka makineye `Ordu.exe -ip <sunucu IP>` ile bağlanır (UnityTransport argümanı
> kendisi okur; denenmedi). Uyarı: build alırken MPPM sanal oyuncuları kapalı olsun —
> açıkken istemci build'i shader derlemesinde kilitlendi.

### M1 — Bölük hareketi ✅
`Battalion : NetworkBehaviour` — replike transform, sol tık seç / sağ tık hareket
ettir (ServerRpc), slot matematiği, debug küreleri (`RenderMeshInstanced`, GameObject
değil), formasyondan türeyen dönüş hızı, bölük etiketi (ikon + sayı).
**Başarı kriteri:** iki pencerede de 100 küre formasyonu koruyarak ilerliyor;
istemciden verilen emir sunucuya ulaşıp sonuç geri replike oluyor.

> **Yapıldı ve test edildi.** Dosyalar: `Formation` (slot matematiği + dönüş
> hızı, saf statik), `Battalion` (ağ + sunucu simülasyonu, `MoveRpc` sahiplik kontrolü),
> `BattalionView` (instanced küreler + OnGUI etiket), `CommandInput` (seç/emir),
> `BattalionSpawner` (bağlanan oyuncuya 2 bölük), `UnitDefinition` (`Test_Piyade`, 100 asker).
> Kestirmeler: düz çizgi hareket (NavMesh engel gelince), etikette ikon yerine metin.
> Testler: **Ordu → Test → Slot Matematiği**.

> Seçim istemci tarafı bir kavramdır, replike edilmez. Sunucuya sadece emir gider.
> Simülasyon SADECE sunucuda koşmalı — `IsServer` kontrolü unutulursa sessiz
> desync olur ve bulması işkencedir.

### M2 — Formasyon ✅
Formasyon tipleri, süreli geçiş, sağ tıkı sürükleyerek hem konum hem yön verme.

> **Yapıldı ve test edildi.** Kontroller (M8a'da değişti, bkz. orası): Hat/Kolon/Kare/Kama ·
> **sağ tık** git (varışta yön değişmez) · **sağ tık sürükle** hat çiz: konum + yön +
> genişlik (çoklu seçimde çizgi bölüklere eşit bölünür). Şekil/genişlik değişince
> `formationChangeTime` (4,5 sn) boyunca hız × `transitionSpeedFactor` (0,4); bitiş
> zamanı sunucu saatiyle replike (`TransitionEndTime`). Görsel geçiş bedava: askerler
> yeni slotlarına yürür. Kestirme: kare dolu (içi boş kare M3'te).

### M3 — Temas ve savaş ✅
Bölük-vs-bölük çarpışma çözümü, temas cephesi, kanat çarpanı, tekil asker ölümü
(yöne göre indeks seçimi + bit maskesi senkronu), hıza bağlı şarj + yorgunluk.
**Basit bot:** sunucuda, oyuncuyla aynı emir yolundan "en yakın düşmana yürü-saldır".
**Bot kararı (kullanıcı, 2026-12-10):** oyun online 1v1; bot yalnız test aracı (build testi, denge ölçümü). Bota
yeni beceri (arazi, taktik) eklenmez; oyun özellikleri bot için iş çıkarmaz.

> **Yapıldı ve test edildi.** `Combat/`: `AliveMask` (256 bit), `CombatMath` (saf:
> dikdörtgen teması, vurulan kenar, temas cephesi, yöne göre ölüm, kanat/arka çarpanı),
> `CombatSystem` (sunucu: temas → kayıp/sn = cephedeki asker × vuruş modeli (bkz. "Savaş çözümü") ×
> yorgunluk × kenar çarpanı × geçiş cezası; temasın ilk karesinde şarj darbesi = asker × hız ×
> `chargeImpact`, kargı önden `antiChargeFront` oranında geri yansıtır), `BotCommander`.
> Temasta düşmanın içine yürünemez, geri çekilmek serbest. Kontroller: **R** koş/yürü.
> Bot: **Ordu → Bota Karşı Oyna** (build'de `-bot`). Testler: **Ordu → Test → Savaş Matematiği**.
> Dokümandan sapma: ölümde indeks deltası değil, maskenin tamamı (32 byte) replike edilir —
> sis/geç bağlanma aynı yoldan çözülür; bant genişliği sorun olursa deltaya geçilir.
> Kestirme: kare görselde dolu ama savaşta her yön cephe.

### M4 — Moral ✅
Sarsılma, rout, toparlanma (düşen moral tavanı), sancaktar, zafer koşulu + 15 dk süre,
etikette moral çubuğu. **M4 bittiğinde oyun oynanabilir demektir.**
Sonrasında: grafiksiz bot-vs-bot denge testi (yüzlerce maç, `UnitDefinition` ayarı),
Tabur cengi ve Mehter kararları.

> **Yapıldı ve test edildi.** `Combat/Morale` (saf kurallar + sabitler),
> `Combat/MatchManager` (sahneye yerleşik `Match` objesi: saat + zafer, `MatchRules` saf).
> Moral 0–100: kayıp (bölüğün tamamı = 150), kanat 4/sn, arka 8/sn (kare ve cephe 0),
> yakında dost kaçarsa −15, sancaktar ilk düşüşte −25, yorgunken savaşta −2/sn;
> `discipline` kayıpları böler. <40 sarsıldı (saldırı ×0,75), <10 kaçış (emir yok, saldırı 0,
> en yakın kenara koşar, kenarda sahadan çıkar). Kaçarken 25 m içinde düşman yoksa +4/sn
> (+4 yakında sağlam dost), 45'te toparlanır. Her kaçış tavanı 25 düşürür → üçüncü kaçış kalıcı.
> Sancaktar = ön safın ortası, büyük çizilir; ölünce ön safın ortasındaki devralır.
> Saat iki takım sahaya çıkınca başlar (`matchDurationSeconds`, sahnede `Match` objesinde).

### M5 — Menzilli birimler ✅
Okçu ve tüfekli. Doldurma penceresi mekaniği, etikette doldurma halkası.
> **Okları replike etme.** Sunucu salvoyu bölük seviyesinde çözer ("hedef bölük
> 14 kayıp verdi, cepheden"), istemci tamamen kozmetik ok spawn eder. Ok fiziği
> ve çarpışması istemcide yok.

> **Yapıldı ve test edildi.** Birim tipleri artık `UnitRoster` asset'inde
> (Piyade, Okçu, Tüfekli); bölük ağda sadece `UnitIndex` taşır. Sunucu (`CombatSystem.TryFire`):
> duran, ateşi serbest, dolu, yakın dövüşte olmayan atıcı önündeki 60° içinde menzildeki en yakın
> düşmana salvo atar → öldürme = atıcı × `killsPerShot` × mesafe düşüşü (menzil sonunda %40) ×
> kenar çarpanı; ölüm yöne göre, tüfekte moral kaybı × `firearmMoraleMultiplier` (2). Doldurma
> bitişi sunucu saatiyle replike (`ReloadEndTime`). Okçu: 70 m, 3 sn, hepsi atar, zayıf.
> Tüfekli: 50 m, 18 sn, 2 saf, yıkıcı, yakında zayıf. Kontrol: **F** ateşi tut/serbest.
> Etikette doldurma çubuğu (rakipte de görünür). Kestirmeler: halka yerine çubuk; salvo
> efekti çizgi (`VolleyRpc` herkese gider — M7'de görenlere sınırlanacak); zırh yok;
> hedef seçme yok (en yakın), odak ateşi sonra.

### M5.5 — Kargılı ve sipahi ✅ *(yol haritasında boşluktu, M6'dan önce eklendi)*
Sadece veri: `Kargili` (180, savunma 14, `antiChargeFront` 0,7 → önden şarjın %70'i
saldırana döner) ve `Sipahi` (50, koşu 9 m/sn, `chargeImpact` 0,15, seyrek dizilim).
Mekanikler M3'ten hazırdı. Her oyuncu 5 bölükle doğar (aralık 38 m, kargılı en dışta).
> **Yapıldı ve test edildi:** sipahi okçuyu ezer, kargılıya önden çarpan sipahi erir.

### M6 — Ordu kurma ekranı + eşleştirme ✅
Hazırlık akışı: ordu kurma (~90 sn) → gizli yerleştirme (~60 sn) → savaş.
10 slot, birim seçimi, Lobby ile eşleştirme, dedicated sunucu barındırma kararı.

> **M6a — yapıldı ve test edildi.** `MatchManager` faz akışı:
> Waiting → ArmySelect (90 sn) → Deploy (60 sn) → Battle (15 dk) → Ended; iki taraf hazırsa süre
> beklenmez, süre biterse varsayılan ordu. `ArmyRules` (saf): 10 slot, tip başına `maxSlots`
> (şimdilik hepsi 3), sunucu orduyu doğrular. Yerleştirme: bölükler sadece kendi takımına
> görünür (`CheckObjectVisibility`, sunucu rakibe göndermez), savaşta FogSystem görüşe göre açar (M7);
> emirler bölge içinde anında konumlar, dizilim geçişi süresiz. Savaş/bot sadece Battle fazında.
> `MatchUI` (IMGUI): ordu paneli, yerde bölge çizgisi, Hazır, saat, sonuç. Kestirmeler: 3. oyuncu
> izleyici, kopan oyuncunun takımı boşalmaz (yeniden bağlanma M6b), IMGUI arayüz.
> **M6b — yapıldı ve test edildi** (build'de kutudan 127.0.0.1 ile bağlanıldı). Karar: şimdilik IP ile bağlanma (bkz. "Sunucu modeli").
> İstemci: editörde ve `-ip` ile kendiliğinden bağlanır, yoksa IP kutusu (IP ya da IP:port,
> son adres hatırlanır); bağlantı kurulamazsa/koparsa kutu geri gelir. **Ordu → Build →
> Dedicated Server (Linux)**. Dışarıdan bağlanmak için sunucuda 7777/UDP açık olmalı.
> Tuzak (çözüldü): `BuildPlayer` aktif platformu değiştirir; Linux sunucu build'inden sonra MPPM
> sanal oyuncuları sunucu platformunda açılıp 7777 için çakıştı. Build menüsü artık eski platforma
> döner, editörde rol tespiti `UNITY_SERVER`'a bakmaz. Linux build Unity'ye toolchain paketleri ekledi.

### M7 — Savaş sisi ✅
Per-client görünürlük (`NetworkShow` / `NetworkHide`).

> **Yapıldı ve test edildi.** `Match/FogSystem` (sunucu, 0,2 sn'de bir): takım, kendi
> bölüklerinden birinin `sightRange`'indeki (varsayılan 60 m, sipahi 90 m) düşmanı görür; gizlemek
> için 10 m fazlası gerekir (sınırda titreme olmasın). Görülmeyen bölük o oyuncuya `NetworkHide`
> ile hiç gönderilmez; yeniden görününce NGO baştan doğurur (konum, maske, moral tam gelir).
> `CheckObjectVisibility` da aynı kuralı söyler (NGO, kural false iken `NetworkShow`'u reddeder).
> Görmediğine ateş yok (`FogSystem.TeamSees`), salvo efekti sadece atanı görenlere, bot da sise
> uyar (kimseyi görmezse rakip tarafa ilerler). Maç bitince herkes her şeyi görür.
> Not: okçu menzili (70) varsayılan görüşten (60) uzun — tam menzil için başka bölük görmeli.

### M8a — Total War tarzı kontroller ✅ *(kullanıcı isteğiyle eklendi, M8b'den önce)*
> **Yapıldı ve test edildi.**
> - **Kamera** (`RtsCamera`): WASD/oklar/ekran kenarı kaydırır, Q/E ya da orta tuş döndürür,
>   tekerlek yakınlaştırır; kırmızı takım kendi arkasından başlar.
> - **Seçim** (`CommandInput`): sol tık seç (Shift ekle/çıkar), sol sürükle kutu, çift tık ekrandaki
>   aynı tip, Ctrl+A hepsi, **Ctrl+0–9** grup ata, **0–9** grubu seç (iki kez: kamera gider).
> - **Emir:** sağ tık zemine git · **düşmana sağ tık = saldır** (sunucu `AttackRpc`: hedefi takip eder,
>   sis/ölüm olunca durur; atıcı menzilin %85'inde durup döner ve **önce hedefe ateş eder** — odak ateşi)
>   · sağ sürükle hat çiz + **hayalet önizleme** (varış slotları) · **Backspace** dur (`HaltRpc`).
> - **Formasyon tuşları Z/X/C/V** (rakamlar artık grup) · R koş · F ateş.
> - **Birim kartları** (`UnitCards`): altta kendi bölüklerin, grup no, sayı, durum, moral/doldurma;
>   tıkla seç, çift tıkla kamera. Kartların üstündeki tık sahaya geçmez.
> - Bot artık `AttackRpc` kullanır.

> **Yakın dövüş hissi (M8a ek) — yapıldı ve test edildi.** Kayıplar yine sunucuda bölük
> seviyesinde; görsel tamamen istemcide (`BattalionView`): temastaki bölükte düşman dikdörtgenine
> 7 m yakın her asker en yakın düşman askerini bulur, 1,1 m dövüş mesafesinde durur, ileri-geri
> hamle yapar, aynı rakibe yığılmamak için yana dağılır; arka saflar 2 m öne yüklenir. Her askerin
> sabit küçük dizilim sapması, hız farkı ve yürürken sallanması var (kutu görünmesin). Sunucu:
> hatlar 3 m iç içe geçebilir (`MeleePenetration`), saldırı emrinde yakın dövüşçü hedefe 35 m
> kala kendiliğinden koşar (`AutoChargeDistance`, Total War gibi).

### M8b — Görsel geçiş
VAT pipeline, minyon modelleri, duman, LOD.

> **Adım 1 — yapıldı ve test edildi.** Siluet: birim tipine göre yerleşik mesh + oran
> (`UnitDefinition.soldierShape`, `OrduMenu.Silhouettes`): piyade kapsül, okçu ince kapsül, tüfekli
> tıknaz silindir, kargılı uzun ince kutu, sipahi uzun gövdeli kutu; gövde takım renginde, askerler
> bölüğün yönüne, dövüşte rakibine döner. Barut dumanı: tüfek salvosunda bölüğün önünde TEK
> parçacık bulutu (12 büyük yumuşak kart, 6–9 sn, yükselip söner; materyal `Sprites/Default` +
> kodla üretilen `SmokePuff.png`). Kestirme: duman henüz görüşü kapatmıyor.
> Sırada: VAT boru hattı + model, ölüm efekti, LOD. **Karar (2026-10-28): modelleri kullanıcı getirecek.**

> **Adım 2 — VAT + modeller: yapıldı, build'de test edildi (2026-11-29, `OrduServer -bot` + `Ordu -autoshot`).**
> Modeller `Art/Models/` (Meshy + Mixamo; tüfekli ve sipahi Blender'da ek animasyonlu). Silahsız gelenlere
> silah el kemiğine takılıyor (piyade kılıç+kalkan, kargılı kargı, okçu yay). **Ordu → Modeller → VAT Pişir**
> (`Editor/VatBaker`): birim → model, klip eşleme (Idle/Walk/Run/Attack/Fire/Die) ve silah yerleri burada;
> 20 fps, döngü klipleri yerinde (kayma geri alınır). Çıktı `Art/VAT/<Birim>_VAT.asset` → `UnitDefinition.vat`.
> Çizim: `Shaders/Vat.shader` (konum+normal dokudan, gölge atar/alır), `BattalionView` asker başına klip
> seçer: dövüş Attack, salvo Fire, hareket Walk/Run, ölünce Die + 30 sn ceset. `vat` boşsa siluet çizilir.
> Test aracı: istemci `-autoshot <klasör>` → kamerayı gezdirip 6 sn'de bir ekran görüntüsü (`Match/AutoShot`).
> **Takım rengi + bayrak: yapıldı (2026-11-29, build'de test edildi).** Takım rengi sadece maskenin beyaz
> olduğu yerlere (kumaş) uygulanır: dokunun parlaklığı korunur, rengi takım rengine döner. Maske
> `<doku>_TeamMask.png`; yoksa **Ordu → Modeller → Takım Görselleri** dokudan otomatik üretir (doygun
> kırmızı/mavi = kumaş), varsa dokunmaz → modelci Blender'da elle düzeltir (`Docs/Modelci_Rehberi.md`).
> Yay maskesi elle siyah yapıldı (bordo cilalı yay mavi olmasın). Bayrak: sancaktarın elinde direk + takım
> renginde dalgalanan bez (`Shaders/Flag.shader`, `BattalionView.DrawFlag`, materyaller `Roster`'da); rüzgâr
> haritada tek yön. Kestirme: bayrak gölge atmıyor. **Millet amblemi (2026-12-10):** `FactionDefinition.flagEmblem`
> (`Art/Flags/<Millet>.png`, `SetupFactions` bağlar); `MatchManager.TeamFactions` (iki takımın milleti, ordular sahaya
> çıkarken açılır) → `BattalionView.DrawFlag` dokuyu verir. `Ordu/Flag` shader'ı dokunun beyaz yerlerini takım rengine
> boyar, amblemi kendi renginde bırakır (eşik 0,80–0,93; Tudor gülünün kremi 0,78 dışarıda). Arka yüzde amblem aynalı.
> **LOD: yapıldı, ölçüldü (2026-12-01).** Unity Mesh LOD (`VatBaker.GenerateLods`, **Ordu → Modeller → VAT
> LOD Üret**, pişirmede otomatik): aynı vertex'ler, seyreltilmiş üçgenler → VAT dokuları her seviyede geçerli;
> 4 seviye, en uzakta üçgen ~%12. `BattalionView` bölük başına seçer (kameradan bölüğün en yakın noktasına:
> <35 m tam, <70, <130, ötesi en sade) + 55 m ötesinde gölge atmaz + sınır kutusu askerlerin gerçek yeri
> (önceden bütün harita → hiçbir şey kırpılmıyordu). Ölçüm (`-autoshot` artık `fps.csv` yazar, vsync kapalı),
> 1.900 asker: yerleştirmede ~130 → ~180 FPS, savaşta ~115 → ~140 FPS. Savaşta kalan yük büyük ölçüde CPU
> (asker başına düello hedefi araması) — gerekirse sonra.
> Not: ilk ölçümler dizüstü pildeyken alındı (kısılmış); prizde savaşta ~220–300 FPS.
> **Ölüm efekti: yapıldı (2026-12-01).** Düşen askerin ayağından toprak renginde küçük toz (atlıda büyük);
> bütün bölükler tek paylaşılan `ParticleSystem`'e `Emit` eder (`BattalionView.DeathDust`), asker başına obje
> yok, FPS etkisi ölçülemeyecek kadar az. Bilerek hafif. **Arazi kararı (kullanıcı, 2026-12-01):** zemin şimdilik
> düz gri; savaş mekaniği bitince savaş alanı gerçekçi yapılacak — toz rengi/yoğunluğu o zaman ayarlanır.
> **Görsel harita: yapıldı (2026-12-10, build'de bot maçıyla görüldü).** **Ordu → Harita → Görsel Haritayı Kur**
> (`Editor/MapBuilder.cs`, tohum sabit) Battle sahnesine `Harita` kurar, eski `Ground` düzlemini siler. 2 × 2 km Terrain
> (`Art/Environment/Map/Ova_Terrain.asset`); oyun alanı (400) ve çevresi (520 m'ye kadar) düz + `Battlefield` tepeleri (collider
> yok, tıklama ışını tepe fonksiyonuna yürür), dışı tepelere yükselir. 7 zemin katmanı (çimen, kuru ot lekeleri, toprak, yol, tarla, yamaçta
> kaya, ordugâhta çamur); ot yok (kullanıcı kaldırttı, 2026-12-10; Unity 6'da detail
> eklenecekse `InstanceCountMode` şart); ormanlarda zemin kuru yaprak/toprak; ağaç/çalı/kaya Terrain ağacı (7103; koruluklar oyun alanı dışında, yol boyunca kavak, alanda yalnız ufak taş); doğuda köy +
> yel değirmeni, iki ordugâh (otağ, çadırlar, tabur arabaları); gökyüzü `Gok_Yaz_OgledenSonra.exr` (Panoramic, pozlama 0,25),
> ortam ışığı sabit üç ton (askerlerin rengi değişmesin), uzak sis 450–1500 m, dış halkada ufku kapatan tepeler, kamera uzak düzlemi 2500 m. FBX malzemeleri URP Lit kopyalarına bağlandı
> (`Map/Malzeme`, yaprak/otta alfa kesme). Yerdeki çizgiler `Battalion.OverlayY` = 0,35 m, ~4 m'de bir nokta ile tepeyi izler. FPS bot maçında
> ort. ~273, en düşük 203. Kestirmeler: güneş yönü ışıkla hizalı değil;
> iki ordugâh aynı (Osmanlı otağı her millette); **Sahneyi Kur sonrası Harita Kur yeniden çalıştırılmalı** (Ground'u geri koyar).
> **Çevre assetleri geldi (2026-12-06, projede, sahnede henüz kullanılmıyor).** `Art/Environment/`: Terrain (8 zemin
> dokusu, 2048, Albedo/Normal/Mask), Grass (8 ot, tek atlas), Trees (meşe, kavak, söğüt, karaçam × 3, kuru ağaç × 2,
> kütük × 2; LODGroup'lu), Bushes, Rocks, Camp (çadır, otağ, sancak…), Wagon (tabur arabası + devrik), Debris, Decals,
> Village (ev, kilise, mescit, köprü, çit/duvar…), Sky (3 HDRI 4K .exr + duman/toz flipbook). Hepsi yardımcının Blender
> betikleriyle sıfırdan, lisans sorunu yok. Notlar: `Docs/Teslim/Cevre_NOTLAR.md`. Unity import'u hatasız; boylar
> notlarla uyumlu. Bilinen: ağaçların LOD2 kartı ağaçtan ~2 kat yüksek (üstü saydam, görünüş doğru, ama sınır kutusu
> büyük → LOD geçişi/kırpma hesabı şaşar; yardımcıya düzelttirilebilir). URP Terrain mask düzeni farklı (notta yazıyor).
> **Tüfekli görünmüyordu — düzeltildi (2026-12-02).** Blender'dan gelen `Musketeer.fbx` cm ölçekliydi: asker
> 1,7 cm boyunda pişmişti (ilk "hepsi görünüyor" testinde gözden kaçtı). `VatBaker` artık dinlenme pozunun
> boyunu ölçer; 0,3–5 m dışındaysa uyarıyla 1,75 m'ye ölçekler. Yeni modelde bu uyarı çıkarsa dışa aktarma
> ölçeğine bakılmalı (`Docs/Modelci_Rehberi.md`: Apply Transform, birim = m).
> **Mermi görseli + menzil yayı: yapıldı (2026-12-01).** Sunucu salvo kaybını mermi uçuş süresi kadar geciktirir
> (`UnitDefinition.missileSpeed`: ok 40 m/sn ≈ 2 sn, kurşun 350 m/sn; `CombatSystem.inFlight`) → adamlar ok
> düştüğü anda ölür, oyuncu isabeti görür. İstemci (`Projectiles`, tek yönetici, instanced): oklar yüksek yayla
> uçup yere saplanır (8 sn kalır), kurşunlar kısa sarı iz; atanlar tüfekte ön saflardan, hedefler hedef bölüğün
> rastgele askerleri + mesafeyle büyüyen dağınıklık; görsel salvo başına en çok 80 mermi. Mermiler ağda yok
> (`VolleyRpc` hedef bölüğü taşır). **Menzil yayı** sadece seçili atıcıda: merkezden menzil yarıçapında ±60°
> yelpaze (`CombatMath.FireArcDegrees`, sunucuyla aynı), bölüğe bağlı. Topçu gelince aynı yol kullanılacak.
> Kestirmeler: piyade/kargılı/okçu Attack klipleri genel Mixamo kombosu (kargı savruluyor); VAT asset'leri metin YAML ~140 MB;
> sunucu build'i de VAT dokularını taşıyor.

**Model teslim şartları (VAT için):**
- Format: **FBX**, Unity'ye import edilebilir; ölçek 1 birim = 1 m, +Y yukarı, model +Z'ye bakar.
- Birim tipi başına bir model: piyade, okçu, tüfekli, kargılı, sipahi (at + binici tek mesh).
- Tek **SkinnedMeshRenderer**, tek materyal (renk dokusu/atlas ya da vertex rengi); takım rengi
  için gövdede boyanabilir bir bölge (ayrı doku kanalı ya da vertex rengi beyaz bölge).
- Bütçe: piyade ~800–1500 üçgen, sipahi ~2000–3000; kemik **15–20** (dokümandaki karar).
- Animasyon klipleri (aynı iskelet, isimler sabit): `Idle`, `Walk`, `Run`, `Attack` (döngü),
  `Fire` (sadece okçu/tüfekli), `Die` (bir kez, yerde biter). Döngüler dikişsiz; 30 fps yeterli.
- Silah modele gömülü (ayrı obje değil). Kemik değil sadece vertex animasyonu gerekir; IK/rig gerekmez.

### M8c — Komutan *(kullanıcı isteğiyle v1'e alındı, 2026-11-30)*
Her orduda **zorunlu ve tek** bir komutan bölüğü (ağır süvari muhafızı, ~30 atlı, 10 slottan biri).
Risk–ödül: bonusu almak için komutanı savaşa sokmak gerekir; kaybedersen bütün ordu kırılganlaşır.
Sıkışmış rakibe "genel hücum" ya da kendi son direnişin bu kararla oynanır.

- **Aura (sadece komutan savaşırken):** komutan bölüğü çarpışmadayken ve kaçmıyorken, belli yarıçaptaki
  dost bölükler (kendisi dahil) yakın dövüş ve salvo gücü ×1,15, moral kaybı ×0,7 alır. Geride bekleyen
  komutan bonus vermez. Birden çok aura üst üste binmez (en güçlüsü geçerli).
- **Komutanın düşmesi:** muhafız bölüğü sahadan çıkınca (son asker öldü **ya da** kaçıp harita kenarından
  çıktı) komutan düşmüş sayılır: bütün dost bölüklere tek seferlik moral şoku + kalıcı moral tavanı düşüşü.
  Maç kaybedilmez ama ordu kırılgan kalır. İki oyuncuya da duyurulur.
- **Veri:** davranış genel alanlarla (`UnitDefinition`): `minSlots`, `auraRadius`, `auraOnlyInCombat`,
  `auraAttackMultiplier`, `auraMoraleFactor`, `lossArmyShock`, `lossArmyCeilingDrop`, `bannerScale`.
  `if (komutan)` yok; ileride **Mehter** aynı alanlarla gelir (`auraOnlyInCombat = false`, savaşmaz).
- **İlk sürümde yok:** aktif "Genel Hücum" yeteneği, botun komutanı akıllıca kullanması (bot onu da
  diğerleri gibi saldırtır). Önce pasif aura + düşme cezası playtest'te denenir.

> **Yapıldı, build'de bot maçıyla test edildi (2026-11-30).** `Data/Units/Komutan.asset` (roster indeksi 5,
> sipahi VAT'ını paylaşır: `VatBaker.Shared`), **Ordu → Denge → Eksik Birimleri Roster'a Ekle**. Aura
> `CombatSystem.UpdateAuras` (her kare, sunucu) → `Battalion.AuraAttack/AuraMorale`; etiket "★ komutan"
> (`Inspired`). Düşme: `Battalion.ServerLeaveField` (ölüm ve kenardan kaçış aynı yol) →
> `MatchManager.LeaderLostMask` → `MatchUI` 6 sn duyuru. Başlangıç değerleri: yarıçap 40 m, ×1,15 saldırı,
> ×0,7 moral kaybı, düşünce −30 moral şoku ve −15 tavan. Denge playtest'te oturacak.

### M8d — Taktik araçları *(tasarım, 2026-12-01; hareket doğallığı + playtest'ten sonra)*
**İlke (kullanıcı kararı): oyun taktik yapmaz, oyuncuya araç verir.** "Mohaç düğmesi", "sahte ricat
emri" gibi hazır manevra yok. Mohaç'ı oyuncu kendisi kurar: ön safı koyar, arkasına topu (ya da tüfekliyi)
gizler, doğru anda ön safı yanlara açar — topu getirmeyi düşünmek de oyuncunun işi. Bizim işimiz bu
hareketleri **mümkün, hassas ve zamanlanabilir** kılan araçlar. Her araç genel olmalı, tek bir taktiğe özel değil.

Bugün olanlar: hat/kolon/kare/kama, sağ sürükle hat çizme (yön + genişlik), grup halinde mesafe koruyarak
gitme, kontrol grupları, saldır/dur/koş/ateşi tut. Eksik olan araçlar:

| Araç | Ne sağlar | Örnek kullanım |
|---|---|---|
| **Yönü koruyarak yürü** (ör. Alt + sağ tık) | Bölük cepheyi düşmana dönük tutup yana/geriye yürür (geri yürüyüş yavaş) | Ön safı yanlara açmak, düşmana arkasını dönmeden çekilmek |
| **Açık / sık düzen** | Asker arası mesafe ×1,6 ↔ ×1: açıkken ok/kurşun/gülleye az kayıp, yakın dövüş ve şarj karşısında zayıf | Topçu ateşi altında dağılmak, sonra temas öncesi sıklaşmak |
| **Emir sırası** (Shift + sağ tık) | Bir bölüğe ardışık noktalar | Kaçar gibi geri çekilip dönerek tekrar gelmek (sahte ricat), dolanıp kanattan vurmak |
| **Hazırla → birlikte başlat** | Seçili bölüklere emir verilir ama bekletilir; bir tuşla hepsi aynı anda başlar | Mohaç açılması: iki yarı aynı saniyede yanlara açılır, merkezdeki top/tüfek boşluğa ateş eder |
| **Grubu şekliyle taşı** | Seçili birden çok bölük göreli düzenini koruyarak sürüklenir (hilal, kademe) | Hilal/kuşatma düzeni, kanatları önde tutmak |
| **Yerini koru** | Bölük kendiliğinden kovalamaz/şarj etmez, yerinde dövüşür | Tuzak merkezi: düşmanı çeker ama dağılmaz |

Sıra önerisi: yönü koruyarak yürü → açık/sık düzen → emir sırası → hazırla/başlat → grubu şekliyle taşı →
yerini koru. Her biri ayrı küçük adım, her adımda bot maçı + oyuncu denemesi.

> **1. Yönü koruyarak yürü — yapıldı (2026-12-05, build'de test edildi).** **Alt + sağ tık** (`CommandInput`):
> seçili bölükler aralarındaki mesafeyi koruyup gider, cephe dönmez (mevcut `MoveRpc`'nin `facing` parametresi =
> bölüğün o anki yönü). Yeni olan iki şey: (1) yürüyüş hızı cepheye göre (`Battalion.DirectionSpeedFactor`): ileri
> ×1, yana ×0,75, geri ×0,5 — bütün hareketlerde geçerli (sürükleyerek ters yöne hat çizmek de artık yavaş), kaçan
> hariç; (2) istemcide asker, adımı cepheden 60°'den fazla sapıyorsa cepheye bakmaya devam eder (geri geri yürür).
> Test: `-autoshot <klasör> -focus kargili -retreat` → savaşta bütün bölükler bir kez 30 m geri çekilir; kargılılar
> sırtı geride, kargı düşmana dönük geriledi. Kestirme: geri yürürken ileri yürüme klibi oynuyor (ayrı klip yok).

> **2. Açık / sık düzen — yapıldı (2026-12-05, build'de test edildi).** **G** seçili bölükleri açık ↔ sık düzene alır
> (`Battalion.Loose`, `SetLooseRpc`); değişim formasyon geçişi sayılır (4,5 sn yavaş + savunmasız). Açıkken asker arası
> mesafe ×1,6 (`Battalion.Spacing` — slot, dikdörtgen, ölüm seçimi, hayalet önizleme hepsi buradan okur). Etkiler
> (`CombatMath.Loose*`): ok/kurşun kaybı ×0,6; gülle ayrıca çarpan almaz, seyrek hatta zaten az askere değer;
> yakın dövüş kaybı ×1,3, temas cephesinde daha az asker dövüşür (mesafe büyüdü); şarj darbesi ×1,5 ve **açık
> düzendeki kargı önden şarjı karşılayamaz**. Topçu (`fixedFormation`) değiştiremez. Etiket "Hat · açık düzen".
> Test: `-autoshot <klasör> -loose` → savaşta bütün bölükler bir kez açılır; seyrekleşme ve etiket görüldü.
>
> **3. Emir sırası — yapıldı (2026-12-05, build'de test edildi).** **Shift + sağ tık / sürükle** (`CommandInput`,
> yalnız savaşta): emir sıraya eklenir (`Battalion.QueueMoveRpc`, en çok `MaxQueuedOrders` = 8). Bölük boştaysa hemen
> başlar, değilse önceki yürüyüş bitince sıradakine geçer (`NextOrder`). Sırasız hareket, saldırı, dur ve bozgun sırayı
> siler (`ClearOrders`). Kalan emir sayısı `QueuedOrders` ile istemciye gider; istemci seçili bölüklerin planlanan
> yolunu beyaz çizgiyle gösterir (`DrawPaths`), sıradaki ilk emir de bir öncekinin bitiş noktasından/genişliğinden
> önizlenir (`PlannedEnd`). Kestirme: sıraya yalnız yürüyüş girer (saldırı emri sırayı siler, sıraya eklenmez).
> Test: `-autoshot <klasör> -queue` → savaşta bütün bölükler bir kez "25 m geri, sonra 25 m sağa" sırası alır;
> bölükler iki adımda yer değiştirdi, topçu yeniden kuruldu. Çizgi bu testte görünmez (RPC doğrudan çağrılıyor),
> oyuncu denemesinde bakılmalı.
>
> **4. Hazırla → birlikte başlat — yapıldı (2026-12-05, build'de test edildi).** **Ctrl + sağ tık / sürükle**
> (yalnız savaşta) emri gönderilmez, istemcide bekletir (`CommandInput.prepared`); **Ctrl + Shift** hazırlanan emre
> nokta ekler. Hazırlanan yollar sarı çizilir ve seçim değişse de görünür; ekranın üstünde "Hazır emir: N bölük —
> Space ile başlat". **Space** bütün hazırlanan emirleri aynı karede yollar (`LaunchPrepared`: ilk nokta `MoveRpc`,
> kalanı `QueueMoveRpc`), yani sunucuya aynı tick'te varırlar — **sunucuda değişiklik yok**. Doğrudan emir, saldırı,
> dur ya da bozgun o bölüğün hazırlığını siler. Kullanım: sol yarıyı seç → Ctrl+sürükle, sağ yarıyı seç →
> Ctrl+sürükle, Space. Kestirme: saldırı emri hazırlanamaz (Ctrl ile düşmana tıklamak oraya yürüme hazırlar).
> Test: `-autoshot <klasör> -prepare` → savaşta bütün bölüklere "40 m yana aç" hazırlanır (sarı yollar görüldü),
> bir çekim sonra hepsi birlikte açıldı.
>
> **5. Grubu şekliyle taşı — yapıldı (2026-12-06, build'de test edildi).** **Alt + sağ sürükle** (`CommandInput.
> GroupShapeOrders`): seçili bölüklerin grup cephesine (ortalama ileri yönleri) göre göreli yerleri ve yönleri korunur;
> grup çizilen çizginin ortasına gider ve çizgiye dik yöne döner (soldan sağa çizilen çizgi ileri). Hat genişlikleri
> aynı kalır. Hilal, kademe, kanatları önde tutmak böyle taşınır. Alt + tık (araç 1) şekli ve yönü korur, Alt + sürükle
> şekli korur ama döndürür. Shift (sıra) ve Ctrl (hazırla) ile birlikte çalışır; sırada şekil planlanan son
> noktalardan alınır. Hayalet önizleme sürüklerken gösterilir. **Sunucuda değişiklik yok.**
> Test: `-autoshot <klasör> -group` → savaşta bütün kendi bölükleri bir kez şekliyle 30 m geri ve 45° sola dönerek
> taşındı; grup tek blok halinde döndü, beyaz yol çizgileri de görüldü (araç 3'ün açık kalan kontrolü).
> Kestirme: yakın dövüşteki bölük de emri alır (normal hareket emri gibi), birbirine bakan bölüklerde grup yönü ilk
> seçilenden alınır.
>
> **6. Yerini koru — yapıldı (2026-12-06, build'de derlendi; kovalamama durumu maçta denk gelmedi).** İnceleme:
> bölükler zaten emirsiz kendiliğinden yürümüyor, kovalamıyor ya da şarj etmiyor (emirsiz bölük yerinde dövüşür).
> Kontrolsüz davranış sadece saldırı emrinin içinde: hedef kaçarsa harita kenarına kadar kovalamak ve 35 m kala
> kendiliğinden koşuya geçmek (`AutoChargeDistance`). **H** seçili bölükleri `Battalion.HoldGround`'a alır
> (`SetHoldGroundRpc`): saldırı hedefi kaçarsa durur (`FollowAttackTarget`), yaklaşırken kendiliğinden koşmaz
> (oyuncu R ile koşturabilir). Etiket "Hat · yerini koru". Kullanım: tuzak merkezi, düşmanı püskürtüp hattı
> bozmadan yerinde kalmak. Test: `-autoshot <klasör> -hold` → savaş başlayınca bütün kendi bölükleri yerini koruya
> alınıp en yakın düşmana saldırtılır; etiket görüldü, hata yok. Kaçan hedefte durma playtest'te bakılmalı.
> Ayrıca "yakın dövüşte itilme/geri çekilme" gibi kendiliğinden hareketler eklenirse bu bayrağa bağlanmalı.
>
> **M8d bitti (6/6 araç).** Hepsi oyuncu denemesinde bakılmalı; tuşlar: Alt, G, Shift, Ctrl + Space, Alt + sürükle, H.

### M9+ — Topçu
**Ayrı bir sistem, v1'e girmemeli.** Sabit konum, kurulum süresi, minimum menzil,
balistik yay, yeniden doldurma, dost ateşi, ayrı mürettebat modeli. Diğer dört
formasyon birimiyle hiç kod paylaşmıyor. Savaş sistemi oturmadan buna girilirse
hiçbir sistem bitmez.

> Topçu mermileri okların aksine **gerçek ve replike** olmalı — oyuncu nişan alıyor,
> düşüş noktasını görmesi gerek, ve sayı az (2 slot × 10 top).

**Tasarım (2026-11-29; v1 sonrası, ilk fraksiyonla birlikte ya da hemen ardından):**
Yukarıdaki "hiç kod paylaşmıyor" notu düzeltilir: **batarya bir bölüktür.** Top ve mürettebat mevcut bölük
altyapısını (hareket, ölüm maskesi, moral, savaş sisi, seçim/emir) kullanır. Yeni olan sadece atış yolu ve gülle.

- **Batarya:** 4–6 top, top başına 3–4 mürettebat. Mürettebat `AliveMask`'taki askerlerdir; bir topun
  mürettebatı ölünce o top susar. Formasyon değiştirmez, koşamaz, çok yavaş (≈1 m/sn).
- **Kurulum:** Durduktan sonra 15–20 sn kurulmadan ateş edemez; hareket emri kurulumu bozar (yeniden kurulmak
  gerekir). Doldurma penceresinin topçu karşılığı: yanlış yere kurulan batarya pahalı bir hatadır.
- **Atış:** Uzun doldurma (≈20–25 sn), uzun menzil, **minimum menzil** (≈40 m altında ateş edemez). İsabet
  mesafeyle düşer; düşüş noktası hedef etrafında saçılır (`missileAccuracy` → saçılma yarıçapı).
- **Gülle bir hat boyunca öldürür:** Sunucu gülleyi düşüş noktasından atış yönünde birkaç sekişle (≈30–50 m)
  ilerletir; hattın yakınındaki slotlardaki askerler ölür (gülle başına üst sınır). Bu yüzden **sık blok
  (kargı, tüfek bloğu) topa karşı savunmasız, seyrek okçu dayanıklı** — yeni bir karşı-taş ilişkisi.
  Dost ateşi de aynı hattan: araya giren kendi bölüğün de ölür.
- **Moral:** Barut kuralının en sert hali (`firearmMoraleMultiplier` ≈3). Yakın dövüşe girdiği anda mürettebat
  çok çabuk bozulur.
- **Zayıflık — süvari:** Yakın dövüşte çaresiz, minimum menzil yüzünden yanına gelen süvariyi vuramaz.
  Döngü: süvari → top → ağır piyade/kargı bloğu.
- **Ağ:** Gülle gerçek ve replike (az sayıda: batarya × top). Sunucu atış anını + başlangıç/düşüş noktasını
  yollar; istemci yayı ve sekişleri kendi çizer, ölümler normal `AliveMask` delta'sıyla gelir.
- **Görsel:** Top statik mesh (atışta basit geri tepme), mürettebat mevcut piyade VAT'ı + doldurma klibi.
  Gülle: küçük küre + toz/duman efekti (ölüm efektiyle aynı sistem).
- **Denge riski — pasif top düellosu:** Slot limiti 1–2 batarya; kurulum süresi uzun; topçu topçuya karşı
  isabetsiz (küçük hedef). Bot testinde maçlar bekleme oyununa dönüyorsa önce slot limiti düşürülür.
- **Fraksiyon rengi:** Osmanlı ve Fransa güçlü (Çaldıran, Mohaç, Ravenna), Habsburg orta, İngiltere zayıf;
  aday havuzunda Safevi, Memlük, Kırım ve İsviçre'nin topçusu ya yok ya çok zayıf. Fark yine sadece değer +
  slot limiti ile verilir.
- **Kod yeri:** Sunucuda `CombatSystem`'in menzilli yoluna "hat boyunca vuruş" eklenir (yeni genel alan,
  örn. `missileLineLength`); "kurulum" de genel bir alan (`deployTime`). Topa özel `if` yazılmaz.

> **İlk sürüm yapıldı, build'de bot maçıyla test edildi (2026-12-05).** Modeller yardımcının Blender teslimi
> (`Art/Models/Top`, `Topcu`, `Props`; notlar `Docs/Teslim/`). `Data/Units/Topcu.asset` (roster indeksi 6, en çok
> 2 slot): **5 top × 4 nefer** — hat 10 sıra × 2 saf, aralık 4 m; her topun mürettebatı 2 sıra (`filesPerGun`), top
> mürettebatın ortasında; mürettebatı ölen top susar. Yürüyüş 1 m/sn, koşamaz, formasyon/genişlik değişmez
> (`fixedFormation`). Yeni genel alanlar (`UnitDefinition`): `minRange` 40 m, `deployTime` 18 sn, `missileLineLength`
> 35 m, `missileLineMaxKills` 5, `filesPerGun`, `fixedFormation`, `gunPrefab`. Menzil 160 m, doldurma 22 sn,
> `missileAccuracy` 0,6 (saçılma 1 + mesafe × 0,04 m), gülle 120 m/sn, moral ×3.
> - **Kurulum:** `Battalion.DeployReadyTime` (ağda): hareket bozar, durunca sayaç başlar; yerleştirmede anında kurulu.
>   Etikette "KURULUYOR %" (rakip de görür). Dönmek kurulumu bozmaz (shortcut: batarya yavaş döner, yeter sandık).
> - **Gülle (sunucu, `CombatSystem.FireBalls/LandBalls`):** top başına bir gülle; düşüş = hedefin rastgele bir askeri
>   + saçılma, atış anında sabitlenir (yürüyen hedef kaçabilir). Uçuş süresi sonunda düşüşten atış yönünde 35 m'lik
>   hattın 0,8 m yakınındaki **bütün** askerler (dost dahil) gülle yolu sırasıyla ölür, en çok 5. Ağ: `BallRpc` (top,
>   namlu, düşüş, son) sadece atanı görenlere; ölümler normal `AliveMask`.
> - **Görsel (istemci):** top modeli bölüğün çocuğu (`BattalionView.UpdateGuns`), atışta 0,9 m geri teper, yürürken
>   tekerlek döner; gülle alçak yayla uçar, iki sekişle hattın sonuna gider, her çarpışta toz (`Projectiles.FireBall`).
>   Nefer VAT'ı: Walk = itme, Attack = tokmak, Fire = fitil, yeni isteğe bağlı **Reload** klibi (doldururken sadece ön
>   saf tokmakla sıkıştırır); dururken nefer topa döner; tokmak sağ elde (bütün kliplerde). Menzil yayı iç (en kısa
>   menzil) ve dış yayla. Test: `-autoshot <klasör> -focus topcu` yakın planı hep bataryaya çeker.
> - **Ölçüm (bot maçı, 8 ölü üst sınırıyla):** 35 gülle, ortalama ~5 ölü/gülle (0–8), dost ateşi görüldü (kendi
>   okçusundan 2) → batarya başına ~25 ölü/22 sn, fazla güçlü → üst sınır 5'e indi. Playtest'te oturacak.
> - **Kestirmeler:** top gövdesinde takım rengi yok (shader VAT'a özel; mürettebat ve bayrak takımı gösteriyor);
>   namlu nişan açısı (yükseliş) yok; tokmak itme ve yürüyüşte de elde; bot topçuyu diğer atıcılar gibi kullanır
>   (en yakın görülen düşmana ilerle, menzilde dur); küçük nesneler (fıçı, gülle yığını, fitil) henüz sahnede değil.

### v2 — Fraksiyonlar *(tasarım, 2026-11-29; v1 bitmeden başlanmaz; liste açık uçlu)*
Ön şart: v1 bitmiş olacak (M8b: takım rengi, LOD, ölüm efekti + bir playtest). **Takım rengi fraksiyondan
bağımsız çözülür:** aynı fraksiyon kendine karşı da oynanabilir, kıyafet farkı takımı göstermez.

**İlke: ortak iskelet + imza.** Her fraksiyon aynı 5 rolü (hat piyadesi, süvariye duvar, sürekli atıcı,
salvo atıcısı, süvari) kendi versiyonuyla doldurur, üstüne **1–2 imza birimi** ekler. Tamamen ayrı kadrolar
1v1'de dengelenemez. Fark iki yoldan gelir: (1) `UnitDefinition` değerleri — rolün ortak değerinden
**en fazla ±%25** sapma; (2) tip başına slot limiti. Kapalı karşı-taş döngüsü (kargı → süvari → atıcı → piyade
→ kargı) her fraksiyonda kurulu kalmalı; bir rol zayıfsa başka bir birim o boşluğu kapatmalı.

**Dönem dayanağı (1500–1550):** Osmanlı — Çaldıran 1514, Mohaç 1526. Habsburg — Pavia 1525 (Landsknecht +
İspanyol arkebüzcü). Fransa — Ravenna 1512, Marignano 1515 (gendarme + İsviçreli paralı + topçu).
İngiltere — Flodden 1513, Spurs 1513 (uzun yay ve teber hâlâ belkemiği, ateşli silah az).

**Fraksiyon sayısı açık uçlu:** dört millet sadece başlangıç. Hedef, dönemin önemli devletlerini akılda kalmış
birimleriyle eklemek; oyuncuya seçenek ve çeşitlilik sunmak. Yeni fraksiyon kabul ölçütü: (1) 1500–1550'de
sahada olmuş olmalı, (2) mevcutlardan **net farklı bir kimliği** olmalı (aynı rolleri başka adla tekrar etmek
yetmez), (3) en az bir **tanınan imza birimi** olmalı. Fraksiyon eklemek veri işidir (asset + model + VAT);
kod değişmez — değişiyorsa veri yapısı yanlış kurulmuştur.

**Birim listeleri — ilk dört** (birim → hangi rol, ortak değerlere göre farkı):

| Fraksiyon | Hat piyadesi | Süvariye duvar | Sürekli atıcı | Salvo atıcısı | Süvari | İmza |
|---|---|---|---|---|---|---|
| **Osmanlı** | Azap (ucuz, kalabalık, düşük moral) | Azap mızraklı (`antiChargeFront` düşük) | Okçu (kompozit yay, menzil +%15) | **Yeniçeri** (`discipline` yüksek, doldurma −%10) | Timarlı sipahi (hızlı, orta şarj) | **Akıncı** (hafif süvari, `sightRange` yüksek, zayıf şarj — keşif ve takip) · tabur cengi (araba siperi) |
| **Habsburg (Alman/İspanyol)** | Landsknecht kılıçlı | **Landsknecht kargılı** (en iyi kargı, `antiChargeFront` yüksek) | Arbaletçi (yavaş, `missileArmorPiercing` yüksek) | İspanyol arkebüzcü (yeniçeriden zayıf salvo, daha kalabalık) | Ağır süvari | **Doppelsöldner** (iki elli kılıç, kargı hattını kırar, az sayıda) |
| **Fransa** | Aventurier (zayıf, ucuz) | **İsviçreli paralı kargılı** (en yüksek moral, saldırgan) | Arbaletçi | Gaskon arkebüzcü (zayıf, slot limiti düşük) | **Gendarme** (oyundaki en sert şarj, zırh yüksek, slot limiti 1–2) | Hafif süvari (argoulet) |
| **İngiltere** | **Billman** (teber: `bonusVsMounted` + `armorPiercing`) | Kargılı (zayıf, slot limiti düşük — kargıyı 1540'larda paralı askerle aldılar) | **Uzun yay okçusu** (menzil +%25, zırh delme orta, imza) | Arkebüzcü (slot limiti 1) | Demi-lancer (orta süvari, zayıf) | Hafif süvari (border reiver) |

Kimlik özeti: Osmanlı **süvari + disiplinli ateş, kargı zayıf** (açığı tabur cengi / akıncı kapatır) ·
Habsburg **kargı + tüfek bloğu, yavaş** · Fransa **şarj gücü, ateş zayıf** · İngiltere **ok yağmuru, süvari zayıf**.
Tablo başlangıç önerisidir; değerler bot-vs-bot denge testi ile oturur (bkz. M4 "grafiksiz denge testi").

**Aday fraksiyonlar** (sırasız havuz; kimlik → imza birimleri):

| Fraksiyon | Dönem dayanağı | Kimlik | İmza birimleri |
|---|---|---|---|
| **Macar** | Mohaç 1526, Kara Ordu mirası | Hafif süvari + ağır şövalye karışımı, piyade zayıf | Hussar (erken hafif süvari, hızlı şarj), Macar ağır süvarisi |
| **Safevi** | Çaldıran 1514 | Saf süvari ordusu, ateşli silah yok denecek kadar az | Kızılbaş süvarisi (yüksek moral, sert şarj), kurçi (muhafız süvari) |
| **Memlük** | Mercidabık 1516, Ridaniye 1517 | Dünyanın en iyi bireysel süvarisi, barutu küçümser | Memlük atlı okçusu (hareket ederken atar), Memlük ağır süvarisi |
| **İsviçre Konfederasyonu** | Novara 1513, Marignano 1515 | Kargı bloğu her şey; süvari ve ateş yok | Reisläufer kargılı (en saldırgan kargı), teberli (halberdier) |
| **Venedik** | Agnadello 1509 | Paralı asker + Balkan süvarisi, dengeli ama orta | Stradiot (Arnavut/Rum hafif süvari), arbaletçi |
| **Lehistan–Litvanya** | Orsha 1514, Obertyn 1531 | Süvari ağırlıklı, araba siperi (tabur) | Polonya hussarı (erken), atlı okçu (Litvanya/Tatar) |
| **Moskova** | Orsha 1514, Kazan 1552 | Kalabalık atlı okçu, sonradan tüfekli piyade | Pomestnoye süvarisi (atlı okçu), strelets (1550, sınırda) |
| **Kırım Hanlığı** | Osmanlı vassalı, sürekli akınlar | Tamamen atlı okçu, piyade yok | Tatar atlı okçusu (hızlı, zayıf zırh) |
| **İspanya** (Habsburg'dan ayrılırsa) | Cerignola 1503, Pavia 1525 | Tüfek + kargı + kalkan piyadesi | Rodelero (kılıç-kalkan), İspanyol arkebüzcü/musketeer |

Atlı okçu (hareket ederken atış) birçok adayda geçiyor → mevcut menzilli yola **genel** bir alan olarak eklenir
(`fireWhileMoving` gibi), fraksiyona özel değil. Uç kadrolar (İsviçre: süvarisiz, Kırım: piyadesiz) dengede risk:
eksik rolü slot limiti / değerlerle telafi etmek gerekebilir; bot testi karar verir.

**Veri yapısı:**
- `FactionDefinition` (ScriptableObject): `factionId`, ad, kendi `UnitRoster`'ı, tip başına slot limitleri.
  `UnitDefinition.factionId` zaten var. Birim değerleri yine kodda değil asset'te; önerilen değerler
  `OrduMenu.UnitSpecs` gibi fraksiyon başına bir tabloda.
- Ordu kurma fazına fraksiyon seçimi eklenir: istemci `(fraksiyon, sayılar)` gönderir; ağda bölük
  `(fraksiyonIndeksi, birimIndeksi)` taşır. `ArmyRules.IsValid` fraksiyonun limitleriyle doğrular.
- Bölük kodu değişmez: davranış zaten tanımdan okunuyor. İmza birimler de mevcut alanlarla ifade edilmeli;
  yeni alan gerekirse (örn. "kargı hattını kırar") genel bir alan olarak eklenir, `if (fraksiyon == …)` yazılmaz.

**Millet teslimi geldi (2026-12-06, projede, henüz bağlanmadı).** Silahlar `Art/Models/Weapons/` (Mizrak_Kisa,
Zweihander, Arbalet, Katzbalger, Kargi_Uzun, Suvari_Mizragi, Teber, Uzun_Yay: dikey, origin tutma noktası), klip setleri
`Art/Animations/Klipler_*.fbx` (IkiElliKilic, Arbalet, Teber, UzunYay: referans Mixamo iskelet `Ref_Rig`; MizrakSarji:
mevcut `Cavalry_Rig`), amblemler `Art/Flags/<Millet>.png`. Asker modelleri yok (Meshy, Ahmet). El bağlama dönüşleri ve
klip ayrıntısı: `Docs/Teslim/Milletler_NOTLAR.md`. Bilinen: (1) Mixamo klipleri yardımcıya göre 30 fps ama Unity 24 fps
okuyor (arbalet doldurma 4,9 yerine 6,1 sn) — bağlarken hız ×1,25 ya da yeniden dışa aktarma; (2) uzun yay **sol elde**
(`_SagEl` yedek klipleri var); (3) bayrak amblemindeki fildişi 0,90 — boyama eşiği ≥ 0,95 olmalı.

**Millet piyadeleri geldi (2026-12-09, 5. parti, projede, henüz bağlanmadı).** 12 model `Art/Models/<Millet>_<Birim>/`
(Osmanli_Azap; Habsburg_Landsknecht, _Doppelsoldner, _Arbaletci, _IspanyolArkebuzcu; Fransa_Aventurier,
_IsvicreliKargili, _Arbaletci, _GaskonArkebuzcu; Ingiltere_Billman, _Kargili, _UzunYayOkcusu): animasyonsuz mesh +
Mixamo iskelet (24 kemik + `headfront`), A-pose, boy 1,70, renk + `_TeamMask` 2048. Üçgen ~3.000; Gaskon 8.192 ve Tudor
okçu 5.874 bütçe üstü, oyunda ölçülüp gerekirse sadeleştirilecek. Temel klipler `Art/Animations/Klipler_Temel.fbx`
(Ref_Rig → Idle, Walk, Run döngülü, Die; `Ordu/Modeller/Temel Klipleri Ayarla`, 30 fps doğru okunuyor). Saldırı klipleri
birim başına NOTLAR'daki tabloda. Süvari modelleri yok (Blender'da yapılacak). Bilinen: gri miğferli 5 birim uzaktan
benziyor (metal, takım rengi almaz); Doppelsöldner çenesinde hafif renklenme.
**Osmanlı bağlandı (2026-12-09, build'de test edildi):** piyade (`Test_Piyade`) = Azap + kılıç/kalkan, kargılı = Azap +
`Mizrak_Kisa` (3 m). Okçu, tüfekli, sipahi, topçu eski modelleriyle. Bot maçında görüldü, FPS ~270–410.
**Millet seçimi + Habsburg: yapıldı (2026-12-09, build'de test edildi).** `FactionDefinition` (Data/Factions/<id>.asset:
id, ad, birim listesi) → `UnitRoster.factions`. Ağda bölük yine düz `roster.units` indeksini taşır (`roster.ToGlobal`);
ortak birimler (komutan, topçu) iki millette de aynı tanım. Ordu kurma panelinin üstünde millet seçimi; istemci
`SubmitArmyRpc(millet, sayılar)`, sunucu milletin limitleriyle doğrular. Bot rastgele millet seçer (sunucu
`-botfaction <id>`); test için istemci `-faction <id>` milleti seçip varsayılan orduyu hemen gönderir. Millet
listeleri ve Habsburg değerleri `OrduMenu.FactionSpecs` / `UnitSpecs` (yeni birim: **Ordu → Denge → Eksik Birimleri
Roster'a Ekle**, sonra VAT Pişir). Habsburg: Landsknecht (Katzbalger), Landsknecht kargılı (`Kargi_Uzun` 5 m, kargı
0,8), arbaletçi (yardımcının klipleri: duruş/atış/doldurma), İspanyol arkebüzcü (tüfeklinin klipleri), ağır süvari,
Doppelsöldner (iki elli kılıç klipleri, en fazla 1), komutan, topçu. VatBaker: `HandW` yardımcının el bağlama
tablosuyla (Blender → Unity x işareti döner; arbalet ve zweihänder önizlemede doğru), `TwoHandW` uzun ekseni sağ
elden sol ele. Bot maçı Habsburg (istemci) – Osmanlı (bot): hatasız, FPS 270–740. Kestirmeler: **ağır süvari sipahi
modeli** (model yok); **arkebüz** (2026-12-10'da gerçek modeli geldi, geçici kutu tüfek silindi);
arkebüz duruşta namlusu yere bakıyor (silah atış pozuna göre sabit); Habsburg komutan/topçu Osmanlı modeliyle;
"Doppelsöldner kargı hattını kırar" henüz yok (sadece yüksek saldırı + zırh delme).

**Grafiksiz bot-vs-bot denge testi: yapıldı (2026-12-09).** Sunucu `-botvsbot`: iki takım da bot, istemci yok,
`Time.captureDeltaTime` sabit adım (`-simdt`, varsayılan 1/30) → ~10× hızlı (4 dk'lık savaş ~25 sn). NGO saati gerçek
zamanla ilerlediği için sunucu zamanlayıcıları (doldurma, düzen değişimi, yerleştirme, faz süresi) `Battalion.Now`
üstünden: denge modunda `Time.timeAsDouble`, normalde `ServerTime`. Argümanlar: `-botfaction osmanli,habsburg` (takım
başına), `-army0/-army1 piyade,okcu,...` (unitId listesi, kural yok: düello/rol eşli ordu), `-seed`, `-port` (paralel),
`-statsout <jsonl>`. `BalanceStats` maç sonunda birim başına asker/ayakta/kaçan/öldürme (öldürme saldırana yazılır) tek
satır yazıp çıkar. Betikler `Tools/Denge/` (Git Bash): `denge.sh` (millet maçları), `duello.sh` (eşleşme dosyası, taraf
değiştirerek), `analiz.py`, `duello_ozet.py`. Değer değiştirince: `OrduMenu.UnitSpecs` → `-executeMethod
OrduMenu.ApplyUnitSpecsBatch` → BuildServer → betikler.
Bulgular: (1) **Diziliş hatası düzeltildi**: bölükler roster genel sırasıyla diziliyordu; ortak komutan+topçu Habsburg'da
ön sıranın başına düşüp erken ölüyordu → `ArmyRules.RoleOrder` (piyade, yay, tüfek, süvari, kargı, komutan, topçu).
(2) Habsburg listesi rol sırasına konuldu (varsayılan ordu sırayla dolar; önceden 2 atıcı, şimdi 3). (3) **Savaş
deterministik ve kartopu**: piyade–piyade aynası hep tam beraberlik; en küçük fark (kargının şarj karşılama 0,8/0,7
farkı) düelloyu %70 kayıpsız zafere çevirir → düello tablosu oransal güç ölçmez, ölçüt ordu maçı. **Savaş şansı
eklendi:** `CombatSystem.meleeFortune` (±0,3) her bölüğün yakın dövüş etkinliğini `fortuneInterval` (3 sn) aralıkla
yeniden çeker; aynalar artık yarı yarıya. Test tohumları karıştırılır (`-seed`; ardışık tohumlarla Unity'nin ilk
sayıları benzerdi → takım 0 ilk çektiği için %70 taraf avantajı çıkmıştı). Şans sonrası varsayılan ordular 120 maçta
Osmanlı 65 – Habsburg 55; rol eşli ordularda Habsburg 19–1.
**Rol eşli üstünlük çözüldü:** sebep birim gücü değil diziliş — ordu genişliğe göre sıralara bölünür (190 m), Habsburg
atıcıları daha geniş olduğu için (arkebüzcü 30, arbaletçi 25) sıra yapısı farklı çıkıyordu; tek birim takası sonucu
çevirmedi. Habsburg atıcı cepheleri karşılıklarına eşitlendi (25/24), arkebüzcü isabeti 0,28 (daha az ateşleyen),
ağır süvari koşu 8,0 + şarj 0,16 (hız × etki sipahiyle eşit; süvari düellosunu kazanan orduyu sürüklüyor). Son tur:
varsayılan ordular Habsburg 46 – Osmanlı 34 (80 maç), rol eşli Osmanlı 12–7. Hassasiyet yüksek: tek değer turdan tura
±15 puan oynatıyor; daha fazla ince ayar gürültü kovalamak. **Açık:** karma millet maçlarında güneydeki taraf ~%58
kazanıyor (260 maç), aynalarda yok (100 maç: 49–51) — iki farklı dizilişin etkileşimi; millet oranını bozmaz (taraflar
eşit), kökü bulunmadı.
**Fransa: yapıldı (2026-12-09).** Aventurier (kılıç, kalkansız, 120 kişi, zayıf), İsviçreli kargılı (`Kargi_Uzun`, disiplin
1,4 en yüksek), arbaletçi (Habsburg değerleri), Gaskon arkebüzcü (zayıf, en fazla 2), gendarme (sipahi modeli; şarj
0,22 oyundaki en serti, zırh 60, 40 kişi, en fazla 2), komutan, topçu. Argoulet yok (model yok). **VAT katlama:** doku
genişliği 16.384'ü aşan model (Gaskon 20.019 vertex) her kareyi `FoldWidth` (8.192) sütunluk satırlara böler; shader
`_VatFold`/`_VatRows` ile okur (0 = eski düzen). Oyunda doğru çizildiği görüldü. Denge (40'ar maç): Fransa–Osmanlı 17–23,
Fransa–Habsburg 21–19. **VAT dosyaları git'te değil** (`.gitignore`: `Assets/Art/VAT/*.asset`; Gaskon 172 MB, GitHub
sınırı 100 MB). `.meta`'lar repoda (GUID'ler korunur). Klonlayınca ya da eski bir commit'e dönünce önce **Ordu → Modeller →
VAT Pişir** (`VatBaker.BakeAll`), yoksa birimler modelsiz görünür.
**İngiltere: eklendi, dengelenmedi (2026-12-09).** Billman (`Teber`, `Klipler_Teber`; zırh delme 12, atlıya +12),
kargılı (kendi modeli, en fazla 1, şarj karşılama 0,6), uzun yay okçusu (`Uzun_Yay` **sol elde**: `HandWL`, yardımcının
sol el tablosu; `Klipler_UzunYay` ana klipleri; menzil 85), arkebüzcü (billman gövdesi + geçici arkebüz, en fazla 1),
demi-lancer (sipahi modeli, orta-zayıf), komutan, topçu. Border reiver yok (model yok). Testler 84/84, bot maçında
hatasız (~420 FPS). **Denge sorunlu** (40'ar maç): İngiltere–Habsburg 36–4, İngiltere–Osmanlı 11–29, İngiltere–Fransa
0–40 (İngiliz komutanı Fransa'ya karşı neredeyse savaşmadan düşüyor). Rakibe göre bu kadar uç sonuç diziliş etkileşimine
benziyor (Habsburg'daki gibi); sıradaki iş. Varsayılan ordu: 2 billman, 2 uzun yay, arkebüzcü, 2 demi-lancer, kargılı.
**Komutan + topçu her millette ayrı arka sırada (2026-12-10).** Sebep: genişliğe göre sıra bölme bazı milletlerde
topçuyu 3. sıraya (korunur, maç başına ~115 öldürme), bazılarında 2. sıraya (ölür) koyuyordu; İngiltere–Fransa 0–40 buydu.
`ArmyRules.Layout(..., breakBefore)` + `BackRole`. Sonra 6 eşleşme × 40 (`Tools/Denge/hepsi.sh`): İng–Fr 25–15, İng–Hab
27–13, İng–Osm 32–8, Fr–Hab 26–14, Fr–Osm 39–1, Osm–Hab 38–2; toplam İngiltere %70, Fransa %67, Osmanlı %39, Habsburg %24;
güney/kuzey 117–123. **Dengelenmedi**: diziliş tutarlı ama denge değerleri eski dizilişe göre ayarlanmıştı, yeniden
ayarlanmalı (önce en uç: Fr–Osm, Osm–Hab).
**Bot dizilişi karışık + 4 millet ayarı (2026-12-10).** Bot ön gruptaki bölüklerin sırasını her maçta karıştırıyor
(`BattalionSpawner`, komutan+topçu arkada sabit); sabit diziliş hep aynı bölük eşleşmelerini üretip sonucu uç yapıyordu
(Osm–Hab 38–2 → 21–19, Fr–Osm 39–1 → 24–16). Değerler: gendarme att 46, zırh 55, şarj 0,18; landsknecht att/def 32;
İspanyol arkebüz isabet 0,30; uzun yay menzil 82, AP 8; billman att 31, def 31, zırh 22. Son ölçüm (6 × 40): Fr–İng 17–23,
Fr–Hab 19–21, Hab–İng 28–12, Fr–Osm 24–16, Hab–Osm 21–19, Osm–İng 23–17; toplam Habsburg %58, Fransa %50, Osmanlı %48,
İngiltere %43; güney/kuzey 118–122. Kalan uç: Habsburg–İngiltere 28–12. 40 maçta ±8 gürültü olağan.
**Denge ilkesi (kullanıcı, 2026-12-10): asimetrik denge.** Milletler kopya gibi eşitlenmez; oyuncu milleti güçlü
askerlerine göre oyun tarzı kurmak için seçer. Hedef yalnızca genel kazanma oranlarının yakın olması. Fazla güçlü bir
milletin imza birimine dokunma (gendarme şarjı, uzun yay menzili, İsviçre kargısı, Osmanlı tüfek/topçu); açığı zayıf
yönünden, slot sınırından ya da destek birimlerinden kapat. Not: 42f941a'daki gendarme ve uzun yay kırpması bu ilkeye
ters; bir sonraki denge işinde geri alınıp açık başka yerden kapatılmalı. → **Yapıldı (2026-12-10):** gendarme (att 50, zırh 60,
şarj 0,22) ve uzun yay (menzil 85, AP 10) geri alındı; açık zayıf yönlerden: aventurier att 25, def 23; Fransız arbaletçi
hasar 22; billman 29/30/20'ye döndü. Ölçüm (6 × 40): Fr–İng 18–22, Fr–Hab 20–20, Hab–İng 15–25, Fr–Osm 20–20,
Hab–Osm 21–19, Osm–İng 13–27; toplam İngiltere %62, Fransa %48, Habsburg %47, Osmanlı %43. Sıradaki: İngiltere biraz
güçlü; uzun yaya dokunmadan zayıf yönünden (demi-lancer, arkebüzcü, billman) kırp. → **Yapıldı:** demi-lancer att 36, def 26,
zırh 34; billman att 27, def 28; İngiliz arkebüz isabet 0,23. Ölçüm (6 × 40): Fr–İng 23–17, Fr–Hab 20–20, Hab–İng 18–22,
Fr–Osm 20–20, Hab–Osm 21–19, Osm–İng 17–23; **toplam İngiltere %52, Fransa %52, Habsburg %49, Osmanlı %47** (gürültü
içinde). Bu, asimetrik dengenin başlangıç noktası. (4) Sonuç: varsayılan ordular Osmanlı 36 – Habsburg 24 (60 maç; başta 33–7). Rol eşli
ordularda (2 piyade, 2 yay, 2 tüfek, süvari, kargı) Habsburg 20–0: kompozisyon değerlerden baskın. Sipahi ordunun en
verimlisi (asker başına 1,6 öldürme). Habsburg değerleri Osmanlı karşılıklarına yaklaştırıldı (disiplin eşit).

**Model boru hattı:** Tüm modeller Mixamo iskeletli, kemik adları aynı → **animasyon klipleri fraksiyonlar
arasında paylaşılır**; yeni fraksiyon için sadece mesh + silah gerekir. **Yapıldı (2026-12-09):** `VatBaker` klip
kaynağı `"Yol.fbx>Klip"` (Assets/Art'a göre) → kaynak FBX ayrı kopyada oynatılır, kemiklerin yerel dönüşleri ada göre
hedefe kopyalanır, kemik boyları hedefin kalır, kalça yükseklik oranıyla ölçeklenir (`ClipSources`/`Retarget`).
Tek dokulu teslimler `Tex("<Klasör>/<Ad>")` (doku sadece modelin materyaline, silahlara değil). Kestirmeler: Azap saldırısı
eski askerin genel kılıç kombosu, kargılı saldırısı genel kombo (kargı savruluyor); rol klipleri (`Klipler_Teber` vb.)
ilgili milletler bağlanırken kullanılacak.

**Sıra:** (1) Mevcut 5 birim = Osmanlı (Test_Piyade → Azap, Kargılı → Azap mızraklı, + Akıncı);
(2) ikinci fraksiyon tek başına (öneri **Habsburg**: Osmanlı'ya en net zıt kimlik), Osmanlı–Habsburg dengesi
bot testiyle oturur; (3) Fransa; (4) İngiltere; (5+) aday havuzdan, her seferinde **bir** fraksiyon.
Her adım: modeller → VAT → değerler → bot testi → playtest.

---

## LAN'da iki kişi oynamak (playtest)
Doğrulandı (2026-12-01): sunucu kodda `0.0.0.0` dinler (`NetworkBootstrap`), sahnedeki adres önemsiz.
1. Bir bilgisayar sunucuyu açar: `Builds/Server/OrduServer.exe` (bot yok → iki oyuncu bekler). İlk açılışta
   Windows Güvenlik Duvarı sorar: **Özel ağlar** için izin ver.
2. İki oyuncu `Builds/Client/Ordu.exe` açar, kutuya sunucunun yerel IP'sini yazar (`ipconfig` → IPv4,
   örn. `192.168.1.104`). Sunucuyu açan kişi de kendi istemcisiyle aynı IP'ye (ya da `127.0.0.1`) bağlanır.
3. Bota karşı: `OrduServer.exe -bot`.

---

## 6. Çalışma Şekli

- Türkçe, doğrudan ve resmi olmayan dil
- Adım adım ilerle, her adımda **çalışan bir şey** çıksın
- Her milestone sonunda dur, test edilsin, sonra devam
- Manuel/tekrarlayan işten kaçın — editör UI'ından 50 değer girmek yerine script yaz
- Scope creep'e karşı sert ol: "bunu da ekleyelim" gelirse hangi milestone'a ait
  olduğunu sor
