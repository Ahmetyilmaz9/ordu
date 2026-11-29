using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Takım rengi görselleri: Ordu → Modeller → Takım Görselleri.
// (1) Her model dokusunun yanında <doku>_TeamMask.png arar; yoksa dokudan otomatik üretir (doygun kırmızı/mavi
//     kumaş = beyaz). Modelci maskeyi Blender'da elle boyayıp üzerine yazabilir; var olan maskeye dokunulmaz.
// (2) Maskeleri VAT materyallerine bağlar. (3) Bayrak materyallerini kurar ve Roster'a bağlar.
public static class TeamVisuals
{
    const string VatDir = "Assets/Art/VAT/";
    const string RosterPath = "Assets/Data/Units/Roster.asset";
    const string FlagPath = "Assets/Art/Materials/Flag.mat";
    const string PolePath = "Assets/Art/Materials/FlagPole.mat";
    const int MaskSize = 1024;
    public const string MaskSuffix = "_TeamMask";

    [MenuItem("Ordu/Modeller/Takım Görselleri (maske + bayrak)")]
    public static void Apply()
    {
        foreach (var path in AssetDatabase.FindAssets("t:VatModel", new[] { VatDir }).Select(AssetDatabase.GUIDToAssetPath))
        {
            var vat = AssetDatabase.LoadAssetAtPath<VatModel>(path);
            foreach (var m in vat.materials)
            {
                var tex = m.GetTexture("_BaseMap");
                string texPath = tex != null ? AssetDatabase.GetAssetPath(tex) : null;
                Texture2D mask = string.IsNullOrEmpty(texPath) ? null : MaskFor(texPath);
                m.SetTexture("_TeamMask", mask);
                m.SetFloat("_TeamTint", 1f);
                EditorUtility.SetDirty(m);
                Debug.Log($"[Takım] {m.name}: {(mask != null ? AssetDatabase.GetAssetPath(mask) : "maske yok")}");
            }
        }
        SetupFlag();
        AssetDatabase.SaveAssets();
    }

    static Texture2D MaskFor(string texPath)
    {
        string maskPath = Path.Combine(Path.GetDirectoryName(texPath), Path.GetFileNameWithoutExtension(texPath) + MaskSuffix + ".png").Replace('\\', '/');
        if (!File.Exists(maskPath))
        {
            File.WriteAllBytes(maskPath, AutoMask(texPath).EncodeToPNG());
            AssetDatabase.ImportAsset(maskPath);
            Debug.Log($"[Takım] otomatik maske üretildi: {maskPath}");
        }
        var imp = (TextureImporter)AssetImporter.GetAtPath(maskPath);
        if (imp.sRGBTexture || imp.maxTextureSize != MaskSize)
        {
            imp.sRGBTexture = false; // maske renk değil veri
            imp.maxTextureSize = MaskSize;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(maskPath);
    }

    // Kumaş sezgisi: doygun kırmızı/bordo (ton ~0°) veya mavi (ton ~228°). Ten, kahverengi deri, gri metal,
    // altın sırma dışarıda kalır. Kenarlar yumuşak (geçiş bandı), böylece dikiş yerleri kırılmaz.
    static Texture2D AutoMask(string texPath)
    {
        var src = new Texture2D(2, 2);
        src.LoadImage(File.ReadAllBytes(texPath)); // içe aktarma ayarından (okunabilirlik, sıkıştırma) bağımsız
        var small = Resize(src, MaskSize);
        Object.DestroyImmediate(src);
        var px = small.GetPixels();
        var outPx = new Color[px.Length];
        for (int i = 0; i < px.Length; i++)
        {
            Color.RGBToHSV(px[i], out float h, out float s, out float v);
            h *= 360f;
            float red = Mathf.Max(Mathf.Clamp01((14f - Mathf.Min(h, 360f - h)) / 6f), Mathf.Clamp01((h - 330f) / 10f));
            float blue = Mathf.Clamp01((1f - Mathf.Abs(h - 228f) / 40f) * 2f);
            float m = Mathf.Max(red, blue) * Mathf.Clamp01((s - 0.45f) / 0.15f) * Mathf.Clamp01((v - 0.18f) / 0.08f);
            outPx[i] = new Color(m, m, m, 1f);
        }
        small.SetPixels(outPx);
        small.Apply();
        return small;
    }

    // CPU'da küçült (batchmode'da GPU'ya güvenme). Kaynak kare değilse de UV ile örneklenir.
    static Texture2D Resize(Texture2D src, int size)
    {
        var dst = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var px = new Color[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                px[y * size + x] = src.GetPixelBilinear((x + 0.5f) / size, (y + 0.5f) / size);
        dst.SetPixels(px);
        dst.Apply();
        return dst;
    }

    static void SetupFlag()
    {
        var shader = Shader.Find("Ordu/Flag");
        var flag = LoadOrCreate(FlagPath, shader);
        flag.SetFloat("_TeamWeight", 1f);
        flag.SetFloat("_Wave", 0.18f);
        var pole = LoadOrCreate(PolePath, shader);
        pole.SetColor("_BaseColor", new Color(0.32f, 0.22f, 0.13f));
        pole.SetFloat("_TeamWeight", 0f);
        pole.SetFloat("_Wave", 0f);
        EditorUtility.SetDirty(flag);
        EditorUtility.SetDirty(pole);

        var roster = AssetDatabase.LoadAssetAtPath<UnitRoster>(RosterPath);
        roster.flagMaterial = flag;
        roster.poleMaterial = pole;
        EditorUtility.SetDirty(roster);
    }

    static Material LoadOrCreate(string path, Shader shader)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) { m.shader = shader; return m; }
        m = new Material(shader);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }
}
