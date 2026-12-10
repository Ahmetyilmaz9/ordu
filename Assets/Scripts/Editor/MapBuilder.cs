using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Görsel harita (sadece görüntü, oynanışa etkisi yok): 2 × 2 km arazi, ortadaki oyun alanı (800 m) ve çevresi
// düz (y = 0, zemin seçimi düzlem matematiğiyle yapılır), dışı tepelere yükselir. Zemin dokuları, otlar, ağaçlar,
// köy, iki ordugâh, gökyüzü ve sis. Bütün çevre asset'leri yardımcının teslimi (Art/Environment). Tohum sabit:
// aynı komut aynı haritayı kurar.
public static class MapBuilder
{
    const string Env = "Assets/Art/Environment/", Out = "Assets/Art/Environment/Map/", ScenePath = "Assets/Scenes/Battle.unity";
    const float Size = 2000f, Half = Size / 2f, MaxHeight = 140f;
    const float Flat = 520f;      // bu kareye kadar düz: oyun alanı (400) + ordugâh ve köy payı
    const int HeightRes = 1025, SplatRes = 1024, DetailRes = 1280; // ot hücresi ~1,56 m
    const int Seed = 1526;        // Mohaç

    static readonly Vector2 Village = new Vector2(478f, 70f), Windmill = new Vector2(505f, -60f);
    static readonly float[] CampZ = { -448f, 448f }; // takım 0 güneyde (z < 0); oyun alanının hemen dışında

    // ---- Zemin katmanları (sıra = alphamap kanalı) ----
    static readonly string[] Layers = { "Cimen", "KuruOt", "Toprak", "Yol", "Tarla", "Kaya", "Camur" };
    const int Cimen = 0, KuruOt = 1, Toprak = 2, Yol = 3, Tarla = 4, Kaya = 5, Camur = 6;

    [MenuItem("Ordu/Harita/Görsel Haritayı Kur")]
    public static void Build()
    {
        Random.InitState(Seed);
        if (!Directory.Exists(Out)) Directory.CreateDirectory(Out);
        AssetDatabase.Refresh();
        FixMaterials();

        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        foreach (var n in new[] { "Harita", "Ground" })
        {
            var old = GameObject.Find(n);
            if (old != null) Object.DestroyImmediate(old);
        }

        var td = BuildTerrainData();
        var root = new GameObject("Harita");
        var tgo = Terrain.CreateTerrainGameObject(td);
        tgo.name = "Arazi";
        tgo.transform.SetParent(root.transform);
        tgo.transform.position = new Vector3(-Half, 0f, -Half);
        Object.DestroyImmediate(tgo.GetComponent<TerrainCollider>()); // fizik yok: seçim düzlemle
        var t = tgo.GetComponent<Terrain>();
        t.drawInstanced = true;
        t.heightmapPixelError = 4f;
        t.basemapDistance = 250f;
        t.detailObjectDistance = 140f;
        t.detailObjectDensity = 1f;
        t.treeDistance = 1400f;
        t.treeBillboardDistance = 1400f; // LODGroup'lu ağaçlarda kullanılmaz; uzak sadeleşmeyi LOD2 kartı yapar
        t.shadowCastingMode = ShadowCastingMode.On;

        PlaceVillage(root.transform, td);
        PlaceCamp(root.transform, td, 0);
        PlaceCamp(root.transform, td, 1);
        SetupSky();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log($"[Harita] kuruldu: {td.treeInstanceCount} ağaç/çalı/kaya, katman {td.terrainLayers.Length}, ot türü {td.detailPrototypes.Length}");
    }

    // ---------------------------------------------------------------- arazi

    static float Fbm(float x, float z, float freq, int oct, float ox)
    {
        float s = 0f, a = 1f, n = 0f;
        for (int i = 0; i < oct; i++)
        {
            s += a * Mathf.PerlinNoise(ox + x * freq, ox * 0.7f + z * freq);
            n += a; a *= 0.5f; freq *= 2f;
        }
        return s / n;
    }

    static float Edge(float x, float z) => Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)); // kare uzaklık

    static float HeightAt(float x, float z)
    {
        float e = Edge(x, z);
        float rise = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Flat, Flat + 110f, e));
        float hills = 5f + 45f * Fbm(x, z, 0.005f, 4, 17.3f);
        float rim = 70f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(820f, 990f, e)) * (0.6f + 0.8f * Fbm(x, z, 0.004f, 2, 5.1f));
        return rise * hills + rim; // dış halka ufku kapatır
    }

    static float RoadX(float z) => 440f + 12f * Mathf.Sin(z * 0.006f);

    static TerrainData BuildTerrainData()
    {
        string path = Out + "Ova_Terrain.asset";
        AssetDatabase.DeleteAsset(path);
        var td = new TerrainData { heightmapResolution = HeightRes };
        td.size = new Vector3(Size, MaxHeight, Size);
        td.alphamapResolution = SplatRes;
        td.baseMapResolution = 1024;
        td.SetDetailScatterMode(DetailScatterMode.InstanceCountMode); // Unity 6 varsayılanı kaplama oranı: 1–2 sayısı hiç ot demek
        td.SetDetailResolution(DetailRes, 16); // küçük yama (25 m): otun bittiği sınır köşeli görünmesin
        AssetDatabase.CreateAsset(td, path);

        // Yükseklik
        var h = new float[HeightRes, HeightRes];
        for (int iz = 0; iz < HeightRes; iz++)
            for (int ix = 0; ix < HeightRes; ix++)
            {
                float x = -Half + Size * ix / (HeightRes - 1), z = -Half + Size * iz / (HeightRes - 1);
                h[iz, ix] = HeightAt(x, z) / MaxHeight;
            }
        td.SetHeights(0, 0, h);

        // Katmanlar
        td.terrainLayers = Layers.Select(MakeLayer).ToArray();
        var a = new float[SplatRes, SplatRes, Layers.Length];
        for (int iz = 0; iz < SplatRes; iz++)
            for (int ix = 0; ix < SplatRes; ix++)
            {
                float u = (ix + 0.5f) / SplatRes, v = (iz + 0.5f) / SplatRes;
                float x = -Half + Size * u, z = -Half + Size * v;
                float d = Edge(x, z);
                var w = new float[Layers.Length];
                w[Cimen] = 1f;
                w[KuruOt] = 1.4f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.48f, 0.66f, Fbm(x, z, 0.011f, 3, 3.1f)))
                            + 0.6f * Mathf.InverseLerp(Flat, Flat + 150f, d);
                w[Toprak] = 1.2f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.66f, 0.78f, Fbm(x, z, 0.035f, 3, 9.7f)));
                float slope = td.GetSteepness(u, v);
                w[Kaya] = 3f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(14f, 26f, slope));
                float road = Mathf.Abs(x - RoadX(z));
                w[Yol] = 6f * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.2f, 3.6f, road)));
                if (InField(x, z)) w[Tarla] = 5f;
                // Ordugâh ve köy: çiğnenmiş toprak, ocak çevresi çamurlu
                for (int c = 0; c < 2; c++)
                {
                    float dc = Vector2.Distance(new Vector2(x, z), new Vector2(0f, CampZ[c]));
                    w[Toprak] += 2.5f * (1f - Mathf.InverseLerp(14f, 34f, dc));
                    w[Camur] += 2f * (1f - Mathf.InverseLerp(4f, 11f, dc));
                }
                float dv = Vector2.Distance(new Vector2(x, z), Village);
                w[Toprak] += 1.8f * (1f - Mathf.InverseLerp(10f, 30f, dv));
                float sum = w.Sum();
                for (int l = 0; l < w.Length; l++) a[iz, ix, l] = w[l] / sum;
            }
        td.SetAlphamaps(0, 0, a);

        Details(td, a);
        Trees(td);
        EditorUtility.SetDirty(td);
        return td;
    }

    // Batıda, oyun alanı (400) dışında üç tarla (sıralar z boyunca, dokunun V ekseni).
    static bool InField(float x, float z) =>
        x > -520f && x < -425f && ((z > -360f && z < -170f) || (z > -140f && z < 40f) || (z > 70f && z < 300f));

    static TerrainLayer MakeLayer(string name)
    {
        string baseP = Env + "Terrain/Zemin_" + name;
        var nrm = baseP + "_Normal.png";
        if (AssetImporter.GetAtPath(nrm) is TextureImporter ti && ti.textureType != TextureImporterType.NormalMap)
        {
            ti.textureType = TextureImporterType.NormalMap;
            ti.SaveAndReimport();
        }
        var layer = new TerrainLayer
        {
            diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(baseP + "_Albedo.png"),
            normalMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(nrm),
            tileSize = new Vector2(4f, 4f),
            metallic = 0f,
            smoothness = 0f,
            normalScale = 1f,
        };
        string path = Out + "Zemin_" + name + ".terrainlayer";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(layer, path);
        return layer;
    }

    // ---------------------------------------------------------------- ot

    // Yardımcının ot öbeği 3-4 kartın ortada kesişmesi: yukarıdan yıldız gibi görünür. Kartları ayırıp (her düzlem
    // bir kart, arka yüzüyle) rastgele açı, kayma, boy ve eğimle dağınık bir öbek kurar; mesh + prefab Map/Ot altına.
    static GameObject Tuft(string name)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(Env + "Grass/Ot_" + name + ".fbx");
        var mf = src.GetComponentInChildren<MeshFilter>();
        var mr = src.GetComponentInChildren<MeshRenderer>();
        var m = mf.sharedMesh;
        var toRoot = src.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;
        var v = m.vertices.Select(p => toRoot.MultiplyPoint3x4(p)).ToArray();
        var nrm = m.normals.Select(n => toRoot.MultiplyVector(n).normalized).ToArray();
        var uv = m.uv;
        var tri = m.triangles;

        // Üçgenleri düzleme göre kartlara ayır (ön/arka yüz aynı kart).
        var planes = new List<Vector3>();
        var cards = new List<List<int>>();
        for (int t = 0; t < tri.Length; t += 3)
        {
            Vector3 fn = Vector3.Cross(v[tri[t + 1]] - v[tri[t]], v[tri[t + 2]] - v[tri[t]]).normalized;
            if (fn.x < -1e-3f || (Mathf.Abs(fn.x) <= 1e-3f && fn.z < 0f)) fn = -fn;
            int g = planes.FindIndex(p => Vector3.Dot(p, fn) > 0.95f);
            if (g < 0) { planes.Add(fn); cards.Add(new List<int>()); g = cards.Count - 1; }
            cards[g].AddRange(new[] { tri[t], tri[t + 1], tri[t + 2] });
        }

        float radius = 0.5f * Mathf.Max(m.bounds.size.x, m.bounds.size.z);
        var rnd = new System.Random(name.GetHashCode() ^ Seed);
        float R(float lo, float hi) => lo + (float)rnd.NextDouble() * (hi - lo);
        var nv = new List<Vector3>(); var nn = new List<Vector3>(); var nuv = new List<Vector2>(); var nt = new List<int>();
        int copies = Mathf.Max(5, cards.Count + 2);
        for (int c = 0; c < copies; c++)
        {
            var card = cards[c < cards.Count ? c : rnd.Next(cards.Count)];
            var idx = card.Distinct().ToList();
            Vector3 center = idx.Aggregate(Vector3.zero, (s, i) => s + v[i]) / idx.Count;
            center.y = 0f;
            float a = R(0f, Mathf.PI * 2f), d = radius * Mathf.Sqrt(R(0.15f, 1f)) * 0.8f;
            var offset = new Vector3(Mathf.Cos(a) * d, 0f, Mathf.Sin(a) * d);
            var rot = Quaternion.Euler(0f, R(0f, 360f), 0f) * Quaternion.Euler(R(-14f, 14f), 0f, R(-14f, 14f));
            float scale = R(0.7f, 1.05f);
            var map = new Dictionary<int, int>();
            foreach (int i in idx)
            {
                map[i] = nv.Count;
                nv.Add(offset + rot * ((v[i] - center) * scale));
                nn.Add(nrm.Length > 0 ? nrm[i] : Vector3.up);
                nuv.Add(uv[i]);
            }
            nt.AddRange(card.Select(i => map[i]));
        }

        var mesh = new Mesh { name = "Ot_" + name + "_Dagink" };
        mesh.SetVertices(nv); mesh.SetNormals(nn); mesh.SetUVs(0, nuv); mesh.SetTriangles(nt, 0);
        mesh.RecalculateBounds();
        string dir = Out + "Ot/";
        if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
        AssetDatabase.DeleteAsset(dir + mesh.name + ".asset");
        AssetDatabase.CreateAsset(mesh, dir + mesh.name + ".asset");

        var go = new GameObject(mesh.name);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterials = mr.sharedMaterials;
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, dir + mesh.name + ".prefab");
        Object.DestroyImmediate(go);
        Debug.Log($"[Harita] ot {name}: {cards.Count} kart → {copies} dağınık kart");
        return prefab;
    }

    static void Details(TerrainData td, float[,,] a)
    {
        string[] names = { "KisaCimen", "KarisikOt", "UzunKuruOt", "CicekliSari", "CicekliBeyaz", "Devedikeni", "Bugday" };
        td.detailPrototypes = names.Select(n => new DetailPrototype
        {
            usePrototypeMesh = true,
            prototype = Tuft(n), // kartlar dağıtılmış öbek: yukarıdan yıldız gibi görünmez
            renderMode = DetailRenderMode.VertexLit,
            useInstancing = true,
            minWidth = 0.8f, maxWidth = 1.25f, minHeight = 0.8f, maxHeight = 1.3f,
            noiseSpread = 0.3f,
            healthyColor = Color.white, dryColor = Color.white,
        }).ToArray();

        var rnd = new System.Random(Seed);
        int N(double lambda) { int n = (int)lambda; return n + (rnd.NextDouble() < lambda - n ? 1 : 0); }
        var layers = names.Select(_ => new int[DetailRes, DetailRes]).ToArray();
        float sr = (float)SplatRes / DetailRes;
        for (int iz = 0; iz < DetailRes; iz++)
            for (int ix = 0; ix < DetailRes; ix++)
            {
                int sx = Mathf.Min(SplatRes - 1, (int)(ix * sr)), sz = Mathf.Min(SplatRes - 1, (int)(iz * sr));
                float x = -Half + Size * (ix + 0.5f) / DetailRes, z = -Half + Size * (iz + 0.5f) / DetailRes;
                float green = a[sz, sx, Cimen], dry = a[sz, sx, KuruOt], field = a[sz, sx, Tarla];
                float bare = a[sz, sx, Yol] + a[sz, sx, Toprak] + a[sz, sx, Kaya] + a[sz, sx, Camur];
                if (field > 0.5f) { layers[6][iz, ix] = 9 + rnd.Next(5); continue; }
                if (bare > 0.5f) continue;
                // Ortalama sayılar hücre (~1,56 m) başına; yoğunluk kameradan 140 m'ye kadar çizilir.
                layers[0][iz, ix] = N(green * 2.0);
                layers[1][iz, ix] = N(green * 0.6);
                layers[2][iz, ix] = N(dry * 2.1);
                float bloom = Fbm(x, z, 0.05f, 2, 41f);
                if (bloom > 0.62f) layers[3 + rnd.Next(2)][iz, ix] = N(0.6);
                if (dry > 0.4f) layers[5][iz, ix] = N(0.05);
            }
        for (int l = 0; l < names.Length; l++) td.SetDetailLayer(0, 0, l, layers[l]);
    }

    // ---------------------------------------------------------------- ağaç, çalı, kaya (terrain ağacı olarak)

    static readonly List<string> Protos = new List<string>();

    static int Proto(string assetPath)
    {
        int i = Protos.IndexOf(assetPath);
        if (i >= 0) return i;
        Protos.Add(assetPath);
        return Protos.Count - 1;
    }

    static string[] Fbx(string folder) =>
        Directory.GetFiles(Env + folder, "*.fbx").Select(p => p.Replace('\\', '/')).OrderBy(p => p).ToArray();

    static bool Blocked(float x, float z, float pad = 0f)
    {
        if (Vector2.Distance(new Vector2(x, z), Village) < 48f + pad) return true;
        if (Vector2.Distance(new Vector2(x, z), Windmill) < 14f + pad) return true;
        for (int c = 0; c < 2; c++)
            if (Mathf.Abs(x) < 55f + pad && Mathf.Abs(z - CampZ[c]) < 34f + pad) return true;
        if (Mathf.Abs(x - RoadX(z)) < 6f + pad) return true;
        if (InField(x, z)) return true;
        return Mathf.Abs(x) > Half - 4f || Mathf.Abs(z) > Half - 4f;
    }

    static void Trees(TerrainData td)
    {
        Protos.Clear();
        var mese = Fbx("Trees/Mese"); var kavak = Fbx("Trees/Kavak"); var sogut = Fbx("Trees/Sogut");
        var cam = Fbx("Trees/Cam"); var kuru = Fbx("Trees/KuruAgac"); var kutuk = Fbx("Trees/Kutuk");
        var cali = Fbx("Bushes"); var kaya = Fbx("Rocks");
        var list = new List<TreeInstance>();
        var rnd = new System.Random(Seed + 1);
        float R(float lo, float hi) => lo + (float)rnd.NextDouble() * (hi - lo);
        T Pick<T>(T[] arr) => arr[rnd.Next(arr.Length)];

        void Add(string asset, float x, float z, float scale)
        {
            if (Mathf.Abs(x) > Half - 2f || Mathf.Abs(z) > Half - 2f) return;
            list.Add(new TreeInstance
            {
                prototypeIndex = Proto(asset),
                position = new Vector3((x + Half) / Size, 0f, (z + Half) / Size),
                widthScale = scale, heightScale = scale * R(0.92f, 1.08f),
                rotation = R(0f, Mathf.PI * 2f),
                color = Color.white, lightmapColor = Color.white,
            });
        }

        // Koruluklar: oyun alanının dışında, tepelerde; yüksekte karaçam, alçakta meşe, arada söğüt.
        for (int c = 0; c < 170; c++)
        {
            float cx, cz; int guard = 0;
            do { cx = R(-Half + 20f, Half - 20f); cz = R(-Half + 20f, Half - 20f); }
            while ((Edge(cx, cz) < 455f || Blocked(cx, cz, 10f)) && ++guard < 200);
            if (guard >= 200) continue;
            int n = 6 + rnd.Next(10);
            for (int i = 0; i < n; i++)
            {
                float x = cx + R(-22f, 22f), z = cz + R(-22f, 22f);
                if (Blocked(x, z) || Edge(x, z) < 425f) continue;
                float hgt = HeightAt(x, z);
                string sp = hgt > 28f ? Pick(cam) : rnd.NextDouble() < 0.15 ? Pick(sogut) : Pick(mese);
                Add(sp, x, z, R(0.85f, 1.15f));
            }
            for (int i = 0; i < 4 + rnd.Next(6); i++)
            {
                float x = cx + R(-28f, 28f), z = cz + R(-28f, 28f);
                if (!Blocked(x, z) && Edge(x, z) > 410f) Add(Pick(cali), x, z, R(0.8f, 1.2f));
            }
        }

        // Savaş alanının kenarında tek tük ağaç, kütük ve kuru ağaç (oyun alanına girmez).
        for (int i = 0; i < 400; i++)
        {
            float x = R(-560f, 560f), z = R(-560f, 560f);
            if (Edge(x, z) < 408f || Edge(x, z) > 540f || Blocked(x, z, 4f)) continue;
            double r = rnd.NextDouble();
            Add(r < 0.55 ? Pick(mese) : r < 0.75 ? Pick(kuru) : Pick(kutuk), x, z, R(0.85f, 1.1f));
        }

        // Yol boyunca kavaklar (köyün iki yanında).
        for (float z = -Half + 30f; z < Half - 30f; z += R(9f, 13f))
        {
            if (Mathf.Abs(z - Village.y) < 40f) continue;
            float side = (Mathf.FloorToInt(z / 60f) & 1) == 0 ? 6.5f : -6.5f;
            float x = RoadX(z) + side;
            if (!Blocked(x, z, -6f)) Add(Pick(kavak), x, z, R(0.9f, 1.1f));
        }

        // Dağınık çalı ve kaya; yamaçlarda iri kaya.
        for (int i = 0; i < 2600; i++)
        {
            float x = R(-Half, Half), z = R(-Half, Half);
            if (Edge(x, z) < 410f || Blocked(x, z)) continue;
            if (rnd.NextDouble() < 0.55) Add(Pick(cali), x, z, R(0.7f, 1.2f));
            else
            {
                float slope = td.GetSteepness((x + Half) / Size, (z + Half) / Size);
                Add(kaya[slope > 15f ? 3 + rnd.Next(3) : rnd.Next(4)], x, z, R(0.8f, 1.4f));
            }
        }
        // Oyun alanında sadece ufak taşlar (askerler üstünden geçer, göz ancak yakından görür).
        for (int i = 0; i < 600; i++)
            Add(kaya[rnd.Next(2)], R(-395f, 395f), R(-395f, 395f), R(0.8f, 1.3f));

        td.treePrototypes = Protos.Select(p => new TreePrototype { prefab = AssetDatabase.LoadAssetAtPath<GameObject>(p) }).ToArray();
        td.SetTreeInstances(list.ToArray(), true);
    }

    // ---------------------------------------------------------------- köy ve ordugâh (sahnede nesne)

    static GameObject Place(Transform parent, TerrainData td, string asset, float x, float z, float yawDeg, float scale = 1f)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(Env + asset + ".fbx");
        if (src == null) { Debug.LogWarning("[Harita] yok: " + asset); return null; }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(src, parent);
        float y = td.GetInterpolatedHeight((x + Half) / Size, (z + Half) / Size);
        go.transform.SetPositionAndRotation(new Vector3(x, y, z), Quaternion.Euler(0f, yawDeg, 0f));
        go.transform.localScale = Vector3.one * scale;
        foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.On;
        return go;
    }

    static float Facing(float x, float z, Vector2 to) => Mathf.Atan2(to.x - x, to.y - z) * Mathf.Rad2Deg + 180f;

    static void PlaceVillage(Transform root, TerrainData td)
    {
        var p = new GameObject("Koy").transform;
        p.SetParent(root);
        string[] houses = { "Ev_Kerpic_Kiremit", "Ev_Kerpic_Saz", "Ev_Ahsap_Kiremit", "Ev_Kerpic_Saz", "Ev_Ahsap_Kiremit",
                            "Ev_Kerpic_Kiremit", "Ev_Yikik", "Ev_Kerpic_Saz", "Ahir" };
        for (int i = 0; i < houses.Length; i++)
        {
            float ang = (i / (float)houses.Length) * Mathf.PI * 2f + 0.3f;
            float r = 18f + 9f * Mathf.PerlinNoise(i * 1.7f, 0.5f);
            float x = Village.x + Mathf.Cos(ang) * r, z = Village.y + Mathf.Sin(ang) * r;
            if (x < RoadX(z) + 9f) x = RoadX(z) + 9f;
            Place(p, td, "Village/" + houses[i], x, z, Facing(x, z, Village));
        }
        Place(p, td, "Village/Kuyu", Village.x, Village.y, 0f);
        Place(p, td, "Village/Kilise", Village.x + 30f, Village.y + 26f, Facing(Village.x + 30f, Village.y + 26f, Village));
        Place(p, td, "Village/Saman_Yigini_Buyuk", Village.x + 22f, Village.y - 24f, 20f);
        Place(p, td, "Village/Saman_Yigini_Kucuk", Village.x + 27f, Village.y - 19f, 70f);
        Place(p, td, "Village/Yel_Degirmeni", Windmill.x, Windmill.y, 200f);
        // Köyün batısında yol kenarı çit dizisi
        for (int i = 0; i < 8; i++)
        {
            float z = Village.y - 30f + i * 4f;
            Place(p, td, i == 5 ? "Village/Cit_Ahsap_Kirik" : "Village/Cit_Ahsap", RoadX(z) + 4f, z, 0f);
        }
    }

    // Her ordunun arkasında ordugâh: ortada otağ, çevresinde çadırlar, ocak, eşya, savaş alanına bakan tabur arabaları.
    static void PlaceCamp(Transform root, TerrainData td, int team)
    {
        var p = new GameObject("Ordugah_" + team).transform;
        p.SetParent(root);
        float cz = CampZ[team], s = team == 0 ? -1f : 1f; // s: savaş alanından uzaklaşan yön
        var c = new Vector2(0f, cz);
        Place(p, td, "Camp/Otag", 0f, cz + 4f * s, team == 0 ? 0f : 180f);
        string[] tents = { "Cadir_Buyuk", "Cadir_Orta", "Cadir_Kucuk", "Cadir_Orta", "Cadir_Kucuk", "Cadir_Orta", "Cadir_Kucuk", "Cadir_Buyuk" };
        for (int i = 0; i < tents.Length; i++)
        {
            float ang = Mathf.Lerp(0.15f, Mathf.PI - 0.15f, i / (tents.Length - 1f)); // otağın arka yarısında yay
            float x = Mathf.Cos(ang) * 26f, z = cz + Mathf.Sin(ang) * 18f * s;
            Place(p, td, "Camp/" + tents[i], x, z, Facing(x, z, c));
        }
        Place(p, td, "Camp/Kazan_Ocak", 12f, cz - 6f * s, 0f);
        Place(p, td, "Camp/Kazan_Ocak", -14f, cz - 4f * s, 90f);
        Place(p, td, "Camp/Eyer_Semer_Yigini", -22f, cz - 10f * s, 30f);
        Place(p, td, "Camp/At_Baglama_Diregi", -32f, cz - 6f * s, 90f);
        Place(p, td, "Camp/At_Baglama_Diregi", 32f, cz - 6f * s, 90f);
        Place(p, td, "Camp/Sandik", 8f, cz + 12f * s, 15f);
        Place(p, td, "Camp/Sandik_Kucuk", 10f, cz + 13.5f * s, 50f);
        Place(p, td, "Camp/Silah_Sehpasi", -8f, cz - 12f * s, team == 0 ? 0f : 180f);
        for (int i = -2; i <= 2; i++) // savaş alanına bakan araba hattı
            Place(p, td, "Wagon/TaburArabasi", i * 9f, cz - 24f * s, (team == 0 ? 0f : 180f) + 90f + i * 4f);
    }

    // ---------------------------------------------------------------- gökyüzü ve sis

    static void SetupSky()
    {
        var exr = Env + "Sky/Gok_Yaz_OgledenSonra.exr";
        if (AssetImporter.GetAtPath(exr) is TextureImporter ti &&
            (ti.textureShape != TextureImporterShape.Texture2D || ti.mipmapEnabled || ti.wrapModeU != TextureWrapMode.Repeat))
        {
            ti.textureShape = TextureImporterShape.Texture2D;
            ti.mipmapEnabled = false; // panoramik dikişte mip çizgisi olmasın
            ti.wrapModeU = TextureWrapMode.Repeat; ti.wrapModeV = TextureWrapMode.Clamp;
            ti.SaveAndReimport();
        }
        string path = Out + "Gokyuzu.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Skybox/Panoramic"));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture>(exr));
        mat.SetFloat("_Exposure", 0.25f); // yardımcının önerisi (güneş diski çok parlak, 32 bit)
        mat.SetFloat("_Mapping", 1f); // latitude-longitude
        mat.SetFloat("_ImageType", 0f); // 360
        EditorUtility.SetDirty(mat);
        RenderSettings.skybox = mat;
        // Askerlerin ışığı değişmesin: ortam ışığı gökyüzünden değil, eski ayarlardaki sabit renklerden (üç ton).
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.55f, 0.6f, 0.68f);
        RenderSettings.ambientEquatorColor = new Color(0.42f, 0.42f, 0.38f);
        RenderSettings.ambientGroundColor = new Color(0.22f, 0.2f, 0.16f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 450f; // en uzak kamerada (420 m) ordular sise girmesin
        RenderSettings.fogEndDistance = 1500f;
        RenderSettings.fogColor = new Color(0.74f, 0.77f, 0.8f);
    }

    // ---------------------------------------------------------------- malzemeler

    // FBX'lerin gömülü malzemeleri URP Lit'e çevrilir ve kopyası Map/Malzeme altına yazılır (alfa kesme, instancing).
    static void FixMaterials()
    {
        string matDir = Out + "Malzeme/";
        if (!Directory.Exists(matDir)) Directory.CreateDirectory(matDir);
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        string[] folders = { "Grass", "Trees", "Bushes", "Rocks", "Village", "Camp", "Wagon" };
        int made = 0;
        foreach (var folder in folders)
            foreach (var fbx in Directory.GetFiles(Env + folder, "*.fbx", SearchOption.AllDirectories).Select(p => p.Replace('\\', '/')))
            {
                var imp = (ModelImporter)AssetImporter.GetAtPath(fbx);
                var remaps = imp.GetExternalObjectMap();
                bool changed = false;
                foreach (var src in AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Material>())
                {
                    var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), src.name);
                    if (remaps.ContainsKey(id)) continue;
                    string dir = Path.GetDirectoryName(fbx).Replace('\\', '/');
                    string matPath = matDir + Path.GetFileName(dir) + "_" + Sanitize(src.name) + ".mat";
                    var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                    if (mat == null)
                    {
                        var tex = src.HasProperty("_BaseMap") ? src.GetTexture("_BaseMap") : src.mainTexture;
                        tex ??= FindAtlas(dir);
                        var nrm = src.HasProperty("_BumpMap") ? src.GetTexture("_BumpMap") : null;
                        mat = new Material(lit) { name = src.name, enableInstancing = true };
                        if (tex != null) mat.SetTexture("_BaseMap", tex);
                        if (nrm != null) { mat.SetTexture("_BumpMap", nrm); mat.EnableKeyword("_NORMALMAP"); }
                        mat.SetFloat("_Smoothness", 0.08f);
                        mat.SetFloat("_Metallic", 0f);
                        bool foliage = folder is "Grass" or "Trees" or "Bushes" ||
                                       tex is Texture2D t2 && GraphicsFormatHasAlpha(t2) && folder != "Rocks";
                        if (foliage)
                        {
                            mat.SetFloat("_AlphaClip", 1f);
                            mat.SetFloat("_Cutoff", 0.4f);
                            mat.EnableKeyword("_ALPHATEST_ON");
                            mat.renderQueue = (int)RenderQueue.AlphaTest;
                            mat.SetOverrideTag("RenderType", "TransparentCutout");
                        }
                        AssetDatabase.CreateAsset(mat, matPath);
                        made++;
                    }
                    imp.AddRemap(id, mat);
                    changed = true;
                }
                if (changed) imp.SaveAndReimport();
            }
        Debug.Log($"[Harita] malzeme: {made} yeni");
    }

    static bool GraphicsFormatHasAlpha(Texture2D t) =>
        AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(t)) is TextureImporter ti && ti.DoesSourceTextureHaveAlpha();

    static Texture FindAtlas(string dir)
    {
        var png = Directory.GetFiles(dir, "*.png").Select(p => p.Replace('\\', '/'))
            .FirstOrDefault(p => !p.Contains("_Normal") && !p.Contains("_Mask") && !p.Contains("TeamMask"));
        return png != null ? AssetDatabase.LoadAssetAtPath<Texture>(png) : null;
    }

    static string Sanitize(string s) => new string(s.Select(ch => char.IsLetterOrDigit(ch) || ch == '_' ? ch : '_').ToArray());
}
