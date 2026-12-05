# Modelci Rehberi (Blender)

Bu belge Ordu'ya asker modeli hazırlayan kişi içindir. Oyun aynı anda binlerce asker çizdiği için modeller
özel bir yoldan geçer: animasyonlar dokuya "pişirilir" (VAT). Bu yüzden birkaç kurala uymak gerekiyor.

## 1. Asker modeli

- **İskelet: Mixamo.** Kemik adları `mixamorig:Hips`, `mixamorig:RightHand` … olmalı. Bütün birimler aynı
  iskeleti kullandığı için animasyonlar birimler ve milletler arasında paylaşılır.
- **Boyut:** ayaklar 0'da, boy ≈ 1.75 m, yüz **+Z** yönüne (Unity'de ileri).
- **Poligon:** asker başına **3.000–5.000 vertex** (silahlar dahil). Ekranda 2.000+ asker olacak; daha fazlası
  hem dokuyu büyütür hem kareyi yavaşlatır.
- **Doku:** tek bir renk dokusu (`..._baseColor.png`), 2048×2048 yeter. Normal/roughness şimdilik kullanılmıyor.
- **Silah:** ayrı FBX olarak da verilebilir (`Assets/Art/Models/Weapons/<Ad>/<Ad>.fbx`); oyun onu el kemiğine
  kendisi takar. Silah modelin içine gömülü gelirse de olur.
- **Animasyonlar** (FBX içinde, adlar serbest; eşlemeyi `VatBaker.cs` yapar):
  bekleme (döngü), yürüme (döngü, **yerinde**), koşu (döngü, yerinde), saldırı (döngü), ateş/atış (tek sefer,
  varsa), ölüm (tek sefer, ≤ 5 sn). "Yerinde" = karakter ileri kaymıyor; kayıyorsa oyun düzeltmeye çalışır ama
  temiz olmaz.
- **Dışa aktarma (FBX):** Apply Transform açık, Armature → Add Leaf Bones **kapalı**, Bake Animation açık,
  Forward = -Z, Up = Y (Blender varsayılanı Unity'de doğru çıkar).

## 2. Takım rengi maskesi (en önemli kısım)

Savaşta iki taraf aynı modeli kullanabilir; askerleri **kumaş renkleri** ayırır. Oyun, maskede **beyaz** olan
yerleri takım rengine (mavi / kırmızı) boyar, **siyah** yerler modelin kendi renginde kalır. Gri = kısmen.

- **Dosya:** renk dokusunun yanına, aynı adla + `_TeamMask.png`.
  Örnek: `Okcu/Textures/BakedMaterial_baseColor.png` → `Okcu/Textures/BakedMaterial_baseColor_TeamMask.png`
- **Boyut:** 1024×1024, siyah-beyaz (gri tonlamalı PNG).
- **Ne beyaz olsun:** üniforma, kaftan, sarık/börk kumaşı, kuşak, pelerin, at örtüsü, sancak kumaşları.
  Uzaktan bakınca askerin "rengi" sayılan büyük kumaş alanları.
- **Ne siyah kalsın:** ten, saç/sakal, deri (çizme, kemer), metal (zırh, miğfer, silah), ahşap, altın süs.
- Boyanan yerin parlaklığı korunur, sadece rengi değişir: açık kırmızı → açık mavi, koyu bordo → koyu mavi.
  Yani çizgili kumaşın desenleri kaybolmaz.

**Şu anki maskeler otomatik üretildi** (doygun kırmızı ve mavi alanlar = beyaz). Çoğunlukla doğru ama kaba;
elle düzeltilmesi en çok fark yaratacak iş bu. Blender'da yapmak için:

1. Modeli aç, **Texture Paint** moduna geç.
2. Malzemeye yeni bir görüntü ekle (Image → Open → mevcut `_TeamMask.png`), boyanacak görüntü olarak seç.
3. Beyaz fırçayla kumaşları, siyah fırçayla geri kalanı boya. Dikiş yerlerinde (UV adası kenarları) taşma
   sorun değil, ama ten/metal üstüne taşmasın.
4. Image → Save. Aynı adla üzerine yaz.

Unity'de: **Ordu → Modeller → Takım Görselleri (maske + bayrak)**. Var olan maskeye dokunulmaz, sadece bağlanır.
Maskeyi silersen otomatik olan yeniden üretilir.

## 3. Bölük bayrağı

Bayrak şu an düz takım renginde bir bez (direk + dalgalanan kumaş, kod içinde üretiliyor). İleride milletlere
amblem eklenecek: **512×320 PNG**, beyaz zemin üzerine amblem. Beyaz yerler takım rengini alır, amblem kendi
renginde kalır. Hazırlanırsa `Assets/Art/Flags/<Millet>.png` olarak koy.

## 4. Yeni bir birim / millet eklerken

1. FBX'i `Assets/Art/Models/<BirimAdı>/<BirimAdı>.fbx` olarak koy.
2. Programcı `VatBaker.cs`'teki listeye birimi ve klip eşlemesini ekler.
3. **Ordu → Modeller → VAT Pişir (tüm birimler)** — dokular çıkarılır, animasyonlar pişirilir, maske yoksa
   otomatik üretilir.
4. Maskeyi Blender'da düzelt, **Takım Görselleri** menüsünü çalıştır.

Milletler ve birim listesi için: `CLAUDE.md` → "v2 — Fraksiyonlar".

## 5. Topçu (M9)

Oyunda bir **batarya** = 4–6 top + top başına 3–4 nefer. Top kendisi animasyonlu karakter değil, ayrı bir
**sabit model**; neferler normal asker gibi (Mixamo iskeleti, VAT). Gülle, alev ve duman kodda üretilir,
model gerekmez. Oyun tasarımı: `CLAUDE.md` → "M9+ — Topçu".

### 5.1 Dönem (1500–1550) — neye benzemeli
- **Sahra topu**, kuşatma topu değil: tunç (bronz) namlu, iki tekerlekli ahşap kundak, arkada yere değen
  kuyruk (tek kirişli ya da iki yanaklı). Atla/insanla çekilebilecek boyda.
- Osmanlı için örnek: **darbzen** (hafif/orta sahra topu; Çaldıran ve Mohaç'ta zincirli arabalarla birlikte).
  Avrupa karşılıkları: **falkonet** (hafif), **saker/sakre** (orta), **kulverin** (uzun namlu).
- İlk model: **orta boy tek bir top** (darbzen/saker). Milletlere özel çeşitler sonra (v2).
- Süs: namluda kabartma halkalar, ağız ve kuyruk tarafında kalınlaşma, iki yanda muylu (kundağa oturan
  çıkıntı). Osmanlı'da namlu üstünde yazı/tuğra süsü olabilir — uzaktan görünmeyeceği için abartma.

### 5.2 Top modeli (sabit, iskeletsiz)
- **Ölçek:** 1 birim = 1 m, Apply Transform. Namlu boyu **~2–2,5 m**, tekerlek çapı **~1,2–1,4 m**, toplam
  boy (kuyruk dahil) ~4 m. Yer y = 0, **namlu ağzı +Z** yönüne (Unity'de ileri).
- **Parçalar ayrı obje, adları sabit** (oyun bunları ayrı oynatır):
  - `Barrel` — namlu. **Merkez noktası (origin) muylularda**: geri tepme ve yükseliş buradan döner.
  - `Carriage` — kundak + kuyruk. Origin tekerlek aksının ortasında, yerde.
  - `Wheel_L`, `Wheel_R` — tekerlekler. Origin tekerlek merkezinde (dönebilsinler).
- **Poligon:** bütün top **3.000–6.000 üçgen** yeterli. Sahada en çok ~12 top olur (askerlerin binlercesine
  karşı), bu yüzden detay için bütçe rahat: kabartmalar, tekerlek parmakları, demir kasnaklar modellenebilir.
  Üst sınır ~10.000; uzaktan oyun otomatik sadeleştirir (LOD).
- **Doku:** tek doku, **2048** (uzaktan görülen bir nesne için 4096 gereksiz): bronz namlu, ahşap kundak, demir kasnaklar.
- **Takım maskesi:** askerlerdeki gibi `_TeamMask.png`; sadece kundakta boyalı bir şerit ya da küçük
  bir flama beyaz. Namlu ve ahşap siyah kalsın.
- İsteğe bağlı küçük nesneler (ayrı FBX, her biri < 200 üçgen): tokmak/harbi (namlu temizleme sopası),
  barut fıçısı, gülle yığını. Topun yanına konup sahneyi canlandırır.

### 5.3 Topçu neferi (VAT, askerler gibi)
- Bölüm 1'deki asker kurallarının hepsi geçerli (Mixamo iskeleti, 3–5 bin vertex, yerinde animasyon).
  Neferler topun aksine çok sayıda değil (~50) ama diğer askerlerle aynı yoldan (VAT) çizildikleri için
  aynı bütçede kalsınlar.
- Kıyafet: hafif, zırhsız; Osmanlı için **topçu ocağı** neferi (sade kaftan, börk). Silah yok ya da belde kısa kılıç.
- **Klipler** (adlar serbest, eşlemeyi programcı yapar):

| Klip | Ne | Döngü |
|---|---|---|
| Bekleme | topun yanında dururken | evet |
| Yürüme / Koşu | normal | evet (yerinde) |
| **İtme** | topu iterken (Mixamo: "Pushing") | evet (yerinde) |
| **Doldurma** | tokmakla namluya bastırma (öne eğilip itip çekme) | evet |
| **Ateşleme** | fitili (uzun sopadaki ateş) falyaya değdirip geri çekilme | hayır |
| Ölüm | normal | hayır |

  Doldurma ve ateşleme Mixamo'da birebir yoksa tüfekliye yaptığın gibi Blender'da benzer klipten
  türetilebilir. Neferin elindeki **tokmak / fitil sopası** ayrı küçük model olarak da verilebilir
  (el kemiğine kod takar, kılıç ve kargıda olduğu gibi).

### 5.4 İş bölümü: Meshy (Ahmet) → Blender (yardımcı)

**Top:** Meshy işi bitti (`Meshy_AI_Field_Artillery_Cannon_8K_Poly_20261202`: görünüş iyi, 8.165 üçgen).
Blender'da kalanlar: (1) dört parçaya ayır — `Barrel` (origin muylularda), `Carriage`, `Wheel_L`, `Wheel_R`
(origin tekerlek merkezinde); (2) ayağa kaldır — Unity'de yan yatık geliyor, namlu ağzı +Z, Apply Transform;
(3) **~2 kat büyüt** — şu an toplam 1,9 m / tekerlek 0,75 m, hedef ~3,8–4 m / tekerlek 1,3–1,4 m.

**Meshy'de yapılacaklar** (istemler İngilizce; Meshy İngilizceyi daha iyi anlıyor):

1. **Topçu neferi** — en önemlisi.
   - **Stil mevcut askerlerle aynı olmalı** (iri kafalı, sevimli low-poly). En güvenlisi: oyundaki bir askerin
     ekran görüntüsünü **Image to 3D**'ye stil referansı olarak vermek.
   - İstem: *"Ottoman artillery soldier (topçu), early 16th century, plain red kaftan, white felt börk cap,
     leather belt, baggy trousers, short boots, no weapon in hands, stylized low poly game character,
     same style as reference, A-pose"*
   - Ayarlar: hedef poligon **~3.000 üçgen**, simetri açık, doku 2048 (sadece renk dokusu yeter).
   - Sonra her zamanki gibi: Meshy'de rig → **Mixamo** animasyonları: Idle, Walking, Running, Dying,
     **Pushing** (topu itme). Doldurma ve ateşleme klibini yardımcı Blender'da türetir (5.3).
2. **Tokmak** (namlu temizleme/doldurma sopası): *"16th century wooden artillery rammer, long wooden staff
   with cylindrical rammer head on one end and sheepskin sponge on the other, low poly"* — **~300 üçgen**.
3. **Fitil sopası**: *"16th century linstock, wooden staff with forked iron head holding a slow match, low poly"*
   — **~300 üçgen**.
4. (İsteğe bağlı) **Barut fıçısı** ve **gülle yığını** (*"small wooden gunpowder barrel"*, *"pyramid stack of
   iron cannonballs"*) — her biri **~200–300 üçgen**.

Silahlarda yaptığın gibi her biri ayrı FBX; ölçek/yön/parça işlerini yardımcı Blender'da halleder.

**Durum (2 Aralık 2026) — Masaüstü `top` klasörü kontrol edildi:**

| Dosya | Durum | Blender'da yapılacak |
|---|---|---|
| Nefer (`Meshy_AI_ottoman_artillery_rig…All_animation.fbx`) | Stil uyumlu (kırmızı kaftan, beyaz börk). 4.058 vertex / 5.105 üçgen; diğer askerlerden (~1.200) ağır ama bütçe içinde. Boy 1,7 m. Klipler: Idle, Walking, Running, Dying | **Pushing eksik** → Meshy/Mixamo'dan eklenmeli (In Place). Doldurma + Ateşleme türetilecek |
| Tokmak (`wooden_artillery_ramm.glb`) | Şekil iyi, 520 üçgen | Çapraz yatıyor → düz çevir; şu an ~1,35 m, hedef **~2,5–3 m** (namludan uzun) |
| Fitil sopası (`linstock_staff.glb`) | Şekil iyi, 516 üçgen | Dik duruyor; şu an 0,95 m, hedef **~1,3–1,5 m** |
| Barut fıçısı (`gunpowder_barrel.glb`) | İyi, 329 üçgen | 0,95 m → **~0,6 m** |
| Gülle yığını (`cannonball_pyramid_st.glb`) | İyi (tahta altlıklı), 504 üçgen | 0,95 m genişlik → **~0,6–0,7 m** |

- Küçük nesneler **GLB** geldi; Unity GLB'yi doğrudan açmıyor → Blender'da düzeltip **FBX** olarak çıkar
  (doku gömülü ya da yanında PNG). Dokular 2048; bu kadar küçük nesneye 512 yeter, Unity'de düşürülür.
- Nefer FBX'i diğer askerlerle aynı biçimde (cm birimi, Mixamo iskeleti); olduğu gibi kullanılabilir.

### 5.5 Teslim
- `Assets/Art/Models/Top/Top.fbx` (+ dokusu), `Assets/Art/Models/Topcu/Topcu.fbx` (nefer, animasyonlu),
  küçük nesneler `Assets/Art/Models/Props/<Ad>/<Ad>.fbx`.
- Önce **sadece topu** yollamak bile yeter: nefer gelene kadar mevcut piyade modeli kullanılabilir.
