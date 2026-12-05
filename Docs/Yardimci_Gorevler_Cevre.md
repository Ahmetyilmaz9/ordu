# Çevre assetleri: savaş alanı için yapılacaklar

> **Kime:** Blender'da çalışan yardımcı (ve onun Claude'u).
> **Oyun:** "Ordu", 16. yüzyılda geçen Osmanlı sahra savaşı RTS'i. Unity 6, URP kullanılıyor. Kamera yüksekten
> ve eğik bakıyor (Total War gibi). Sahada aynı anda ~2.000 asker oluyor.
> **Neden şimdi:** Savaş mekanikleri bitince haritalar kurulacak. O zamana kadar bu parçalar hazır olursa
> haritayı birkaç günde kurabiliriz. Şu an zemin düz gri.
> Genel ölçek ve dışa aktarma kuralları `Docs/Modelci_Rehberi.md` ve `Docs/Yardimci_Gorevler_Topcu.md`
> dosyalarındakiyle aynı. Kısa hali aşağıda.

**Mekân:** Balkanlar ve Macaristan ovası, Anadolu bozkırı. Mohaç gibi geniş ovalar, dere kenarları, seyrek
koruluklar, tarlalar ve küçük köyler. Yaz sonu havası: sararmış ot, toz, kuru toprak.

---

## Her dosyada geçerli kurallar

- **Ölçek:** 1 birim = 1 metre. İş bitince **Apply → All Transforms** yap.
- **Origin noktası:** nesnenin **taban ortasında** ve z = 0'da olsun. Ağaçta bu nokta gövdenin dibidir.
  Modüler parçalarda (çit, duvar) origin **bir uçta** olsun ki parçalar uç uca eklenebilsin.
- **Yön:** belirgin bir önü olan nesnelerde (çadır kapısı, araba oku, ev kapısı) ön taraf **-Y** yönüne baksın.
- **FBX ayarları:** Apply Transform **açık**, Forward = **-Z**, Up = **Y**. Dokular FBX'in yanında PNG olarak
  dursun.
- **LOD (uzaklık detayı):** Ağaç, çalı ve binalarda aynı dosyaya üç sürüm koy: `Ad_LOD0` (tam), `Ad_LOD1`
  (~%30), `Ad_LOD2` (çok sade). Unity bu adları görünce uzaklık geçişlerini kendisi kurar.
- **Renk kuralı (önemli):** Takımlar **kırmızı ve mavi**. Askerlerin sahada hemen seçilebilmesi için çevrede
  doygun kırmızı ve mavi **olmasın**. Renkler toprak, haki, sarımsı yeşil ve gri tonlarında, hafif soluk
  olsun. Askerlerden daha parlak hiçbir şey olmamalı.
- **Kaynak ve lisans:** Ya kendin yap ya da **CC0** lisanslı kaynak kullan: Poly Haven (doku, HDRI, bazı
  modeller), ambientCG (doku), Quaternius ve Kenney (alçak poligon bitki). Meshy de olur. Her teslimde
  `NOTLAR.md` dosyasına neyin nereden geldiğini yaz. Lisansı belirsiz hiçbir şey kullanma.
- **Saydamlık (yaprak, ot):** Alfa kanallı PNG kullan. Yaprak yüzeyleri iki taraftan da görünmeli. Ya iki
  yüzlü yap ya da Ahmet'e "iki yüzlü malzeme gerek" diye not düş.

**Üçgen ve doku sınırları** (sahada askerlerle birlikte duracaklar; aşmamaya çalış):

| Tür | LOD0 | LOD1 | LOD2 | Doku |
|---|---|---|---|---|
| Ağaç | ≤ 4.000 | ≤ 1.200 | ≤ 150 (çapraz kartlar) | 2048 (gövde ve yaprak aynı atlas) |
| Çalı | ≤ 1.500 | ≤ 400 | ≤ 60 | 1024 |
| Ot / çiçek öbeği | ≤ 64, LOD yok | | | bütün otlar **tek** 1024 atlasta |
| Kaya | ≤ 1.500 | ≤ 400 | ≤ 100 | 1024 |
| Bina | ≤ 5.000 | ≤ 1.500 | ≤ 300 | 2048 |
| Küçük nesne (fıçı, sandık, kalkan) | ≤ 800, LOD yok | | | 512 |

---

## Öncelik 1: Zemin dokuları (en çok göze çarpan iş bu)

Kameradan bakınca ekranın büyük kısmını zemin kaplıyor, bu yüzden ilk iş bu. Her doku **döşenebilir**
(kenarları birbirine dikişsiz uyan), **2048×2048** boyutunda ve 1 karesi yaklaşık **4×4 m** alanı kapsasın.

Her doku için üç dosya: `_Albedo.png` (renk), `_Normal.png` (OpenGL biçiminde) ve mümkünse `_Mask.png`
(R kanalı = pürüzlülük, G kanalı = yükseklik). Poly Haven ve ambientCG'den alıp renk ayarı yapmak yeterli.

| Ad | Ne |
|---|---|
| `Zemin_Cimen` | kısa yeşil-sarı çimen, ana zemin |
| `Zemin_KuruOt` | sararmış kuru ot, bozkır |
| `Zemin_Toprak` | çıplak kuru toprak |
| `Zemin_Camur` | ıslak, ezilmiş çamur (dere kenarı, ordunun çiğnediği yer) |
| `Zemin_Yol` | araba izli toprak yol |
| `Zemin_Tarla` | sürülmüş tarla, sıra sıra çizgili |
| `Zemin_Kaya` | kayalık yamaç |
| `Zemin_Kum` | dere kumu, çakıl |

**Kontrol:** Blender'da 40×40 m bir düzleme 10×10 döşeyip yukarıdan bak. Tekrar eden desen göze
batmamalı, belirgin tek bir leke olmamalı.

---

## Öncelik 2: Bitki örtüsü

**2a. Ot öbekleri (6–8 çeşit).** Birbirini kesen 3–5 düz kart, yükseklik 0,3–0,7 m. Çeşitler: kısa çimen,
uzun kuru ot, çiçekli ot (sarı ya da beyaz; mor olabilir, **kırmızı ya da mavi olmasın**), devedikeni, sazlık
(1–1,5 m, dere kenarı için), buğday ya da başak öbeği (tarla için). Hepsi **tek bir atlası** paylaşsın.
Haritaya on binlerce kopya serpileceği için ucuz olmaları şart.

**2b. Ağaçlar (4 tür, her türden 2–3 farklı biçim).**

| Tür | Boy | Not |
|---|---|---|
| Meşe | 10–15 m | geniş, yuvarlak taç; ovanın ana ağacı |
| Kavak | 15–20 m | ince ve uzun; dere ve yol boyunca sıra halinde |
| Söğüt | 8–12 m | sarkık dallar; dere kenarı |
| Çam ya da karaçam | 12–18 m | tepe ve yamaçlar için |

Ayrıca **1–2 kuru ağaç** (yaprak yok) ve **2 kütük** yap; savaş alanına iyi gidiyorlar.
Blender'ın ücretsiz **Sapling Tree Gen** eklentisi ya da Quaternius'un ağaçları iyi bir başlangıç.
LOD2 için 2–3 çapraz kart yeterli: ağacın yandan resmi kartın üzerine basılır.

**2c. Çalılar (3–4 çeşit).** 0,8–2 m. Böğürtlen ya da yabani gül çalısı, ardıç, kuru çalı.

**2d. Kayalar (6 boy).** 0,3 m'lik taştan 4 m'lik kaya bloğuna kadar. 2–3 tanesi yassı olsun
(yamaçta toprağa gömülü gibi durması için). Hepsi tek bir doku paylaşabilir.

---

## Öncelik 3: Savaş alanı ve ordugâh hissi

**3a. Osmanlı ordugâhı** (oyuncunun başlangıç tarafına konacak, savaş sahnesinin arka planı):
- Çadırlar: 3 boyda **asker çadırı** (konik ya da sivri), 1 büyük **otağ** (komutan çadırı, ~8×6 m, süslü).
  Renkler beyaz, krem ve soluk yeşil; **kırmızı süs olmasın** (takım rengiyle karışır).
- Sancak direği (bayrak ayrı nesne olsun; kodla takım rengine boyanacak).
- Kazan ve ocak (yeniçeri kazanı), sandıklar, eğer ve semer yığını, silah sehpası, at bağlama direği.

**3b. Tabur cengi arabası.** Osmanlı'nın zincirle bağlanmış savaş arabaları. İleride oynanışa da girebilir.
- Dört tekerlekli ağır ahşap araba, ~4×2 m. Yan tahtaları yüksek.
- Parçalar ayrı nesne: `Body`, `Wheel_FL`, `Wheel_FR`, `Wheel_BL`, `Wheel_BR`.
- Bir de **devrik** sürümü olsun (enkaz olarak kullanılacak).

**3c. Savaş enkazı** (savaştan sonra ya da önce sahaya serpiştirilecek). Hepsi küçük ve ucuz olsun:
- Yerde kırık kargı ve mızrak, düşmüş kalkan, miğfer, kırık ok demeti, gülle.
- Kırık tekerlek, devrik fıçı, yarı gömülü top namlusu.
- Toprağa saplanmış oklar (5–10 oklu küçük öbek).

**3d. Zemin izleri (decal).** Düz kare üzerine alfa kanallı PNG, 1024×1024:
- Gülle çukuru (yanık ve savrulmuş toprak), at nalı ve ayak izi şeridi, araba tekerleği izi, ezilmiş ot
  lekesi, kül lekesi (ocak yeri).

---

## Öncelik 4: Köy ve yapılar (haritada siper ve hedef noktası olacaklar)

- **Köy evi** 2–3 çeşit: Balkan ya da Macar kırsal evi; kerpiç ya da ahşap, saz veya kiremit çatı.
  ~6×8 m.
- **Ahır ya da samanlık**, **saman yığını** (2 boy), **kuyu**, **yel değirmeni** ya da **su değirmeni**.
- **Küçük kilise** (Mohaç gibi Macar ovası haritaları için) ve **küçük mescit** (Anadolu haritaları için).
- **Ahşap köprü** (12–15 m, dere üstü). Ayrıca 1–2 tane **taş köprü** kemeri.
- **Modüler çit:** ahşap çit (3 m'lik parça), taş duvar (3 m'lik parça), kırık ve yıkık sürümleri.
  Uç uca eklenince boşluk kalmamalı.
- **Yıkık ve yanmış ev** sürümü: aynı evin çatısı çökmüş hali.

---

## Öncelik 5: Gökyüzü ve atmosfer

- **HDRI gökyüzü** 2–3 tane: Poly Haven'dan bulutlu yaz öğleden sonrası, sisli sabah, kızıl gün batımı.
  4K **.exr** formatında. Hiçbir şey modellemek gerekmiyor, uygun olanları seçip ver.
- **Duman ve toz dokusu:** top ve tüfek dumanı için alfa kanallı 4×4 kare animasyon karesi atlası
  (512×512 ya da 1024×1024), beyazımsı gri.

---

## Teslim

Her öncelik bitince yolla; hepsini birlikte bekleme. Klasör yapısı:

```
Assets/Art/Environment/Terrain/      Zemin_*.png
Assets/Art/Environment/Grass/        Ot_*.fbx + Ot_Atlas.png
Assets/Art/Environment/Trees/<Tür>/  Mese_A.fbx ... (+ dokular)
Assets/Art/Environment/Bushes/
Assets/Art/Environment/Rocks/
Assets/Art/Environment/Camp/         Cadir_*, Otag, Sancak, Kazan ...
Assets/Art/Environment/Wagon/        TaburArabasi.fbx, TaburArabasi_Devrik.fbx
Assets/Art/Environment/Debris/
Assets/Art/Environment/Decals/
Assets/Art/Environment/Village/
Assets/Art/Environment/Sky/          *.exr
NOTLAR.md                            her dosyanın kaynağı ve lisansı, varsa sorunlar
```

**En faydalı ilk teslim:** 8 zemin dokusu + 6 ot öbeği + 2 ağaç türü + kayalar. Bunlarla ilk gerçekçi
savaş alanı kurulabilir.

**Son kontrol (her teslimde):** Blender'da 50×50 m'lik bir alana yolladığın parçaları yerleştir. Kamerayı
~60 m yükseğe, 45° eğik koy ve bir ekran görüntüsü al; görüntüyü teslime ekle. Ortada 1,7 m boyunda
kırmızı ve mavi birer kutu dursun (asker yerine). Kutular hâlâ hemen göze çarpıyorsa renkler doğrudur.

---

## Kendi Claude'una verebileceğin istem

> Blender'da bir strateji oyunu için çevre assetleri hazırlayacağım. Ekteki `Yardimci_Gorevler_Cevre.md`
> dosyasındaki işleri öncelik sırasıyla yapmama yardım et. Her iş için Blender Python (bpy) betiği yaz ya da adım
> adım ne yapacağımı söyle. Ölçek, origin, LOD adları, üçgen sınırları ve renk kuralına (kırmızı ve mavi yok)
> harfiyen uy. CC0 dışında kaynak önerme. Her teslimden önce son kontrolü benimle yap.
