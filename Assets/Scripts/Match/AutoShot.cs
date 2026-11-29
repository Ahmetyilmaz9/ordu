using System.IO;
using UnityEngine;

// Test aracı: istemci "-autoshot <klasör>" ile açılırsa kamerayı kendisi gezdirir ve belli aralıklarla ekran
// görüntüsü kaydeder (genel görünüm ↔ bir bölüğe yakın plan). Argüman yoksa hiç oluşmaz.
public class AutoShot : MonoBehaviour
{
    const float Interval = 6f;
    string dir;
    int shot;
    float next = 8f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Create()
    {
        var args = System.Environment.GetCommandLineArgs();
        int i = System.Array.IndexOf(args, "-autoshot");
        if (i < 0 || i + 1 >= args.Length || Application.isBatchMode) return;
        var go = new GameObject("AutoShot");
        go.AddComponent<AutoShot>().dir = args[i + 1];
        Directory.CreateDirectory(args[i + 1]);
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
            // Yakın plan: sırayla bir bölük, en çok çarpışanı tercih etmeden basitçe döngü.
            Vector3 target = close ? views[(shot / 2) % views.Length].transform.position : center;
            Vector3 offset = close ? new Vector3(9f, 6f, -12f) : new Vector3(0f, 45f, -70f);
            cam.transform.position = target + offset;
            cam.transform.LookAt(target + Vector3.up * (close ? 1f : 0f));
        }

        if (Time.time < next) return;
        next = Time.time + Interval;
        ScreenCapture.CaptureScreenshot(Path.Combine(dir, $"shot_{shot:000}.png"));
        shot++;
    }
}
