using System.Collections.Generic;
using UnityEngine;

/// 司机只在镜头附近时才出现
public class Crew : MonoBehaviour { public Person p; void Update() { var c = Camera.main; bool on = c && (c.transform.position - transform.position).sqrMagnitude < 1600; p.Show(on); } }

/// 公交车：自己设计的圆角低地板电动公交，能看见车厢、座椅、扶手和司机
public static class BusKit
{
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Material clear, dim;
    static Material Glass(ref Material m, float a) { if (m) return m; m = new Material(Resources.Load<Shader>("Glass")); m.SetColor("_Tint", new Color(0.010f, 0.016f, 0.018f, a)); return m; }
    public static Transform Make(string line)
    {
        const float L = Vehicles.BusL / 2, W = 1.19f, R = 0.34f; var root = new GameObject("Bus").transform; var s = new Shape();
        Material body = Models.Mat("DAD8CC", 0.82f, 0, 0.15f), skirt = Models.Mat("0B6A67", 0.82f, 0, 0.2f), black = Models.Mat("0C0D0F", 0.9f), matt = Models.Mat("17181A", 0.25f), rubber = Models.Mat("0D0D0E", 0.12f), hub = Models.Mat("A3A7AB", 0.75f, 0, 0.85f), head = Models.Mat("F2F6FF", 0.4f, 7), tail = Models.Mat("FF1E14", 0.4f, 2.5f), amber = Models.Mat("FF9A1E", 0.4f, 0.5f), wind = Glass(ref clear, 0.18f), side = Glass(ref dim, 0.42f);
        // 俯视轮廓：两侧直边按窗柱和车门切开，四角是圆的
        float[] cut = { -4.46f, -4.38f, -3.30f, -3.22f, -1.96f, -1.88f, -0.62f, -0.54f, 0.54f, 0.62f, 1.82f, 1.90f, 3.06f, 3.14f, 4.24f, 4.46f }; var o = new List<Vector2>(); int nc = cut.Length;
        for (int k = nc - 1; k >= 0; k--) o.Add(new Vector2(W, cut[k])); void Arc(float cx, float cz, float a0) { for (int k = 1; k < 7; k++) { float a = a0 - k / 7f * Mathf.PI / 2; o.Add(new Vector2(cx + Mathf.Cos(a) * R, cz + Mathf.Sin(a) * R)); } }
        Arc(W - R, -L + R, 0); int rear0 = o.Count; o.Add(new Vector2(W - R, -L)); o.Add(new Vector2(-W + R, -L)); Arc(-W + R, -L + R, -Mathf.PI / 2); int left0 = o.Count; for (int k = 0; k < nc; k++) o.Add(new Vector2(-W, cut[k])); Arc(-W + R, L - R, Mathf.PI); int front0 = o.Count; for (int k = 0; k <= 6; k++) o.Add(new Vector2(Mathf.Lerp(-W + R, W - R, k / 6f), L)); Arc(W - R, L - R, Mathf.PI / 2);
        int n = o.Count; float[] ys = { 0.27f, 0.60f, 0.96f, 1.20f, 2.28f, 2.40f, 2.70f, 2.82f, 2.89f, 2.92f }, inset = { 0.02f, 0, 0, 0, 0.02f, 0.025f, 0.04f, 0.10f, 0.22f, 0.42f };
        Vector3 P(int i, int j) { var q = o[(i % n + n) % n]; float z = q.y, bow = z > 4 ? (1 - q.x * q.x / (W * W)) * 0.13f - Mathf.Max(0, ys[j] - 1.0f) * 0.10f * Mathf.InverseLerp(4.1f, 4.8f, z) : 0; float w = inset[j]; return V(q.x * (1 - w / W), ys[j], z * (1 - w / L) + bow); }
        int Kind(int i, int j)   // 0 车身 1 裙边 2 亮黑 3 前挡 4 侧窗 5 不画
        {
            i = (i % n + n) % n; float y = ys[j]; var m = (o[i] + o[(i + 1) % n]) / 2; bool R0 = i < nc - 1, L0 = i >= left0 && i < left0 + nc - 1, sideOn = R0 || L0, front = m.y > 4.46f, back = m.y < -4.46f; float len = (o[i] - o[(i + 1) % n]).magnitude;
            if (R0 && (Mathf.Abs(m.y) < 0.5f || m.y > 3.2f && m.y < 4.2f)) return j == 0 ? 2 : j < 4 ? 4 : j == 4 ? 2 : 0;
            if (front) return j < 2 ? j == 0 ? 2 : 0 : j == 2 ? 2 : j < 5 ? 3 : j == 5 ? 2 : 0; if (back) return j < 2 ? 1 : j == 3 && Mathf.Abs(m.x) < 0.9f ? 4 : j == 4 || j == 3 ? 2 : 0;
            if (sideOn) return j < 2 ? 1 : j == 3 ? len < 0.12f ? 2 : 4 : j == 4 ? 2 : 0; return 0;
        }
        Material[] mt = { body, skirt, black, wind, side };
        for (int q = 0; q < 5; q++) { var map = new Dictionary<int, int>(); var v = new List<Vector3>(); var t = new List<int>(); int At(int i, int j) { int key = i % n * 100 + j; if (!map.TryGetValue(key, out int k)) { map[key] = k = v.Count; v.Add(P(i, j)); } return k; } for (int j = 0; j + 1 < ys.Length; j++) for (int i = 0; i < n; i++) if (Kind(i, j) == q) { int a = At(i, j), b = At(i + 1, j), c = At(i, j + 1), d = At(i + 1, j + 1); t.AddRange(new[] { a, b, c, b, d, c }); } s.Mesh(mt[q], v, t); }
        // 车厢内壁：同样的不透明部分翻个面；顶盖、底板
        { var v = new List<Vector3>(); var t = new List<int>(); for (int j = 0; j + 1 < ys.Length; j++) for (int i = 0; i < n; i++) if (Kind(i, j) < 3) { int k = v.Count; foreach (var e in new[] { P(i, j), P(i + 1, j), P(i, j + 1), P(i + 1, j + 1) }) v.Add(V(e.x * 0.975f, e.y, e.z * 0.994f)); t.AddRange(new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3 }); } s.Mesh(Models.Mat("B9BBB6", 0.2f, 0.10f), v, t); }
        int J = ys.Length - 1; var top = new Vector3[n]; for (int i = 0; i < n; i++) top[i] = P(n - 1 - i, J); var under = new Vector3[n]; for (int i = 0; i < n; i++) under[i] = P(i, 0); s.Poly(body, top); System.Array.Reverse(top); s.Poly(Models.Mat("CFD0CA", 0.2f, 0.18f), System.Array.ConvertAll(top, e => e + Vector3.down * 0.06f)); s.Poly(matt, under);
        if (Vector3.Cross(top[8] - top[0], top[20] - top[0]).y > 0) { } s.Box(matt, V(0, 0.42f, 0), V(W * 1.92f, 0.05f, L * 1.92f)).Prism(body, V(0, 3.0f, -1.6f), V(1.7f, 0.22f, 3.2f), 0.9f, 0.94f).Prism(body, V(0, 2.98f, 1.9f), V(1.5f, 0.18f, 1.7f), 0.88f, 0.9f);
        foreach (int k in new[] { -1, 1 }) s.Box(Models.Mat("F4F2E8", 0.3f, 2.2f), V(k * 0.55f, 2.80f, -0.2f), V(0.10f, 0.02f, 7.6f));
        // 座椅、扶手、拉环
        Material seat = Models.Mat("1C7C8A", 0.35f), rail = Models.Mat("E0A81C", 0.5f), grey = Models.Mat("4A4E52", 0.3f); foreach (int k in new[] { -1, 1 }) for (float z = -4.1f; z < 2.8f; z += 0.82f)
        { if (k > 0 && Mathf.Abs(z) < 0.95f || Mathf.Abs(z - 0.9f) < 0.3f) continue; s.Prism(grey, V(k * 0.78f, 0.62f, z), V(0.40f, 0.36f, 0.36f), 1, 1).Prism(seat, V(k * 0.78f, 0.85f, z), V(0.46f, 0.09f, 0.44f), 0.94f, 0.94f).Prism(seat, V(k * 0.78f, 1.20f, z - 0.22f), V(0.44f, 0.64f, 0.07f), 0.86f, 0.8f).Rod(rail, V(k * 0.56f, 1.36f, z - 0.23f), V(k * 0.56f, 1.58f, z - 0.23f), 0.015f, -1, 5); }
        foreach (int k in new[] { -1, 1 }) { s.Rod(rail, V(k * 0.42f, 2.18f, -4.0f), V(k * 0.42f, 2.18f, 3.0f), 0.017f, -1, 6); foreach (float z in new[] { -3f, -0.75f, 0.75f, 2.6f }) s.Rod(rail, V(k * 0.42f, 0.44f, z), V(k * 0.42f, 2.8f, z), 0.018f, -1, 6); for (float z = -3.6f; z < 2.8f; z += 0.45f) s.Box(grey, V(k * 0.42f, 2.05f, z), V(0.02f, 0.22f, 0.10f)); }
        // 驾驶台
        s.Box(matt, V(-0.1f, 0.98f, 4.36f), V(1.9f, 0.34f, 0.42f)).Prism(seat, V(-0.62f, 0.94f, 3.52f), V(0.50f, 0.12f, 0.48f), 0.95f, 0.95f).Prism(seat, V(-0.62f, 1.36f, 3.26f), V(0.48f, 0.80f, 0.09f), 0.8f, 0.8f).Box(grey, V(-0.62f, 0.66f, 3.5f), V(0.36f, 0.44f, 0.36f)); var c0 = V(-0.62f, 1.24f, 4.02f); for (int a = 0; a < 16; a++) { Vector3 Q(int i) { float f = i / 16f * Mathf.PI * 2; return c0 + V(Mathf.Cos(f) * 0.23f, Mathf.Sin(f) * 0.14f, -Mathf.Sin(f) * 0.17f); } s.Rod(matt, Q(a), Q(a + 1), 0.017f, -1, 5); }
        // 门缝、门边、腰线、灯、后视镜、雨刮、车牌
        foreach (float z in new[] { 3.69f, 0f }) { s.Box(black, V(W + 0.003f, 1.36f, z), V(0.02f, 1.96f, 0.05f)); foreach (int k in new[] { -1, 1 }) s.Rod(rail, V(W - 0.05f, 0.9f, z + k * 0.12f), V(W - 0.05f, 1.7f, z + k * 0.12f), 0.013f, -1, 5); }
        foreach (int k in new[] { -1, 1 })
        {
            s.Box(Models.Mat("E7B93C", 0.5f), V(k * (W + 0.002f), 0.965f, k > 0 ? -2.4f : 0), V(0.008f, 0.03f, k > 0 ? 3.4f : 8.4f)); s.Rod(head, V(k * 0.92f, 0.80f, 4.80f), V(k * 0.50f, 0.78f, 4.925f), 0.045f, 0.032f, 8).Rod(amber, V(k * 1.0f, 0.70f, 4.74f), V(k * 0.86f, 0.69f, 4.84f), 0.025f, -1, 6).Prism(tail, V(k * 0.98f, 1.06f, -4.75f), V(0.12f, 0.62f, 0.09f), 0.8f, 1).Box(amber, V(k * 0.98f, 0.70f, -4.76f), V(0.11f, 0.09f, 0.07f));
            s.Rod(matt, V(k * 1.02f, 2.52f, 4.62f), V(k * 1.36f, 2.44f, 4.95f), 0.022f, -1, 6).Rod(matt, V(k * 1.36f, 2.44f, 4.95f), V(k * 1.37f, 2.26f, 4.95f), 0.022f, -1, 6).Prism(black, V(k * 1.37f, 2.06f, 4.95f), V(0.20f, 0.42f, 0.10f), 0.9f, 0.8f).Rod(matt, V(k * 0.10f, 1.18f, 4.97f), V(k * 0.72f, 1.62f, 4.86f), 0.012f, -1, 5);
            foreach (float z in new[] { 2.48f, -2.62f })
            {
                float x = k * W; s.Rod(matt, V(x - k * 0.30f, 0.52f, z), V(x + k * 0.008f, 0.52f, z), 0.60f, -1, 28); Vector3 X(float u) => V(x + k * u, 0.47f, z); s.Rod(rubber, X(-0.26f), X(0.014f), 0.47f, -1, 28).Rod(rubber, X(0.014f), X(0.026f), 0.46f, 0.42f, 28).Rod(hub, X(0.02f), X(0.030f), 0.31f, 0.30f, 24).Rod(matt, X(0.026f), X(0.032f), 0.255f, -1, 24).Rod(hub, X(0.03f), X(0.075f), 0.13f, 0.09f, 14); for (int a = 0; a < 10; a++) { float f = a * Mathf.PI / 5; var e = V(0, Mathf.Cos(f), Mathf.Sin(f)); s.Rod(hub, X(0.028f) + e * 0.19f, X(0.056f) + e * 0.19f, 0.022f, -1, 6).Rod(hub, X(0.034f) + e * 0.10f, X(0.034f) + e * 0.27f, 0.020f, -1, 4); }
            }
        }
        s.Box(Models.Mat("5FB882", 0.45f, 0.3f), V(0, 0.44f, 4.955f), V(0.44f, 0.14f, 0.012f)).Box(Models.Mat("5FB882", 0.45f, 0.3f), V(0, 0.44f, -4.81f), V(0.44f, 0.14f, 0.012f)).Box(matt, V(0, 2.55f, 4.60f), V(1.7f, 0.24f, 0.10f)).Make("Body", root);
        Signs.Face.RequestCharactersInTexture(line, 64, FontStyle.Bold); var led = new Color(1, 0.55f, 0.12f); foreach (int k in new[] { 1, -1 }) { var q = Signs.Text(line, 0.24f, led, 2.4f, root); q.localPosition = k > 0 ? V(0, 2.55f, 4.86f) : V(0, 2.34f, -4.83f); q.localRotation = Quaternion.Euler(0, k > 0 ? 180 : 0, 0); }
        { var q = Signs.Text(line, 0.17f, led, 2.4f, root); q.localPosition = V(W + 0.012f, 2.34f, 2.4f); q.localRotation = Quaternion.Euler(0, -90, 0); }
        var d0 = Person.Make("Male_Adult_02", root); d0.transform.localPosition = Vector3.zero; d0.cabin = root; d0.seat = V(-0.62f, 1.02f, 3.50f); d0.wheel = c0; d0.lean = -6; d0.feet = 0.54f; d0.reach = 0.55f; root.gameObject.AddComponent<Crew>().p = d0; return root;
    }
}
