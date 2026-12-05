# Topçu modelleri: Blender'da yapılacaklar

> **Kime:** Blender'da modelleri düzenleyen yardımcı (ve onun Claude'u).
> **Oyun:** "Ordu", 16. yy Osmanlı RTS'i. Unity 6, URP. Askerler VAT (vertex animation texture) yöntemiyle
> çiziliyor. Bu yüzden ölçek, yön ve animasyon kurallarına uymak önemli.
> Genel kurallar `Docs/Modelci_Rehberi.md` dosyasında (özellikle Bölüm 1 ve Bölüm 5). Bu not, şu an elimizdeki
> dosyalar için **somut iş listesi**.

**Kaynak dosyalar:** Ahmet'in masaüstündeki `top` klasörü ile `Meshy_AI_Field_Artillery_Cannon_…_fbx` klasörü.

---

## Her dosyada geçerli kurallar

- **Ölçek:** 1 Blender birimi = 1 metre. İşin sonunda **Apply → All Transforms** (Ctrl+A).
- **Zemin:** modelin en alt noktası z = 0'da (Blender'da yukarısı Z).
- **Yön:** nesnenin "önü" (top için namlu ağzı, nefer için yüzü) Blender'da **-Y** yönüne baksın. Yani Front
  görünümde (Numpad 1) kameraya doğru baksın. Unity'de bu, ileri yön olan **+Z** olur.
- **FBX dışa aktarma ayarları:**
  - Apply Transform **açık**, Forward = **-Z**, Up = **Y**.
  - Armature → Add Leaf Bones **kapalı**; animasyonlu dosyada Bake Animation **açık**.
  - Path Mode = Copy, Embed Textures **açık** (ya da PNG'yi FBX'in yanına koy).
- **Modelleri sadeleştirme:** üçgen sayıları uygun. Decimate yapma.

---

## Görev 1: Top (en önemlisi)

**Dosya:** `Meshy_AI_Field_Artillery_Cannon_8K_Poly_20261202_texture_remesh_tri.fbx`

**Şu anki durum:**
- Tek parça mesh, adı `output_unwrapped`.
- 8.165 üçgen, doku 4096.
- Boyutları 1,90 × 0,93 × 0,81 m, yani gerçek boyun yarısı kadar.
- Unity'de yan yatık geliyor.

**Yapılacaklar:**
1. **Ayağa kaldır ve yönlendir:** tekerlekler yerde, namlu ağzı -Y yönünde (Front görünümde kameraya doğru),
   kuyruk +Y yönünde.
2. **~2 kat büyüt:** kuyruk dahil toplam boy **~3,8–4 m**, tekerlek çapı **1,3–1,4 m**, namlu boyu
   **~2–2,5 m** olsun.
3. **Dört parçaya ayır** (Edit Mode → parçayı seç → P → Selection). Nesne adları ve origin noktaları:

   | Nesne adı | İçerik | Origin noktası |
   |---|---|---|
   | `Barrel` | namlu | **muylular** (namlunun kundağa oturduğu yan çıkıntılar); namlu buradan yukarı-aşağı döner |
   | `Carriage` | kundak ve kuyruk | tekerlek aksının ortası, **yerde** (z = 0) |
   | `Wheel_L` | sol tekerlek | tekerleğin merkezi |
   | `Wheel_R` | sağ tekerlek | tekerleğin merkezi |

   - Parçalar arasında boşluk ya da üst üste binme olmasın. Ayırınca görünüş değişmemeli.
   - Origin'i ayarlamak için: 3D cursor'u istenen noktaya koy, sonra Object → Set Origin → Origin to 3D Cursor.
4. **Takım rengi maskesi** (Rehber Bölüm 2): kundaktaki mavi-beyaz şerit takım rengine boyanacak. Oyun
   kırmızı ve mavi tonlardan otomatik bir maske üretiyor. İstersen `<doku_adı>_TeamMask.png` dosyasını elle de
   yapabilirsin: 1024×1024, siyah-beyaz; beyaz yerler takım rengine boyanır. Namlu ve tekerlekler **siyah**
   kalsın.
5. **Doku:** 4096'dan **2048**'e düşür (Image → Scale ya da dışa aktarmadan önce yeniden boyutlandır).
6. **Dışa aktar:** `Top.fbx` adıyla, dokusu yanında.

**Kontrol listesi:**
- [ ] Toplam boy ~4 m, tekerlek ~1,35 m.
- [ ] Namlu ağzı -Y yönünde, tekerlekler z = 0'da.
- [ ] 4 nesne, adları tam olarak `Barrel`, `Carriage`, `Wheel_L`, `Wheel_R`.
- [ ] `Barrel`'ı X ekseninde ±15° döndürünce namlu muylu etrafında düzgün iniyor ve kalkıyor.
- [ ] Tekerlekleri kendi eksenlerinde döndürünce yerinde dönüyorlar.

---

## Görev 2: Topçu neferi (animasyonlar)

**Dosya:** `Meshy_AI_ottoman_artillery_rig_20261202_animated_mixamo_All_animation.fbx` (+ `.png` dokusu)

**Şu anki durum: model iyi, dokunma.**
- Boyu 1,7 m, Mixamo iskeleti, 4.058 vertex.
- İçindeki klipler: `Idle_9`, `Walking`, `Running`, `dying_backwards`.

**Eksikler:**
1. **Pushing (topu itme), döngü, yerinde.** Ahmet bunu Mixamo'dan "Pushing" adıyla, **In Place** işaretli
   indirip sana verecek. Gelmezse sen de Mixamo'dan aynı karakterle alabilirsin.
2. **Doldurma, döngü, ~2 sn, yerinde.**
   - Ne: nefer namlunun önünde durur. Uzun tokmağı **iki eliyle** tutar, öne doğru namluya itip geri çeker.
   - Kaynak: Mixamo'da birebir yok. Benzer bir klipten (ör. "Pushing", "Stabbing" ya da kargı saldırısı) ya da
     elle 3–4 anahtar pozla Blender'da türet. Tüfekli için yaptığın nişan ve ateş klibindeki yöntemin aynısı.
3. **Ateşleme, tek sefer, ~1,5 sn.**
   - Ne: nefer sağ elindeki fitil sopasını uzatıp topun arkasındaki ateş deliğine (falya) değdirir. Sonra
     hızla geri çekilir ve hafifçe yana döner. Top patlıyor gibi.
   - Kaynak: elle anahtar pozla ya da benzer bir klipten türet.

**Animasyon kuralları:**
- Bütün klipler **yerinde** olmalı: kalça ileri kaymasın.
- Klip adları serbest, ama anlaşılır olsun: `Pushing`, `Loading`, `Firing`.
- Tokmak ve fitil sopası modele **gömülmeyecek**. Oyun onları el kemiğine (`mixamorig:RightHand`) kendisi
  takar. Animasyonu yaparken elleri tutuyormuş gibi kapalı ve doğru açıda tut. Gerekirse önizleme için
  sopayı geçici olarak ele bağla (Child Of), ama dışa aktarmadan önce sil.
- Bütün klipler **tek bir FBX** içinde olsun (NLA'da her biri ayrı action).

**Dışa aktar:** `Topcu.fbx` adıyla, dokusu yanında.

**Kontrol listesi:**
- [ ] 7 klip var: Idle, Walking, Running, Dying, Pushing, Loading, Firing.
- [ ] Hiçbir klipte karakter yerinden kaymıyor.
- [ ] Leaf bone yok, kemik adları `mixamorig:` ile başlıyor.

---

## Görev 3: Küçük nesneler

Dört dosyanın dördü de **GLB** biçiminde. Unity GLB'yi doğrudan açmıyor, bu yüzden her birini düzeltip **FBX**
olarak dışa aktar. Meshy hepsini ~1 m'lik bir kutuya sığdırmış; şekiller iyi, sadece ölçek ve yön düzeltilecek.

| Dosya | Şu an | Yapılacak | Çıktı |
|---|---|---|---|
| `wooden_artillery_ramm.glb` (tokmak) | ~1,35 m, **çapraz yatıyor** | düz dikey çevir (uzun ekseni Z), boyu **2,5–3 m** | `Tokmak.fbx` |
| `linstock_staff.glb` (fitil sopası) | 0,95 m, dik | boyu **1,3–1,5 m**, çatallı uç yukarıda | `Fitil.fbx` |
| `gunpowder_barrel.glb` (barut fıçısı) | 0,95 m | boyu **~0,6 m** | `BarutFicisi.fbx` |
| `cannonball_pyramid_st.glb` (gülle yığını) | 0,95 m genişlik | genişliği **0,6–0,7 m** | `GulleYigini.fbx` |

- Tokmak ve fitil: dikey dursun, **origin alt uçta** (z = 0). Elde nasıl tutulacağını kod ayarlar.
- Fıçı ve gülle: origin taban ortasında, z = 0.
- Dokuları **512×512**'ye düşür; bu kadar küçük nesneye yeter.

---

## Teslim

Dosyaları projeye şöyle koy, ya da Ahmet'e bu yapıda bir klasör olarak ver:

```
Assets/Art/Models/Top/Top.fbx            (+ doku)
Assets/Art/Models/Topcu/Topcu.fbx        (+ doku)
Assets/Art/Models/Props/Tokmak/Tokmak.fbx
Assets/Art/Models/Props/Fitil/Fitil.fbx
Assets/Art/Models/Props/BarutFicisi/BarutFicisi.fbx
Assets/Art/Models/Props/GulleYigini/GulleYigini.fbx
```

**Öncelik sırası:** Top → Nefer → Tokmak ve Fitil → Fıçı ve Gülle. **Önce sadece topu** yollamak bile işe
yarar: programcı topçu birliğini kodlamaya topla başlayabilir.

---

## Kendi Claude'una verebileceğin istem

> Blender'da bir oyun için modelleri düzenleyeceğim. Ekteki `Yardimci_Gorevler_Topcu.md` dosyasındaki görevleri
> sırayla yapmama yardım et. Her görev için Blender Python (bpy) betiği yaz ya da adım adım ne tıklayacağımı
> söyle. Ölçek ve yön kurallarına ve kontrol listelerine harfiyen uy. Her görevin sonunda kontrol listesini
> benimle birlikte doğrula.
