# Diğer milletlerin birlikleri: yapılacaklar

> **Güncel durum ve eksikler (10 Aralık 2026):** `Docs/Yardimci_Gorevler_Eksikler.md`. Bu dosyadaki kurallar geçerli;
> görev tablolarının bir kısmı tamamlandı.

> **Kime:** Ahmet (Meshy) ve Blender'da çalışan yardımcı (ve onun Claude'u).
> **Oyun:** "Ordu", 1500–1550 yılları arasında geçen sahra savaşı RTS'i. Unity 6, URP. Askerler VAT ile
> çiziliyor. Model kuralları `Docs/Modelci_Rehberi.md` dosyasında (Bölüm 1–4). Bu not, yeni milletler için
> **somut iş listesi**. Milletlerin tasarımı ve birim rolleri `CLAUDE.md` → "v2 — Fraksiyonlar" bölümünde.
> **Neden şimdi:** Millet sistemi v1 bittikten sonra kodlanacak. Kod tarafı hazır olunca modeller de hazır
> olursa her millet birkaç günde eklenebilir. Şu anki VAT hattı yeni birimleri zaten kabul ediyor.

**İş bölümü:** Ahmet Meshy'de modeli üretir, Meshy'de rig'ler ve Mixamo'dan temel klipleri alır. Yardımcı
Blender'da ölçek ve yönü düzeltir, takım maskesini boyar, silahları ayırır ve eksik klipleri türetir. Bu düzen
topçuda işe yaradı.

---

## Durum (8 Aralık 2026 kontrolü): önce bunu oku

Ahmet'in Meshy'den çıkardığı 13 piyade modeli geldi (`Desktop\görevler`, Mixamo "All animation" zip'leri). Unity'de
ölçüldü. Hepsinde Mixamo iskeleti var ve leaf bone yok. Ayaklar zeminde, boy ~1,8 m, silah gömülü değil, renk
dokusu 2048. **Blender işi henüz yapılmadı:** takım maskesi, eksik klipler, adlandırma ve NOTLAR.md eksik.

| Millet | Model (zip adı) | Üçgen | Not |
|---|---|---|---|
| Osmanlı | ottoman_azap_infantry | 3.000 | Idle, Dead ve kılıç saldırısı klipleri de içinde. **Kaftan kırmızı, maskede beyaz boya** |
| Habsburg | Landsknecht | 3.000 | **Bere kırmızı-beyaz, maskede beyaz boya** |
| Habsburg | doppelsoldner | 3.000 | |
| Habsburg | habsburg_crossbowman | 3.000 | |
| Habsburg | spanish_arquebusier | 3.000 | |
| Fransa | french_aventurier_soldier | 3.000 | |
| Fransa | swiss_pikeman | 3.207 | |
| Fransa | french_crossbowman | 3.137 | |
| Fransa | gascon_soldier | **8.192** | bütçenin üstünde, şimdilik kalsın (aşağıya bak) |
| İngiltere | billman_soldier | 3.000 | |
| İngiltere | english_pikeman_3k / English_Pikeman | 3.000 | iki sürüm var, birini seçin |
| İngiltere | Tudor_Archer | **5.874** | bütçenin üstünde, şimdilik kalsın (aşağıya bak) |

**Henüz yok:** Akıncı, Habsburg ağır süvarisi ve komutanı, Gendarme, Argoulet, Demi-lancer ve Border reiver
(**bütün süvariler**).

**Karar:** Bütçeyi aşan modeller (Gaskon, Tudor okçu) şimdilik olduğu gibi kullanılır. Oyun içinde performans
ölçülür, gerekirse sonra sadeleştirilir.

**Bilinen sorun:** Billman, iki kargılı, aventurier ve iki arbaletçi aynı gri miğferi taşıyor. Uzaktan bunları
ancak silah ayırt ettirecek, o yüzden silahlar belirgin olsun.

### Piyadelere klip ekleme (Blender)

- **Kemik adlarına dokunma.** Hepsi `mixamorig:Hips` … `mixamorig:RightToeBase` adlarını kullanıyor. Bir ad
  değişirse klipler o modelde çalışmaz. Bazı modellerde (Azap, Landsknecht, Billman) Spine2 kemiğine ağırlık
  verilmemiş; bu sorun değil.
- **Klipleri tek bir referans model üzerinde yap** (öneri: Landsknecht) ve **her set için ayrı bir FBX** ver
  (`Klipler_<Set>.fbx`). Hepsi aynı iskeleti kullandığı için oyun klipleri diğer modellere kendisi aktarır. 12
  modelin her birine ayrı ayrı animasyon gömmeye gerek yok.
- **Klipler yerinde olsun** (kalça ileri kaymasın).
- **Her birimde şunlar olmalı:** Idle, Walking, Running, Dying ve birimin saldırı klibi. Şu an Azap dışındaki
  modellerde yalnızca Walking ve Running var. Azap'taki Idle ve Dead olduğu gibi kullanılabilir.
- **Modeli teslim ederken** animasyonsuz da olabilir (yalnızca mesh, iskelet ve A-pose). Klipler ayrı FBX'ten
  gelir. Şu an her FBX'e animasyon gömülü olduğu için dosyalar 30–36 MB.

### Süvariler (iskelet ve animasyon Blender'da)

- At ve binici **Sipahi modelindeki gibi tek bir birleşik model** olsun: aynı iskelet düzeni, aynı ölçek. Mevcut
  süvari klipleri ve VAT hattı o zaman doğrudan çalışır. Sipahi FBX'ini referans olarak aç.
- Bütçe: at ve binici birlikte **~5.000 üçgen** (Sipahi 2.500).
- Klipler: Idle, Walking, Running (dörtnala), saldırı, Dying. Gendarme, ağır süvari ve demi-lancer için
  **mızrak şarjı** klibi gerekiyor (Görev 0).
- Kumaş ve at örtüsü takım maskesinde beyaz olsun.

### Oyuna bağlananlar ve yeni ihtiyaçlar (9 Aralık 2026)

Osmanlı ve Habsburg piyadeleri oyunda. Arbalet ve iki elli kılıç klipleri, el bağlama tablosuyla birlikte doğru
çalışıyor. Şunlar eksik:
- **Arkebüz (tüfek) silahı:** `Weapons/Arkebuz/Arkebuz.fbx`. Kurallar diğer silahlarla aynı: dikey, uç (namlu) +Z,
  origin sağ elin tuttuğu yer (tetik/kabza), ~1,3 m, ~300 üçgen. Şu an oyunda kodla yapılmış geçici bir kutu tüfek var.
  İspanyol, Gaskon ve İngiliz arkebüzcüleri bunu kullanacak.
- **Habsburg ağır süvarisi** (at + binici, `Cavalry_Rig`): şimdilik sipahi modeli kullanılıyor.
- *(sonra)* Habsburg komutanı ve topçu neferi (Landsknecht gövdesi): şimdilik Osmanlı modelleri kullanılıyor.

### Her teslimde

- Takım maskesini elle boya (`<Ad>_TeamMask.png`). Kumaş beyaz; ten, metal, deri ve ahşap siyah.
- Dosyaları `<Millet>_<Birim>` diye adlandır (örnek: `Habsburg_Landsknecht`). Teslim düzeni aşağıdaki "Teslim"
  bölümünde.
- Kısa bir NOTLAR.md ekle: üçgen sayısı, boy, içerdiği klipler, sorunlar.

---

## Temel ilke: milleti siluet gösterir, renk değil

Oyunda kumaş renkleri **takım rengine** (kırmızı ya da mavi) boyanıyor. Aynı millet kendisine karşı da
oynanabildiği için bu böyle kalacak. Bu yüzden bir Landsknecht ile bir yeniçeriyi oyuncu **renkten değil,
biçimden** ayıracak. Yüksekten bakan kamerada bile seçilebilecek üç şey kullanılmalı:

1. **Başlık:** sarık ya da börk, tüylü bere, morion miğferi, kapalı miğfer, sallet, kürk kalpak.
2. **Silah:** kargı, iki elli kılıç, teber, arbalet, uzun yay.
3. **Gövde hacmi:** kabarık yırtmaçlı kollar (Landsknecht), tam zırh (gendarme), sade kaftan (azap).

Her modelde bu üçünden en az biri, uzaktan bakınca mevcut birimlerden açıkça farklı olsun.

---

## Her modelde geçerli kurallar (kısa hali)

- **Stil:** Mevcut askerlerle aynı: iri kafalı, sevimli, low-poly. Meshy'de **Image to 3D** kullan ve stil
  referansı olarak oyundaki bir askerin ekran görüntüsünü ver.
- **Boyut ve yön:** Boy ≈ 1,75 m, ayaklar z = 0'da. **A-pose** ver. Yüz Blender'da -Y yönüne baksın.
- **Bütçe:** **≤ 3.000 üçgen** (silahsız), doku 2048, yalnızca renk dokusu yeterli. Mevcut askerler ~1.200,
  topçu neferi 5.100 üçgen; o fazla oldu.
- **İskelet:** Mixamo. Kemik adları `mixamorig:` ile başlasın, leaf bone olmasın.
- **Silah modele gömülmesin.** Silahlar ayrı FBX olarak verilsin (`Assets/Art/Models/Weapons/<Ad>/<Ad>.fbx`).
  Oyun silahı el kemiğine kendisi takar. Böylece **aynı gövde + farklı silah = farklı birim** olur. Örneğin
  Landsknecht kılıçlı ve Landsknecht kargılı tek bir modelden çıkar.
- **Takım maskesi:** Kumaş = beyaz; ten, metal, deri ve ahşap = siyah (Rehber Bölüm 2). Yeni modellerde
  maskeyi otomatiğe bırakma, **elle boya**. Landsknecht'in kabarık kolları gibi büyük kumaş alanları beyaz
  olsun ki takım rengi uzaktan okunsun.
- **Kıyafette doygun kırmızı ya da mavi olmasın** (otomatik maske bunları kumaş sanır). Kumaşı açık gri ya da
  krem boya; takım rengini oyun verir.
- **FBX ayarları:** Apply Transform açık, Forward -Z, Up Y, Add Leaf Bones kapalı, Bake Animation açık.

---

## Görev 0: Ortak klip kütüphanesi (bir kez yapılır, bütün milletler kullanır)

Bütün modeller aynı Mixamo iskeletini kullandığı için **bir klip bir kez yapılır, her millette kullanılır**.
Elimizde şunlar zaten var: kılıç saldırısı, kargı saldırısı, yay, tüfek nişan ve ateş, süvari, topçu klipleri.
Eksik olanlar, ihtiyaç sırasıyla:

| Klip seti | Klipler | Hangi birimler kullanacak |
|---|---|---|
| **İki elli kılıç** | bekleme (kılıç omuzda), saldırı döngüsü (geniş yatay savuruş) | Doppelsöldner, İsviçreli teberli (yaklaşık) |
| **Arbalet** | nişan ve ateş (tek sefer), **doldurma** (~4 sn: ayağını üzengiye koyup kirişi çeker) | Habsburg, Fransa ve Venedik arbaletçileri |
| **Teber** | saldırı döngüsü (yukarıdan indirme + itme) | İngiliz billman, İsviçreli teberli |
| **Mızrak şarjı (atlı)** | binici kargıyı koltuk altında tutarak yürüyüş ve koşu, çarpışma vuruşu | Gendarme, Habsburg ağır süvarisi, demi-lancer |
| **Uzun yay** | mevcut yay klibi olabilir; mümkünse daha dik çekiş ve yüksek atış | İngiliz okçu |
| *(sonra)* **Atlı okçu** | koşarken yana dönüp ok atma | Memlük, Kırım, Moskova (aday milletler) |

**Kurallar:** Klipler yerinde olacak (kalça ileri kaymaz). Klipleri **tek bir referans modelin** üzerinde yap ve
her set için ayrı bir FBX ver (`Klipler_IkiElliKilic.fbx` gibi). Oyun klipleri başka modellere kendisi aktarır.
Elleri silahı tutuyormuş gibi kapalı tut; önizleme için silahı geçici olarak ele bağlayabilirsin ama dışa
aktarmadan önce sil.

---

## Görev 1: Osmanlı'yı tamamla (en kolay ve en kısa iş, önce bu)

Mevcut birimler Osmanlı olacak. Eksik üç model var:

| Birim | Görünüş | Silah | Meshy istemi (İngilizce) |
|---|---|---|---|
| **Azap** (hat piyadesi) | zırhsız, sade kısa kaftan, basit külah ya da keçe başlık, yalın ayak ya da çarık | kılıç ve küçük yuvarlak kalkan (mevcut) | *"Ottoman azap infantry, early 16th century, simple short kaftan, plain felt cap, sash, sandals, no armor, poor militia look, stylized low poly game character, same style as reference, A-pose, no weapon"* |
| **Azap mızraklı** | **aynı Azap modeli** | mızrak (mevcut kargıdan kısa, ~3 m) | yeni model gerekmez, sadece silah |
| **Akıncı** (hafif süvari, imza) | kürk kalpak, kısa kaftan, kurt postu ya da kürk pelerin, zırhsız; hafif, küçük at | yay + kılıç | *"Ottoman akinci light cavalry raider, fur kalpak hat, short kaftan, fur cape, no armor, riding a small light horse, stylized low poly, same style as reference"* |

Akıncının at yapısı **Sipahi modelindeki gibi** olsun (at ve binici aynı şekilde birleşik). Mevcut süvari
klipleri kullanılır.

---

## Görev 2: Habsburg (ikinci millet, Osmanlı'nın en net zıddı)

| Birim (rol) | Siluet işareti | Silah | Meshy istemi |
|---|---|---|---|
| **Landsknecht** (hat piyadesi + kargılı, iki birim **tek model**) | çok kabarık, yırtmaçlı kol ve pantolon, tüylü geniş bere | katzbalger kılıcı / uzun kargı (~5 m) | *"German landsknecht mercenary 1520, puffed and slashed sleeves and trousers, wide feathered beret, breastplate, stylized low poly game character, same style as reference, A-pose, no weapon"* |
| **Doppelsöldner** (imza) | Landsknecht + daha çok zırh (göğüs, omuz, kol), büyük tüy | iki elli kılıç (zweihänder, ~1,7 m) | aynı istem + *"heavier armor, pauldrons, large plume"* |
| **Arbaletçi** (sürekli atıcı) | kapalı yüzsüz miğfer (kettle hat), dolgulu ceket, belde sadak | arbalet | *"16th century crossbowman, kettle hat helmet, padded gambeson, quiver of bolts on belt, stylized low poly, A-pose, no weapon"* |
| **İspanyol arkebüzcü** (salvo atıcısı) | **morion** miğferi (tepeli, kenarları kalkık) | arkebüz (mevcut tüfek) | *"Spanish arquebusier 1525, morion helmet, doublet, bandolier, stylized low poly, A-pose, no weapon"* |
| **Ağır süvari** (süvari) | tam plaka zırh, kapalı miğfer; at zırhlı (barding) | mızrak (~3,5 m) + kılıç | *"Habsburg men-at-arms heavy cavalry 1520, full plate armor, closed helmet with plume, armored horse with barding, stylized low poly"* |
| **Topçu neferi** | Landsknecht gövdesi olabilir (tüysüz bere) | mevcut tokmak ve fitil | yeni model gerekmeyebilir |
| **Komutan** | süslü zırh, büyük tüy, pelerin | kılıç | *"Habsburg commander general 1525, ornate plate armor, cape, large plume, on horseback, stylized low poly"* |

**Yeni silahlar:** katzbalger, zweihänder, arbalet, uzun kargı (~5 m, Landsknecht kargısı Osmanlı'nınkinden
uzun olsun), süvari mızrağı. Hepsi ~300 üçgen, dikey, origin tutma noktasında.

---

## Görev 3: Fransa

| Birim | Siluet işareti | Silah | Not |
|---|---|---|---|
| **Aventurier** (hat piyadesi) | sade, düzensiz kıyafet, basit miğfer | kılıç / kısa mızrak | ucuz görünsün |
| **İsviçreli kargılı** | Landsknecht'e benzer ama daha sade, yırtmaç az, düz bere ve göğüste haç işareti **olmasın** (renk sorunu) | uzun kargı | Landsknecht modelinden türetilebilir |
| **Arbaletçi** | Habsburg arbaletçisi kullanılabilir, sadece başlık değişsin | arbalet | |
| **Gaskon arkebüzcü** | bere, hafif ceket | arkebüz | |
| **Gendarme** (imza süvari) | oyundaki en ağır görünüş: tam zırh, büyük tüy demeti, at örtüsü yere kadar | mızrak | at örtüsü kumaş = takım rengi (maskede beyaz) |
| **Argoulet** (hafif süvari) | hafif zırh, açık miğfer | kısa tüfek ya da kılıç | |

## Görev 4: İngiltere

| Birim | Siluet işareti | Silah | Not |
|---|---|---|---|
| **Billman** (hat piyadesi, imza) | sallet miğferi, brigandin yelek | **teber (bill)** | teber klibi gerekir |
| **Kargılı** | billman gövdesi | kargı | yeni model gerekmez |
| **Uzun yay okçusu** (imza) | başlıksız ya da bez başlık, kısa ceket, kalçada büyük ok torbası | **uzun yay (~1,9 m)** | |
| **Arkebüzcü** | billman gövdesi olabilir | arkebüz | |
| **Demi-lancer** | yarım zırh, açık miğfer | mızrak | |
| **Border reiver** (hafif süvari) | çelik başlık (steel bonnet), dolgulu ceket, küçük at | kılıç + kısa mızrak | |

---

## Bayrak amblemleri (her millet için bir tane)

Boyut **512×320 PNG**, beyaz zemin üzerine amblem. Beyaz yerler takım rengini alır, amblem kendi renginde kalır.
**Amblem siyah, altın ve beyaz tonlarında olsun; kırmızı ya da mavi olmasın.**

- Osmanlı: hilal ve yıldız ya da tuğ
- Habsburg: çift başlı kartal (siyah)
- Fransa: zambak (fleur-de-lis; altın)
- İngiltere: Tudor gülü (beyaz ve altın; kırmızısız sürüm)

Dosyaları `Assets/Art/Flags/<Millet>.png` olarak koy.

---

## Teslim

```
Assets/Art/Models/<Millet>_<Birim>/<Millet>_<Birim>.fbx   (+ doku, + _TeamMask.png)
   örnek: Osmanli_Azap, Osmanli_Akinci, Habsburg_Landsknecht, Habsburg_Arbaletci
Assets/Art/Models/Weapons/<Silah>/<Silah>.fbx
Assets/Art/Animations/Klipler_<Set>.fbx
Assets/Art/Flags/<Millet>.png
NOTLAR.md   her model: üçgen sayısı, boyu, hangi klipleri içerdiği, sorunlar
```

**Sıra:** Görev 1 (Osmanlı) → Görev 0'dan iki elli kılıç ve arbalet → Görev 2 (Habsburg) → mızrak şarjı →
Görev 3 ve 4. Her millet bitince yolla, hepsini birlikte bekleme.

**Her model için kontrol listesi:**
- [ ] Boy ~1,75 m, ayaklar z = 0'da, A-pose, yüz -Y yönünde.
- [ ] ≤ 3.000 üçgen, doku 2048.
- [ ] Mixamo iskeleti, leaf bone yok. Idle, Walking, Running ve Dying klipleri var ve yerinde.
- [ ] Silah gömülü değil, ayrı FBX.
- [ ] `_TeamMask.png` elle boyandı: kumaş beyaz, ten/metal/deri siyah.
- [ ] Kıyafette doygun kırmızı ya da mavi yok.
- [ ] Yan yana dizilmiş ekran görüntüsü: mevcut askerlerle aynı stil, ama başlık veya silahtan **hemen**
      ayırt ediliyor. Görüntüyü teslime ekle.

---

## Kendi Claude'una verebileceğin istem

> Blender'da bir strateji oyunu için asker modellerini hazırlayacağım. Ekteki `Yardimci_Gorevler_Milletler.md`
> dosyasındaki görevleri sırayla yapmama yardım et. Her iş için Blender Python (bpy) betiği yaz ya da adım adım
> ne yapacağımı söyle. Ölçek, yön, Mixamo iskeleti, üçgen sınırı ve takım maskesi kurallarına harfiyen uy.
> Yeni animasyon kliplerini tek bir referans model üzerinde, yerinde ve ayrı FBX olarak hazırla. Her teslimden
> önce kontrol listesini benimle birlikte doğrula.
