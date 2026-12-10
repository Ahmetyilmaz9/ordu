using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

// İstemci tarafı Total War tarzı kontroller. Seçim replike edilmez, sunucuya sadece emir gider.
// Sol tık: seç (Shift ekle, çift tık aynı tipten hepsi) · sol tık sürükle: kutuyla seç · Ctrl+A: hepsi
// Sağ tık: zemine = git, düşmana = saldır (takip eder) · sağ tık sürükle: hat çiz (hayalet önizlemeli)
// Alt + sağ tık: yönü koruyarak yürü (cephe düşmana dönük yana/geri çekil)
// Alt + sağ sürükle: grubu şekliyle taşı (göreli düzen korunur, grup çizilen çizgiye döner: hilal, kademe)
// Shift + sağ tık / sürükle: emir sırasına ekle (bölük önceki noktaya varınca devam eder)
// Ctrl + sağ tık / sürükle: emri hazırla (bekler, sarı yol) · Space: hazırlanan bütün emirler aynı anda başlar
// Ctrl+0-9 grup ata, 0-9 grubu seç (iki kez = kamerayı götür) · Z/X/C/V: Hat/Kolon/Kare/Kama
// R: koş/yürü · F: ateşi tut/serbest · G: açık/sık düzen · H: yerini koru (kovalama yok) · Backspace: dur
public class CommandInput : MonoBehaviour
{
    const float MinDragMeters = 3f;
    const float BoxDragPixels = 8f;
    const float DoubleClickSeconds = 0.35f;

    static readonly (Key key, FormationType type)[] FormationKeys =
    {
        (Key.Z, FormationType.Line), (Key.X, FormationType.Column),
        (Key.C, FormationType.Square), (Key.V, FormationType.Wedge),
    };
    static readonly Key[] DigitKeys =
    {
        Key.Digit0, Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4,
        Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9,
    };
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    readonly List<Battalion> selected = new List<Battalion>();
    readonly List<Battalion>[] groups = new List<Battalion>[10];

    Vector2 leftDownScreen;
    bool leftDown;
    float lastClickTime, lastGroupTime;
    Battalion lastClicked;
    int lastGroup = -1;

    Vector3 rightDragStart;
    bool rightDragging;
    MaterialPropertyBlock ghostProps;
    readonly List<Matrix4x4> ghostMatrices = new List<Matrix4x4>();

    public IReadOnlyList<Battalion> Selected => selected;

    void Update()
    {
        var nm = NetworkManager.Singleton;
        var mouse = Mouse.current;
        var kb = Keyboard.current;
        var cam = Camera.main;
        if (nm == null || !nm.IsConnectedClient || mouse == null || kb == null || cam == null) return;

        selected.RemoveAll(b => b == null || !b.IsSpawned);
        Vector2 mousePos = mouse.position.ReadValue();
        bool overUi = UnitCards.BlocksPointer(mousePos);
        bool ctrl = kb.ctrlKey.isPressed, shift = kb.shiftKey.isPressed;

        // Sol tık: tıkla ya da kutu
        if (mouse.leftButton.wasPressedThisFrame && !overUi)
        {
            leftDown = true;
            leftDownScreen = mousePos;
        }
        if (leftDown && mouse.leftButton.wasReleasedThisFrame)
        {
            leftDown = false;
            if ((mousePos - leftDownScreen).magnitude >= BoxDragPixels) BoxSelect(cam, leftDownScreen, mousePos, shift);
            else ClickSelect(cam, mouse, shift);
        }

        if (ctrl && kb.aKey.wasPressedThisFrame)
        {
            ClearSelection();
            foreach (var b in Battalion.All) if (b.IsOwner) AddToSelection(b);
        }

        // Kontrol grupları
        for (int g = 0; g < DigitKeys.Length; g++)
        {
            if (!kb[DigitKeys[g]].wasPressedThisFrame) continue;
            if (ctrl) groups[g] = new List<Battalion>(selected);
            else SelectGroup(g);
        }

        if (selected.Count > 0)
        {
            foreach (var (key, type) in FormationKeys)
                if (kb[key].wasPressedThisFrame)
                    foreach (var b in selected) b.SetFormationRpc(type);

            if (kb.rKey.wasPressedThisFrame)
            {
                bool run = !selected[0].Running.Value; // ilk seçilene göre aç/kapa, hepsi aynı olsun
                foreach (var b in selected) b.SetRunRpc(run);
            }
            if (kb.fKey.wasPressedThisFrame)
            {
                bool hold = !selected[0].HoldFire.Value;
                foreach (var b in selected) if (b.IsRanged) b.SetHoldFireRpc(hold);
            }
            if (kb.gKey.wasPressedThisFrame)
            {
                bool loose = !selected[0].Loose.Value;
                foreach (var b in selected) b.SetLooseRpc(loose);
            }
            if (kb.hKey.wasPressedThisFrame)
            {
                bool hold = !selected[0].HoldGround.Value;
                foreach (var b in selected) b.SetHoldGroundRpc(hold);
            }
            if (kb.backspaceKey.wasPressedThisFrame)
                foreach (var b in selected) { b.HaltRpc(); paths.Remove(b); prepared.Remove(b); }
        }
        if (kb.spaceKey.wasPressedThisFrame) LaunchPrepared();

        HandleRightButton(cam, mouse, overUi);
        DrawPaths();
    }

    // ---- Seçim ----

    public void Select(Battalion b, bool additive)
    {
        if (!additive) ClearSelection();
        if (selected.Contains(b))
        {
            if (additive) RemoveFromSelection(b); // Shift ile tekrar tıklamak çıkarır
            return;
        }
        AddToSelection(b);
    }

    public int GroupOf(Battalion b)
    {
        for (int g = 1; g <= 10; g++)
            if (groups[g % 10] != null && groups[g % 10].Contains(b)) return g % 10;
        return -1;
    }

    void ClickSelect(Camera cam, Mouse mouse, bool shift)
    {
        Battalion hit = null;
        if (TryGroundPoint(cam, mouse.position.ReadValue(), out Vector3 point))
            foreach (var b in Battalion.All)
                if (b.IsOwner && b.Contains(point)) { hit = b; break; }

        if (hit == null)
        {
            if (!shift) ClearSelection();
            return;
        }

        // Çift tık: ekrandaki aynı tipten bütün bölükler
        bool doubleClick = hit == lastClicked && Time.unscaledTime - lastClickTime < DoubleClickSeconds;
        lastClicked = hit;
        lastClickTime = Time.unscaledTime;
        if (doubleClick)
        {
            if (!shift) ClearSelection();
            foreach (var b in Battalion.All)
                if (b.IsOwner && b.UnitIndex.Value == hit.UnitIndex.Value && OnScreen(cam, Battlefield.OnGround(b.transform.position)))
                    AddToSelection(b);
            return;
        }
        Select(hit, shift);
    }

    void BoxSelect(Camera cam, Vector2 a, Vector2 b, bool additive)
    {
        if (!additive) ClearSelection();
        var rect = Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        foreach (var bat in Battalion.All)
        {
            if (!bat.IsOwner) continue;
            Vector3 s = cam.WorldToScreenPoint(Battlefield.OnGround(bat.transform.position));
            if (s.z > 0f && rect.Contains(s)) AddToSelection(bat);
        }
    }

    void SelectGroup(int g)
    {
        var group = groups[g];
        if (group == null) return;
        group.RemoveAll(b => b == null || !b.IsSpawned);
        if (group.Count == 0) return;

        // Aynı grup tuşuna iki kez: kamerayı gruba götür
        if (g == lastGroup && Time.unscaledTime - lastGroupTime < DoubleClickSeconds && RtsCamera.Instance != null)
            RtsCamera.Instance.Focus(Center(group));
        lastGroup = g;
        lastGroupTime = Time.unscaledTime;

        ClearSelection();
        foreach (var b in group) AddToSelection(b);
    }

    void AddToSelection(Battalion b)
    {
        if (selected.Contains(b)) return;
        selected.Add(b);
        b.GetComponent<BattalionView>().Selected = true;
    }

    void RemoveFromSelection(Battalion b)
    {
        selected.Remove(b);
        b.GetComponent<BattalionView>().Selected = false;
    }

    void ClearSelection()
    {
        foreach (var b in selected) if (b != null) b.GetComponent<BattalionView>().Selected = false;
        selected.Clear();
    }

    // ---- Emirler ----

    void HandleRightButton(Camera cam, Mouse mouse, bool overUi)
    {
        if (selected.Count == 0) { rightDragging = false; return; }

        Vector2 mousePos = mouse.position.ReadValue();
        if (mouse.rightButton.wasPressedThisFrame && !overUi && TryGroundPoint(cam, mousePos, out rightDragStart))
            rightDragging = true;
        if (!rightDragging) return;

        TryGroundPoint(cam, mousePos, out Vector3 dragEnd);
        bool isDrag = (dragEnd - rightDragStart).magnitude >= MinDragMeters;

        if (mouse.rightButton.isPressed)
        {
            var k = Keyboard.current;
            bool q = k.shiftKey.isPressed && MatchManager.BattleRunning, prep = k.ctrlKey.isPressed && MatchManager.BattleRunning;
            if (isDrag) DrawGhosts(DragOrders(rightDragStart, dragEnd, k.altKey.isPressed, q ? prep : (bool?)null));
            return;
        }

        // Bırakıldı
        rightDragging = false;
        var kb = Keyboard.current;
        bool queue = kb.shiftKey.isPressed && MatchManager.BattleRunning;   // yerleştirmede sıra yok
        bool prepare = kb.ctrlKey.isPressed && MatchManager.BattleRunning;  // yerleştirmede hazırlık yok
        if (isDrag)
        {
            foreach (var o in DragOrders(rightDragStart, dragEnd, kb.altKey.isPressed, queue ? prepare : (bool?)null))
                Order(o.battalion, o.center, o.facing, o.width, queue, prepare);
            return;
        }

        var enemy = EnemyAt(rightDragStart);
        if (enemy != null && !prepare)
        {
            foreach (var b in selected) { b.AttackRpc(enemy.NetworkObject); paths.Remove(b); prepared.Remove(b); }
            return;
        }
        IssuePointOrder(rightDragStart, kb.altKey.isPressed, queue, prepare);
    }

    // ---- Emir sırası (M8d) ----
    // Sunucu sırayı tutar; istemci kendi verdiği noktaları hatırlar ve sunucudaki bekleyen sayıya göre kırpar.
    readonly Dictionary<Battalion, List<Vector3>> paths = new Dictionary<Battalion, List<Vector3>>();
    readonly Dictionary<Battalion, LineRenderer> pathLines = new Dictionary<Battalion, LineRenderer>();

    void Order(Battalion b, Vector3 target, Vector3 facing, int width, bool queue, bool prepare)
    {
        if (prepare)
        {
            // Hazırlık yalnız istemcide bekler; Shift ile hazırlanan emre nokta eklenir, Shift'siz yenisi yerine geçer.
            if (!queue || !prepared.TryGetValue(b, out var plan)) prepared[b] = plan = new List<(Vector3, Vector3, int)>();
            if (plan.Count < Battalion.MaxQueuedOrders + 1) plan.Add((target, facing, width));
            return;
        }
        prepared.Remove(b); // doğrudan emir hazırlığı geçersiz kılar
        if (!queue) { b.MoveRpc(target, facing, width); paths[b] = new List<Vector3> { target }; return; }
        b.QueueMoveRpc(target, facing, width);
        if (!paths.TryGetValue(b, out var list)) paths[b] = list = new List<Vector3>();
        if (list.Count < Battalion.MaxQueuedOrders + 1) list.Add(target);
    }

    // Sıradaki noktanın başlangıcı: son sıradaki nokta (yoksa bölüğün yeri). Hazırlıkta: son hazırlanan nokta.
    Vector3 PlannedEnd(Battalion b, bool prepare)
    {
        if (prepare) return prepared.TryGetValue(b, out var plan) && plan.Count > 0 ? plan[plan.Count - 1].target : b.transform.position;
        return paths.TryGetValue(b, out var list) && list.Count > 0 ? list[list.Count - 1] : b.transform.position;
    }

    // ---- Hazırla → birlikte başlat (M8d) ----
    // Emirler istemcide bekler; Space'te hepsinin RPC'si aynı karede gider, sunucuya aynı tick'te varır.
    // İlk nokta yeni emir (eski sırayı siler), kalanı sıraya eklenir.
    readonly Dictionary<Battalion, List<(Vector3 target, Vector3 facing, int width)>> prepared =
        new Dictionary<Battalion, List<(Vector3, Vector3, int)>>();

    public int PreparedCount => prepared.Count;

    public void LaunchPrepared()
    {
        foreach (var (b, plan) in prepared)
        {
            if (b == null || !b.IsSpawned || b.IsRouting || plan.Count == 0) continue;
            var path = new List<Vector3>();
            for (int k = 0; k < plan.Count; k++)
            {
                var (target, facing, width) = plan[k];
                if (k == 0) b.MoveRpc(target, facing, width); else b.QueueMoveRpc(target, facing, width);
                path.Add(target);
            }
            paths[b] = path;
        }
        prepared.Clear();
    }

    // Test aracı (AutoShot): kendi bütün bölüklerini seçip grubu şekliyle taşır.
    public void MoveOwnGroupShape(Vector3 start, Vector3 end)
    {
        ClearSelection();
        foreach (var b in Battalion.All) if (b.IsOwner) AddToSelection(b);
        if (selected.Count == 0) return;
        foreach (var o in GroupShapeOrders(start, end, null)) Order(o.battalion, o.center, o.facing, o.width, false, false);
    }

    // Test aracı (AutoShot): yolları çizmeden hazırlık ekler.
    public void Prepare(Battalion b, Vector3 target, Vector3 facing) => Order(b, target, facing, 0, false, true);

    // Seçili bölüğün yolu: bölük → kalan noktalar. Varılan nokta düşer; sunucu sırayı sildiyse (saldırı, kaçış) yol da silinir.
    void DrawPaths()
    {
        var stale = new List<Battalion>();
        foreach (var (b, list) in paths)
        {
            if (b == null || !b.IsSpawned || b.IsRouting) { stale.Add(b); continue; }
            int keep = b.QueuedOrders.Value + 1;                      // bekleyenler + şu an gidilen
            if (list.Count > keep) list.RemoveRange(0, list.Count - keep);
            Vector3 p = b.transform.position; p.y = 0f;
            if (list.Count > 0 && b.QueuedOrders.Value == 0 && (list[0] - p).magnitude < 3f) list.RemoveAt(0);
            if (list.Count == 0) stale.Add(b);
        }
        foreach (var b in stale) paths.Remove(b);

        var dead = new List<Battalion>();
        foreach (var b in prepared.Keys) if (b == null || !b.IsSpawned || b.IsRouting) dead.Add(b);
        foreach (var b in dead) prepared.Remove(b);

        // Hazırlanan yol sarı, hep görünür (Space'e basmadan bütün planı görmek için); yürüyen yol beyaz, yalnız seçiliyken.
        foreach (var (b, line) in pathLines)
            if (line != null) line.enabled = b != null && (prepared.ContainsKey(b) || paths.ContainsKey(b) && selected.Contains(b));
        foreach (var (b, plan) in prepared)
        {
            var line = PathLine(b);
            line.startColor = line.endColor = new Color(1f, 0.85f, 0.2f, 0.8f);
            linePoints.Clear();
            linePoints.Add(b.transform.position);
            foreach (var o in plan) linePoints.Add(o.target);
            SetGroundLine(line, linePoints);
        }
        foreach (var (b, list) in paths)
        {
            if (!selected.Contains(b) || prepared.ContainsKey(b)) continue;
            var line = PathLine(b);
            line.startColor = line.endColor = new Color(1f, 1f, 1f, 0.6f);
            linePoints.Clear();
            linePoints.Add(b.transform.position);
            linePoints.AddRange(list);
            SetGroundLine(line, linePoints);
        }
    }

    readonly List<Vector3> linePoints = new List<Vector3>(), groundLine = new List<Vector3>();

    // Yol çizgisi tepeleri izlesin: her ~4 m'de bir nokta, arazinin OverlayY üstünde.
    void SetGroundLine(LineRenderer line, List<Vector3> points)
    {
        groundLine.Clear();
        for (int k = 0; k < points.Count; k++)
        {
            Vector3 a = points[k];
            if (k > 0)
            {
                Vector3 prev = points[k - 1];
                int n = Mathf.Clamp(Mathf.CeilToInt(Vector3.Distance(prev, a) / 4f), 1, 200);
                for (int j = 1; j < n; j++) groundLine.Add(Lift(Vector3.Lerp(prev, a, j / (float)n)));
            }
            groundLine.Add(Lift(a));
        }
        line.positionCount = groundLine.Count;
        line.SetPositions(groundLine.ToArray());
    }

    static Vector3 Lift(Vector3 p) => Battlefield.OnGround(p) + Vector3.up * Battalion.OverlayY;

    LineRenderer PathLine(Battalion b)
    {
        if (!pathLines.TryGetValue(b, out var line) || line == null)
        {
            line = new GameObject("OrderPath").AddComponent<LineRenderer>();
            line.widthMultiplier = 0.3f;
            line.material = new Material(b.Roster.smokeMaterial) { mainTexture = Texture2D.whiteTexture };
            pathLines[b] = line;
        }
        line.enabled = true;
        return line;
    }

    // Görünen (yani istemcide var olan) bir düşman bölüğün üstüne mi tıklandı?
    static Battalion EnemyAt(Vector3 point)
    {
        foreach (var b in Battalion.All)
            if (!b.IsOwner && b.Contains(point)) return b;
        return null;
    }

    // Tıklama: bölükler aralarındaki mesafeyi koruyarak gider, varışta yön değişmez.
    // Alt basılıysa yönü korur: bölük cephesini çevirmeden yana/geriye yürür (geri yavaş; sunucu Battalion.Move).
    // Sıraya eklerken düzen bir önceki noktalara göre korunur.
    void IssuePointOrder(Vector3 target, bool keepFacing, bool queue, bool prepare)
    {
        Vector3 center = Vector3.zero;
        foreach (var b in selected) center += queue ? PlannedEnd(b, prepare) : b.transform.position;
        center /= selected.Count;
        foreach (var b in selected)
        {
            Vector3 from = queue ? PlannedEnd(b, prepare) : b.transform.position;
            Order(b, target + (from - center), keepFacing ? b.transform.forward : Vector3.zero, 0, queue, prepare);
        }
    }

    List<(Battalion battalion, Vector3 center, Vector3 facing, int width)> DragOrders(Vector3 start, Vector3 end, bool keepShape, bool? queuedFrom) =>
        keepShape ? GroupShapeOrders(start, end, queuedFrom) : LineOrders(start, end);

    // Grubu şekliyle taşı (M8d): seçili bölüklerin grup cephesine göre göreli yerleri ve yönleri korunur; grup
    // çizginin ortasına gider ve çizgiye dik yöne (soldan sağa çizilen çizgi ileri) döner. Hat genişlikleri aynı kalır.
    // Sıraya eklerken (queuedFrom = hazırlık mı) şekil bir önceki planlanan noktalardan alınır.
    List<(Battalion battalion, Vector3 center, Vector3 facing, int width)> GroupShapeOrders(Vector3 start, Vector3 end, bool? queuedFrom)
    {
        Vector3 groupForward = Vector3.zero, center = Vector3.zero;
        foreach (var b in selected)
        {
            groupForward += b.transform.forward;
            center += queuedFrom.HasValue ? PlannedEnd(b, queuedFrom.Value) : b.transform.position;
        }
        center /= selected.Count;
        groupForward.y = 0f;
        if (groupForward.sqrMagnitude < 0.01f) groupForward = selected[0].transform.forward; // birbirine bakan bölükler
        var turn = Quaternion.LookRotation(Vector3.Cross(end - start, Vector3.up).normalized) * Quaternion.Inverse(Quaternion.LookRotation(groupForward));
        Vector3 mid = (start + end) * 0.5f;

        var orders = new List<(Battalion, Vector3, Vector3, int)>();
        foreach (var b in selected)
        {
            Vector3 from = queuedFrom.HasValue ? PlannedEnd(b, queuedFrom.Value) : b.transform.position;
            orders.Add((b, mid + turn * (from - center), turn * b.transform.forward, b.FormationWidth.Value));
        }
        return orders;
    }

    // Sürükleme: çizgi seçili bölüklere soldan sağa eşit bölünür; her biri kendi parçasının
    // ortasına gider, çizgiye dik yöne bakar, hat genişliği parça uzunluğundan çıkar.
    List<(Battalion battalion, Vector3 center, Vector3 facing, int width)> LineOrders(Vector3 start, Vector3 end)
    {
        Vector3 along = end - start;
        Vector3 facing = Vector3.Cross(along, Vector3.up).normalized; // soldan sağa çizilen hat ileri bakar
        Vector3 step = along / selected.Count;

        // Soldaki bölük solda kalsın: bölükleri çizgi yönündeki konumlarına göre sırala.
        var ordered = new List<Battalion>(selected);
        ordered.Sort((a, b) => Vector3.Dot(a.transform.position, along).CompareTo(Vector3.Dot(b.transform.position, along)));

        var orders = new List<(Battalion, Vector3, Vector3, int)>();
        for (int i = 0; i < ordered.Count; i++)
        {
            var b = ordered[i];
            int width = Mathf.RoundToInt(step.magnitude / b.Spacing) + 1;
            orders.Add((b, start + step * (i + 0.5f), facing, width));
        }
        return orders;
    }

    // Hayalet: askerlerin varınca duracağı yerler (hat genişliği dahil), soluk küreler.
    void DrawGhosts(List<(Battalion battalion, Vector3 center, Vector3 facing, int width)> orders)
    {
        ghostProps ??= new MaterialPropertyBlock();
        ghostProps.SetColor(BaseColorId, new Color(0.85f, 0.85f, 0.85f));
        foreach (var (b, center, facing, width) in orders)
        {
            var def = b.Definition;
            int count = b.SoldierCount.Value;
            int lineWidth = b.Type.Value == FormationType.Line && !def.fixedFormation ? Mathf.Clamp(width, Battalion.MinLineWidth, count) : b.FormationWidth.Value;
            var rot = Quaternion.LookRotation(facing);
            var alive = b.Alive.Value;

            ghostMatrices.Clear();
            for (int i = 0; i < count; i++)
            {
                if (!alive.Get(i)) continue;
                Vector3 p = center + rot * Formation.SlotLocalOffset(b.Type.Value, i, lineWidth, count, b.Spacing);
                ghostMatrices.Add(Matrix4x4.TRS(Battlefield.OnGround(p) + Vector3.up * 0.2f, Quaternion.identity, Vector3.one * 0.45f));
            }
            var rp = new RenderParams(def.soldierMaterial)
            {
                matProps = ghostProps,
                worldBounds = new Bounds(center, Vector3.one * (Battalion.MapHalfSize * 2f)),
            };
            Graphics.RenderMeshInstanced(rp, def.soldierMesh, 0, ghostMatrices);
        }
    }

    // ---- Yardımcılar ----

    static Vector3 Center(List<Battalion> list)
    {
        Vector3 c = Vector3.zero;
        foreach (var b in list) c += b.transform.position;
        return c / Mathf.Max(1, list.Count);
    }

    static bool OnScreen(Camera cam, Vector3 world)
    {
        Vector3 s = cam.WorldToScreenPoint(world);
        return s.z > 0f && s.x >= 0f && s.y >= 0f && s.x <= Screen.width && s.y <= Screen.height;
    }

    static bool TryGroundPoint(Camera cam, Vector2 screen, out Vector3 point)
    {
        // Tepeye tıklanınca o tepenin üstü; simülasyon düzlemde (y = 0) çalışır.
        if (Battlefield.Raycast(cam.ScreenPointToRay(screen), out point))
        {
            point.y = 0f;
            return true;
        }
        return false;
    }

    // Kutu seçimi çerçevesi
    void OnGUI()
    {
        if (prepared.Count > 0)
        {
            var style = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            style.normal.textColor = new Color(1f, 0.85f, 0.2f);
            GUI.Label(new Rect(0f, 50f, Screen.width, 30f), $"Hazır emir: {prepared.Count} bölük — Space ile başlat", style);
        }
        var mouse = Mouse.current;
        if (!leftDown || mouse == null) return;
        Vector2 a = leftDownScreen, b = mouse.position.ReadValue();
        if ((b - a).magnitude < BoxDragPixels) return;
        // IMGUI y ekseni ters
        var r = Rect.MinMaxRect(Mathf.Min(a.x, b.x), Screen.height - Mathf.Max(a.y, b.y), Mathf.Max(a.x, b.x), Screen.height - Mathf.Min(a.y, b.y));
        GUI.color = new Color(1f, 1f, 1f, 0.15f);
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.Box(r, GUIContent.none);
    }
}
