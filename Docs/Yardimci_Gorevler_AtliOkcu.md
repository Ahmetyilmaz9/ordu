# Atlı okçu klipleri (akıncı): iş listesi (12 Aralık 2026)

> **Kime:** Blender'da çalışan yardımcı (ve onun Claude'u).
> **Durum:** 7. partinin hepsi oyunda. Silahla yürüme, gendarme, ağır süvari, demi-lancer, kısa kargı ve üç hafif
> süvari (akıncı, border reiver, argoulet) çalışıyor. Teşekkürler.
> **Genel kurallar değişmedi:** `Docs/Modelci_Rehberi.md`, `Docs/Teslim/Milletler_NOTLAR.md` (el bağlama tabloları,
> `Cavalry_Rig`) ve `Docs/Yardimci_Gorevler_Suvari_Yuruyus.md` (A bölümü, süvari kuralları).

## Sorun

Akıncı oyunda **atlı okçu**: 55 m'den ok atıyor. Ama elinde yay yok, sipahinin klipleriyle oynuyor:
- ok atarken kılıcını savuruyor;
- yürürken ve beklerken elinde kılıç var.

Uzaktan bakan oyuncu akıncıyı sipahiden ayırt edemiyor, ok attığını da anlamıyor.

## Oyunun kuralı (klibi buna göre yap)

- **Akıncı ok atarken durur.** Oyunda bütün atıcılar yalnız dururken ateş ediyor, akıncı da öyle. Bu yüzden **asıl atış
  klibi duran atın üstünde.** Dörtnalda atış (B2) ileride kod değişirse kullanılacak; şimdilik isteğe bağlı.
- **Atış döngüsü 3,5 sn.** Önce atış klibi bir kez oynar (`Fire`). Sonra bir sonraki atışa kadar dolum klibi döner
  (`Reload`): yeni ok takma.
- **Okun çıktığı an** klibin ~%40'ında olsun (1,2 sn'lik klipte ~0,5. sn). Oyun oku atış komutu geldiği anda yolluyor;
  bırakış ne kadar erken olursa görüntü o kadar tutar.
- **Yakın dövüşte kılıç çeker.** Saldırı klibi (`Cavalry_Gallop_SwordSwing`) yerinde kalıyor. Yay o sırada gizlenir,
  kılıç görünür. Bunu oyun klip başına silah görünürlüğüyle kendisi yapıyor.

## Klipler

Kurallar sipahi klipleriyle aynı:
- `Cavalry_Rig`, 31 kemik, adlar birebir;
- 30 fps, **yerinde** (kök hareketi yok);
- akıncı modeli üzerinde yapılır.

**Yay sol elde, ok sağ elde çekilir.**

| # | Klip | Süre | Döngü | Ne yapıyor |
|---|---|---|---|---|
| **A1** | `HorseArcher_Shot` | ~1,2 sn | tek sefer | **At duruyor** (`Cavalry_Idle`'daki gibi hafif nefes). Binici yayı kaldırır, sağ elle çeker (kiriş yanağa), bırakır (~0,5. sn), yayı biraz indirir. Gövde hedefe (öne) dönük. |
| **A2** | `HorseArcher_Nock` | ~2 sn | döngü | At duruyor. Binici sağ eliyle sağ kalçadaki sadaktan ok alır, yaya takar, yay yarı kalkık bekler. Döngünün sonu başıyla birleşsin. |
| **A3** | `HorseArcher_Idle` | 2 sn | döngü | At duruyor, yay sol elde aşağıda, eyerin önünde. Sipahi `Cavalry_Idle` ile aynı at hareketi. |
| **A4** | `HorseArcher_Walk` | 1 adım döngüsü | döngü | `Cavalry_Walk` ile **aynı at hareketi**, binici yayı sol elde dik tutuyor. |
| **A5** | `HorseArcher_Gallop` | 1 adım döngüsü | döngü | `Cavalry_Gallop` ile **aynı at hareketi**, yay sol elde gövdeye yakın, binici öne eğik. |
| **B1** *(isteğe bağlı)* | `HorseArcher_Gallop_Shot` | ~1,2 sn | tek sefer | Dörtnalda binici gövdesini sola döndürür, çeker, bırakır, geri döner. At `Cavalry_Gallop` döngüsünde. |
| **B2** *(isteğe bağlı)* | `HorseArcher_Parthian` | ~1,2 sn | tek sefer | Dörtnalda **geriye dönüp** atış (kaçarken atış). |

- **At hareketi:** A4 ve A5'te at, sipahi kliplerinin **aynısı** olsun. Kopyala, yalnız binicinin kollarını ve gövdesini
  değiştir. Böylece oyundaki hızla uyumu bozulmaz.
- **Öncelik:** A1 → A3 → A4/A5 → A2 → B. A1 ve A3 gelirse akıncı oyunda okçu gibi görünür; gerisi cila.

## Yay modeli

- **İlk tercih:** Osmanlı okçusunun kompozit yayı (`Assets/Art/Models/Weapons/Bow`) atlı ölçeğinde (×0,72). Yeni model
  gerekmez.
- **Daha kısa bir atlı yayı istersen:** ayrı FBX olarak yolla:
  - yer: `Weapons/Atli_Yay/Atli_Yay.fbx`;
  - boy ~1,0 m (atlı ölçeğinden önce);
  - origin tutma noktasında (yayın ortası);
  - ~300 üçgen.
- **Sadak** (ok kılıfı) modelin parçası olabilir, sağ kalçada, `hips` kemiğine bağlı.
- **Ok:** oyunda uçan ok zaten var, klipte ok modeli gerekmez. Çekiş sırasında ince bir ok istersen yay FBX'ine
  ayrı nesne olarak ekle, onu da yazarız.

## El bağlama (bizim için ölçü)

Yay **sol elde** (`hand.L`) ve dönüşsüz bağlanacak, mızrak gibi. NOTLAR'a şunları yaz:
- **`hand.L` dinlenme pozu:** avuç içindeki tutma noktasının kemiğe göre konumu (`handPos`);
- **yayın ekseni:** yayın yukarı ucunun yönü (`handTip`);
- **avucun baktığı yön** (`handPalm`).

Bu, 3. partideki `Suvari_Mizragi` tablosunun sol el karşılığı.

## Teslim

```
Assets/Art/Animations/Klipler_AtliOkcu.fbx      (A1–A5, varsa B1–B2; akıncı modeliyle, Cavalry_Rig)
Assets/Art/Models/Weapons/Atli_Yay/...          (yalnız yeni yay yaptıysan)
Docs/Teslim/Milletler_NOTLAR.md                 (klip adları, süreler, bırakış karesi, hand.L ölçüsü)
```

**Kontrol listesi:**
- [ ] Klip adları tablodakiyle birebir.
- [ ] A1'de okun bırakıldığı kare NOTLAR'da yazıyor.
- [ ] A4/A5'te atın bacakları sipahi klipleriyle kare kare aynı (yan yana mp4).
- [ ] Yay sol elde, çekişte kiriş yanağa geliyor, yay gövdeye ya da at başına girmiyor.
- [ ] Yukarıdan (oyun kamerası) bakınca atış uzaktan okunuyor: yay kalkık, kol geride.
- [ ] Her klip için önizleme mp4'ü (önceki partiler gibi).
