using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// 改装件。全是 HCS 自己的配件，0 都表示原厂
[Serializable] public class Tune
{
    public int paint, rim, tint, wing, low, power, brake, glow;
    public static readonly (string name, string hex)[] Paints = { ("原厂漆", ""), ("江雾白", "DDE3E6"), ("夜航黑", "0C0D10"), ("外滩金", "B8862E"), ("梧桐绿", "2C5A3A"), ("石库门红", "8E2A20"), ("苏河蓝", "1F4E86"), ("晚霞紫", "6A3A78") };
    public static readonly (string name, string hex)[] Rims = { ("原厂轮毂", ""), ("亮银", "E6EAEE"), ("曜黑", "1A1B1E"), ("香槟金", "D8A850"), ("朱红", "C8281C") };
    public static readonly (string name, string hex)[] Glows = { ("不装", ""), ("江水青", "20E0D0"), ("霓虹粉", "FF3A9A"), ("琥珀", "FFA020"), ("电光蓝", "3060FF") };
    public static readonly string[] Tints = { "原厂玻璃", "浅色膜", "深色膜" }, Wings = { "不装", "小鸭尾", "鸥翼大尾翼" }, Lows = { "原厂高度", "降低 3 厘米", "降低 6 厘米" }, Powers = { "原厂电机", "一级电机", "二级电机", "三级电机" }, Brakes = { "原厂刹车", "加大刹车盘", "赛道刹车" };
    public static readonly float[] TintP = { 0, 200, 350 }, WingP = { 0, 600, 1500 }, LowP = { 0, 350, 700 }, PowerP = { 0, 1500, 3500, 7000 }, BrakeP = { 0, 900, 2000 };
    public float Top => 1 + 0.06f * power; public float Pull => 1 + 0.16f * power; public float Stop => 11 + 2.5f * brake; public float Grip => 7 + 0.45f * low + 0.4f * wing;
}

/// 撞瘪：把撞击点附近的顶点往里推。第一次撞才复制模型，修好或换车时还原
public class Dents : MonoBehaviour
{
    readonly List<(MeshFilter f, Mesh old, Mesh mine)> all = new List<(MeshFilter, Mesh, Mesh)>();
    // 近处的精细车模是几辆车轮流用的：凹痕记在车上，换车模时照着重敲一遍，收回时敲平，不带到别的车上
    public const string Swap = "CloseUp"; readonly List<(Vector3 at, Vector3 dir, float depth)> log = new List<(Vector3, Vector3, float)>();
    public int hits; static Transform Inner(Transform car) { foreach (Transform t in car) if (t.name == Swap) return t; return null; }
    public static void Copy(Transform from, Transform to) { if (from && from.GetComponent<Dents>() is Dents d && d) foreach (var h in d.log) Hit(to, to.TransformPoint(h.at), to.TransformDirection(h.dir), h.depth); }
    static bool Skip(Transform t, Transform root) { for (; t && t != root; t = t.parent) if (t.name.StartsWith("Wheel") || t.name == "Shade" || t.name == Swap || t.name == "Stop" || t.name == "Left" || t.name == "Right" || t.name == "Text" || t.name == "Head") return true; return false; }
    public static void Hit(Transform car, Vector3 at, Vector3 dir, float depth)
    {
        if (!car || depth < 0.02f) return; var d = car.GetComponent<Dents>(); if (!d) { d = car.gameObject.AddComponent<Dents>(); foreach (var f in car.GetComponentsInChildren<MeshFilter>()) if (!Skip(f.transform, car) && !f.GetComponent<TextMesh>() && f.sharedMesh && f.sharedMesh.isReadable && f.sharedMesh.vertexCount > 0) { var o = f.sharedMesh; d.all.Add((f, o, null)); } }
        d.hits++; if (d.log.Count < 16) d.log.Add((car.InverseTransformPoint(at), car.InverseTransformDirection(dir), depth)); if (Inner(car) is Transform inner && inner) Hit(inner, at, dir, depth);
        const float R = 0.75f; depth = Mathf.Min(depth, 0.32f);
        for (int k = 0; k < d.all.Count; k++)
        {
            var (f, old, mine) = d.all[k]; if (!f) continue; var p = f.transform.InverseTransformPoint(at); var v = f.transform.InverseTransformDirection(dir); var b = old.bounds; b.Expand(R * 2); if (!b.Contains(p)) continue; if (!mine) { mine = Instantiate(old); f.sharedMesh = mine; d.all[k] = (f, old, mine); }
            var a = mine.vertices; var o = old.vertices; var n = mine.normals; bool any = false; for (int i = 0; i < a.Length; i++) { var e = a[i] - p; e.y *= 0.6f; float q = e.magnitude / R; if (q >= 1) continue; q = (1 - q) * (1 - q) * (3 - 2 * (1 - q)); float w = Mathf.PerlinNoise(o[i].x * 5 + 9, o[i].y * 5 + o[i].z * 5 + 9); var to = a[i] + v * depth * q * (0.45f + w); if ((to - o[i]).magnitude > 0.42f) continue; a[i] = to; if (n.Length > i) n[i] = (n[i] + new Vector3(w - 0.5f, Mathf.PerlinNoise(o[i].z * 7 + 3, o[i].x * 7 + 3) - 0.5f, 0.5f - w) * q * depth * 5).normalized; any = true; }
            if (any) { mine.vertices = a; if (n.Length == a.Length) mine.normals = n; }
        }
    }
    public static void Fix(Transform car) { if (car && Inner(car) is Transform inner && inner) Fix(inner); if (car && car.GetComponent<Dents>() is Dents d && d) { d.Clear(); DestroyImmediate(d); } }
    void Clear() { foreach (var (f, old, mine) in all) { if (f) f.sharedMesh = old; if (mine) Destroy(mine); } all.Clear(); } void OnDestroy() => Clear();
}

/// 把改装件装到车上
public static class Garage
{
    static Color C(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }
    public static Transform Make(int kind, Tune m) { string p = Tune.Paints[m.paint].hex; var t = kind == 0 ? Vehicles.MakeCar(p == "" ? "6E7478" : p, false, true, true) : Vehicles.MakeGull(kind, p); Fit(t, m); return t; }
    static void Fit(Transform car, Tune m)
    {
        var ws = car.GetComponent<Wheels>(); var hubs = ws ? ws.w : new Transform[0]; var body = car.GetComponentsInChildren<MeshFilter>().Where(f => f.name != "Shade" && !f.GetComponent<TextMesh>() && !hubs.Any(h => f.transform.IsChildOf(h))).ToList();
        if (m.rim > 0) foreach (var h in hubs) foreach (var r in h.GetComponentsInChildren<MeshRenderer>()) { string n = r.name; if (n.StartsWith("Tire") || n == "Disc" || n == "Brake" || n.Contains("tire") || n == "Hardware") continue; var b = new MaterialPropertyBlock(); b.SetColor("_Color", C(Tune.Rims[m.rim].hex)); if (n == "Rim") b.SetFloat("_Vert", 0); r.SetPropertyBlock(b); }
        if (m.tint > 0) foreach (var f in body) { var r = f.GetComponent<MeshRenderer>(); if (r && r.sharedMaterial && r.sharedMaterial.shader.name == "Hupiao/Glass") { var b = new MaterialPropertyBlock(); b.SetColor("_Tint", new Color(0.006f, 0.007f, 0.008f, m.tint == 1 ? 0.62f : 0.9f)); r.SetPropertyBlock(b); } }
        // 量一量车尾多高、车身多长，尾翼和底灯按尺寸装
        if (m.wing > 0 || m.glow > 0) { float back = 0, front = 0, half = 0; var pts = new List<Vector3>(); foreach (var f in body) if (f.sharedMesh.isReadable) foreach (var v in f.sharedMesh.vertices) { var p = car.InverseTransformPoint(f.transform.TransformPoint(v)); back = Mathf.Min(back, p.z); front = Mathf.Max(front, p.z); if (Mathf.Abs(p.y - 0.6f) < 0.2f && Mathf.Abs(p.z) < 1) half = Mathf.Max(half, Mathf.Abs(p.x)); if (p.z < -1.2f) pts.Add(p); } half = Mathf.Clamp(half, 0.7f, 1.0f);
        if (m.wing > 0 && pts.Count > 0)
        {
            var near = pts.Where(p => Mathf.Abs(p.x) < 0.6f && p.z < back + 0.38f && p.z > back + 0.08f).ToList(); float y = near.Count > 0 ? near.Max(p => p.y) : 0.95f, z = back + 0.22f; if (y > 1.3f) z = back + 0.12f; var s = new Shape(); Material k = Models.Mat("0E0F11", 0.85f); const int N = 10;
            float Gull(float x) { float a = Mathf.Abs(x); return m.wing == 1 ? 0.05f - a * 0.03f : 0.24f + 0.10f * Mathf.Sin(a * Mathf.PI) - 0.05f * a; } float W = m.wing == 1 ? half * 0.78f : half * 0.98f, D = m.wing == 1 ? 0.13f : 0.27f; Vector3[] Q(int i) { float x = i / (float)N * 2 - 1, h = y + Gull(x); return new[] { new Vector3(x * W, h, z + D / 2), new Vector3(x * W, h + 0.022f, z + D * 0.2f), new Vector3(x * W, h + 0.045f, z - D / 2), new Vector3(x * W, h + 0.015f, z - D / 2) }; }
            for (int i = 0; i < N; i++) { var a = Q(i); var b = Q(i + 1); for (int j = 0; j < 4; j++) { int q = (j + 1) % 4; s.Poly(k, a[j], a[q], b[q], b[j]).Poly(k, b[j], b[q], a[q], a[j]); } } if (m.wing == 2) foreach (int d in new[] { -1, 1 }) s.Box(k, new Vector3(d * W * 0.45f, y + 0.15f, z), new Vector3(0.03f, 0.36f, 0.14f)).Box(k, new Vector3(d * W, y + 0.2f, z), new Vector3(0.02f, 0.16f, D + 0.05f)); s.Make("Wing", car);
        }
        if (m.glow > 0)
        {
            var c = C(Tune.Glows[m.glow].hex); var s = new Shape(); var g = Models.Mat(Tune.Glows[m.glow].hex, 0.3f, 5); foreach (int d in new[] { -1, 1 }) s.Rod(g, new Vector3(d * (half - 0.14f), 0.17f, 1.0f), new Vector3(d * (half - 0.14f), 0.17f, -0.9f), 0.012f, -1, 5); s.Make("Glow", car); foreach (float z in new[] { 1.1f, -1.1f }) { var l = new GameObject("Under").AddComponent<Light>(); l.transform.SetParent(car, false); l.transform.localPosition = new Vector3(0, 0.32f, z); l.type = LightType.Point; l.color = c; l.range = 3.2f; l.intensity = 2.6f; l.renderMode = LightRenderMode.ForcePixel; }
        } }
        if (m.low > 0) { float d = 0.03f * m.low; foreach (Transform t in car) if (t.name != "Shade" && t.name != "Under" && !hubs.Contains(t)) t.localPosition += Vector3.down * d; if (ws) { ws.seat.y = ws.seat.y > 0 ? ws.seat.y - d : 0; ws.wheel.y -= d; } }
    }
}
