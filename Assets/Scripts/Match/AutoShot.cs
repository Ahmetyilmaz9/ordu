using System.IO;
using UnityEngine;

// Test aracı: istemci "-autoshot <klasör>" ile açılırsa kamerayı kendisi gezdirir ve belli aralıklarla ekran
// görüntüsü kaydeder (genel görünüm ↔ bir bölüğe yakın plan). Argüman yoksa hiç oluşmaz.
// Performans: her aralığın ortalama FPS'ini ve sahadaki asker sayısını <klasör>/fps.csv'ye yazar.
public class AutoShot : MonoBehaviour
{
    const float Interval = 6f;
    string dir, focus;
    bool retreat, loose, queue, prepare, group, hold, holdDone;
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
        shot.retreat = System.Array.IndexOf(args, "-retreat") >= 0;
        shot.loose = System.Array.IndexOf(args, "-loose") >= 0;
        shot.queue = System.Array.IndexOf(args, "-queue") >= 0;
        shot.prepare = System.Array.IndexOf(args, "-prepare") >= 0;
        shot.group = System.Array.IndexOf(args, "-group") >= 0;
        shot.hold = System.Array.IndexOf(args, "-hold") >= 0;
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
            Vector3 target = Battlefield.OnGround(close ? views[pick].transform.position : center);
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
        // "-loose": savaşta bir kez bütün kendi bölüklerini açık düzene al (M8d testi).
        if (loose && shot == 5 && MatchManager.BattleRunning)
            foreach (var b in Battalion.All)
                if (b.IsOwner) b.SetLooseRpc(true);
        // "-queue": savaşta bir kez bütün kendi bölüklerine sıralı iki emir: 25 m geri, sonra 25 m sağa (M8d testi).
        if (queue && shot == 5 && MatchManager.BattleRunning)
            foreach (var b in Battalion.All)
                if (b.IsOwner)
                {
                    Vector3 back = b.transform.position - b.transform.forward * 25f;
                    b.QueueMoveRpc(back, Vector3.zero, 0);
                    b.QueueMoveRpc(back + b.transform.right * 25f, b.transform.forward, 0);
                }
        // "-prepare": savaşta kendi bölüklerinin hepsine "40 m yana aç" emri hazırlanır (sol yarı sola, sağ yarı sağa),
        // bir sonraki çekimde (sarı yollar görünür) Space'e basılmış gibi hepsi birlikte başlar (M8d testi).
        if (prepare && shot == 5 && MatchManager.BattleRunning)
        {
            var input = FindAnyObjectByType<CommandInput>();
            Vector3 mid = Vector3.zero; int n = 0;
            foreach (var b in Battalion.All) if (b.IsOwner) { mid += b.transform.position; n++; }
            mid /= Mathf.Max(1, n);
            foreach (var b in Battalion.All)
                if (b.IsOwner)
                {
                    float side = Mathf.Sign(Vector3.Dot(b.transform.position - mid, b.transform.right));
                    input.Prepare(b, b.transform.position + b.transform.right * side * 40f, b.transform.forward);
                }
        }
        if (prepare && shot == 6 && MatchManager.BattleRunning) FindAnyObjectByType<CommandInput>().LaunchPrepared();
        // "-group": savaşta bir kez kendi bütün bölüklerini şekliyle 30 m geri ve 45° sola dönmüş olarak taşı (M8d testi).
        if (group && shot == 5 && MatchManager.BattleRunning)
        {
            Vector3 c = Vector3.zero, f = Vector3.zero; int n = 0;
            foreach (var b in Battalion.All) if (b.IsOwner) { c += b.transform.position; f += b.transform.forward; n++; }
            if (n > 0)
            {
                c /= n; f.y = 0f; f.Normalize();
                Vector3 newF = Quaternion.Euler(0f, -45f, 0f) * f, right = Vector3.Cross(Vector3.up, newF);
                Vector3 mid = c - f * 30f;
                FindAnyObjectByType<CommandInput>().MoveOwnGroupShape(mid - right * 20f, mid + right * 20f);
            }
        }
        // "-hold": savaşta bir kez bütün kendi bölüklerini "yerini koru"ya alıp en yakın görünen düşmana saldırt (M8d testi).
        if (hold && !holdDone && MatchManager.BattleRunning && (holdDone = true))
            foreach (var b in Battalion.All)
            {
                if (!b.IsOwner) continue;
                b.SetHoldGroundRpc(true);
                Battalion near = null;
                foreach (var e in Battalion.All)
                    if (!e.IsOwner && (near == null || (e.transform.position - b.transform.position).sqrMagnitude < (near.transform.position - b.transform.position).sqrMagnitude)) near = e;
                if (near != null) b.AttackRpc(near.NetworkObject);
            }
        // "-retreat": savaşta bir kez bütün kendi bölüklerine yönü koruyarak 30 m geri çekil emri (M8d testi).
        if (retreat && shot == 5 && MatchManager.BattleRunning)
            foreach (var b in Battalion.All)
                if (b.IsOwner) b.MoveRpc(b.transform.position - b.transform.forward * 30f, b.transform.forward, 0);
        shot++;
    }
}
