# Milletler: teslim notları

Bu partide Görev 1'in silahı ve Görev 0'dan iki elli kılıç ve arbalet klip setleri var. Hepsi Blender'da Python ile
sıfırdan yapıldı (`silah_build.py`, `klip_build.py`, `klip_export.py`, `klip_verify.py`), dışarıdan bir şey kullanılmadı.

**Birim modelleri (Azap, Akıncı, Landsknecht…) bu partide yok.** Ahmet Meshy'de üretip gönderince:
- boy, yön, üçgen sınırı ve iskelet düzeltilecek;
- takım maskesi elle boyanacak;
- yan yana karşılaştırma görüntüsü çekilecek.

---

## Silahlar: `Assets/Art/Models/Weapons/<Ad>/<Ad>.fbx` (+ 512 PNG)

Hepsi **dikey** (uzun eksen +Z, uç yukarı). **Origin, sağ elin tuttuğu nokta.** Forward -Z / Up Y, kök dönüşü 0, ölçek 1.

| Dosya | Boy | Üçgen | Origin nerede | Kim kullanır |
|---|---|---|---|---|
| `Mizrak_Kisa` | 3,0 m (z -1,0 … +2,0) | 74 | dip ucundan 1,0 m yukarıda | Azap mızraklı (Görev 1) |
| `Zweihander` | 1,71 m (z -0,43 … +1,28) | 176 | kabzada, balçağın hemen altında | Doppelsöldner (Görev 2); kliplerin önizlemesi |
| `Arbalet` | 1,04 m (z -0,14 … +0,90) | 206 | tetik/kabza, dipçik ucundan 0,14 m | Habsburg, Fransa, Venedik arbaletçileri; kliplerin önizlemesi |

- Zweihänder ve arbalet Görev 2'de de lazımdı; klip önizlemesi için şimdiden yapıldılar.
- Arbaletin kirişi gerili (kurulu) hâlde modellendi. Ok (cıvata) yok, onu oyun atıyor.

### Silahı ele bağlama (bütün silahlar için aynı kural)
Silahın yerel eksenleri elin kavrama üçlüsüne denk gelir:
- **+Z = başparmak yönü** (silahın ucu)
- **+Y = avuç yönü**
- **+X = parmak / eklem yönü** (kılıçta keskin kenar, arbalette yay kolları X boyunca, ok oluğu +Y)

`mixamorig:RightHand` kemiğinin yerel uzayında (Blender ekseni; Topçu notundaki tokmak bağlamasıyla aynı el):

| | değer |
|---|---|
| Tutma noktası (origin) | (-0,0297, 0,0650, 0,0039) m |
| Silah X | (0, 1, 0) |
| Silah Y | (-0,9916, 0, 0,1297) |
| Silah Z | (0,1297, 0, 0,9916) |

Klipler bu bağlamaya göre hazırlandı. Oyun silahı el kemiğine bu konum ve dönüşle takarsa elde doğru durur.
- Unity'de FBX eksen dönüşümünden sonra bir kez gözle kontrol edin.
- Silah ters duruyorsa büyük olasılıkla X/Z işaretidir.

---

## Klipler: `Assets/Art/Animations/Klipler_<Set>.fbx`

- Hepsi aynı Mixamo iskeletli **referans model** üzerinde: teslim edilmiş Topçu, 23 kemik, hepsi `mixamorig:`, leaf bone yok.
- Dosyada iskelet (`Ref_Rig`) ve referans mesh (`Ref_Mesh`, dokusuz) var, silah yok. Oyun klipleri diğer modellere
  kendisi aktaracak.
- 30 fps. Unity'de klip adları `Ref_Rig|TwoHand_Idle` gibi gelir.
- **Yerinde:** kalça ileri kaymıyor.
  - Bekleme ve nişan kliplerinde kalça yatayda hiç oynamıyor.
  - Saldırıda en fazla 3,7 cm, kurmada 7 cm oynuyor (eğilirken). Klip sonunda başa dönüyor, birikmez.

### `Klipler_IkiElliKilic.fbx`
| Klip | Kare | Döngü | Ne yapıyor |
|---|---|---|---|
| `TwoHand_Idle` | 61 | ✔ | Kılıç sağ omuzda, sağ el kabzada, sol el serbest yanda; hafif nefes |
| `TwoHand_Attack` | 41 | ✔ | Sağ omuz arkasından **geniş yatay savuruş**: sağdan öne, oradan sola; gövde ±50° döner. Sonra kılıç önden aşağıdan dolaşıp tekrar sağ omuza kalkar. Vuruş anı ~11. kare |

### `Klipler_Arbalet.fbx`
| Klip | Kare | Döngü | Ne yapıyor |
|---|---|---|---|
| `Crossbow_Idle` | 61 | ✔ | Hazır duruş: arbalet göğüs önünde çapraz, iki el üzerinde |
| `Crossbow_Aim_Fire` | 76 | ✘ | Kaldırır (4–18), nişan alır, **40. karede ateş** (kısa geri tepme), indirir (56–70) |
| `Crossbow_Reload` | 147 (~4,9 s) | ✘ | Ön ucu yere indirir, **sağ ayağını üzengiye koyar**, eğilir, **sol eliyle kirişi çekip fındığa takar**, doğrulur, ayağını çeker, arbaleti kaldırır, sol eliyle sağ kalçadaki sadaktan ok alıp oluğa koyar |

### Bilinmesi gerekenler
- **Kısa kollar:** Referans askerin kolu omuzdan bileğe ~0,29 m. İki el kullanan pozlar bu yüzden gövdeye yakın.
  - Kılıç ve arbalet gövde döndürülerek tutuluyor.
  - Bazı karelerde el hedefinin birkaç cm gerisinde kalıyor (sağ el en fazla 9 cm, sol el kılıçta 7 cm, arbalette 11 cm).
  - Silah sağ ele bağlı olduğu için bu yalnızca sol elin silaha tam değmemesi olarak görünür; yukarıdan bakan
    kamerada fark edilmiyor.
- **Kurmada kiriş:** Arbalet sabit mesh, kiriş hep gerili duruyor. Sol el kirişi aşağıdan yukarı "çekiyor" ama
  kiriş hareket etmiyor.
  - En alt noktada sol el kirişe yetişmiyor (29 cm kısa kalıyor, kol tam uzanmış hâlde).
  - Gerekirse kirişi ayrı bir kemikle hareketli yapabilirim. Ama silah ayrı FBX ve ele bağlı olduğu için bunu oyunun
    da sürmesi gerekir.
- **Kurma, silah ele bağlı kalacak şekilde tasarlandı:** Sağ el klip boyunca kundaktan ayrılmıyor. Silahı başka bir
  yere taşımaya gerek yok.
- Walking / Running gibi temel klipler her modelin kendi Mixamo setinden gelecek, burada yok.
- Arbalet koşarken ya da iki elli kılıçla yürürken farklı kol pozu istenirse ayrıca yapılabilir.
- Unity'de denenmedi. Blender'da geri yükleyip kemik, klip ve kayma kontrolü yapıldı (`klip_verify.py`).

### Önizleme
`Onizleme_Klip_<Klip>.mp4` (3/4 açı, silah takılı) ve `Onizleme_Klip_<Klip>_Tablo.png` (anahtar kareler).
Yukarıdan bakan kamera için `_Tablo_RTS.png`.

---

# 2. parti: Habsburg silahları ve bayrak amblemleri

## Silahlar (aynı kurallar: dikey +Z, origin sağ elin tuttuğu nokta, yukarıdaki el bağlama tablosu geçerli)

| Dosya | Boy | Üçgen | Origin nerede | Kim kullanır |
|---|---|---|---|---|
| `Katzbalger` | 0,83 m (z -0,15 … +0,68) | 162 | kabzanın ortası | Landsknecht (kılıçlı) |
| `Kargi_Uzun` | 5,0 m (z -1,6 … +3,4) | 98 | dip ucundan 1,6 m | Landsknecht kargılı, İsviçreli kargılı |
| `Suvari_Mizragi` | 3,5 m (z -0,9 … +2,6) | 202 | tutma yeri, el siperinin hemen arkası | Habsburg ağır süvari, gendarme, demi-lancer |

- **Katzbalger:** geniş, düz ağızlı, ucu yuvarlak kısa kılıç; S biçimli balçak, yassı topuz.
- **Uzun kargı:** Osmanlı kısa mızrağından (3 m) belirgin uzun. Ucun altında demir şeritler (langet) var.
- **Süvari mızrağı:** tutma yerinin önünde koni biçimli çelik el siperi (vamplate). Gövde siperin önünde kalınlaşıp
  uca doğru incelir.
- Hepsinin dokusu 512 PNG. Önizleme: `Onizleme_Silahlar.png`. Altı silah yan yana, origin'leri aynı çizgide,
  ölçek için yanda referans asker.

## Bayrak amblemleri: `Assets/Art/Flags/<Millet>.png` (512 × 320)

| Dosya | Amblem | Renkler |
|---|---|---|
| `Osmanli.png` | hilal ve yıldız | altın, siyah kontur |
| `Habsburg.png` | çift başlı kartal | siyah; taç, gaga, pençe ve göğüs kalkanı altın |
| `Fransa.png` | zambak (fleur-de-lis) | altın, siyah kontur |
| `Ingiltere.png` | Tudor gülü, **kırmızısız** | dış gül altın, iç gül fildişi, yapraklar ve kontur siyah |

- Zemin **saf beyaz** (1,0), takım rengini alacak yerler bunlar. Kırmızı ya da mavi hiç yok.
- Amblemin açık tonları bilerek saf beyaz değil:
  - Tudor gülünün içi fildişi (0,90 / 0,87 / 0,78).
  - Oyun "çok beyaz" pikselleri takım rengine boyuyorsa eşik ~0,95'in üstünde olmalı.
  - Eşik daha düşükse iç gül de boyanır. O durumda söyleyin, iç gülü daha koyu yaparım.
- Önizleme: `Onizleme_Bayraklar.png`. Her bayrak beyaz hâliyle, kırmızı ve mavi takım rengiyle (saf beyaz yerler
  boyanmış olarak) yan yana.
- Kenarlar yumuşatılmış: 4 kat çözünürlükte çizilip küçültüldü. Doku sıkıştırmasında ince kontur kaybolursa
  söyleyin, kalınlaştırırım.

---

# 3. parti: Mızrak şarjı (atlı) klipleri

## `Assets/Art/Animations/Klipler_MizrakSarji.fbx`

**İskelet Mixamo değil, mevcut süvari iskeleti (`Cavalry_Rig`).**
- Sipahi'deki at ve binici tek iskelette birleşik: 31 kemik (`root`, `body`, `leg_up.FL`… / `rider_root`, `hips`,
  `upper_arm.R`, `hand.R`…). Mevcut `Cavalry_*` klipleriyle aynı iskelet ve aynı kemik adları.
- Atlı birimler (gendarme, Habsburg ağır süvarisi, demi-lancer) bu iskelete bağlanırsa bu klipler doğrudan çalışır.
  Doküman da atlıların "Sipahi modelindeki gibi" birleşik olmasını istiyor.
- Dosyada iskelet, at ve binici mesh'leri var (dokusuz, sadece referans). Mızrak yok.
- **24 fps**, mevcut süvari klipleriyle aynı (diğer setler 30 fps).
- Unity'de klip adları `Cavalry_Rig|Lance_Gallop` gibi gelir.
- **Yerinde:** `root` ileri gitmiyor. Dörtnalda binicinin kalçası atın sallanmasıyla ~5 cm oynuyor
  (mevcut `Cavalry_Gallop` ile aynı). Her klipte son kare ilk kareyle aynı.

| Klip | Kare | Döngü | Ne yapıyor |
|---|---|---|---|
| `Lance_Idle` | 41 | ✔ | At duruyor. Mızrak dik, sağ elde, hafif dışa yatık; dip ucu aşağıda. Sol el dizginde |
| `Lance_Walk` | 33 | ✔ | At adımda. Mızrak koltuk altında, ucu ~20° yukarıda |
| `Lance_Gallop` | 17 | ✔ | Dörtnal. Mızrak koltuk altında, yatay, ileri. Binici öne eğik |
| `Lance_Charge_Hit` | 33 | (✔) | Dörtnalda çarpışma: 0–7 öne eğilip hazırlanır, 7–11 mızrağı biraz indirip ileri iter. **Vuruş 12. kare.** Ardından gövde geri sarsılır, mızrak ucu yukarı ve dışa sapar, at başını kaldırır. 19–32 tekrar koltuk altı pozuna döner |

- `Lance_Charge_Hit` dörtnalın iki adımı uzunluğunda. Gallop ile aynı pozda başlayıp bitiyor, yani
  Gallop → Charge_Hit → Gallop geçişleri harmanlamaya gerek duymadan dikişsiz.

### Mızrağı ele bağlama (süvari iskeleti)
Süvari iskeletinde silah `hand.R` kemiğine **dönüşsüz** bağlanır (eski Sipahi kılıcıyla aynı kural):

| | değer |
|---|---|
| Tutma noktası (origin) | `hand.R` yerel (0, 0,0397, 0) m: el kemiği boyunca %45 |
| Dönüş | yok: silah X/Y/Z = kemik X/Y/Z (silahın +Z'si, yani ucu, kemiğin Z'sine) |
| Ölçek | **0,72** |

- **Ölçek neden 0,72:** Sipahi binicisi asker modelinin 0,72 katı (`CAV_SCALE`). Silahlar 1,75 m piyadeye göre
  yapıldı, bu yüzden atlıda aynı oranda küçültülmeli. Mızrak atlıda 2,5 m görünüyor; ölçeksiz takılırsa 3,5 m olur
  ve atın iki katı uzun kalır.
- Klipler bu bağlamaya göre hazırlandı. Mızrak at kafasına ve kulaklarına değmiyor: her karede ölçüldü, en yakın
  noktası dörtnalda 4,5 cm, yürüyüşte 10 cm.

### Bilinmesi gerekenler
- **Sağ el mızrakta, sol el dizginde.** Kol IK ile çözüldü. Mızrak çizgisi koltuk altından geçiyor, el onun önünde.
  - Kol yetişmeme hatası yalnızca çarpışmanın en ileri anında 2 cm, diğer kliplerde 0.
- Gerçek şövalyeler mızrağı at boynunun üstünden sola çapraz tutar. Bizim atın başı binicinin omzuna çok yakın ve
  yüksek (chibi oranlar), çapraz tutunca mızrak kulaklardan geçiyordu. Bu yüzden mızrak sağ tarafta, düz ileri tutuluyor.
- Mevcut `Cavalry_Die`, `Cavalry_Rear` gibi klipler mızraklı birlikte de kullanılabilir; ama mızrak o kliplerde
  kılıç pozunda (yukarı) durur.
- Unity'de denenmedi. Blender'da geri yükleme kontrolü yapıldı (`mizrak_verify.py`): 31 kemik, leaf bone yok, kök
  dönüşü 0, ölçek 1, 4 klip.
- Kaynak: `mizrak_build.py` (`cavalry_output/suvari.blend` üzerinde çalışır).

### Önizleme
`Onizleme_Klip_Lance_<Klip>.mp4` (3/4 açı, mızrak takılı), `_Tablo.png` (3/4), `_Tablo_Yan.png` (yandan),
`_Tablo_RTS.png` (yukarıdan oyun kamerası).

---

# 4. parti: Teber ve uzun yay (silah + klip)

## Silahlar (1. partideki kurallar ve el bağlama tablosu aynen geçerli)

| Dosya | Boy | Üçgen | Origin nerede | Kim kullanır |
|---|---|---|---|---|
| `Teber` | 2,27 m (z -0,55 … +1,72) | 130 | sap, dip ucundan 0,55 m (arka/sağ elin yeri) | İngiliz billman, İsviçreli teberli |
| `Uzun_Yay` | 1,93 m (z -0,96 … +0,96) | 226 | kabzanın ortası | İngiliz uzun yay okçusu |

- **Teber:**
  - Balta ağzı +X'te, yani parmak/eklem yönünde: indirme vuruşunda önde giden kenar.
  - -X'te kanca, tepede şiş, sapın demir başlığa girdiği yerde demir şeritler.
  - Billman'ın "bill"i ile İsviçreli teberi tek model. Ayrı bill (kancalı, eğri ağız) istenirse yaparım.
- **Uzun yay:** kurulu hâlde, kiriş takılı.
  - Kollar XZ düzleminde. Uçlar -X'e, yani okçuya doğru kıvrık; kiriş kabzanın 16 cm gerisinde.
  - +X (parmak yönü) hedefe bakar, +Z üst kol.
  - Ok yok, oyun atıyor.

## Klipler: `Klipler_Teber.fbx`, `Klipler_UzunYay.fbx`
Diğer setler gibi: referans Topçu iskeleti, `mixamorig:`, 30 fps, yerinde, silah dosyada yok.
Kalça teber saldırısında en fazla 5 cm, yay atışında 2 cm oynuyor (eğilme ve yaslanma); klip sonunda başa dönüyor.

| Klip | Kare | Döngü | Ne yapıyor |
|---|---|---|---|
| `Halberd_Idle` | 61 | ✔ | Teber sağ elde dik, dibi yerde, balta öne bakar; sol el serbest |
| `Halberd_Attack` | 45 | ✔ | Hazır duruştan (sap önde çapraz, iki el sapta) teberi sağ omuz üstüne kaldırır, **17. karede yukarıdan indirir** (balta ağzı önde). Geri çeker, **31. karede ileri itiş** (şiş önde), hazır duruşa döner |
| `Longbow_Idle` | 61 | ✔ | Yay **sol elde**, alt ucu önde yere yaslı, çapraz |
| `Longbow_Draw_Fire` | 75 | ✘ | Sağ el sağ kalçadaki torbadan ok alır (8–16), kirişe takar (24). Gövde sola döner (sol omuz hedefe), geriye yaslanır, yayı **38° yukarı** kaldırıp çeker (24–38), kısa nişan, **44. karede bırakır** (sağ el geriye savrulur), indirir (56–70) |
| `Longbow_Idle_SagEl`, `Longbow_Draw_Fire_SagEl` | 61, 75 | | Yedek: aynı klipler aynalı, yay sağ elde (solak okçu). Oyun silahı yalnız sağ ele takabiliyorsa bunları kullanın |

### Bilinmesi gerekenler
- **Yay sol elde (ana klipler).** Bu, diğer silahlardaki "silah sağ ele bağlanır" kuralının tek istisnası. Gerçek
  (sağ elli) okçu böyle tutar; Mixamo'nun hazır okçu klipleri de yayı sol elde tutar, oyundaki mevcut yay klibiyle
  uyumlu olması beklenir.
  - Oyun yayı `mixamorig:LeftHand` kemiğine şu değerlerle takmalı (Blender ekseni; +Z başparmak/üst kol, +X parmak/
    hedef; sol elde +Y elin **sırtı**, böylece dönüş aynalama değil gerçek bir dönüş olur):

    | | değer |
    |---|---|
    | Tutma noktası (origin) | (0,0290, 0,0650, 0,0076) m |
    | Silah X | (0, 1, 0) |
    | Silah Y | (-0,9677, 0, -0,2523) |
    | Silah Z | (-0,2523, 0, 0,9677) |

  - Referans iskelet tam simetrik olmadığından eğim sağ elinkinden biraz farklı.
  - Oyun silahı yalnız sağ ele takabiliyorsa `_SagEl` kliplerini kullanın: yay sağ el bağlama tablosuyla sağ elde,
    okçu solak çeker. Yukarıdan bakan kamerada fark pek görünmez.
  - Ok torbası sağ kalçada varsayıldı (`_SagEl`'de sol kalçada).
- **Daha dik atış:** doküman "daha dik çekiş ve yüksek atış" istiyordu.
  - Yay 38° yukarı kalkıyor, gövde 14° geriye yaslanıyor.
  - Kısa kollar ve büyük kafa yüzünden kiriş yüze değil göğüs hizasına çekiliyor.
  - Yay üst kolu başa çarpmasın diye ~40° yana yatık (cant).
- **Kiriş hareket etmiyor:** yay sabit mesh. El kirişi "çeker" ama kiriş düz kalır (arbaletteki gibi).
  Gerekirse kirişi ayrı kemikle yapabilirim; ama oyunun da onu sürmesi gerekir.
- **Uzanamama:**
  - Teberde kaldırma anında (10. kare civarı) sol el sapa 11 cm kısa kalıyor. Teber sağ ele bağlı olduğu için bu
    yalnızca sol elin sapa tam değmemesi olarak görünür.
  - Yayda ok takarken (24. kare) çeken el kirişe 12–14 cm kısa. Yayı tutan el her karede tam yerinde.
  - Diğer karelerde fark 2 cm'nin altında.
- Unity'de denenmedi.

### Önizleme
`Onizleme_Klip_<Klip>.mp4`, `_Tablo.png`, `_Tablo_RTS.png`; silahlar `Onizleme_Silahlar.png` içinde (sekizi yan yana).

---

**Sıradaki (doküman sırasıyla):**
- Ahmet'in Azap ve Akıncı modelleri gelince Görev 1'in model işleri.
- Habsburg birim modelleri gelince onların işleri (ağır süvari: at + binici `Cavalry_Rig`'e bağlanacak).
- Fransa ve İngiltere birimleri (modeller gelince).
- *(sonra)* Atlı okçu klibi.

---

# 5. parti: 12 piyade modeli + temel klipler

Ahmet'in 13 Meshy/Mixamo modeli temizlendi; İngiliz kargılının iki sürümünden **`english_pikeman_3k`** seçildi
(diğeri billman'la neredeyse aynı görünüyor). Süvari modelleri henüz gelmediği için bu partide yok.

## Modeller: `Assets/Art/Models/<Millet>_<Birim>/`
Her klasörde `<Ad>.fbx` (animasyonsuz, mesh + iskelet, A-pose), `<Ad>.png` (renk, 2048) ve `<Ad>_TeamMask.png` (2048) var.
- Forward -Z / Up Y, kök dönüşü 0, ölçek 1, ayak z=0, yüz -Y.
- Tek malzeme; nesneler `<Ad>_Rig` ve `<Ad>_Mesh`.
- **Kemik adlarına dokunulmadı** (24 Mixamo kemiği, `HeadTop_End` dahil; leaf bone eklenmedi).
- Geri yükleme kontrolü yapıldı: 12 modelin hepsinde dönüş 0, ölçek 1, 24 kemik, boy 1,70 m.

| Model | Kaynak | Üçgen | Boy | Saldırı klibi |
|---|---|---|---|---|
| `Osmanli_Azap` | azap | 3.000 | 1,70 | oyunun kılıç/kargı klibi |
| `Habsburg_Landsknecht` | landsknecht | 3.000 | 1,70 | kılıç / kargı (oyundaki) |
| `Habsburg_Doppelsoldner` | doppelsoldner | 3.000 | 1,70 | `Klipler_IkiElliKilic` |
| `Habsburg_Arbaletci` | hb crossbow | 3.000 | 1,70 | `Klipler_Arbalet` |
| `Habsburg_IspanyolArkebuzcu` | arquebusier | 3.000 | 1,70 | oyunun tüfek nişan/ateş klibi |
| `Fransa_Aventurier` | aventurier | 3.000 | 1,70 | kılıç (oyundaki) |
| `Fransa_IsvicreliKargili` | swiss_pikeman | 3.207 | 1,70 | kargı (oyundaki) |
| `Fransa_Arbaletci` | fr crossbow | 3.137 | 1,70 | `Klipler_Arbalet` |
| `Fransa_GaskonArkebuzcu` | gascon | **8.192** | 1,70 | tüfek (oyundaki) |
| `Ingiltere_Billman` | billman | 3.000 | 1,70 | `Klipler_Teber` |
| `Ingiltere_Kargili` | english_pikeman_3k | 3.000 | 1,70 | kargı (oyundaki) |
| `Ingiltere_UzunYayOkcusu` | tudor archer | **5.874** | 1,70 | `Klipler_UzunYay` |

- Boy dokümandaki ≈1,75 değil **1,70 m**; hepsi aynı ve Topçu ile aynı boyda (`Onizleme_Milletler_Dizi.png`). Değiştirmedim.
- Gaskon ve Tudor okçu bütçe üstünde; doküman gereği şimdilik olduğu gibi bırakıldı.

## Takım maskesi ve renk dokusu
- Maske: kumaş **beyaz**; ten, metal, deri, ahşap ve saç **siyah**.
  - Metallic haritası, renk kuralları ve kemik ağırlığından çıkan baş/el bölgeleri birlikte kullanıldı; model başına elle düzeltildi.
  - Azap'ın kırmızı kaftanı ve Landsknecht'in kırmızı-beyaz beresi beyaz.
- **Renk dokusunda doygun kırmızı/mavi kumaş krem renge çevrildi** (parlaklık korundu). Takım rengini oyun versin, iki renk çakışmasın diye.
- Dokular 4096'dan **2048**'e indirildi. Yalnızca renk dokusu teslim edildi; normal, roughness ve metallic haritaları kullanılmadı.
- Yırtmaçlı kumaşlardaki gri şeritler gri kaldı (takım renginde iki tonlu görünüyor, bilerek).
- Bilinen küçük kusur: Doppelsöldner'in çenesinde (sakal/kırma yaka) hafif renklenme var.
- Dokümandaki gri miğfer sorunu duruyor: billman, kargılı, aventurier ve iki arbaletçi uzaktan birbirine benziyor.
  Miğferler metal olduğu için takım rengi almıyor; ayırt etmek için model veya miğfer değişikliği gerekir.

## Temel klipler: `Assets/Art/Animations/Klipler_Temel.fbx`
Referans model Landsknecht (`Ref_Rig` / `Ref_Mesh`, dokusuz). Kemikler bütün modellerle aynı, klipler doğrudan paylaşılabilir.

| Klip | Kare (30 fps) | Kaynak | Notlar |
|---|---|---|---|
| `Idle` | 61 | Azap `Idle_9` | Landsknecht'e aktarıldı |
| `Walking` | 32 | Landsknecht'in kendi klibi | yerinde (kalça kayması 3 cm) |
| `Running` | 20 | Landsknecht'in kendi klibi | yerinde (3 cm) |
| `Dying` | 90 | Azap `Dead` | Landsknecht'e aktarıldı; düşerken kalça 36 cm yer değiştiriyor (son kare yerde) |

- Idle ve Dying kliplerinde **mutlak yerel dönüşler** korundu. Modellerin dinlenme kol açısı farklı (6°–51°), bu sayede bozulmuyor.
- Saldırı klipleri yukarıdaki tabloda. Oyunda zaten kılıç, kargı, tüfek ve yay klipleri var; yeniler önceki partilerde gönderildi.
- Azap'ın ek kılıç klipleri (`Left_Slash`, `Sword_Shout`, `Triple_Combo_Attack`) dahil edilmedi; istenirse aynı yolla eklenebilir.
- Unity'de denenmedi.

### Önizleme
- `Onizleme_Milletler_Dizi.png`:
  - en solda Topçu, sonra 12 model;
  - üst sıra kendi dokusuyla, alt sıra kırmızı/mavi takım rengiyle.
- `Onizleme_Milletler_Maske.png`: maske tablosu.
- `Onizleme_Klip_Idle|Walking|Running|Dying.mp4` ve `_Tablo.png`.

---

# 6. parti: gerçekçi savaş klipleri, arkebüz, sadeleştirme (10 Aralık belgeleri)

Kaynak: `Yardimci_Gorevler_Animasyon.md` ve `Yardimci_Gorevler_Eksikler.md`. Bu partide modelciyi beklemeyen işler var:
- Görev 1: arkebüz silahı.
- Görev 3 / A7: kargı seti ve arkebüz bekleme.
- A1–A6: piyade klipleri.
- S1–S4: süvari klipleri.
- Görev 4: Gaskon ve Tudor sadeleştirme.

Görev 2, 5 ve 6 (yeni süvari, akıncı, komutan modelleri) Ahmet'in Meshy modellerini bekliyor.

Bütün klipler yerinde (en fazla ~0,5 m geri kayma serbest olanlar aşağıda yazıyor). Mixamo kemik adları birebir aynı, leaf bone yok.
Piyade klipleri Topçu referans modelinde yapıldı (30 fps). Süvari klipleri `Cavalry_Rig` üzerinde, Sipahi ve `Klipler_MizrakSarji` ile aynı iskelette (24 fps).

## Arkebüz: `Assets/Art/Models/Weapons/Arkebuz/Arkebuz.fbx` (+ 512 PNG)

| Boy | Üçgen | Origin | Eksenler |
|---|---|---|---|
| 1,35 m (z -0,37 … +0,98) | 178 | kabza bileği, tetiğin hemen arkası | +Z namlu ucu, +Y silahın üstü (namlu), -Y altı (tetik), fitilli kilit (serpantin) +X yanında |

- Ahşap kundak, düz demir namlu, harbi, kilit levhası, falya ve S biçimli serpantin var.
- Dipçik kısa ve aşağı eğik. Namlu ucu genişlemiyor.
- El bağlama: diğer silahlarla aynı kural ve aynı `RightHand` soketi (1. parti tablosu).
- Arbaletle aynı yön kuralını izliyor: silahın üstü avuç tarafında.

## Kargı ve kısa mızrak: tutma noktası değişti (önemli)
`Kargi_Uzun` ve `Mizrak_Kisa` yeniden dışa aktarıldı: origin artık **dipten 0,75 m** yukarıda. Eskiden 1,6 m ve 1,0 m'ydi.
- Neden: bu boydaki askerin omzu 0,80 m'de. Dik kargıda el dipten 1,6 m'ye yetişmiyor; dip yerin 0,8 m altına giriyordu.
- 0,75 m'de dik beklemede dip yere değiyor. Hazır duruşta kargının 4,25 m'si önde kalıyor.
- Kargı z -0,75 … +4,25. Kısa mızrak z -0,75 … +2,25.
- Üçgen ve doku değişmedi; yalnızca origin kaydı.
- Unity'de prefab bu iki FBX'i yeniden almalı.

## Piyade klipleri

### `Klipler_Kargi.fbx` (A7)
Önizlemede `Kargi_Uzun` kullanıldı; `Mizrak_Kisa` ile de çalışır.

| Klip | Kare (30 fps) | Süre | Döngü | Ne yapıyor |
|---|---|---|---|---|
| `Pike_Idle` | 61 | 2,0 sn | ✔ | Kargı dik, dibi sağ ayağın yanında yerde, sağ elde. Sol el serbest. Hafif nefes. |
| `Pike_Ready` | 61 | 2,0 sn | ✔ | **Hazır duruş:** kargı alçakta, öne uzatılmış, iki elle. Sağ el arka kalçada, sol el 0,4 m önde. Sol ayak önde, dizler kırık, gövde yana dönük. |
| `Pike_Attack` | 35 | 1,13 sn | ✔ | Hazır duruştan geri çekme (10), **16. karede öne itme** (el 0,25 m ileri), geri dönüş. Savurma yok. |

### `Klipler_Arkebuz.fbx`

| Klip | Kare | Süre | Döngü | Ne yapıyor |
|---|---|---|---|---|
| `Arquebus_Idle` | 61 | 2,0 sn | ✔ | Tüfek sağ bacağın yanında dik, **namlu yukarı**, sağ el kabza bileğinde. Dipçik yerden ~10 cm yukarıda. |

- Göğüs önünde çapraz tutuş denendi. Bu modelin büyük başı ve kısa kolları yüzünden tüfek yüzün ve gövdenin içinden geçti; yan tutuş seçildi.

### `Klipler_Carpisma.fbx`

| Klip | Kare | Süre | Döngü | Ne yapıyor |
|---|---|---|---|---|
| `Sendele` (A1) | 22 | 0,70 sn | tek sefer | Göğse darbe: gövde ve baş geri (3. kare), iki küçük geri adım (6 ve 12), kollar dengede, silah elde. Son kare hazır duruş. **Geri kayma 0,21 m.** |
| `DusKalk` (A2) | 61 | 2,0 sn | tek sefer | Sırt üstü düşüş (0–9, 0,3 sn), kısa yatış (9–20), dirseğe kalkış (28), oturma (36), dizden kalkış (46), ayakta (56). Silah elde. Ölümden farkı: düşüş kısa, kalkış açık. **Kalça yatarken en fazla 0,35 m geride, son karede 0,13 m.** |

### `Klipler_Itisme.fbx`

| Klip | Kare | Süre | Döngü | Ne yapıyor |
|---|---|---|---|---|
| `SavasDurusu` (A3) | 73 | 2,4 sn | ✔ | Hazır bekleme: silah önde, dizler kırık, gövde hafif öne. İki derin soluk (omuzlar ve gövde iner kalkar). |
| `GeriYuru` (A4) | 33 | 1,07 sn | ✔ | Yüzü ileride, kısa temkinli geri adımlar (adım 0,22 m), silah önde. Bir adım çifti. |
| `Itis` (A5) | 37 | 1,2 sn | ✔ | Sol omuz önde, gövde öne eğik, sol el öne dayalı, silah göğüs önünde. Kısa itici adımlar. |
| `PanikKos` (A6) | 41 | 1,33 sn | ✔ | Kaçış koşusu: gövde öne eğik, kollar düzensiz. Silah sağ elde geriye sarkıyor (atılmadı). **İki adım çifti**; ikincisinde omzunun üstünden geriye bakıyor. |

- `Pike_Attack` itiş anında (16. kare) sol el sapa 15 cm kısa kalıyor; kargı sol elin içinden kayıyormuş gibi okunur.
- Bu genel kliplerde silah sağ elde. Önizlemede Katzbalger kullanıldı; kılıç, teber, kargı ve tüfekle aynı soketle çalışır.
- Uzun silahlarda (kargı) `Itis` ve `PanikKos` sırasında silah yere ya da yan askere değebilir. Oyunda kargılılara bu iki klipte kargı yerine `Pike_Ready` / koşu düşünülebilir.
- `Itis` için kalkan yok; sol el öne dayanıyor ("omuz ve el ile yüklenme").

## Süvari klipleri: `Klipler_SuvariCarpisma.fbx` (at + binici tek iskelet)

| Klip | Kare (24 fps) | Süre | Döngü | Ne yapıyor |
|---|---|---|---|---|
| `SahaKalk` (S1) | 31 | 1,25 sn | tek sefer | Arka bacaklar çöker (5). **11–19. karede ~44° şaha kalkış**, ön ayaklar havada çırpınır. İniş (23–26), toparlanma. Binici öne eğilir, mızrak elde, ucu yukarı kalkar. **Geri kayma 0,42 m.** |
| `AtSendele` (S2) | 17 | 0,67 sn | tek sefer | Baş aşağı ve geri, iki küçük geri adım. Binici geri sarsılıp öne düşer. **Geri kayma 0,24 m.** |
| `AtGeriAdim` (S3) | 33 | 1,33 sn | ✔ | At geri geri yürür (yürüyüş tersten), baş hafif yukarıda. Binici dik, mızrak dik. |
| `AtPanik` (S4) | 33 | 1,33 sn | ✔ | Dörtnal (iki adım). At başını sallar, binici çok öne eğik, mızrak geriye yatık. Binici ikinci adımda geriye bakar. |

- Toynaklar her karede yere basacak şekilde kök dikey olarak düzeltiliyor. Bu yüzden panik dörtnalında havada kalma anı yok.
- `AtPanik`'te mızrağın dip ucu atın sağrısına çok yakın geçiyor (~4 mm). Oyunda hafif kesişme görülebilir.
- Binici ve at sipahi modeli. Yeni süvari modelleri (Görev 2) aynı iskelet düzeninde gelirse klipler aynen çalışır.

## Gaskon ve Tudor sadeleştirme (Görev 4), Fransız arbaletçi
Gaskon modelinin köşeleri birbirine kaynaklanmamıştı (her üçgen ayrı). Önce kaynaklandı, sonra Decimate yapıldı. Değerler UV dikişleriyle bölünmüş köşe sayısıdır:

| Model | Köşe önce → sonra | Üçgen önce → sonra |
|---|---|---|
| `Fransa_GaskonArkebuzcu` | 24.402 → **3.495** | 8.192 → 2.999 |
| `Ingiltere_UzunYayOkcusu` | 4.698 → **2.795** | 5.874 → 2.998 |
| `Fransa_Arbaletci` | 6.304 → **3.166** (yalnızca kaynak) | 3.137 (aynı) |

- Kemikler, ağırlıklar, UV, doku ve maske aynı kaldı. Önce/sonra görüntüsü gözle karşılaştırıldı, fark görülmedi.
- Fransız arbaletçi de bütçe üstündeydi (6.304), o da düzeltildi.
- Gaskon'un animasyon dokusu kabaca 7 kat küçülmeli (172 MB → ~25 MB). Ölçüm Unity'de yapılmadı.

## Önizleme
- `Onizleme_Klip_<Klip>.mp4`: her yeni klip için.
- `Onizleme_SuvariCarpisma_Tablo.png`
- `Onizleme_Piyade_Tablo.png`
- `Onizleme_Arkebuz.png`
- `Onizleme_Sadelestirme.png`

Unity'de denenmedi.

**Sıradaki:** Görev 2 (gendarme, Habsburg ağır süvarisi, demi-lancer), Ahmet'in Meshy modelleri gelince. Sonra Görev 5 (akıncı, argoulet, border reiver) ve Görev 6.
