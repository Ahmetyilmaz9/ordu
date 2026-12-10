# Animasyon iş listesi: gerçekçi savaş klipleri (10 Aralık 2026)

> **Kime:** Blender'da çalışan yardımcı (ve onun Claude'u).
> **Neden:** Oyuna gerçekçi savaş mekanikleri eklendi: hücum çarpması, hat itişmesi, dövüşte nefeslenme, dağınık
> kaçış. Bazı hareketler şu an **klipsiz, modeli eğerek** taklit ediliyor; sağlam görünmüyor. Bu liste o klipleri ister.
> **Genel kurallar değişmedi:** `Docs/Modelci_Rehberi.md` Bölüm 1 (Mixamo iskeleti, **yerinde**, Apply Transform,
> Leaf Bones kapalı, Forward -Z / Up Y) ve `Docs/Yardimci_Gorevler_Milletler.md` Görev 0 (tek referans modelde yap,
> set başına ayrı FBX). Eski listedeki klipler (`Yardimci_Gorevler_Eksikler.md` Görev 3: kargı, arkebüz bekleme,
> geri yürüme) hâlâ geçerli; aşağıda yerleri sıraya kondu.

---

## Oyunda şu an ne oluyor, ne eksik

| Oyundaki olay | Şu an nasıl görünüyor | Gereken klip |
|---|---|---|
| Hücumla çarpılan ön saf geri savruluyor | asker dimdik geriye kayıyor, gövde 25° geriye **eğiliyor** | **Sendeleme** (A1) |
| Sert çarpmada bazı askerler yere düşüp kalkıyor | asker **tahta gibi 80° devriliyor**, sonra dikiliyor | **Düşüp kalkma** (A2) |
| Kargı duvarına çarpan atlılar geri sekiyor | at ve binici birlikte 30° **geriye eğiliyor** | **At şaha kalkma** (S1) |
| Dövüşte askerler sırayla geri çekilip nefesleniyor | **sıradan bekleme** klibi oynuyor (silah aşağıda, rahat) | **Savaş duruşu** (A3) |
| Hat geri itiliyor, bölük yönünü koruyarak geri çekiliyor | **ileri yürüme** klibi oynuyor (ayaklar ters) | **Geri yürüme** (A4) |
| Güçlü hat karşı hattı itiyor | normal saldırı döngüsü | **İtişme** (A5) |
| Kaçan bölük dağınık koşuyor | normal koşu | **Panik kaçışı** (A6) |
| Kargılılar | kargıyı kılıç gibi savuruyor | **Kargı seti** (eski Görev 3, burada A7) |

---

## Piyade klipleri (tek referans model; bütün piyadeler paylaşır)

Hepsi **yerinde**. Oyun klipleri 20 kare/sn'ye pişiriyor; her klip animasyon dokusunu büyüttüğü için **süreler kısa
kalsın** (aşağıdaki süreleri aşmayın).

| # | Klip (FBX içindeki ad önerisi) | Süre | Döngü | Ne yapıyor |
|---|---|---|---|---|
| **A1** | `Sendele` | 0,6–0,8 sn | tek sefer | Göğsüne darbe yemiş gibi: gövde geri, bir iki küçük geri adım, kollar dengeyi tutar, silah elde kalır, toparlanıp duruşa döner. Son kare bekleme pozuna yakın olsun. |
| **A2** | `DusKalk` | 1,8–2,2 sn | tek sefer | Sırt üstü düşer (0,3 sn), kısa yatar, dirsek ve dizden kalkar (~1 sn). Silah elde kalır. **Ölüm klibinden farklı olmalı**, oyuncu "öldü mü?" diye karıştırmasın: düşüş daha kısa, kalkış net. |
| **A3** | `SavasDurusu` | 2–3 sn | döngü | Hazır bekleme: silah önde, dizler hafif kırık, nefes nefese (omuzlar inip kalkar). Dövüşün arasında geri çekilen asker bunu oynatacak. |
| **A4** | `GeriYuru` | 1 adım çifti | döngü | Yüzü ileride, geri geri yürüme; silah önde, temkinli. (Eski Görev 3'teki "geri yürüme" bu.) |
| **A5** | `Itis` | 1–1,5 sn | döngü | Omuz ve kalkanla (kalkan yoksa silah sapıyla) öne yüklenme: gövde öne eğik, ayaklar yere basıp iter, küçük ileri adımlar. Hat itişmesinde öndeki saf. |
| **A6** | `PanikKos` | 1 adım çifti | döngü | Kaçış koşusu: gövde öne eğik, kollar düzensiz, ara ara omzunun üstünden geriye bakar. Silah tek elde sallanır (ya da atılmış gibi gizlenebilir; tercih senin, NOTLAR'a yaz). |

**Kargı seti (A7, eski Görev 3)**, `Klipler_Kargi.fbx`: bekleme (kargı dik), **hazır duruş** (kargı alçak, iki elle
öne uzatılmış), **saldırı döngüsü** (öne itme ve geri çekme; savurma yok). Kargı duvarı oyunda süvariyi durduran
şey; hazır duruş ve itme klibi bunu oyuncuya gösterecek.

**Arkebüz bekleme (eski Görev 3)**, `Klipler_Arkebuz.fbx`: tüfek omuzda ya da göğüs önünde, namlu yukarı. Şu an
dururken namlu yere bakıyor.

---

## Süvari klipleri (at + binici birleşik model, Sipahi / `Cavalry_Rig` yapısı)

Süvari modeli at ve biniciyi tek iskelette taşıyor; klipler de öyle olmalı (at ve binici birlikte hareket eder).
Referans: Sipahi FBX'i ve `Klipler_MizrakSarji.fbx`.

| # | Klip | Süre | Döngü | Ne yapıyor |
|---|---|---|---|---|
| **S1** | `SahaKalk` | 1,0–1,4 sn | tek sefer | Kargı duvarına çarpan at: ön ayaklarını kaldırıp şaha kalkar, geri bir iki adım atar, iner. Binici öne eğilip yeleye tutunur, mızrak elde. **Oyundaki en görünür yeni an; önce bu.** |
| **S2** | `AtSendele` | 0,6–0,8 sn | tek sefer | At çarpmada sendeler (baş aşağı, bir adım geri), binici sarsılır. Kargısız ama sert çarpmalar için. |
| **S3** | `AtGeriAdim` | 1 adım döngüsü | döngü | At geri geri adım atar; itilen ya da yönünü koruyarak çekilen süvari. |
| **S4** | `AtPanik` | 1 dörtnal döngüsü | döngü | Kaçış dörtnalı: at başını sallar, binici dağınık, eğilmiş. |

---

## Öncelik

1. **S1 şaha kalkma**: çarpma mekaniğinin en çok göze batan anı.
2. **A7 kargı seti**: kargı duvarı artık oyunun merkezinde; kargıyı savurmak çok yanlış görünüyor.
3. **A1 sendeleme** ve **A2 düşüp kalkma**: hücum çarpması.
4. **A4 geri yürüme** ve **A5 itişme**: hat itişmesi.
5. **A3 savaş duruşu**, **arkebüz bekleme**.
6. **S2–S4**, **A6 panik kaçışı**.

Her parça bitince yolla; hepsini birlikte bekleme.

---

## Teslim

```
Assets/Art/Animations/Klipler_Carpisma.fbx     A1 Sendele, A2 DusKalk
Assets/Art/Animations/Klipler_Itisme.fbx       A3 SavasDurusu, A4 GeriYuru, A5 Itis, A6 PanikKos
Assets/Art/Animations/Klipler_Kargi.fbx        A7 (bekleme, hazır duruş, saldırı)
Assets/Art/Animations/Klipler_Arkebuz.fbx      arkebüz bekleme
Assets/Art/Animations/Klipler_SuvariCarpisma.fbx   S1 SahaKalk, S2 AtSendele, S3 AtGeriAdim, S4 AtPanik
NOTLAR.md   her teslim: klip adları, süreleri, döngü mü, tek sefer mi, bilinen sorunlar
```

Klip adları serbest (yukarıdakiler öneri); eşlemeyi programcı `VatBaker.cs`'te yapar. Klip FBX'lerinde **model
olmasa da olur** (yalnız iskelet + animasyon), ama Mixamo kemik adları birebir aynı olmalı.

### Kontrol listesi (her klip)
- [ ] Yerinde (karakter ileri/geri kaymıyor; A1, A2 ve S1'de küçük geri kayma serbest, ama son karede başladığı
      yere en fazla ~0,5 m uzakta).
- [ ] Döngülerde ilk ve son kare aynı (takılma yok).
- [ ] Tek seferlik kliplerin son karesi bekleme pozuna yakın (oyun oradan bekleme/yürümeye geçecek).
- [ ] Silah elde kalıyor (el kemiği `mixamorig:RightHand` bağlı silahı taşır; elin açılıp kapanmaması iyi).
- [ ] Süre tablodaki sınırın içinde.
- [ ] Referans modelle ekran görüntüsü: klibin en uç karesi (düşmüş, şaha kalkmış vs.).

---

## Kendi Claude'una verebileceğin istem

> Blender'da bir strateji oyunu için Mixamo iskeletli askerlere ve at+binici süvari modeline animasyon klipleri
> yapacağım. Ekteki `Yardimci_Gorevler_Animasyon.md` dosyasındaki klipleri öncelik sırasıyla yapmama yardım et;
> genel kurallar `Modelci_Rehberi.md` ve `Yardimci_Gorevler_Milletler.md` (Görev 0) dosyalarında. Her klip için ya
> bpy betiği yaz ya da anahtar pozları ve zamanlamayı adım adım anlat. Klipler yerinde olsun, süre sınırlarına uy,
> döngülerde ilk ve son kare aynı olsun. Her teslimden önce kontrol listesini benimle birlikte doğrula.
