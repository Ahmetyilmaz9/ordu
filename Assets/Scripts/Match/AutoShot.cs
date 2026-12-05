using System.IO;
using UnityEngine;

// Test aracı: istemci "-autoshot <klasör>" ile açılırsa kamerayı kendisi gezdirir ve belli aralıklarla ekran
// görüntüsü kaydeder (genel görünüm ↔ bir bölüğe yakın plan). Argüman yoksa hiç oluşmaz.
// Performans: her aralığın ortalama FPS'ini ve sahadaki asker sayısını <klasör>/fps.csv'ye yazar.
public class AutoShot : MonoBehaviour
{
    const float Interval = 6f;
    string dir, focus;
    int shot;
    float next = 8f;
    int frames;
    float frameTime;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Create()
    {
        var args = System.Environment.GetCommandLineArgs();
        int i = System.Array.IndexOf(args, "-autoshot");
        if (i < 0 || i + 1 >= args.Length || Application.isBatchMode) return;
        var go = new GameObject("AutoShot");
        var shot = go.AddComponent<AutoShot>();
        shot.dir = args[i + 1];
        int f = System.Array.IndexOf(args, "-focus");
        if (f >= 0 && f + 1 < args.Length) shot.focus = args[f + 1];
        Directory.CreateDirectory(args[i + 1]);
        QualitySettings.vSyncCount = 0;    // ölçüm: ekran tazelemesine kilitlenmesin
        Application.targetFrameRate = -1;
        DontDestroyOnLoad(go);
    }

    void LateUpdate()
    {
        var cam = Camera.main;
        if (cam == null) return;
        if (RtsCamera.Instance != null) RtsCamera.Instance.enabled = false;

        var views = FindObjectsByType<BattalionView>(FindObjectsSortMode.None);
        if (views.Length > 0)
        {
            Vector3 center = Vector3.zero;
            foreach (var v in views) center += v.transform.position;
            center /= views.Length;
            bool close = shot % 2 == 1;
            // Yakın plan: sırayla bir bölük; "-focus <unitId>" verilmişse hep o tipten biri (yeni birimi incelemek için).
            int pick = (shot / 2) % views.Length;
            if (focus != null)
                for (int k = 0; k < views.Length; k++)
                    if (views[k].GetComponent<Battalion>().Definition.unitId == focus) { pick = k; break; }
            Vector3 target = close ? views[pick].transform.position : center;
            // Yakın planda o bölüğü seçili göster (menzil yayı gibi seçim görsellerini de kontrol etmek için).
            for (int k = 0; k < views.Length; k++) views[k].Selected = close && k == pick;
            Vector3 offset = close ? (focus != null ? new Vector3(18f, 12f, -24f) : new Vector3(9f, 6f, -12f)) : new Vector3(0f, 45f, -70f);
            cam.transform.position = target + offset;
            cam.transform.LookAt(target + Vector3.up * (close ? 1f : 0f));
        }

        frames++;
        frameTime += Time.unscaledDeltaTime;
        if (Time.time < next) return;
        next = Time.time + Interval;
        int soldiers = 0;
        foreach (var b in Battalion.All) soldiers += b.AliveCount;
        File.AppendAllText(Path.Combine(dir, "fps.csv"),
            $"{shot},{(shot % 2 == 1 ? "yakin" : "genel")},{(frames / Mathf.Max(0.001f, frameTime)).ToString("F1", System.Globalization.CultureInfo.InvariantCulture)},{Battalion.All.Count},{soldiers},{BattalionView.DustParticles}\n");
        frames = 0;
        frameTime = 0f;
        ScreenCapture.CaptureScreenshot(Path.Combine(dir, $"shot_{shot:000}.png"));
        shot++;
    }
}
