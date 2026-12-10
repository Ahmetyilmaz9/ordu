# Eksik modeller ve klipler: güncel iş listesi (10 Aralık 2026)

> **Kime:** Ahmet (Meshy) ve Blender'da çalışan yardımcı (ve onun Claude'u).
> **Durum:** Dört millet oyunda ve dengede: Osmanlı, Habsburg, Fransa, İngiltere. Bazı birimler geçici olarak
> başka birimin modelini kullanıyor. Bu liste, bu geçici modellerin yerine gerçeklerini koymak için.
> **Kurallar değişmedi:** `Docs/Modelci_Rehberi.md` (Bölüm 1–4) ve `Docs/Yardimci_Gorevler_Milletler.md` ("Her modelde
> geçerli kurallar", "Süvariler", "Teslim", kontrol listesi). Burada yalnız **ne eksik** ve **hangi sırayla** yazıyor.

**İş bölümü aynı:** Ahmet modeli Meshy'de üretir, rig'ler ve Mixamo'dan temel klipleri alır. Yardımcı Blender'da
ölçeği ve yönü düzeltir, takım maskesini elle boyar, silahı ayırır, eksik klipleri türetir ve NOTLAR.md yazar.

---

> **Güncel (10 Aralık):** Görev 1, 3 ve 4 bitti ve oyunda. Süvari ve komutan işleri (Görev 2, 5, 6) artık
> `Docs/Yardimci_Gorevler_Suvari_Yuruyus.md`'de, silahla yürüme klipleri ve kısa kargıyla birlikte. İkisi çelişirse oradaki geçerli.

## Şu an oyunda geçici olanlar

| Birim | Şu an ne kullanıyor | Gereken |
|---|---|---|
| Habsburg ağır süvari | Osmanlı sipahi modeli | kendi modeli (Görev 2) |
| Fransa gendarme | Osmanlı sipahi modeli | kendi modeli (Görev 2) |
| İngiltere demi-lancer | Osmanlı sipahi modeli | kendi modeli (Görev 2) |
| İngiliz arkebüzcü | billman gövdesi | gövde kalabilir; yalnız silah değişir |
| Habsburg, Fransa ve İngiltere komutanı | Osmanlı komutanı (sipahi modeli) | kendi modelleri (Görev 6) |
| Habsburg, Fransa ve İngiltere topçu neferi | Osmanlı topçu neferi | kendi modelleri (Görev 6) |
| Bütün kargılılar | genel Mixamo kombosu (kargı savruluyor) | kargı klip seti (Görev 3) |

**Hiç olmayan birimler** (model gelince oyuna eklenecek): Osmanlı **akıncı**, Fransız **argoulet**, İngiliz
**border reiver** (Görev 5).

---

## Görev 1: Arkebüz silahı (küçük iş, üç birimi birden düzeltir)

- Dosya: `Assets/Art/Models/Weapons/Arkebuz/Arkebuz.fbx` (+ 512 PNG).
- Diğer silahlarla aynı kurallar: **dikey** (namlu ucu +Z), **origin sağ elin tuttuğu yerde** (kabza, tetiğin hemen
  arkası), boy **~1,3 m**, **~300 üçgen**. El bağlama tablosu `Docs/Teslim/Milletler_NOTLAR.md`'de.
- Görünüş (1500–1550): ahşap kundak, düz ve uzun demir namlu, yan tarafta fitilli kilit (serpantin). Dipçik kısa ve
  aşağı eğik; omuza değil yanağa dayanır. Namlu ucu genişlemesin (o tromblon).
- Meshy istemi: *"16th century matchlock arquebus, wooden stock, long iron barrel, serpentine match lock, low poly,
  game weapon"*.
- Bilinen sorun: arkebüzcüler dururken namlu yere bakıyor. Silah atış pozuna göre bağlı, bekleme klibinde de öyle
  kalıyor. Görev 3'teki **arkebüz bekleme** klibi bunu çözer.

## Görev 2: Ağır süvari gövdeleri (en çok fark yaratacak iş)

Üç milletin imza ya da ağır süvarisi şu an Osmanlı sipahisi gibi görünüyor. Fransa'nın en güçlü birimi gendarme,
ama oyuncu onu uzaktan sipahiden ayıramıyor.

- **Yapı Sipahi modelindeki gibi:** at ve binici tek birleşik model, aynı iskelet düzeni, aynı ölçek. Sipahi FBX'ini
  referans olarak aç. Bütçe: at + binici birlikte **~5.000 üçgen**.
- **Klipler hazır:** `Klipler_MizrakSarji.fbx` (koltuk altında mızrak, yürüyüş, koşu, çarpışma) var. Mızrak silahı da
  hazır: `Weapons/Suvari_Mizragi`. Yeni modellerde bu klipler çalışmalı; Idle ve Dying de eklenmeli.
- **Her biri uzaktan ayırt edilmeli.** Fark başlıktan, zırhın hacminden ve at örtüsünden gelsin:

| Birim | Siluet | Meshy istemi |
|---|---|---|
| **Gendarme** (Fransa, imza) | oyundaki en ağır görünüş: tam plaka zırh, kapalı miğfer, **büyük tüy demeti**, **yere kadar inen at örtüsü** | *"French gendarme heavy cavalry 1515, full plate armor, closed armet helmet with huge plume, horse with long caparison reaching the ground, stylized low poly, same style as reference"* |
| **Ağır süvari** (Habsburg) | tam zırh, kapalı miğfer, küçük tüy; at **plaka zırhlı** (barding), örtü kısa | *"Habsburg men-at-arms heavy cavalry 1520, full plate armor, closed helmet with small plume, horse with steel barding, stylized low poly, same style as reference"* |
| **Demi-lancer** (İngiltere) | **yarım zırh** (göğüs + kol, bacak açık), açık miğfer, tüysüz; at zırhsız, sade eyer | *"English demi-lancer 1520, half armor, open burgonet helmet, no plume, unarmored horse with simple saddle, stylized low poly, same style as reference"* |

- **Takım maskesi:** at örtüsü ve binicinin kumaşı beyaz. Gendarme'nin yere kadar örtüsü takım rengini en iyi taşıyan
  yer olacak.

## Görev 3: Klip setleri (Blender, tek referans modelde)

> **Güncel:** klip işleri artık `Docs/Yardimci_Gorevler_Animasyon.md`'de tek listede (yeni savaş klipleriyle birlikte,
> öncelik sırasıyla). Aşağıdaki tablo oraya taşındı; ikisi çelişirse oradaki geçerli.

Kurallar Görev 0'dakiyle aynı: yerinde, tek referans model, set başına ayrı FBX
(`Assets/Art/Animations/Klipler_<Set>.fbx`).

| Klip seti | Klipler | Neden |
|---|---|---|
| **Kargı** (`Klipler_Kargi`) | bekleme (kargı dik), **hazır duruş** (kargı alçak, öne uzatılmış, iki elle), **saldırı döngüsü** (öne itme ve geri çekme; savurma yok) | Bütün kargılılar (Osmanlı, Habsburg, İsviçre, İngiliz) şu an kargıyı kılıç gibi savuruyor |
| **Arkebüz** (`Klipler_Arkebuz`) | bekleme (tüfek omuzda ya da göğüs önünde, namlu yukarı) | Dururken namlu yere bakıyor (Görev 1) |
| **Geri yürüme** (`Klipler_Temel` içine ya da ayrı) | yerinde geri yürüme | Oyunda "yönü koruyarak geri çekil" emri var; asker şimdi geri giderken ileri yürüme klibi oynatıyor |

## Görev 4: Gaskon arkebüzcüyü sadeleştir

- Gaskon modeli **20.019 vertex** (bütçe 3.000–5.000). Oyunda çalışıyor ama animasyon dokusu 172 MB tutuyor (diğerlerinin çoğu
  20–45 MB) ve bu yüzden git'e konamıyor.
- Hedef: **≤ 5.000 vertex**, görünüş aynı kalsın (Blender Decimate, ardından gözle kontrol).
- Aynı iş daha hafif olarak Tudor okçu için de geçerli (5.874 üçgen → ~3.000), ama acil değil.

## Görev 5: Yeni hafif süvariler (oyuna yeni birim ekler)

Süvari yapısı Görev 2'deki gibi (Sipahi referans, ~5.000 üçgen, at + binici tek model). Bunlar **hafif**: küçük at,
zırh az, hızlı görünsün.

| Birim | Millet | Siluet | Silah | Meshy istemi |
|---|---|---|---|---|
| **Akıncı** | Osmanlı (imza) | kürk kalpak, kısa kaftan, kurt postu ya da kürk pelerin, zırhsız; küçük at | yay + kılıç | *"Ottoman akinci light cavalry raider, fur kalpak hat, short kaftan, fur cape, no armor, riding a small light horse, stylized low poly, same style as reference"* |
| **Argoulet** | Fransa | hafif zırh, açık miğfer (morion değil, burgonet); orta at | kısa tüfek ya da kılıç | *"French argoulet light cavalry 1520, light armor, open helmet, riding a light horse, stylized low poly, same style as reference"* |
| **Border reiver** | İngiltere | **çelik başlık** (steel bonnet), dolgulu ceket, küçük tüylü at | kılıç + kısa mızrak (`Mizrak_Kisa` var) | *"English border reiver 1520, steel bonnet helmet, padded jack coat, riding a small shaggy pony, stylized low poly, same style as reference"* |

Atlı okçu klibi (koşarken yana dönüp ok atma) akıncı için gerekecek. İlk sürümde sipahinin klipleri kullanılabilir;
klip sonra eklenir.

## Görev 6: Komutanlar ve topçu neferleri (en son)

Bunlar sahada az görünüyor, şimdilik Osmanlı modelleri iş görüyor.

- **Komutanlar** (atlı, süslü, uzaktan "lider" okunmalı): Habsburg (süslü zırh, pelerin, büyük tüy), Fransa (zambak
  işlemeli pelerin, altın zırh süsü; kırmızı ya da mavi olmasın), İngiltere (Tudor tarzı zırh, kısa pelerin).
- **Topçu neferleri:** Habsburg için Landsknecht gövdesi (tüysüz bere), Fransa için aventurier gövdesi, İngiltere için
  billman gövdesi yeter. Yeni model gerekmeyebilir; gövde aynı, kıyafet sadeleştirilmiş.

---

## Sıra ve teslim

**Sıra:** Görev 1 (arkebüz) → Görev 2 (gendarme önce, sonra ağır süvari ve demi-lancer) → Görev 3 (kargı klipleri
önce) → Görev 4 → Görev 5 → Görev 6. Her parça bitince yolla, hepsini birlikte bekleme.

**Teslim yerleri** önceki gibi:
```
Assets/Art/Models/<Millet>_<Birim>/<Millet>_<Birim>.fbx   (+ doku, + _TeamMask.png)
   örnek: Fransa_Gendarme, Habsburg_AgirSuvari, Ingiltere_DemiLancer, Osmanli_Akinci
Assets/Art/Models/Weapons/Arkebuz/Arkebuz.fbx
Assets/Art/Animations/Klipler_<Set>.fbx
NOTLAR.md   her teslim: üçgen/vertex sayısı, boy, içerdiği klipler, sorunlar
```

Kontrol listesi `Docs/Yardimci_Gorevler_Milletler.md`'nin sonunda. Süvarilerde ek olarak: at ve binici **Sipahi ile
yan yana** ekran görüntüsü (aynı ölçekte, ama başlıktan ve at örtüsünden hemen ayırt ediliyor).

**Bayrak amblemleri tamam ve oyunda** (`Assets/Art/Flags/`): her bölük bayrağında milletin amblemi görünüyor.

---

## Kendi Claude'una verebileceğin istem

> Blender'da bir strateji oyunu için asker ve süvari modellerini hazırlayacağım. Ekteki
> `Yardimci_Gorevler_Eksikler.md` dosyasındaki görevleri sırayla yapmama yardım et; genel kurallar
> `Yardimci_Gorevler_Milletler.md` ve `Modelci_Rehberi.md` dosyalarında. Her iş için Blender Python (bpy) betiği yaz
> ya da adım adım ne yapacağımı söyle. Süvarilerde Sipahi modelinin yapısını ve ölçeğini referans al. Ölçek, yön,
> Mixamo iskeleti, vertex sınırı ve takım maskesi kurallarına harfiyen uy. Her teslimden önce kontrol listesini benimle
> birlikte doğrula.
