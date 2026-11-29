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
