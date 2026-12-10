using UnityEngine;

// Sol altta mini harita: kendi bölüklerin ve GÖRDÜĞÜN düşmanlar (sis: görünmeyen istemciye hiç gelmez),
// kamera çerçevesi. Sol tık / sürükle: kamerayı oraya götür. Kendi ordun hep altta (kırmızıda harita döner).
// shortcut: IMGUI; gerçek arayüz M8b'de. UnitCards.OnGUI çağırır.
public static class Minimap
{
    const float Size = 190f, Margin = 8f;

    static Rect input; // Input System koordinatı (y aşağıdan)
    static Texture2D pixel;

    public static bool BlocksPointer(Vector2 screen) => input.Contains(screen);

    public static void Draw()
    {
        var match = MatchManager.Current;
        if (match == null || !match.IsSpawned || match.Phase.Value < MatchPhase.Deploy) { input = Rect.zero; return; }
        if (pixel == null) { pixel = new Texture2D(1, 1); pixel.SetPixel(0, 0, Color.white); pixel.Apply(); }

        var r = new Rect(Margin, Screen.height - Margin - Size, Size, Size);
        input = new Rect(Margin, Margin, Size, Size);
        bool flip = match.LocalTeam == 1;
        float h = Battalion.MapHalfSize;

        Vector2 ToMap(Vector3 w)
        {
            float u = (w.x + h) / (2f * h), v = (w.z + h) / (2f * h);
            if (flip) { u = 1f - u; v = 1f - v; }
            return new Vector2(r.x + u * r.width, r.y + (1f - v) * r.height);
        }
        Vector3 ToWorld(Vector2 gui)
        {
            float u = (gui.x - r.x) / r.width, v = 1f - (gui.y - r.y) / r.height;
            if (flip) { u = 1f - u; v = 1f - v; }
            return new Vector3(u * 2f * h - h, 0f, v * 2f * h - h);
        }

        Box(r, new Color(0.05f, 0.06f, 0.04f, 0.9f));
        Box(new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4), new Color(0.33f, 0.4f, 0.24f, 0.9f));

        // Yerleştirmede kendi bölgen
        if (match.Phase.Value == MatchPhase.Deploy && match.LocalTeam >= 0)
        {
            float s = match.LocalTeam == 0 ? -1f : 1f, e = h - 5f;
            Vector2 a = ToMap(new Vector3(-e, 0f, s * ArmyRules.DeployFront)), b = ToMap(new Vector3(e, 0f, s * e));
            Box(Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y)), new Color(1f, 0.9f, 0.3f, 0.18f));
        }

        foreach (var b in Battalion.All)
        {
            if (b.AliveCount == 0) continue;
            Vector2 p = ToMap(b.transform.position);
            bool selected = b.IsOwner && b.TryGetComponent(out BattalionView view) && view.Selected;
            float d = selected ? 7f : 5f;
            if (selected) Box(new Rect(p.x - d * 0.5f - 1f, p.y - d * 0.5f - 1f, d + 2f, d + 2f), Color.white);
            Box(new Rect(p.x - d * 0.5f, p.y - d * 0.5f, d, d), BattalionView.TeamColors[b.Team.Value % 2]);
        }

        // Kamera: odak noktası etrafında görüş genişliğine yakın bir çerçeve
        var cam = RtsCamera.Instance;
        if (cam != null)
        {
            Vector2 c = ToMap(cam.Pivot);
            float w = Mathf.Clamp(cam.Distance * 1.6f / (2f * h) * r.width, 6f, r.width);
            Frame(new Rect(c.x - w * 0.5f, c.y - w * 0.35f, w, w * 0.7f), new Color(1f, 1f, 1f, 0.8f));

            var ev = Event.current;
            if ((ev.type == EventType.MouseDown || ev.type == EventType.MouseDrag) && ev.button == 0 && r.Contains(ev.mousePosition))
            {
                cam.Focus(ToWorld(ev.mousePosition));
                ev.Use();
            }
        }
    }

    static void Box(Rect r, Color c)
    {
        var old = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, pixel);
        GUI.color = old;
    }

    static void Frame(Rect r, Color c)
    {
        Box(new Rect(r.x, r.y, r.width, 1f), c);
        Box(new Rect(r.x, r.yMax - 1f, r.width, 1f), c);
        Box(new Rect(r.x, r.y, 1f, r.height), c);
        Box(new Rect(r.xMax - 1f, r.y, 1f, r.height), c);
    }
}
