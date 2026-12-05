# Topçu neferi — teslim notları

**Dosyalar:** `Assets/Art/Models/Topcu/Topcu.fbx` + `Topcu.png` (2048)

## Model
- Rig: 23 kemik, hepsi `mixamorig:` (Meshy'nin ekstra `headfront` kemiği silindi, ağırlıkları `mixamorig:Head`'e verildi). Leaf bone yok.
- Kök: rotation 0, scale 1, 1 birim = 1 m, yüz -Y (Unity'de +Z ileri). Boy şapkayla ≈ 1.73 m.
- Model/doku değiştirilmedi.

## Klipler (30 fps, hepsi yerinde)
| Klip | Kare | Loop | Not |
|---|---|---|---|
| Idle | 61 | ✔ | Meshy orijinali |
| Walking | 32 | ✔ | Meshy orijinali |
| Running | 20 | ✔ | Meshy orijinali |
| Dying | 67 | ✘ | Meshy `dying_backwards`, kalça XY sabitlendi (yerinde düşer) |
| Loading | 61 | ✔ | Tokmakla 2 kez sıkıştırma |
| Firing | 46 | ✘ | Fitili falya deliğine uzatır, ateşte geri çekilir, sonra döner |
| Pushing | 49 | ✔ | **Geçici.** Walking'den türetildi (öne eğik, eller önde). Mixamo "Pushing" (In Place) gelirse onunla değiştirilmeli |

Unity'de klip adları `Topcu_Rig|Idle` gibi gelir; Animation sekmesinde yeniden adlandırılabilir.

Hiyerarşi: `Topcu_Rig` (iskelet, altında `mixamorig:Hips`) ve `Topcu_Mesh` kardeş düğümler (Mixamo düzeni).
`Topcu_Rig` üzerindeki sabit (0/0/1) anahtarlar bu yüzden prefab kökünü kilitlemez.

## Tokmak / fitil bağlama (`mixamorig:RightHand`)
- Tutma noktası: el kemiği yerelinde parmak yönünde (bone Y) **~6.5 cm**, avuç yönüne **~3 cm**.
- Sopa ekseni (başparmak yönü) RightHand yerelinde ≈ **(0.13, 0, 0.99)** (Blender ekseni; Unity'de FBX dönüşümü sonrası kontrol edilmeli).
- Tokmak: 2.7 m, elden alt uca 0.35 m. Fitil: 1.4 m, elden alt uca 0.35 m, çatallı uç yukarı/ileri.
- Sol el Loading'de sopanın 21 cm ilerisini tutar (sadece görsel; ayrı bağlama gerekmez).

## Topa göre konum (önizlemede kullanılan)
- **Loading:** Top nefere dönük (180°), namlu ağzı neferin ≈ 2.0 m önünde, ≈ 1.4 m yükseklikte.
- **Firing:** Top ile nefer aynı yöne bakar, nefer kuyruk tarafında; falya deliği neferin ≈ 1.3 m önünde.
- **Pushing:** Nefer tekerleğin hemen arkasında, ellerin tekerlek/ kundak üzerinde.

## Açık soru
- Top tekerleği 1.22 m çıktı (hedef 1.35 m). Bkz. Top teslimi notu.
