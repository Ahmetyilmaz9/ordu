# Süvari modelleri, silahlı yürüyüş ve kısa kargı: iş listesi (10 Aralık 2026)

> **Kime:** Ahmet (Meshy) ve Blender'da çalışan yardımcı (ve onun Claude'u).
> **Durum:** 6. parti oyunda (savaş klipleri, kargı seti, arkebüz, sadeleştirme): teşekkürler, hepsi çalışıyor.
> **Genel kurallar değişmedi:** `Docs/Modelci_Rehberi.md`, `Docs/Yardimci_Gorevler_Milletler.md` (Görev 0, kontrol
> listesi) ve `Docs/Teslim/Milletler_NOTLAR.md` (el bağlama tabloları, `Cavalry_Rig`). Bu belge üç iş istiyor:
>
> - **A.** Süvari modelleri. Oyundaki bütün süvariler hâlâ sipahi gibi görünüyor.
> - **B.** Silahla yürüme ve koşma klipleri. Askerler şu an silahsız yürüyüş klibiyle yürüyor, silah elde sallanıyor.
> - **C.** Kısa kargı ve mızrak modelleri. Oyunda kargı çok uzun duruyordu.

**Önerilen sıra:** C (küçük iş) → B'de kargı ve arkebüz → A'da gendarme → B'nin kalanı → A'nın kalanı. Her parça
bitince yolla; hepsini birlikte bekleme.

---

## A. Süvari modelleri

### Şu an oyunda olan

| Birim | Millet | Şu an | Not |
|---|---|---|---|
| Gendarme | Fransa (imza) | sipahi modeli | en acil: Fransa'nın en güçlü birimi sipahiden ayırt edilemiyor |
| Ağır süvari | Habsburg | sipahi modeli | |
| Demi-lancer | İngiltere | sipahi modeli | |
| Komutan | dört millet | sipahi modeli + büyük bayrak | |
| Akıncı | Osmanlı | **yok** | model gelince oyuna eklenecek |
| Argoulet | Fransa | **yok** | |
| Border reiver | İngiltere | **yok** | |

### Yapı (bütün süvariler)

- **Sipahi ile aynı iskelet: `Cavalry_Rig`.** At ve binici tek iskelette, **31 kemik**, adlar birebir aynı:
  `root, body, leg_up.FL/FR/HL/HR, leg_lo.FL/FR/HL/HR, neck_h, head_h, tail, rider_root, hips, spine, chest, neck, head,
  upper_arm.L/R, forearm.L/R, hand.L/R, thigh.L/R, shin.L/R, foot.L/R`. Kemik adları ve dinlenme pozu aynı kalırsa
  elimizdeki bütün süvari klipleri yeni modelde **hiç değişiklik yapmadan** çalışır:
  - `Cavalry_*`: bekleme, yürüyüş, dörtnal, kılıç savuruşu, ölüm, şaha kalkma;
  - `Klipler_MizrakSarji`;
  - `Klipler_SuvariCarpisma`.
- **Boyut:** at ve binici Sipahi ile aynı ölçekte (binici asker modelinin 0,72 katı, `CAV_SCALE`). Yan yana
  konduğunda at boyu aynı olmalı; fark yalnız kıyafet, zırh ve at örtüsünde.
- **Bütçe:** at + binici + eyer birlikte **~5.000 üçgen**. Doku 2048, bir ya da iki materyal (sipahideki gibi at ve
  binici ayrı olabilir). Yanında `_TeamMask.png`.
- **Önerilen yol:** **atın gövdesini sipahiden al** (aynı mesh, aynı ağırlıklar), üstüne yeni örtü ya da zırh ekle;
  biniciyi Meshy'den üret ve sipahi binicisinin iskeletine oturt. At her modelde baştan yapılmazsa hem iş azalır hem
  klipler kesin uyar.
- **At örtüsü (caparison):** gendarme'nin yere kadar inen örtüsü dörtnalda bacakların içinden geçebilir. Örtüyü
  ön ve arka iki parça yap, çoğunu `body` kemiğine bağla. Alt kenarı bacaklara biraz ağırlık versin, yeter.
  Yukarıdan bakan kamerada küçük kesişmeler görünmez.
- **Takım maskesi:** at örtüsü, binicinin kumaşı ve tüy beyaz (takım rengi). Metal, deri ve at derisi siyah.
- **Silah:** modelde gömülü olmasın, ayrı FBX olarak ele takılıyor. Mızraklılar `Weapons/Suvari_Mizragi`'yi
  kullanır: `hand.R`, dönüşsüz, ölçek 0,72 (Milletler_NOTLAR 3. parti). Kılıçlılar sipahideki gibi.

### Birimler (öncelik sırasıyla)

| # | Birim | Siluet (uzaktan ayırt edilmeli) | Silah ve klipler | Meshy istemi (binici) |
|---|---|---|---|---|
| **A1** | **Gendarme** (Fransa, imza) | oyundaki en ağır görünüş: tam plaka zırh, kapalı miğfer, **büyük tüy demeti**, **yere kadar inen at örtüsü** | süvari mızrağı, `Klipler_MizrakSarji` | *"French gendarme 1515, full plate armor, closed armet helmet with huge plume, stylized low poly, same style as reference"* |
| **A2** | **Ağır süvari** (Habsburg) | tam zırh, kapalı miğfer, küçük tüy; at **plaka zırhlı** (barding), örtü kısa | süvari mızrağı, `Klipler_MizrakSarji` | *"Habsburg men-at-arms 1520, full plate armor, closed helmet with small plume, stylized low poly, same style as reference"* |
| **A3** | **Demi-lancer** (İngiltere) | **yarım zırh** (göğüs + kol, bacak açık), açık miğfer, tüysüz; at zırhsız, sade eyer | süvari mızrağı, `Klipler_MizrakSarji` | *"English demi-lancer 1520, half armor, open burgonet helmet, no plume, stylized low poly, same style as reference"* |
| **A4** | **Akıncı** (Osmanlı, imza) | kürk kalpak, kısa kaftan, kürk pelerin, zırhsız; **küçük at** | yay + kılıç; **yeni klip:** atlı okçu (aşağıda) | *"Ottoman akinci light cavalry raider, fur kalpak hat, short kaftan, fur cape, no armor, stylized low poly, same style as reference"* |
| **A5** | **Border reiver** (İngiltere) | **çelik başlık** (steel bonnet), dolgulu ceket; **küçük tüylü at** (pony) | kılıç + kısa mızrak (`Mizrak_Kisa`), sipahi klipleri | *"English border reiver 1520, steel bonnet helmet, padded jack coat, stylized low poly, same style as reference"* |
| **A6** | **Argoulet** (Fransa) | hafif zırh, açık burgonet miğfer; orta at | kılıç (ya da kısa tüfek), sipahi klipleri | *"French argoulet light cavalry 1520, light armor, open burgonet helmet, stylized low poly, same style as reference"* |
| **A7** | **Komutanlar** (Habsburg, Fransa, İngiltere) | süslü ve uzaktan "lider" okunur. Habsburg: süslü zırh, pelerin, büyük tüy. Fransa: zambak işlemeli pelerin, altın süs (kırmızı ya da mavi değil). İngiltere: Tudor zırhı, kısa pelerin | kılıç, sipahi klipleri | (her biri için ayrı istem; Osmanlı komutanı yerinde kalır) |

**Hafif atlar (A4, A5):** at küçük ama **iskelet aynı** kalmalı. Atı yalnızca ölçekle küçültme, kemik konumları değişir
ve klipler bozulur. Bunun yerine mesh'i inceltip alçalt: bacakları kısaltmadan gövdeyi daralt, yeleyi ve kuyruğu
gürleştir.

### Yeni süvari klibi (yalnız akıncı için)

| Klip | Süre | Döngü | Ne yapıyor |
|---|---|---|---|
| `Cavalry_HorseArcher_Shot` | ~1,2 sn | tek sefer | Dörtnalda binici gövdesini yana (sola) döndürür, yayı kaldırır, çeker, bırakır, geri döner. At dörtnala devam eder (`Cavalry_Gallop` ile aynı poz döngüsünde başlayıp biter). Yay **sol elde**. |
| `Cavalry_Bow_Idle` | 2 sn | döngü | At duruyor, yay sol elde aşağıda. |

İlk sürümde akıncı bu klip olmadan da oyuna girebilir (sipahinin klipleriyle).

### Teslim

```
Assets/Art/Models/<Millet>_<Birim>/<Millet>_<Birim>.fbx   (+ .png, + _TeamMask.png)
   Fransa_Gendarme, Habsburg_AgirSuvari, Ingiltere_DemiLancer, Osmanli_Akinci, Ingiltere_BorderReiver,
   Fransa_Argoulet, Habsburg_Komutan, Fransa_Komutan, Ingiltere_Komutan
Assets/Art/Animations/Klipler_AtliOkcu.fbx   (akıncı klipleri)
```

**Kontrol listesi (her süvari):**
- [ ] 31 kemik, adlar `Cavalry_Rig` ile birebir, leaf bone yok.
- [ ] Sipahi ile **yan yana** ekran görüntüsü: aynı ölçek, ama başlıktan ve at örtüsünden hemen ayırt ediliyor.
- [ ] Yukarıdan (oyun kamerası) görüntü: uzaktan bile birbirinden ve sipahiden ayrılıyor mu?
- [ ] `Cavalry_Gallop`, `Lance_Gallop` ve `SahaKalk` bu modelde oynatıldığında örtü ve zırh ciddi kesişmiyor.
- [ ] Üçgen sayısı ve takım maskesi NOTLAR'da.

---

## B. Silahla yürüme ve koşma

### Sorun

Bütün piyadeler `Klipler_Temel`'in **silahsız** yürüyüş ve koşusunu kullanıyor. Kollar serbest sallanıyor, silah sağ
elde onunla birlikte sarkaç gibi gidip geliyor:
- kargı ve teber ucu havada savruluyor;
- iki elli kılıç bacağın içinden geçiyor;
- arbalet ve arkebüz yanda sallanıyor.

Gerçekte asker silahını **taşır**: omuzda, göğüs önünde, iki elle. Her silah grubu için yürüme ve koşma klibi gerekiyor.

### Klipler

Kurallar diğer setlerle aynı: referans model, `mixamorig:`, 30 fps, **yerinde**. Silah önceki partilerdeki el bağlaması
ile sağ elde (yay sol elde), aynı soket. **Tempo `Klipler_Temel` ile aynı olsun:** yürüme bir adım çifti ~1,07 sn
(32 kare), koşu ~0,67 sn (20 kare). Oyundaki hızlar bu tempoya göre ayarlı; değişirse ayaklar kayar.

| # | Set (`Klipler_<Set>.fbx` içine) | Birimler | Yürüme | Koşma |
|---|---|---|---|---|
| **B1** | **Kargı** (`Klipler_Kargi`) | azap mızraklı, Landsknecht kargılı, İsviçreli, İngiliz kargılı | `Pike_Walk`: kargı **dik**, sağ elde göğüs hizasında, dibi yerden biraz yukarıda; sol el serbest ya da kargıda | `Pike_Run`: kargı **omuzda, öne eğik** (uç yukarı-ileri ~45°), iki elle |
| **B1+** | (aynı set) | aynı | `Pike_Walk_Ready`: **hazır duruşla ilerleme**, kargı alçakta öne uzatılmış, kısa temkinli adımlar (düşmana yürürken) | yok |
| **B2** | **Arkebüz** (`Klipler_Arkebuz`) | İspanyol, Gaskon, İngiliz arkebüzcü | `Arquebus_Walk`: tüfek **sağ omuzda**, namlu yukarı-geri, sağ el dipçikte | `Arquebus_Run`: tüfek **iki elle göğüs önünde çapraz**, namlu yukarı (göğüs çaprazı gövdeye giriyorsa omuzda kalabilir) |
| **B3** | **Teber** (`Klipler_Teber`) | İngiliz billman | `Halberd_Walk`: teber **omuzda**, balta arkada | `Halberd_Run`: teber iki elle göğüs önünde çapraz |
| **B4** | **İki elli kılıç** (`Klipler_IkiElliKilic`) | Doppelsöldner | `TwoHand_Walk`: kılıç **sağ omuzda** (bekleme klibindeki gibi) | `TwoHand_Run`: aynı tutuş, kol sabit |
| **B5** | **Arbalet** (`Klipler_Arbalet`) | Habsburg ve Fransız arbaletçi | `Crossbow_Walk`: arbalet göğüs önünde, iki el üzerinde (bekleme tutuşu) | `Crossbow_Run`: arbalet sağ elde, yay kolları dikey, gövdeye yakın |
| **B6** | **Kılıç** (`Klipler_Kilic`, yeni) | Landsknecht, aventurier | `Sword_Walk`: kılıç sağ elde, ucu aşağı-ileri, kol az sallanır | `Sword_Run`: kılıç önde yukarı, saldırıya hazır |
| **B7** | **Kılıç + kalkan** (`Klipler_Kilic` içine) | Osmanlı azap | `SwordShield_Walk`: kalkan sol kolda **göğüs önünde**, kılıç yanda | `SwordShield_Run`: kalkan önde, gövde hafif eğik |
| **B8** | **Yay** (`Klipler_UzunYay`) | İngiliz uzun yay okçusu (Osmanlı okçusu kendi modelinin kliplerini kullanıyor, gerekmez) | `Longbow_Walk`: yay sol elde **dik**, kol az sallanır | `Longbow_Run`: yay sol elde, gövdeye yakın |

**Öncelik:** B1 (kargı, en göze batan) → B2 → B3 → B4 → B5 → B6/B7 → B8.

**Not:** geri yürüme (`GeriYuru`), itişme ve panik kaçışı şimdilik genel kalabilir. Kargılılar geri yürürken
`Pike_Walk_Ready`'nin tersini kullanabilir; istersen `Pike_Back` olarak ekle (kargı alçakta, geri adımlar).

**Önizleme:** her klip için mp4 ve tablo (önceki gibi). Ek olarak **dört askerlik bir sıra** halinde yürürken yandan bir
görüntü at. Silahların yan askere girip girmediği ancak öyle görülür.

---

## C. Kısa kargı ve mızrak

### Sorun

Kargı 5 m (gerçek pike boyu). Ama askerlerimiz 1,70 m ve iri kafalı (chibi orantı); yanlarında 5 m kargı direk gibi
duruyor, oyuncu "çok uzun" dedi. **Oyunda kargı geçici olarak 3,5 m'ye, kısa mızrak 2,3 m'ye ölçeklendi.** Ama ölçekleme
her şeyi orantılı küçültüyor:
- sap %30 inceldi, uç da küçüldü;
- tutma noktası dipten 0,75 m'den 0,53 m'ye indi; dik beklemede kargının dibi yerden ~20 cm havada kalıyor.

### İş

| Dosya | Yeni boy | Tutma noktası (origin) | Not |
|---|---|---|---|
| `Weapons/Kargi_Uzun/Kargi_Uzun.fbx` | **3,5 m** (z -0,75 … +2,75) | dipten **0,75 m** (aynı) | sap kalınlığı ve uç boyu **5 m'lik modelle aynı** kalsın (inceltme yok) |
| `Weapons/Mizrak_Kisa/Mizrak_Kisa.fbx` | **2,3 m** (z -0,75 … +1,55) | dipten **0,75 m** (aynı) | aynı |

- Önizlemede 3,0 / 3,5 / 4,0 m'lik üç kargıyı **asker yanında, oyun kamerasından** yan yana göster. Hangisi iyi
  duruyorsa onu teslim et, NOTLAR'a yaz. Oyunda boy tek bir sayı (`KargiBoy`), ona göre ayarlarım.
- `Pike_Idle`, `Pike_Ready`, `Pike_Attack` ve B1 klipleri yeni boyla kontrol edilsin: dip yere değiyor mu, uç yan
  askere giriyor mu?
- Savaşta kargının etkisi (menzil, süvariyi durdurma) değişmiyor; bu yalnız görüntü.

---

## Kendi Claude'una verebileceğin istem

> Blender'da bir strateji oyunu için süvari modelleri, silahla yürüme/koşma klipleri ve iki silah modeli hazırlayacağım.
> Ekteki `Yardimci_Gorevler_Suvari_Yuruyus.md` dosyasındaki işleri önerilen sırayla yapmama yardım et; genel kurallar
> `Modelci_Rehberi.md`, `Yardimci_Gorevler_Milletler.md` ve `Milletler_NOTLAR.md` (el bağlama tabloları, Cavalry_Rig)
> dosyalarında. Süvarilerde Sipahi modelinin iskeletini (31 kemik, aynı adlar) ve ölçeğini birebir koru. Klipler yerinde
> olsun ve Klipler_Temel ile aynı tempoda olsun. Her iş için bpy betiği yaz ya da adım adım anlat; her teslimden önce
> kontrol listesini benimle birlikte doğrula.
