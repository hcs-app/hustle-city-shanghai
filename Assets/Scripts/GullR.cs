using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

/// 车轮：转动和打方向
public class Wheels : MonoBehaviour
{
    public Transform[] w; public Vector3 seat, wheel; float spin, turn;
    public void Turn(float speed, float steer, float dt) { spin = Mathf.Repeat(spin + speed * dt / 0.38f * Mathf.Rad2Deg, 360); turn = Mathf.Lerp(turn, steer * Mathf.Lerp(30, 6, Mathf.Abs(speed) / 16), 8 * dt); for (int k = 0; k < 4; k++) w[k].localRotation = Quaternion.Euler(0, k < 2 ? turn : 0, 0) * Quaternion.Euler(spin, 0, 0); }
}

/// 江鸥 R：由 Khronos「Car Concept」（CC BY 4.0）改装，去掉原标志，换了漆、灯和车牌
public static class GullR
{
    class Part { public int at; public string mat; public Mesh mesh; } static List<Part> parts; static readonly Vector3[] hub = new Vector3[4]; static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
    static void Load()
    {
        parts = new List<Part>(); using var r = new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("Car/gull_r").bytes)); for (int k = 0; k < 4; k++) hub[k] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); int n = r.ReadInt32();
        for (int g = 0; g < n; g++)
        {
            var p = new Part { at = r.ReadInt32() }; p.mat = System.Text.Encoding.UTF8.GetString(r.ReadBytes(r.ReadByte())); int nv = r.ReadInt32(), nt = r.ReadInt32(); var v = new Vector3[nv]; var m = new Vector3[nv]; var u = new Vector2[nv]; for (int k = 0; k < nv; k++) { v[k] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); m[k] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); u[k] = new Vector2(r.ReadSingle(), r.ReadSingle()); }
            var t = new int[nt]; for (int k = 0; k < nt; k++) t[k] = r.ReadInt32(); p.mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, vertices = v, normals = m, uv = u, triangles = t }; p.mesh.RecalculateTangents(); parts.Add(p);
        }
    }
    static Material Mat(string n, string paint)
    {
        string key = n.StartsWith("Paint 1") ? n + paint : n; if (mats.TryGetValue(key, out var m) && m) return m; Color C(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }
        Material P(string hex, float gloss, float metal = 0, float glow = 0, string bump = null, float tile = 1, string tex = null) { var q = new Material(Resources.Load<Shader>("Prop")) { color = C(hex) }; q.SetFloat("_Gloss", gloss); q.SetFloat("_Metal", metal); q.SetFloat("_Glow", glow); if (bump != null) q.SetTexture("_BumpMap", Resources.Load<Texture2D>("Car/" + bump)); if (tex != null) q.mainTexture = Resources.Load<Texture2D>("Car/" + tex); q.mainTextureScale = new Vector2(tile, tile); return q; }
        if (n.StartsWith("Paint")) { m = new Material(Resources.Load<Shader>("Paint")) { color = C(n.StartsWith("Paint 1") ? paint : "1A1B1E") }; m.SetFloat("_Gloss", n.StartsWith("Paint 1") ? 0.74f : 0.6f); }
        else if (n == "Glass") { m = new Material(Resources.Load<Shader>("Glass")); m.SetColor("_Tint", new Color(0.01f, 0.014f, 0.016f, 0.30f)); }
        else m = n switch { "Headlight" => P("EAF2FF", 0.5f, 0, 9), "Brakelight" => P("FF1A10", 0.5f, 0, 3.2f), "Signallight" => P("C8781E", 0.5f, 0, 0.5f), "Tiretread" => P("141415", 0.25f, 0, 0, "Tiretread_N", 4), "Tireside" => P("1B1B1C", 0.4f, 0, 0, "Tireside_N"), "Rim1" => P("17181A", 0.65f, 0.4f), "Rim2" => P("C9CDD2", 0.88f, 0.9f), "Disc" => P("9A9DA2", 0.55f, 0.9f, 0, "Dot_N", 12), "Brake" => P("E0A21A", 0.7f, 0.2f), "Mirror" => P("DADDE2", 0.97f, 1), "Hardware" => P("8E9196", 0.6f, 0.9f), "Mechanical" => P("2A2B2E", 0.4f, 0.5f, 0, "Mechanical_N"), "Dashboard" => P("FF8A2A", 0.4f, 0, 2.5f, null, 1, "Dash_E"), "Interior 3 Carmine" => P("A8431F", 0.42f, 0, 0, "Hex_N", 60), "Interior 1" => P("1C1D20", 0.4f, 0, 0, "Hex_N", 60), "Interior 2" => P("222327", 0.4f), _ => P("101113", 0.35f) };
        return mats[key] = m;
    }
    public static Transform Make(string paint)
    {
        if (parts == null) Load(); var root = new GameObject("GullR").transform; var w = new Transform[4]; for (int k = 0; k < 4; k++) { w[k] = new GameObject("Wheel" + k).transform; w[k].SetParent(root, false); w[k].localPosition = hub[k]; }
        foreach (var p in parts) { var g = new GameObject(p.mat); g.transform.SetParent(p.at == 0 ? root : w[p.at - 1], false); g.AddComponent<MeshFilter>().sharedMesh = p.mesh; g.AddComponent<MeshRenderer>().sharedMaterial = Mat(p.mat, paint); }
        var s = new Shape(); s.Box(Models.Mat("4FA06A", 0.5f, 0.35f), new Vector3(0, 0.33f, -1.925f), new Vector3(0.44f, 0.14f, 0.012f)); s.Make("Plate", root); var t = Signs.Text("江鸥·R", 0.09f, new Color(0.01f, 0.02f, 0.01f), 1, root); t.localPosition = new Vector3(0, 0.33f, -1.935f); var ws = root.gameObject.AddComponent<Wheels>(); ws.w = w; ws.seat = new Vector3(0, 0.36f, 0.20f); ws.wheel = new Vector3(0, 0.70f, 0.80f); return root;
    }
}

/// 下载来的车：路上的车用 Comrade1280 的车包，江鸥 3 用 Márcio Meireles 的轿车（都是 CC BY 4.0），换了漆和车牌
public static class CarKit
{
    class Kit { public Vector3[] hub = new Vector3[4]; public List<(int at, string mat, Mesh mesh)> parts = new List<(int, string, Mesh)>(); public Mesh wheels; }
    static readonly Dictionary<string, Kit> kits = new Dictionary<string, Kit>(); static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
    /// 每种车原来的漆色，换漆时认它
    static readonly Dictionary<string, string> From = new Dictionary<string, string> { { "sedan", "A08F28" }, { "wagon", "589898" }, { "hatchback", "F8F808" }, { "compact", "08F8F8" }, { "minivan", "5E0000" }, { "suv", "" } };
    static Color C(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }
    static Texture2D T(string n) => Resources.Load<Texture2D>("Car/" + n);
    static Kit Load(string n)
    {
        if (kits.TryGetValue(n, out var k)) return k; kits[n] = k = new Kit(); using var r = new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("Car/" + n).bytes)); for (int i = 0; i < 4; i++) k.hub[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); int g = r.ReadInt32();
        while (g-- > 0)
        {
            int at = r.ReadInt32(); string m = System.Text.Encoding.UTF8.GetString(r.ReadBytes(r.ReadByte())); int nv = r.ReadInt32(), nt = r.ReadInt32(); var v = new Vector3[nv]; var nn = new Vector3[nv]; var u = new Vector2[nv]; for (int i = 0; i < nv; i++) { v[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); nn[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); u[i] = new Vector2(r.ReadSingle(), r.ReadSingle()); }
            var t = new int[nt]; for (int i = 0; i < nt; i++) t[i] = r.ReadInt32(); var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, vertices = v, normals = nn, uv = u, triangles = t }; mesh.RecalculateTangents(); k.parts.Add((at, m, mesh));
        }
        return k;
    }
    static Material Prop(string hex, float gloss, float metal = 0, float glow = 0, string tex = null) { var q = new Material(Resources.Load<Shader>("Prop")) { color = C(hex) }; q.SetFloat("_Gloss", gloss); q.SetFloat("_Metal", metal); q.SetFloat("_Glow", glow); if (tex != null) q.mainTexture = T(tex); return q; }
    static Material Paint(string tex, string from, string to) { var m = new Material(Resources.Load<Shader>("Paint")) { mainTexture = T(tex), color = Color.white }; if (from != "" && to != "") { m.color = C(to); m.SetColor("_From", C(from)); m.SetFloat("_Swap", 1); } m.SetFloat("_Gloss", 0.78f); return m; }
    static Material Glass(float a) { var m = new Material(Resources.Load<Shader>("Glass")); m.SetColor("_Tint", new Color(0.008f, 0.010f, 0.012f, a)); return m; }
    static void Add(Transform p, Mesh mesh, Material m) { var g = new GameObject(mesh.name); g.transform.SetParent(p, false); g.AddComponent<MeshFilter>().sharedMesh = mesh; g.AddComponent<MeshRenderer>().sharedMaterial = m; }

    /// spin：轮子要不要单独转（只有自己开的车需要，其余合成一块省性能）
    public static Transform Pack(string kind, string paint, bool lights, bool spin, bool dye = false)
    {
        var k = Load("pack_" + kind); var root = new GameObject("Car").transform; Material M(string m) { string key = kind + m + (m == "Body" ? paint + dye : m == "Optics" ? lights.ToString() : ""); if (m == "Optics" || m == "Glass") key = key.Substring(kind.Length); if (mats.TryGetValue(key, out var q) && q) return q; return mats[key] = m == "Body" ? Paint($"pack_{kind}_body", dye && From[kind] == "" ? "1C1C1C" : From[kind], paint) : m == "Glass" ? Prop("060809", 0.95f) : m == "Optics" ? Prop("FFFFFF", 0.7f, 0, lights ? 2.6f : 0.06f, "pack_optics") : Prop("FFFFFF", 0.45f, 0.2f, 0, $"pack_{kind}_wheel"); }
        foreach (var p in k.parts) if (p.at == 0) Add(root, p.mesh, M(p.mat));
        if (spin) Hubs(root, k, M); else { if (!k.wheels) { k.wheels = new Mesh { name = "Wheels" }; k.wheels.CombineMeshes(k.parts.Where(p => p.at > 0).Select(p => new CombineInstance { mesh = p.mesh, transform = Matrix4x4.Translate(k.hub[p.at - 1]) }).ToArray(), true, true); } Add(root, k.wheels, M("Wheel")); }
        return root;
    }
    static Wheels Hubs(Transform root, Kit k, System.Func<string, Material> M) { var w = new Transform[4]; for (int i = 0; i < 4; i++) { w[i] = new GameObject("Wheel" + i).transform; w[i].SetParent(root, false); w[i].localPosition = k.hub[i]; } foreach (var p in k.parts) if (p.at > 0) Add(w[p.at - 1], p.mesh, M(p.mat)); var s = root.gameObject.AddComponent<Wheels>(); s.w = w; return s; }

    public static Transform Sedan(string paint)
    {
        var k = Load("sedan3"); var root = new GameObject("Gull3").transform;
        Material M(string n)
        {
            string key = "s3" + n + paint; if (mats.TryGetValue(key, out var q) && q) return q; if (n.StartsWith("honey")) { q = Prop("FFFFFF", 0.4f, 0, 0, n.EndsWith("small") ? "sedan_honeycomb-grill-pattern-small" : "sedan_honeycomb-grill-pattern"); q.SetFloat("_Cut", 0.5f); q.EnableKeyword("CUTOUT"); q.SetFloat("_Cull", 0); q.renderQueue = 2450; return mats[key] = q; }
            if (n == "tire-low") { q = Prop("FFFFFF", 0.3f, 0, 0, "sedan_tire-low"); return mats[key] = q; }
            return mats[key] = n switch { "Car_Paint_-_All_Colors" => Paint("sedan_Car", "676A73", paint), "Glass_ext" => Glass(0.25f), "Glass_ext-tinted" => Glass(0.72f), "Glass_-_Clear" => Glass(0.04f), "Glass_-_Red" => Glass(0.05f), "Glass_-_Clear_-_Bumps" => Prop("EAF2FF", 0.6f, 0, 5), "Glass_-_Red_-_Rough" => Prop("FF1A10", 0.6f, 0, 2.6f), "interior" => Prop("FFFFFF", 0.35f, 0, 0, "sedan_interior"), "Headlight_Metal" => Prop("3A3D42", 0.9f, 0.8f), "Metal_-_Chrome_-_Rough" => Prop("B8BCC0", 0.85f, 0.9f), "MetalStainlessSteelBrushedElongated005_2K" => Prop("A4A8AC", 0.75f, 0.85f), "suspension-pipe-brakes" => Prop("55585C", 0.5f, 0.6f), "car-bottom" => Prop("151617", 0.3f), "Plastic_ext_gloss" => Prop("101112", 0.8f), _ => Prop("131415", 0.4f) };
        }
        foreach (var p in k.parts) if (p.at == 0 && p.mat != "honeycomb-grill-pattern-small") Add(root, p.mesh, M(p.mat));
        // 江鸥自己的脸：封闭前脸、海鸥展翅形的灯带、贯穿尾灯、绿牌
        var s = new Shape(); Material skin = Models.Mat(paint, 0.85f, 0, 0.3f), gloss = Models.Mat("08090A", 0.92f), lamp = Models.Mat("EAF3FF", 0.4f, 6), tail = Models.Mat("FF1A10", 0.4f, 3), plate = Models.Mat("5FB882", 0.45f, 0.3f); const int N = 12; float Z(float x) => 2.452f - 0.30f * x * x; Vector3 F(float x, float y, float o) => new Vector3(x, y, Z(x) + o - Mathf.Max(0, y - 0.66f) * 0.55f);
        for (int i = 0; i < N; i++)
        {
            float a = Mathf.Lerp(-0.60f, 0.60f, i / (float)N), b = Mathf.Lerp(-0.60f, 0.60f, (i + 1f) / N); s.Poly(skin, F(b, 0.55f, 0), F(b, 0.66f, 0.006f), F(a, 0.66f, 0.006f), F(a, 0.55f, 0)); s.Poly(gloss, F(b, 0.66f, 0.006f), F(b, 0.765f, 0), F(a, 0.765f, 0), F(a, 0.66f, 0.006f));
            float Wing(float x) => 0.695f + 0.035f * Mathf.Sin(Mathf.Abs(x) / 0.60f * Mathf.PI); s.Rod(lamp, F(a, Wing(a), 0.012f), F(b, Wing(b), 0.012f), 0.008f, -1, 6);
            float t0 = a * 0.9f, t1 = b * 0.9f; float B(float x) => -2.440f + 0.09f * x * x; s.Rod(tail, new Vector3(t0, 0.885f, B(t0)), new Vector3(t1, 0.885f, B(t1)), 0.013f, -1, 6);
        }
        s.Box(plate, new Vector3(0, 0.47f, 2.505f), new Vector3(0.44f, 0.13f, 0.012f)).Box(plate, new Vector3(0, 0.50f, -2.50f), new Vector3(0.44f, 0.13f, 0.012f)); s.Make("Face", root); foreach (int d in new[] { 0, 1 }) { var q = Signs.Text("江鸥·3", 0.085f, new Color(0.01f, 0.03f, 0.02f), 1, root); q.localPosition = d == 0 ? new Vector3(0, 0.50f, -2.51f) : new Vector3(0, 0.47f, 2.515f); q.localRotation = Quaternion.Euler(0, d * 180, 0); }
        var w = Hubs(root, k, M); w.seat = new Vector3(-0.39f, 0.60f, 0.22f); w.wheel = new Vector3(-0.38f, 0.92f, 0.62f); return root;
    }
}
