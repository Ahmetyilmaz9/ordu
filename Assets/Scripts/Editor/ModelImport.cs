using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Teslim edilen modellerin klip adlarını teslim şartındaki sabit adlara çevirir (Idle, Walk, Run, Attack, Fire, Die).
// Ayar .meta'ya yazılır; inspector'dan sonradan elle değiştirilebilir.
public static class ModelImport
{
    const string MusketeerPath = "Assets/Art/Models/Musketeer/Musketeer.fbx";

    // kaynak take adının sonu -> (yeni ad, döngü mü)
    static readonly Dictionary<string, (string name, bool loop)> MusketeerClips = new()
    {
        { "Musket_Idle_Stand", ("Idle", true) },
        { "Walking", ("Walk", true) },
        { "Running", ("Run", true) },
        { "Weapon_Combo", ("Attack", true) },
        { "Musket_Fire_Loop", ("Fire", true) },
        { "Shot_and_Slow_Fall_Backward", ("Die", false) },
        // ekstra: tek seferlik nişan-ateş-indir, nişana geçiş, doldurma
        { "Musket_Aim_Fire", ("Aim_Fire", false) },
        { "Musket_Aim_Enter", ("Aim_Enter", false) },
        { "Kneeling_Reload", ("Reload", false) },
    };

    // Millet piyadelerinin ortak temel klipleri (referans Ref_Rig, bütün Mixamo modelleriyle paylaşılır)
    const string TemelPath = "Assets/Art/Animations/Klipler_Temel.fbx";
    static readonly Dictionary<string, (string name, bool loop)> TemelClips = new()
    {
        { "Idle", ("Idle", true) },
        { "Walking", ("Walk", true) },
        { "Running", ("Run", true) },
        { "Dying", ("Die", false) },
    };

    [MenuItem("Ordu/Modeller/Temel Klipleri Ayarla")]
    public static void SetupTemel() => Setup(TemelPath, TemelClips);

    [MenuItem("Ordu/Modeller/Tüfekli Klip Adlarını Ayarla")]
    public static void SetupMusketeer() => Setup(MusketeerPath, MusketeerClips);

    static void Setup(string path, Dictionary<string, (string name, bool loop)> map)
    {
        var imp = (ModelImporter)AssetImporter.GetAtPath(path);
        if (imp == null) { Debug.LogError("Model yok: " + path); return; }
        imp.animationType = ModelImporterAnimationType.Generic;
        imp.importAnimation = true;
        imp.SaveAndReimport();   // defaultClipAnimations güncel olsun

        var clips = new List<ModelImporterClipAnimation>();
        foreach (var c in imp.defaultClipAnimations)
        {
            var key = map.Keys.FirstOrDefault(k => c.takeName.EndsWith(k) || c.takeName.EndsWith(k + "|BaseLayer"));
            if (key == null) continue;
            var (name, loop) = map[key];
            c.name = name;
            c.loopTime = loop;
            clips.Add(c);
        }
        imp.clipAnimations = clips.ToArray();
        imp.SaveAndReimport();

        var found = string.Join(", ", clips.Select(c => $"{c.name} ({c.takeName}, {c.firstFrame}-{c.lastFrame})"));
        Debug.Log($"[ModelImport] {path}: {clips.Count}/{map.Count} klip -> {found}");
        if (clips.Count != map.Count) Debug.LogWarning("[ModelImport] eşleşmeyen klip var; take adlarını kontrol et");

        // teslim şartı kontrolü: üçgen, kemik, boy
        var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>())
            Debug.Log($"[ModelImport] {smr.name}: {smr.sharedMesh.triangles.Length / 3} üçgen, {smr.bones.Length} kemik, " +
                      $"{smr.sharedMaterials.Length} materyal");

        // sahnedeki gerçek boy ve kliplerin yerinde olup olmadığı (VAT yerinde ister)
        var inst = Object.Instantiate(go);
        var body = inst.GetComponentsInChildren<SkinnedMeshRenderer>().OrderByDescending(s => s.sharedMesh.vertexCount).First();
        foreach (var clip in AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview")))
        {
            clip.SampleAnimation(inst, 0); var a = BakedBounds(body);
            clip.SampleAnimation(inst, clip.length); var b = BakedBounds(body);
            Debug.Log($"[ModelImport] {clip.name}: {clip.length:F2} sn, boy {a.size.y:F2} m, " +
                      $"başta/sonda merkez kayması {Vector3.Distance(a.center, b.center):F2} m");
        }
        Object.DestroyImmediate(inst);
    }

    static Bounds BakedBounds(SkinnedMeshRenderer smr)
    {
        var m = new Mesh(); smr.BakeMesh(m, true);
        var v = m.vertices; var b = new Bounds(smr.transform.TransformPoint(v[0]), Vector3.zero);
        foreach (var p in v) b.Encapsulate(smr.transform.TransformPoint(p));
        Object.DestroyImmediate(m);
        return b;
    }
}
