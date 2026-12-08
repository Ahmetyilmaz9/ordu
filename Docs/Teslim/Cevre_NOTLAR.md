# Çevre assetleri — NOTLAR

## Öncelik 1: Zemin dokuları (teslim edildi)

Klasör: `Assets/Art/Environment/Terrain/`

| Doku | İçerik | Kaynak / lisans |
|---|---|---|
| `Zemin_Cimen` | kısa yeşil-sarı çimen, yer yer kuru sap | kendi üretimimiz (prosedürel) |
| `Zemin_KuruOt` | sararmış, yatık kuru ot | kendi üretimimiz (prosedürel) |
| `Zemin_Toprak` | kuru toprak, ince çatlak, küçük taş | kendi üretimimiz (prosedürel) |
| `Zemin_Camur` | ıslak çamur, su birikintisi, toynak/çizme/tekerlek izleri | kendi üretimimiz (prosedürel) |
| `Zemin_Yol` | iki tekerlek izli toprak yol, kenarlarda kuru ot | kendi üretimimiz (prosedürel) |
| `Zemin_Tarla` | sürülmüş tarla, 10 sıra / 4 m, toprak topakları, anız | kendi üretimimiz (prosedürel) |
| `Zemin_Kaya` | kaya plakaları, aralarda toprak, çakıl ve ot, soluk liken | kendi üretimimiz (prosedürel) |
| `Zemin_Kum` | dere kumu, çakıl öbekleri, nemli lekeler | kendi üretimimiz (prosedürel) |

**Kaynak:** Hepsi Blender içinde Python/numpy ile sıfırdan üretildi (`cevre_zemin.py`). Dışarıdan hiçbir doku, foto
ya da model kullanılmadı, lisans sorunu yok; oyunla birlikte serbestçe kullanılabilir.

**Teknik:**
- 2048×2048 PNG, **1 kare = 4×4 m**. Unity Terrain Layer'da *Tile Size = 4 × 4* verin.
- Dört kenar dikişsiz (tüm gürültüler periyodik üretildi). 40×40 m düzlemde 10×10 döşenerek kontrol edildi.
- `_Albedo.png`: sRGB renk. Içinde çok hafif gölge (oyuk karartması) var, ışık yönü yok.
- `_Normal.png`: **OpenGL** (yeşil = +Y). Unity'de Texture Type = *Normal map*. Unity DirectX bekliyorsa
  sorun değil, Unity normal map'i kendisi dönüştürür; elle yeşili çevirmeyin.
- `_Mask.png`: **R = pürüzlülük** (1 = mat), **G = yükseklik** (0–1), B = 0. sRGB kapalı (*Linear*) içe aktarın.
  - Not: URP Terrain'in kendi mask map düzeni farklı (R=metal, G=AO, B=yükseklik, A=pürüzsüzlük). URP Terrain
    Lit kullanılıyorsa bu düzende ayrı bir dosya istenirse kolayca üretebilirim.
- Renkler soluk tutuldu (en doygun %1 piksel bile doygunluk ≤ 0,53, çoğu ≤ 0,40). Kırmızı ya da mavi ton yok.

**Bilinen durumlar:**
- `Zemin_Yol` yönlüdür: tekerlek izleri dokunun **V (dikey) ekseni** boyunca uzanır ve her 4 m'de tekrar eder.
  Geniş alana terrain katmanı olarak boyanırsa paralel çizgiler oluşur. Yol için en iyisi yol boyunca UV'si
  açılmış bir şerit mesh / spline. Terrain'e boyanacaksa yalnızca dar ve Z yönündeki yollara uygun.
- `Zemin_Tarla` da yönlüdür (sıralar V ekseni boyunca).
- `Zemin_Kaya` 40 m yükseklikten bakınca çok hafif bir ızgara tekrarı seçilebiliyor. Terrain'de başka bir
  katmanla karıştırıldığında kaybolur.

**Son kontrol (zemin):** `Kontrol_Zemin_60m_45derece.png`: 50×50 m alanda 8 doku şeridi, her şeritte 1,7 m'lik kırmızı ve
mavi kutu, kamera 60 m yükseklikte 45°. Kutular her zeminde hemen seçiliyor.


---

## Öncelik 2 (ilk kısım): Ot öbekleri, ağaçlar, kayalar (teslim edildi)

**Kaynak:** Hepsi Blender içinde Python ile sıfırdan üretildi (`cevre_ot.py`, `cevre_agac.py`, `cevre_kaya.py`).
Dışarıdan hiçbir model, doku ya da eklenti kullanılmadı, lisans sorunu yok. Sapling eklentisi de kullanılmadı;
ağaçlar kendi yazdığımız dal üreteciyle yapıldı.

Bütün FBX'ler: 1 birim = 1 m, kök rotation 0 / scale 1, origin taban ortasında z = 0, Forward -Z / Up Y.

### 2a. Ot öbekleri: `Assets/Art/Environment/Grass/`
Tek atlas: `Ot_Atlas.png` (1024, alfa kanallı). Her öbek 3-4 kesişen kart, **iki yüzlü geometri** (arka yüzler
ayrı üçgen olarak var, özel iki yüzlü malzeme gerekmez). Normaller yukarı bakar (zeminle aynı ışığı alır).

| Dosya | Boy | Üçgen |
|---|---|---|
| `Ot_KisaCimen` | 0,30 m | 12 |
| `Ot_KarisikOt` (yeşil + kuru) | 0,40 m | 12 |
| `Ot_CicekliSari` | 0,45 m | 12 |
| `Ot_CicekliBeyaz` | 0,45 m | 12 |
| `Ot_UzunKuruOt` | 0,70 m | 16 |
| `Ot_Devedikeni` (soluk mor başlık) | 0,60 m | 16 |
| `Ot_Sazlik` (dere kenarı) | 1,40 m | 16 |
| `Ot_Bugday` (tarla) | 0,85 m | 16 |

**Ahmet için:** malzemede **Alpha Clipping açık** olmalı (eşik ~0,4). Çok yüksekten bakınca çapraz kartlar
yıldız gibi görünebilir; otları kameraya uzaklıkla soldurmak (Terrain Detail ya da LOD/culling mesafesi) iyi olur.

### 2b. Ağaçlar: `Assets/Art/Environment/Trees/<Tür>/`
Her tür için tek atlas `<Tür>_Atlas.png` (2048, alfa): kabuk + 4 yaprak öbeği + 3 biçimin yandan resmi.
Her dosyada `Ad_LOD0`, `Ad_LOD1`, `Ad_LOD2` (boş bir kök nesnenin çocukları).

| Dosya | Boy | Taç genişliği | LOD0 / LOD1 / LOD2 üçgen |
|---|---|---|---|
| `Mese/Mese_A` | 11,0 m | 12,0 m | 3524 / 860 / 8 |
| `Mese/Mese_B` | 13,0 m | 12,7 m | 3560 / 872 / 8 |
| `Mese/Mese_C` | 14,5 m | 15,2 m | 3544 / 868 / 8 |
| `Kavak/Kavak_A` | 16,0 m | 5,3 m | 2792 / 664 / 8 |
| `Kavak/Kavak_B` | 18,0 m | 5,2 m | 2792 / 664 / 8 |
| `Kavak/Kavak_C` | 19,5 m | 5,4 m | 2792 / 664 / 8 |

- Sınırlar: LOD0 ≤ 4000, LOD1 ≤ 1200, LOD2 ≤ 150. Hepsi içinde.
- LOD2 = 2 çapraz kart (iki yüzlü), üzerinde ağacın yandan render'ı. Bu resimde ışık gömülü olduğu için LOD2
  biraz koyu görünebilir; geçiş mesafesi uzak tutulursa fark edilmez.
- Yaprak kartları iki yüzlü; normalleri taç merkezinden dışarı bakar (yumuşak, hacimli ışık için).
- Malzeme: **Alpha Clipping açık**, gövde ve yaprak aynı malzeme. Gövde tabanı z = -0,12 m'den başlar (eğimli
  zeminde boşluk kalmasın); origin z = 0.

### 2d. Kayalar: `Assets/Art/Environment/Rocks/`
Hepsi aynı doku: `Kayalar_Albedo.png` + `Kayalar_Normal.png` (1024, dikişsiz, 1 UV = 2 m, normal OpenGL).
LOD0 / LOD1 / LOD2 = 1280 / 320 / 80 üçgen (sınır 1500 / 400 / 100).

| Dosya | Boyut (G × D × Y) | Not |
|---|---|---|
| `Kaya_01` | 0,30 × 0,17 × 0,22 m | taş |
| `Kaya_02` | 0,60 × 0,35 × 0,37 m | |
| `Kaya_03` | 1,00 × 0,89 × 0,45 m | **yassı** |
| `Kaya_04` | 1,60 × 1,53 × 0,67 m | |
| `Kaya_05` | 2,50 × 2,43 × 0,57 m | **yassı** (yamaçta gömülü durur) |
| `Kaya_06` | 4,00 × 3,89 × 1,57 m | kaya bloğu |

Kayaların alt yüzü düz ve zemin seviyesinin (z = 0) biraz altında, böylece toprağa gömülü görünürler.

**Son kontrol (bitki):** `Kontrol_Bitki_60m_45derece.png`: 50×50 m alan; çimen zemin, dere (kum, sazlık,
kavaklar), buğday tarlası, toprak yol, 5 meşe, 10 kaya, ~1.700 ot öbeği; ortada 1,7 m kırmızı ve mavi kutu,
kamera 60 m / 45°. Kutular hemen seçiliyor. Ayrıca `Kontrol_Bitki_Yakin.png` ve `Kontrol_LOD.png`.

---

## Öncelik 2 (kalan kısım): Söğüt, karaçam, kuru ağaç, çalılar, kütükler (teslim edildi)

**Kaynak:** Hepsi Blender içinde Python ile sıfırdan üretildi (`cevre_agacgen.py` + `cevre_agac2.py`, `cevre_kutuk.py`).
Dışarıdan model, doku ya da eklenti yok, lisans sorunu yok. Kurallar öncekiyle aynı: 1 birim = 1 m, origin taban
ortasında z = 0, Forward -Z / Up Y, LOD'lar `Ad_LOD0/1/2` (boş kök nesnenin çocukları), malzemede **Alpha Clipping açık**.

### Ağaçlar: `Assets/Art/Environment/Trees/<Tür>/`
Her tür kendi 2048 atlasını kullanır (`<Tür>_Atlas.png`: kabuk + yaprak öbekleri + LOD2 yan resimleri).

| Dosya | Boy | Taç genişliği | LOD0 / LOD1 / LOD2 üçgen |
|---|---|---|---|
| `Sogut/Sogut_A` | 8,5 m | 10,4 m | 2732 / 736 / 8 |
| `Sogut/Sogut_B` | 10,0 m | 13,1 m | 2760 / 744 / 8 |
| `Sogut/Sogut_C` | 11,5 m | 14,9 m | 2784 / 752 / 8 |
| `Cam/Cam_A` (karaçam) | 12,5 m | 8,6 m | 2988 / 708 / 8 |
| `Cam/Cam_B` | 15,0 m | 11,3 m | 2992 / 708 / 8 |
| `Cam/Cam_C` | 17,5 m | 11,4 m | 2992 / 708 / 8 |
| `KuruAgac/KuruAgac_A` (yapraksız) | 9,0 m | 7,8 m | 2960 / 552 / 8 |
| `KuruAgac/KuruAgac_B` | 11,0 m | 9,5 m | 2960 / 552 / 8 |

- Söğüt: sarkık dal kartları (aşağı sallanan ince yaprak telleri), en alt uç yerden ≥ 0,3 m yukarıda.
- Karaçam: gövde ağacın tepesine kadar gider, alt 1/3 dalsız; iğne yastıkları yukarı bakan kartlar.
- Kuru ağaç: yalnız dallar, gri kabuk. LOD2 kartı ince dallardan oluştuğu için uzaktan seyrek görünür (doğal).

### 2c. Çalılar: `Assets/Art/Environment/Bushes/`
Ortak atlas `Cali_Atlas.png` (1024). Sınır LOD0 ≤ 1500, LOD1 ≤ 400, LOD2 ≤ 60.

| Dosya | Boy | Genişlik | LOD0 / LOD1 / LOD2 üçgen |
|---|---|---|---|
| `Cali_Bogurtlen` (böğürtlen, kemerli saplar, koyu meyve) | 0,9 m | 1,5 m | 840 / 230 / 8 |
| `Cali_Ardic` (ardıç, dik) | 1,8 m | 1,7 m | 918 / 174 / 8 |
| `Cali_KuruCali` (sararmış seyrek çalı) | 1,2 m | 1,6 m | 1176 / 312 / 8 |

### Kütükler: `Assets/Art/Environment/Trees/Kutuk/`
Küçük obje: LOD yok. Ortak atlas `Kutuk_Atlas.png` (512, alfasız): kabuk + yıllık halka + kıymık lifi.

| Dosya | Boyut (G × D × Y) | Üçgen |
|---|---|---|
| `Kutuk_Kesik` (testere kesiği, yıllık halkalı düz üst) | 0,84 × 0,85 × 0,59 m | 260 |
| `Kutuk_Kirik` (kırık, kıymık uçlu) | 1,14 × 1,04 × 1,31 m | 340 |

Tabanları kök çıkıntılı ve z = -0,06'ya kadar iner (zemine gömülü görünsün).

**Son kontrol:** `Kontrol_Bitki2_60m_45derece.png`: 50×50 m alan; dere kenarında söğütler, sağda karaçam
korusu, 2 kuru ağaç, 26 çalı, 5 kütük, ~1.400 ot; ortada 1,7 m kırmızı ve mavi kutu, kamera 60 m / 45°. Kutular
hemen seçiliyor. Ayrıca `Kontrol_Bitki2_Yakin.png`, `Kontrol_LOD2_Agaclar.png` (her ağaç LOD0/1/2 yan yana),
`Kontrol_LOD2_Calilar.png` (çalılar LOD0/1/2 ve kütükler).

**Bilinen durumlar:**
- Söğüt yukarıdan bakınca dikey tel perdesi gibi görünür (sarkık kartlar). 60 m / 45° bakışta kabul edilebilir.
- Ardıçta birkaç yaprak kartı dal ucunda dışarı taşar; yakından seçilebilir.

**Öncelik 2 tamamlandı.** Sıradaki: Öncelik 3 (ordugâh, araba, enkaz vb.); istenirse.

---

## Öncelik 3: Savaş alanı ve ordugâh (teslim edildi)

**Kaynak:** Hepsi Blender içinde Python ile sıfırdan modellendi ve dokulandı (`cevre_mod.py`, `cevre_doku3.py`,
`cevre_ordugah.py`, `cevre_araba.py`, `cevre_enkaz.py`, `cevre_decal.py`). Dışarıdan model, doku ya da eklenti yok,
lisans sorunu yok. Kurallar aynı: 1 birim = 1 m, origin taban ortasında z = 0, kapı / ön / araba oku **-Y** yönünde,
Forward -Z / Up Y. Renkler beyaz, krem, soluk yeşil, toprak ve gri. **Kırmızı ya da mavi süs yok.**

### 3a. Ordugâh: `Assets/Art/Environment/Camp/`
Çadırlar ve otağ ortak `Cadir_Atlas.png` (1024) kullanır, küçük eşyalar ortak `Esya_Atlas.png` (512).
Bu atlasların alfa kanalı yok; malzemede Alpha Clipping gerekmez.

| Dosya | Boyut (ipler dahil) | Üçgen LOD0 / LOD1 / LOD2 | Not |
|---|---|---|---|
| `Cadir_Kucuk` | Ø 3,2 m gövde, 3,35 m boy | 550 / 183 / 69 | beyaz, sivri, kapı -Y |
| `Cadir_Orta` | Ø 4,4 m, 4,05 m | 550 / 183 / 69 | krem |
| `Cadir_Buyuk` | Ø 6,0 m, 4,95 m | 550 / 183 / 69 | soluk yeşil, koyu yeşil süslü saçak |
| `Otag` | gövde 8 × 6 m, 5,7 m boy | 608 / 434 / 48 | komutan çadırı: saçaklı kalça çatı, alemler, önde gölgelik |
| `Sancak` | direk 6 m (+ alem) | direk 214, bayrak 160 | **bayrak ayrı nesne**, aşağıya bakın |
| `Kazan_Ocak` | 1,55 × 1,55 m | 510 | bakır kazan, taş ocak, odunlar, kül |
| `Sandik` / `Sandik_Kucuk` | 0,95 / 0,6 m | 84 / 84 | demir bantlı |
| `Eyer_Semer_Yigini` | 2,3 × 1,6 m | 634 | 3 eğer + 2 semer |
| `Silah_Sehpasi` | 2,4 m | 238 | dayalı kargılar ve tüfekler |
| `At_Baglama_Diregi` | 3,0 m | 186 | ip halkaları, yerde saman |

- Çadırlarda LOD var (`Ad_LOD0/1/2`). Küçük eşyalarda LOD yok (≤ 800 üçgen).
- Otağın LOD1'i 434 üçgen; %30'un üstünde ama zaten çok düşük.
- **Sancak bayrağı:** `Sancak.fbx` içinde iki nesne var: `Sancak_Direk` ve `Sancak_Bayrak`. Bayrağın kendi malzemesi
  ve kendi dokusu var (`Sancak_Bayrak.png`): açık gri zemin üzerinde beyaz hilal, kıvrım gölgeleri.
  - Kodla takım rengine boyamak için malzeme rengini (Base Color tint) takım rengi yapmak yeterli; doku çarpılınca
    hilal açık tonda kalır.
  - Bayrak iki yüzlü (arka yüzler ayrı üçgen).

### 3b. Tabur cengi arabası: `Assets/Art/Environment/Wagon/` (`Araba_Atlas.png`, 1024)
- `TaburArabasi.fbx`: kök `TaburArabasi` + çocuklar `Body`, `Wheel_FL`, `Wheel_FR`, `Wheel_BL`, `Wheel_BR`.
  - Gövde 4,0 × 1,8 m; yan tahtalar yerden 2,2 m. Yanlarda mazgal yarıkları ve demir köşebentler var.
  - Önde -Y yönünde 2,6 m'lik çekme oku var. Dört köşede zincir kancası ve sarkan zincir var.
  - **Tekerleklerin origin'i kendi poyrasında**, dönme ekseni yan eksen (Blender X). Kodla döndürülebilir.
  - Üçgen: Body 1152, her tekerlek 424, toplam 2848.
- `TaburArabasi_Devrik.fbx`: tek mesh (enkaz). Araba sol yanına devrilmiş, iki tekerleği havada, bir tekerlek
  kopup yanına düşmüş. 2424 üçgen.
- LOD yok (araç, ayrı parçalı). Gerekirse ayrı LOD çıkarabilirim.

### 3c. Savaş enkazı: `Assets/Art/Environment/Debris/` (`Esya_Atlas.png`, 512; ordugâhtaki ile aynı dosya)

| Dosya | Boyut | Üçgen |
|---|---|---|
| `Kirik_Kargi` (iki parça, kıymık uçlu) | 3,4 m | 74 |
| `Mizrak_Yerde` | 2,8 m | 50 |
| `Kalkan_Yerde` (yuvarlak, deri + pirinç göbek, eğik duruyor) | Ø 0,65 m | 264 |
| `Migfer_Yerde` (sivri, siperlikli, yan yatmış) | 0,45 m | 216 |
| `Kirik_Ok_Demeti` | 0,85 m | 202 |
| `Gulle_Yerde` (3 gülle, yarı gömülü) | 0,8 m | 360 |
| `Kirik_Tekerlek` (eksik parmak ve jant, yanında kopuk parça) | 1,9 m | 268 |
| `Devrik_Fici` | 1,0 m | 280 |
| `Gomulu_Namlu` (tunç top namlusu, %35'i toprak altında) | 2,0 m | 452 |
| `Ok_Obegi` (toprağa saplanmış 7 ok) | 0,7 m | 133 |

### 3d. Zemin izleri (decal): `Assets/Art/Environment/Decals/`
Her biri 1024×1024 **alfa kanallı PNG** ve aynı adlı düz kare FBX (z = 0,02 m, normal yukarı).
Unity'de iki yol var:
- (a) Kareyi zemine koyup malzemede Alpha Clipping ya da Transparent kullanmak.
- (b) PNG'yi URP **Decal Projector** malzemesinde Base Map olarak kullanmak. Eğimli zemin için daha iyi.

| Dosya | Kare boyu | Not |
|---|---|---|
| `Iz_GulleCukuru` | 3 m | yanık merkez, savrulmuş toprak ışınları, topaklar |
| `Iz_AtNaliAyak` | 2 m | nal izleri + çizme izleri şeridi; **V yönünde dikişsiz**, art arda dizilir |
| `Iz_Tekerlek` | 2,5 m | iki tekerlek izi (~1,75 m aralık); **V yönünde dikişsiz** |
| `Iz_EzikOt` | 3 m | yatmış sarımsı ot lekesi |
| `Iz_Kul` | 2 m | ocak yeri: kül, kömür parçaları, yanık halka |

Üst üste binen kareler z-fighting yapabilir; dizerken birbirine değmeyecek aralık bırakın (ya da projector kullanın).

**Son kontrol:** `Kontrol_Savas_60m_45derece.png`: 50×50 m alan.
- Arkada ordugâh: otağ, 2 sancak, 10 çadır, kazanlar, eşyalar.
- Ortada çamur şerit ve iki sıra zincirli tabur arabası, bir devrik araba.
- Önde enkaz, gülle çukurları, tekerlek ve nal izleri, ot.
- Ortada 1,7 m kırmızı ve mavi kutu, kamera 60 m / 45°.

Kutular hemen seçiliyor; çadırlar beyaz-krem olsa da askerlerden parlak değil. Ayrıca `Kontrol_Camp_Yakin.png`,
`Kontrol_Debris_Yakin.png` ve tek tek parçalar için `Onizleme_Camp.png`, `Onizleme_Wagon.png`, `Onizleme_Debris.png`,
`Onizleme_Decals.png`.

**Bilinen durumlar:**
- Gömülü namlu yakından bakınca biraz kütük gibi görünebilir (mat tunç). 60 m'den sorun yok.
- At nalı ve ayak izleri 60 m'den pek seçilmiyor (gerçek boyutlu); yakın kamerada görünür.

**Öncelik 3 tamamlandı.**

> **Klasör adı düzeltmesi (Öncelik 4 ile birlikte):** Öncelik 3 ilk teslimde `Ordugah/`, `Araba/`, `Enkaz/` klasörleriyle ve `Tabur_Arabasi` adıyla gitmişti. Dokümana uysun diye bunlar `Camp/`, `Wagon/`, `Debris/` ve `TaburArabasi.fbx` / `TaburArabasi_Devrik.fbx` (kök nesne `TaburArabasi`) olarak değiştirildi. Eski klasörler projede varsa silin, bu paketteki yenileri kullanın. İçerik aynı.

---

## Öncelik 4: Köy ve yapılar (teslim edildi)

**Kaynak:** Hepsi Blender içinde Python ile sıfırdan modellendi ve dokulandı (`cevre_koy_doku.py`, `cevre_koy_lib.py`,
`cevre_koy_ev.py`, `cevre_koy_yapi.py`, `cevre_koy_kopru.py`). Dışarıdan model, doku ya da eklenti yok, lisans sorunu yok.
Kurallar aynı: 1 birim = 1 m, origin taban ortasında z = 0, kapı / ön **-Y** yönünde, Forward -Z / Up Y.
Renkler kireç beyazı, okr, kerpiç, gri taş, soluk kiremit, eski ahşap. **Doygun kırmızı ya da mavi yok.**

Klasör: `Assets/Art/Environment/Village/`. İki doku var:
- `Koy_Atlas.png` (2048): sıva, kerpiç, taş, saz, kiremit, şindıra, tahta, kiriş, is, pencere, kapı vb. bölgeleri.
  Binaların hepsi bunu kullanır. Alfa yok.
- `Tas_Orgu.png` (1024): **dikişsiz** taş örgü. Taş köprüler ve taş duvar bunu kullanır; UV metrik (1 UV = 2 m),
  o yüzden duvar ne kadar uzarsa uzasın doku aynı ölçekte kalır. Malzemede Wrap Mode = Repeat olmalı (varsayılan).

Binalarda LOD var (`Ad_LOD0/1/2`); modüler parçalarda LOD yok. Bütün binalar 5000 / 1500 / 300 sınırının çok altında.

### 4a. Evler

| Dosya | Boyut (saçak dahil) | Üçgen LOD0 / LOD1 / LOD2 | Not |
|---|---|---|---|
| `Ev_Kerpic_Saz` | 9,3 × 7,3 × 6,5 m (gövde 6 × 8) | 194 / 94 / 18 | beyaz badanalı, saz kalça çatı, önde sundurma |
| `Ev_Ahsap_Kiremit` | 8,8 × 7,0 × 6,2 m | 478 / 164 / 26 | taş temel, okr dolgulu ahşap çatkı, kiremit beşik çatı, baca |
| `Ev_Kerpic_Kiremit` | 10,7 × 8,2 × 4,6 m | 142 / 62 / 28 | kerpiç, basık kiremit kalça çatı, yanda ahşap sundurma (odunluk) |
| `Ev_Yikik` | 9,7 × 6,1 × 3,8 m | 582 / 464 / 120 | **yanık / yıkık ev**: çatı çökmüş, isli duvarlar düzensiz kırık, içeride yanık kirişler ve moloz |

### 4b. Köy yapıları

| Dosya | Boyut | Üçgen LOD0 / LOD1 / LOD2 | Not |
|---|---|---|---|
| `Ahir` | 11,7 × 8,0 × 6,9 m | 146 / 66 / 22 | ahşap ahır / samanlık, büyük kapı, üstte samanlık kapağı |
| `Saman_Yigini_Kucuk` | Ø 2,6 m, 3,6 m | 248 / 102 / 36 | ortada sırık |
| `Saman_Yigini_Buyuk` | Ø 4,0 m, 5,1 m | 248 / 102 / 36 | |
| `Kuyu` | 2,6 × 2,1 × 2,8 m | 234 / 148 / 110 | taş bilezik, çatılı makara, kova |
| `Yel_Degirmeni` | gövde Ø ~5 m, 15 m (kanatlar dahil) | 320 / 176 / 94 | beyaz taş gövde, şindıra külah. **Kanatlar sabit** (gövdeyle tek mesh) |
| `Kilise` | 7,9 × 19,2 m, kule 18,7 m | 188 / 140 / 76 | küçük köy kilisesi: beyaz sıva, apsis, çan kulesi + sivri külah. Giriş -Y |
| `Mescit` | 10,7 × 11,6 m, minare 15,7 m | 390 / 292 / 126 | 8 × 8 m taş mescit, kiremit kalça çatı, önde revak, taş minare + şerefe |

### 4c. Köprüler
Köprüler **Y ekseni boyunca** uzanır; origin köprünün ortasında, z = 0 **kıyı seviyesi**. Dere yatağı z = -1,6 m
varsayıldı. Araziye otururken iki ucu kıyıya, ortası dereye gelecek şekilde konur.

| Dosya | Boyut | Üçgen LOD0 / LOD1 / LOD2 | Not |
|---|---|---|---|
| `Kopru_Ahsap` | 3,8 × 14 m | 460 / 316 / 96 | tahta döşeme (üst yüz z = 0,55), iki uçta rampa, korkuluk, kazıklar -2,2'ye kadar |
| `Kopru_Tas_Tek` | 4,0 × 16 m | 516 / 276 / 76 | tek kemer, `Tas_Orgu` |
| `Kopru_Tas_Cift` | 4,0 × 20 m | 684 / 376 / 124 | iki kemer, ortada ayak, `Tas_Orgu` |

### 4d. Modüler çit ve duvar
**Origin parçanın bir ucunda** (x = 0), parça **+X yönünde 3 m** uzanır. Parçaları 3 m arayla dizince boşluk kalmaz;
köşe için 90° döndürmek yeterli.

| Dosya | Boyut | Üçgen | Not |
|---|---|---|---|
| `Cit_Ahsap` | 3,0 × 0,2 × 1,4 m | 48 | iki direk arası üç yatay kol |
| `Cit_Ahsap_Kirik` | 3,0 m | 72 | kolu kırık, biri yere düşmüş, direk eğik |
| `Cit_Ahsap_Direk` | 1,4 m | 12 | sıranın son ucunu kapatmak için tek direk |
| `Duvar_Tas` | 3,0 × 0,7 × 1,1 m | 40 | kuru taş duvar; iki ucu düz kesik, art arda dikişsiz |
| `Duvar_Tas_Yikik` | 3,0 m | 148 | ortası yıkılmış, önünde dağılmış taşlar |

### Son kontrol
`Kontrol_Koy_60m_45derece.png`: 50×50 m köy.
- Ortada kuzey-güney toprak yol, önde dere; yol dereyi ahşap köprüyle, batıda taş köprü geçiyor.
- Yolun iki yanında evler (kapılar yola bakıyor) ve yıkık ev.
- Arkada kilise ve mescit, batıda yel değirmeni, doğuda ahır, saman yığınları, çit ve taş duvar.
- Yolun ortasında 1,7 m kırmızı ve mavi kutu, kamera 60 m / 45°.

Kutular kolayca seçiliyor; beyaz badanalı duvarlar askerlerden parlak değil. Yakın görünümler: `Kontrol_Koy_Yakin.png`,
`Kontrol_Koy_Yakin2.png`. Tek tek parçalar: `Onizleme_Koy_*.png`.

**Bilinen durumlar:**
- Yel değirmeni kanatları sabit. Döndürmek gerekirse kanatları ayrı nesne yapabilirim.
- Ahırın samanlık kapağı düz koyu bir yüzey (içi modellenmedi).
- Yıkık evin LOD1'i 464 üçgen (%80); moloz ve kirişler çok küçük olduğu için fazla inmiyor, yine de çok düşük.
- Unity'de denenmedi (Blender'dan render ile kontrol edildi).

**Öncelik 4 tamamlandı.** Sıradaki: Öncelik 5 (HDRI gökyüzü, duman/toz flipbook); istenirse.

---

## Öncelik 5: Gökyüzü ve atmosfer (teslim edildi)

**Kaynak:** Dokümanda Poly Haven önerilmiş ama kararımız her şeyi kendimiz yapmaktı, o yüzden HDRI'lar da indirilmedi,
**Blender'da üretildi** (`cevre_gok.py`, `cevre_duman.py`):
- Gökyüzü Cycles'ın fiziksel gök modeliyle (Sky Texture, Multiple Scattering) 360° equirect olarak render edildi.
- Bulutlar, pus/sis ve ufkun altındaki uzak arazi numpy ile eklendi.
- Lisans sorunu yok.

Klasör: `Assets/Art/Environment/Sky/`

### 5a. HDRI gökyüzü (4096 × 2048, 32-bit float **.exr**, lineer)

| Dosya | Güneş yüksekliği | Güneşin görüntüdeki yatay yeri (u) | Önerilen Skybox Exposure | Not |
|---|---|---|---|---|
| `Gok_Yaz_OgledenSonra.exr` | 36° | 0,333 | ~0,25 | açık mavi gök, dağınık kümülüs bulutlar |
| `Gok_Sisli_Sabah.exr` | 7° | 0,292 | ~0,5 | soluk, puslu; ufuk sisle kaybolur, güneş çevresinde yaygın parlama |
| `Gok_Gun_Batimi.exr` | 0,7° | 0,236 | ~1,5 | ufukta turuncu-sarı güneş, pembe-turuncu bulutlar |

- **Neden 32 bit:** Güneş diski çok parlak (yaz HDRI'sında ~2,6 milyon). Half float (16 bit) en fazla 65504 tutar,
  güneş taşardı. Dosyalar ~70 MB. Unity içeri alırken zaten sıkıştırır (BC6H).
- **Unity'de içeri alma:**
  - Texture Shape = **Cube**, Mapping = **Latitude-Longitude Layout**.
  - Malzeme `Skybox/Cubemap`; Lighting > Environment > Skybox Material.
- **Güneş ile Directional Light'ı hizalamak:**
  - Light'ın X rotasyonu = tablodaki güneş yüksekliği.
  - Y rotasyonunu ya da skybox malzemesindeki Rotation'ı, ışığın geldiği yön gökteki parlak güneş lekesine
    denk gelene kadar çevirin.
- **Ambient:**
  - Güneş HDRI'nın içinde de olduğu için Environment Lighting = Skybox kullanılınca ambient biraz sıcak ve parlak olabilir.
    Intensity Multiplier'ı ~0,6–0,8'e çekin.
  - İstenirse güneşi silinmiş (yalnız gök) sürümler de çıkarabilirim.
- Ufkun altı: 12 m yükseklikten görülen uzak tarla/bozkır, ufka doğru pusla karışıyor. Arazi zaten üstünü örteceği için
  çoğunlukla sadece ışığa katkı veriyor.

### 5b. Duman ve toz kare animasyonu (4×4, 1024 × 1024, alfa kanallı PNG)

| Dosya | Renk | Kullanım |
|---|---|---|
| `Duman_Flipbook_4x4.png` | beyazımsı gri | tüfek ve top dumanı. İlk 2 karede namlu ağzına yakın hafif sıcak ton |
| `Toz_Flipbook_4x4.png` | soluk toprak bej | at, araba, gülle tozu; daha basık ve yayvan |

- 16 kare; sıra sol üstten sağa, sonra alt satır (Unity **Texture Sheet Animation**: Tiles 4 × 4, varsayılan sıra).
- Bir döngü = bir puf: küçük ve yoğun doğar, büyür, hafifçe yükselir, seyrelip kaybolur. Döngü yapmaz; parçacık
  ömrü boyunca bir kez oynatın (Start Lifetime ~2–4 s tüfek, ~5–8 s top).
- Alfa düz (premultiplied değil). Alfa sıfır olan yerlerde renk ortalama duman rengiyle dolduruldu, kenarda siyah hale olmaz.
- Her karenin kenarında ~18 px boş (alfa 0) pay var; komşu kareden taşma olmaz.
- URP malzeme: `Universal Render Pipeline/Particles/Lit` (ya da Unlit), Surface = Transparent, Blending = Alpha.

### Son kontrol
Köy sahnesi (öncelik 4'teki 50×50 m alan) üç HDRI ile ayrı ayrı aydınlatıldı:
- Lamba kapalı, ışık tamamen HDRI'dan geliyor (Cycles).
- Yola tüfek dumanı sırası ve iki büyük top dumanı, köprü başına toz sprite'ları kondu.
- Her gök için iki görüntü: 60 m / 45° (`Kontrol_Gok_*_60m.png`) ve gökyüzünün göründüğü alçak açı (`Kontrol_Gok_*_Ufuk.png`).
- Ortada 1,7 m kırmızı ve mavi kutu.

Ayrıca gökyüzü önizlemeleri `Onizleme_Gok_*.png`, atlasların önizlemesi `Onizleme_Duman.png` ve `Onizleme_Toz.png`
(sol yarı çimen zemin, sağ yarı dama arka plan üzerinde).
