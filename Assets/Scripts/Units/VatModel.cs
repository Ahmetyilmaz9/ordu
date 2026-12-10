using System;
using UnityEngine;

// VAT: asker animasyonları dokuya pişirilmiş (satır = kare, sütun = vertex). GPU'da instancing ile çizilir;
// her asker sadece hangi satırda olduğunu (_Anim) taşır. Üretim: Ordu → Modeller → VAT Pişir.
public class VatModel : ScriptableObject
{
    public const string Idle = "Idle", Walk = "Walk", Run = "Run", Attack = "Attack", Fire = "Fire", Die = "Die";
    public const string Reload = "Reload"; // isteğe bağlı: doldururken (topçu tokmakla), sadece ön saf
    // Gerçekçi savaş klipleri (isteğe bağlı; yoksa eğim ya da temel klip): sendeleme, düşüp kalkma, şaha kalkma (tek
    // sefer); savaş duruşu (nefeslenirken), geri yürüme, itişme, panik kaçışı (döngü).
    public const string Stagger = "Stagger", FallRise = "FallRise", Rear = "Rear";
    public const string Guard = "Guard", Back = "Back", Push = "Push", Flee = "Flee";
    public static bool IsOneShot(string name) => name == Die || name == Fire || name == Stagger || name == FallRise || name == Rear;

    [Serializable]
    public struct Clip
    {
        public string name;
        public int start;    // dokudaki ilk satır
        public int frames;
        public bool loop;
        public float Length(float fps) => frames / fps;
    }

    public Mesh mesh;                 // alt mesh başına bir materyal
    public Material[] materials;
    public Texture2D positions, normals;
    public float fps = 20f;
    public Clip[] clips;

    public int IndexOf(string name)
    {
        for (int i = 0; i < clips.Length; i++) if (clips[i].name == name) return i;
        return -1;
    }

    // Shader'a giden değer: (satır, sonraki satır, ara oran, 0).
    public Vector4 Sample(int clip, float time)
    {
        var c = clips[clip];
        float f = time * fps;
        if (c.loop) f = Mathf.Repeat(f, c.frames);
        else f = Mathf.Clamp(f, 0f, c.frames - 1);
        int a = Mathf.FloorToInt(f);
        int b = c.loop ? (a + 1) % c.frames : Mathf.Min(a + 1, c.frames - 1);
        return new Vector4(c.start + a, c.start + b, f - a, 0f);
    }
}
