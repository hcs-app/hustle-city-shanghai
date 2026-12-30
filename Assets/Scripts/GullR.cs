using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

/// 车轮：转动和打方向
public class Wheels : MonoBehaviour
{
    public Transform[] w; public Vector3 seat, wheel; public float lean = -20, feet = 0.28f, reach = 1.0f; float spin, turn;
    /// 让人按这辆车的座椅坐好
    public void Sit(Person p) { p.seat = seat; p.wheel = wheel; p.lean = lean; p.feet = feet; p.reach = reach; }
    public void Turn(float speed, float steer, float dt) { spin = Mathf.Repeat(spin + speed * dt / 0.38f * Mathf.Rad2Deg, 360); turn = Mathf.Lerp(turn, steer * Mathf.Lerp(30, 6, Mathf.Abs(speed) / 16), 8 * dt); for (int k = 0; k < 4; k++) w[k].localRotation = Quaternion.Euler(0, k < 2 ? turn : 0, 0) * Quaternion.Euler(spin, 0, 0); }
}

/// 轮子跟着车往前走的距离自己转
public class Rolling : MonoBehaviour { public Transform[] w; public float rad = 0.5f; Vector3 was; float spin; void LateUpdate() { var p = transform.position; float d = Vector3.Dot(p - was, transform.forward); was = p; if (Mathf.Abs(d) > 5 || d == 0) return; spin = Mathf.Repeat(spin + d / rad * Mathf.Rad2Deg, 360); foreach (var q in w) q.localRotation = Quaternion.Euler(spin, 0, 0); } }

/// 原装的驾驶座车门：转换模型时就单独存着，绕前边的铰链转
public class Leaf : MonoBehaviour
{
    public Vector3 pivot; public void Set(float deg) { var r = Quaternion.Euler(0, deg, 0); transform.localRotation = r; transform.localPosition = pivot - r * pivot; }
    /// 铰链在门的前边、贴着外皮；后视镜伸在外面，只看低处
    public static Vector3 Pivot(IEnumerable<Mesh> door) { float z = -9; var l = door.Select(m => m.vertices).ToList(); foreach (var v in l) foreach (var p in v) if (p.y < 0.75f) z = Mathf.Max(z, p.z); float x = 0; foreach (var v in l) foreach (var p in v) if (p.y < 0.75f && p.z > z - 0.12f) x = Mathf.Min(x, p.x); return new Vector3(x + 0.05f, 0, z - 0.03f); }
    public static Transform On(Transform root, Vector3 pivot) { var t = root.Find("Door"); if (t) return t; t = new GameObject("Door").transform; t.SetParent(root, false); t.gameObject.AddComponent<Leaf>().pivot = pivot; return t; }
}

/// 江鸥 R：由 Khronos「Car Concept」（CC BY 4.0）改装，去掉原标志，换了漆、灯和车牌
public static class GullR
{
    class Part { public int at; public string mat; public Mesh mesh; } static List<Part> parts; static Vector3 hinge; static readonly Vector3[] hub = new Vector3[4]; static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
    static void Load()
    {
        parts = new List<Part>(); using var r = new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("Car/gull_r").bytes)); for (int k = 0; k < 4; k++) hub[k] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); int n = r.ReadInt32();
        for (int g = 0; g < n; g++)
        {
            var p = new Part { at = r.ReadInt32() }; p.mat = System.Text.Encoding.UTF8.GetString(r.ReadBytes(r.ReadByte())); int nv = r.ReadInt32(), nt = r.ReadInt32(); var v = new Vector3[nv]; var m = new Vector3[nv]; var u = new Vector2[nv]; for (int k = 0; k < nv; k++) { v[k] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); m[k] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); u[k] = new Vector2(r.ReadSingle(), r.ReadSingle()); }
            var t = new int[nt]; for (int k = 0; k < nt; k++) t[k] = r.ReadInt32(); p.mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, vertices = v, normals = m, uv = u, triangles = t }; p.mesh.RecalculateTangents(); parts.Add(p);
        }
        var dl = parts.Where(p => p.at < 0).Select(p => p.mesh).ToList(); if (dl.Count > 0) hinge = Leaf.Pivot(dl);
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
        foreach (var p in parts) { var g = new GameObject(p.mat); g.transform.SetParent(p.at == 0 ? root : p.at < 0 ? Leaf.On(root, hinge) : w[p.at - 1], false); g.AddComponent<MeshFilter>().sharedMesh = p.mesh; g.AddComponent<MeshRenderer>().sharedMaterial = Mat(p.mat, paint); }
        var s = new Shape(); s.Box(Models.Mat("4FA06A", 0.5f, 0.35f), new Vector3(0, 0.33f, -1.925f), new Vector3(0.44f, 0.14f, 0.012f)); s.Make("Plate", root); var t = Signs.Text("江鸥·R", 0.09f, new Color(0.01f, 0.02f, 0.01f), 1, root); t.localPosition = new Vector3(0, 0.33f, -1.935f); var ws = root.gameObject.AddComponent<Wheels>(); ws.w = w; ws.seat = new Vector3(0, 0.36f, 0.20f); ws.wheel = new Vector3(0, 0.70f, 0.80f); return root;
    }
}

/// 下载来的车：路上的车用 Comrade1280 的车包，江鸥 3 用 Márcio Meireles 的轿车（都是 CC BY 4.0），换了漆和车牌
public static class CarKit
{
    class Kit { public Vector3[] hub = new Vector3[4]; public List<(int at, string mat, Mesh mesh)> parts = new List<(int, string, Mesh)>(); public Mesh wheels; public Vector3 hinge; public void Door(Transform root, System.Func<string, Material> M) { foreach (var p in parts) if (p.at < 0) Add(Leaf.On(root, hinge), p.mesh, M(p.mat)); } }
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
        var dl = k.parts.Where(p => p.at < 0).Select(p => p.mesh).ToList(); if (dl.Count > 0) k.hinge = Leaf.Pivot(dl);
        // 这辆轿车的原模型前轮是打着方向的，滚起来会甩；前轮改用同侧后轮的模型
        if (n == "sedan3") { k.parts.RemoveAll(p => p.at == 1 || p.at == 2); foreach (var p in k.parts.Where(p => p.at > 2).ToArray()) k.parts.Add((p.at - 2, p.mat, p.mesh)); }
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

    static Material SedanMat(string n, string paint)
    {
            string key = "s3" + n + paint; if (mats.TryGetValue(key, out var q) && q) return q; if (n.StartsWith("honey")) { q = Prop("FFFFFF", 0.4f, 0, 0, n.EndsWith("small") ? "sedan_honeycomb-grill-pattern-small" : "sedan_honeycomb-grill-pattern"); q.SetFloat("_Cut", 0.5f); q.EnableKeyword("CUTOUT"); q.SetFloat("_Cull", 0); q.renderQueue = 2450; return mats[key] = q; }
            if (n == "tire-low") { q = Prop("FFFFFF", 0.3f, 0, 0, "sedan_tire-low"); return mats[key] = q; }
            return mats[key] = n switch { "Car_Paint_-_All_Colors" => Paint("sedan_Car", "676A73", paint), "Glass_ext" => Glass(0.25f), "Glass_ext-tinted" => Glass(0.72f), "Glass_-_Clear" => Glass(0.04f), "Glass_-_Red" => Glass(0.05f), "Glass_-_Clear_-_Bumps" => Prop("EAF2FF", 0.6f, 0, 5), "Glass_-_Red_-_Rough" => Prop("FF1A10", 0.6f, 0, 2.6f), "interior" => Prop("FFFFFF", 0.35f, 0, 0, "sedan_interior"), "Headlight_Metal" => Prop("3A3D42", 0.9f, 0.8f), "Metal_-_Chrome_-_Rough" => Prop("B8BCC0", 0.85f, 0.9f), "MetalStainlessSteelBrushedElongated005_2K" => Prop("A4A8AC", 0.75f, 0.85f), "suspension-pipe-brakes" => Prop("55585C", 0.5f, 0.6f), "car-bottom" => Prop("151617", 0.3f), "Plastic_ext_gloss" => Prop("101112", 0.8f), _ => Prop("131415", 0.4f) };
    }
    /// 江鸥 7：由 MMC Works「Generic Small SUV Car」（CC BY 4.0），外形保持原样
    public static Transform Suv(string paint, bool far = false, bool lights = true)
    {
        var k = Load(far ? "suv5_far" : "suv5"); var root = new GameObject(far ? "Suv" : "Gull7").transform; if (paint == "") paint = "2C3A42";
        Material M(string n)
        {
            string key = "s7" + n + (n == "body" ? paint : "") + (n.StartsWith("Glass") || n.StartsWith("glass") ? far : false) + (n.StartsWith("headl") || n.StartsWith("Glass_-_Red") ? lights : false); if (mats.TryGetValue(key, out var q) && q) return q;
            return mats[key] = n switch { "body" => Paint("suv_body", "A08F28", paint), "glass-windshield" => far ? Prop("0A0C0E", 0.95f) : Glass(0.22f), "Glass_ext-tinted" => far ? Prop("060809", 0.95f) : Glass(0.62f), "glass-headlight-cover" => far ? Prop("30343A", 0.9f) : Glass(0.06f), "headligth-lines" => Prop("EAF2FF", 0.5f, 0, lights ? 6 : 0.3f), "Headlight_Metal" => Prop("8A8E93", 0.9f, 0.85f), "Glass_-_Red" => Prop("FF1A10", 0.6f, 0, lights ? 3 : 0.3f), "Glass_-_Red_-_Rough_0.001" => Prop("8E0E0A", 0.8f, 0, lights ? 0.8f : 0.1f), "interior" => Prop("FFFFFF", 0.3f, 0, 0, "suv_interior"), "wheels-brakes" => Prop("FFFFFF", 0.75f, 0.7f, 0, "suv_wheels-brakes"), "tire-low" => Prop("FFFFFF", 0.25f, 0, 0, "suv_tire-low"), "mechanics-chassis" => Prop("FFFFFF", 0.3f, 0, 0, "suv_mechanics-chassis"), "mirror" => Prop("AEB6BC", 0.98f, 0.95f), _ => Prop("0B0C0D", 0.85f) };
        }
        foreach (var p in k.parts) if (p.at == 0) Add(root, p.mesh, M(p.mat));
        k.Door(root, M); var s = new Shape(); Material plate = Models.Mat("5FB882", 0.45f, 0.3f);
        s.Box(plate, new Vector3(0, 0.53f, 2.165f), new Vector3(0.44f, 0.13f, 0.012f)).Box(plate, new Vector3(0, 0.80f, -2.262f), new Vector3(0.44f, 0.13f, 0.012f)); s.Make("Face", root);
        if (far) { if (!k.wheels) { k.wheels = new Mesh { name = "Wheels", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; k.wheels.CombineMeshes(k.parts.Where(p => p.at > 0 && p.mat != "tire-low").Select(p => new CombineInstance { mesh = p.mesh, transform = Matrix4x4.Translate(k.hub[p.at - 1]) }).ToArray(), true, true); tyres = new Mesh { name = "Tyres", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; tyres.CombineMeshes(k.parts.Where(p => p.at > 0 && p.mat == "tire-low").Select(p => new CombineInstance { mesh = p.mesh, transform = Matrix4x4.Translate(k.hub[p.at - 1]) }).ToArray(), true, true); } Add(root, k.wheels, M("wheels-brakes")); Add(root, tyres, M("tire-low")); return root; }
        foreach (int d in new[] { 0, 1 }) { var q = Signs.Text("江鸥·7", 0.085f, new Color(0.01f, 0.03f, 0.02f), 1, root); q.localPosition = d == 0 ? new Vector3(0, 0.83f, -2.272f) : new Vector3(0, 0.56f, 2.175f); q.localRotation = Quaternion.Euler(0, d * 180, 0); }
        var w = Hubs(root, k, M); w.seat = new Vector3(-0.39f, 0.76f, -0.02f); w.wheel = new Vector3(-0.39f, 1.06f, 0.40f); return root;
    }
    static Mesh tyres;
    class RealKit { public Vector3 hinge; public Vector3[] hub = new Vector3[4]; public float rad, high; public List<(int at, string mat, Mesh mesh)> parts = new List<(int, string, Mesh)>(); }
    static readonly Dictionary<string, RealKit> reals = new Dictionary<string, RealKit>(); static readonly Dictionary<string, bool> has = new Dictionary<string, bool>();
    /// 方向盘中心和坐的位置，按各车内饰量的
    static readonly Dictionary<string, (Vector3 wheel, Vector3 seat)> Grip = new Dictionary<string, (Vector3, Vector3)> { { "su7", (new Vector3(-0.38f, 0.91f, 0.415f), new Vector3(-0.38f, 0.51f, 0.16f)) }, { "yu7", (new Vector3(-0.38f, 1.025f, 0.31f), new Vector3(-0.38f, 0.62f, -0.07f)) }, { "et7", (new Vector3(-0.38f, 0.99f, 0.48f), new Vector3(-0.38f, 0.56f, 0.08f)) }, { "es7", (new Vector3(-0.38f, 1.165f, 0.4f), new Vector3(-0.38f, 0.73f, 0.03f)) }, { "ep9", (new Vector3(-0.29f, 0.715f, 0.1f), new Vector3(-0.29f, 0.36f, -0.12f)) }, { "m9", (new Vector3(-0.4f, 1.165f, 0.555f), new Vector3(-0.4f, 0.755f, 0.15f)) }, { "m3", (new Vector3(-0.42f, 0.82f, 0.57f), new Vector3(-0.42f, 0.4f, 0.19f)) }, { "my", (new Vector3(-0.38f, 1f, 0.42f), new Vector3(-0.38f, 0.58f, 0.04f)) }, { "ms", (new Vector3(-0.37f, 0.9f, 0.32f), new Vector3(-0.37f, 0.48f, -0.06f)) }, { "mx", (new Vector3(-0.38f, 1.01f, 0.47f), new Vector3(-0.38f, 0.59f, 0.09f)) }, { "ct", (new Vector3(-0.41f, 1.21f, 0.9f), new Vector3(-0.41f, 0.77f, 0.5f)) }, { "rs", (new Vector3(-0.33f, 0.66f, 0.51f), new Vector3(-0.33f, 0.32f, 0.09f)) },
        { "z009", (new Vector3(-0.39f, 1.10f, 0.73f), new Vector3(-0.39f, 0.70f, 0.33f)) }, { "dolphin", (new Vector3(-0.35f, 0.95f, 0.36f), new Vector3(-0.35f, 0.53f, -0.03f)) }, { "mini", (new Vector3(-0.29f, 1.00f, 0.29f), new Vector3(-0.29f, 0.62f, -0.08f)) }, { "rs6", (new Vector3(-0.38f, 0.91f, 0.46f), new Vector3(-0.38f, 0.49f, 0.07f)) },
        { "ghost", (new Vector3(-0.4f, 0.95f, 0.58f), new Vector3(-0.4f, 0.6f, 0.14f)) }, { "tur", (new Vector3(-0.34f, 0.79f, 0.24f), new Vector3(-0.34f, 0.37f, -0.16f)) }, { "gt3", (new Vector3(-0.34f, 0.8f, 0.27f), new Vector3(-0.34f, 0.37f, -0.14f)) }, { "f8", (new Vector3(-0.34f, 0.74f, 0.39f), new Vector3(-0.34f, 0.32f, -0.02f)) }, { "sf90", (new Vector3(-0.34f, 0.72f, 0.39f), new Vector3(-0.34f, 0.3f, -0.02f)) }, { "rev", (new Vector3(-0.36f, 0.76f, 0.64f), new Vector3(-0.36f, 0.32f, 0.2f)) }, { "bent", (new Vector3(-0.39f, 0.89f, 0.38f), new Vector3(-0.39f, 0.48f, -0.03f)) }, { "g63", (new Vector3(-0.39f, 1.19f, 0.47f), new Vector3(-0.39f, 0.8f, 0.05f)) } };
    public static bool HasReal(string n) { if (has.TryGetValue(n, out bool b)) return b; return has[n] = Resources.Load<TextAsset>("Car/real_" + n + "_far") && Resources.Load<TextAsset>("Car/real_" + n); }
    static readonly UnityEngine.Rendering.VertexAttributeDescriptor[] Lay = { new UnityEngine.Rendering.VertexAttributeDescriptor(UnityEngine.Rendering.VertexAttribute.Position), new UnityEngine.Rendering.VertexAttributeDescriptor(UnityEngine.Rendering.VertexAttribute.Normal), new UnityEngine.Rendering.VertexAttributeDescriptor(UnityEngine.Rendering.VertexAttribute.Color), new UnityEngine.Rendering.VertexAttributeDescriptor(UnityEngine.Rendering.VertexAttribute.TexCoord0, UnityEngine.Rendering.VertexAttributeFormat.Float32, 2), new UnityEngine.Rendering.VertexAttributeDescriptor(UnityEngine.Rendering.VertexAttribute.TexCoord1, UnityEngine.Rendering.VertexAttributeFormat.Float32, 4) };
    static RealKit LoadReal(string n, bool far)
    {
        string id = n + (far ? "_far" : ""); if (reals.TryGetValue(id, out var k)) return k; reals[id] = k = new RealKit(); var asset = Resources.Load<TextAsset>("Car/real_" + id); var d = asset.GetData<byte>(); int o = 0; float F() { float f = System.BitConverter.ToSingle(new[] { d[o], d[o + 1], d[o + 2], d[o + 3] }, 0); o += 4; return f; } int I() { int v = d[o] | d[o + 1] << 8 | d[o + 2] << 16 | d[o + 3] << 24; o += 4; return v; }
        for (int i = 0; i < 4; i++) k.hub[i] = new Vector3(F(), F(), F()); k.rad = F(); k.high = F(); int g = I(); const int W = 60;
        while (g-- > 0)
        {
            int at = I(), nl = d[o++]; string m = System.Text.Encoding.UTF8.GetString(d.GetSubArray(o, nl).ToArray()); o += nl; int nv = I(), nt = I(); var mesh = new Mesh { name = at > 0 ? "Hub" : "Real" }; mesh.SetVertexBufferParams(nv, Lay); mesh.SetVertexBufferData(d, o, 0, nv * W); o += nv * W; mesh.SetIndexBufferParams(nt, UnityEngine.Rendering.IndexFormat.UInt32); mesh.SetIndexBufferData(d, o, 0, nt * 4); o += nt * 4; mesh.subMeshCount = 1; mesh.SetSubMesh(0, new UnityEngine.Rendering.SubMeshDescriptor(0, nt)); mesh.RecalculateBounds();
            if (at <= 0 || far) { k.parts.Add((at, m, mesh)); continue; }
            // 轮子分成轮毂和轮胎刹车两块，改装换轮毂颜色时只染轮毂朝外的那面
            var v = mesh.vertices; var t = mesh.triangles; float sg = at % 2 == 1 ? -1 : 1; List<int> rim = new List<int>(), rest = new List<int>(); for (int i = 0; i < t.Length; i += 3) { var c = (v[t[i]] + v[t[i + 1]] + v[t[i + 2]]) / 3; bool r = c.x * sg > 0.01f && c.y * c.y + c.z * c.z < k.rad * k.rad * 0.56f; (r ? rim : rest).AddRange(new[] { t[i], t[i + 1], t[i + 2] }); }
            foreach (var (l, nm) in new[] { (rim, "Rim"), (rest, "Tire") }) if (l.Count > 0) { var q = Object.Instantiate(mesh); q.name = nm; q.triangles = l.ToArray(); k.parts.Add((at, m, q)); }
        }
        var dl = k.parts.Where(p => p.at < 0).Select(p => p.mesh).ToList(); if (dl.Count > 0) k.hinge = Leaf.Pivot(dl);
        // 远处用的：车身、玻璃和轮子合成两块
        if (far) { var all = k.parts; k.parts = new List<(int, string, Mesh)>(); foreach (var q in all.GroupBy(p => p.mat)) { var one = new Mesh { name = "Real", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; one.CombineMeshes(q.Select(p => new CombineInstance { mesh = p.mesh, transform = p.at == 0 ? Matrix4x4.identity : Matrix4x4.Translate(k.hub[p.at - 1]) }).ToArray(), true, true); k.parts.Add((0, q.Key, one)); } }
        Resources.UnloadAsset(asset); return k;
    }
    /// 真车：外形、内饰、原厂漆都照原模型。模型文件只在自己电脑上，不上传
    static Material Skin(string n, string m, string paint, bool far, bool lights)
    {
        string key = "real" + (m == "paint" ? n + paint : m == "solid" ? far + "" + lights : m); if (mats.TryGetValue(key, out var q) && q) return q; if (m == "paint") { q = new Material(Resources.Load<Shader>("Paint")) { color = paint == "" ? Color.white : C(paint) }; q.SetFloat("_Own", paint == "" ? 1 : 0); q.SetFloat("_Gloss", 0.82f); }
        else if (m.StartsWith("glass")) q = Glass(Mathf.Clamp(float.Parse(m.Substring(5), System.Globalization.CultureInfo.InvariantCulture), 0.03f, 0.8f)); else if (m == "solid") { q = Prop("FFFFFF", 0.4f); q.SetFloat("_Vert", 1); q.SetFloat("_Off", lights ? 0 : 1); if (!far) q.SetFloat("_Cull", 0); }
        else { q = Prop("FFFFFF", 0.4f, 0.1f, 0, m.Substring(4)); q.SetFloat("_Cull", 0); if (m.StartsWith("cut:")) { q.SetFloat("_Cut", 0.4f); q.EnableKeyword("CUTOUT"); q.renderQueue = 2450; } } return mats[key] = q;
    }
    /// 电瓶车模型：车身、车把前叉、前轮、后轮四组。没有模型文件就返回 null，用自己画的
    public static Vehicles.Ebike Bike(string paint)
    {
        if (!HasReal("bike")) return null; var k = LoadReal("bike", false); var e = new Vehicles.Ebike { root = new GameObject("Ebike").transform, rad = k.rad }; Transform T(string s, Transform p, Vector3 at) { var t = new GameObject(s).transform; t.SetParent(p, false); t.localPosition = at; return t; }
        var rake = T("Rake", e.root, k.hub[0]); rake.localRotation = Quaternion.Euler(-24, 0, 0); e.front = T("Front", rake, Vector3.zero); var fork = T("Fork", e.front, Vector3.zero); fork.localRotation = Quaternion.Euler(24, 0, 0); e.wheelF = T("Wheel", fork, k.hub[1] - k.hub[0]); e.wheelB = T("Wheel", e.root, k.hub[2]); e.hold = fork; e.grip = new Vector3(0.30f, 1.09f, 0.27f) - k.hub[0];
        foreach (var p in k.parts) Add(p.at == 0 ? e.root : p.at == 1 ? fork : p.at == 2 ? e.wheelF : e.wheelB, p.mesh, Skin("bike", p.mat, paint, false, true)); return e;
    }
    /// 路边成排停着的：同一个模型的粗略版，按颜色拆成几块，好和别的车合并着画
    public static Transform BikeRough(string paint)
    {
        if (!HasReal("bike")) return null; var k = LoadReal("bike", true); var root = new GameObject("Ebike").transform; foreach (var p in k.parts)
        {
            if (p.mat == "paint") { Add(root, p.mesh, Models.Mat(paint, 0.86f)); continue; } var c = p.mesh.colors; var t = p.mesh.triangles; var by = new Dictionary<string, List<int>>();
            for (int i = 0; i < t.Length; i += 3) { var q = (c[t[i]] + c[t[i + 1]] + c[t[i + 2]]) / 3; string h = q.r > 0.25f && q.g < 0.1f ? "9C1712" : q.r > 0.3f ? "A9AEB2" : q.r > 0.05f ? "4A4D50" : "17181A"; if (!by.TryGetValue(h, out var l)) by[h] = l = new List<int>(); l.Add(t[i]); l.Add(t[i + 1]); l.Add(t[i + 2]); }
            var all = p.mesh.vertices; foreach (var kv in by) { var at = new Dictionary<int, int>(); var v = new List<Vector3>(); var ix = kv.Value.Select(i => { if (!at.TryGetValue(i, out int j)) { at[i] = j = v.Count; v.Add(all[i]); } return j; }).ToArray(); var m = new Mesh { name = "Real", vertices = v.ToArray(), triangles = ix }; m.RecalculateNormals(); Add(root, m, Models.Mat(kv.Key, 0.35f)); }
        }
        return root;
    }
    /// 公交车模型：近处精细、远处粗略，自动切换
    public static Transform Bus(string hue)
    {
        var root = new GameObject("Bus").transform; Transform near = new GameObject("Near").transform, far = new GameObject("Far").transform; near.SetParent(root, false); far.SetParent(root, false); var k = LoadReal("bus", false); var w = new Transform[4]; for (int i = 0; i < 4; i++) { w[i] = new GameObject("Wheel" + i).transform; w[i].SetParent(near, false); w[i].localPosition = k.hub[i]; }
        foreach (var p in k.parts) Add(p.at > 0 ? w[p.at - 1] : near, p.mesh, Skin("bus", p.mat, hue, false, true)); foreach (var p in LoadReal("bus", true).parts) Add(far, p.mesh, Skin("bus", p.mat, hue, true, true));
        var g = root.gameObject.AddComponent<LODGroup>(); g.SetLODs(new[] { new LOD(0.34f, near.GetComponentsInChildren<Renderer>()), new LOD(0.004f, far.GetComponentsInChildren<Renderer>()) }); g.RecalculateBounds(); var r = root.gameObject.AddComponent<Rolling>(); r.w = w; r.rad = k.rad; return root;
    }
    public static Transform Real(string n, string paint, bool far = false, bool lights = true)
    {
        if (!HasReal(n)) return far ? Pack("sedan", paint == "" ? "8C9298" : paint, lights, false) : Sedan(paint == "" ? "8C9298" : paint);
        var k = LoadReal(n, far); var root = new GameObject("Real").transform; Material M(string m) => Skin(n, m, paint, far, lights);
        foreach (var p in k.parts) if (p.at == 0) Add(root, p.mesh, M(p.mat)); if (far) return root; foreach (var p in k.parts) if (p.at < 0) Add(Leaf.On(root, k.hinge), p.mesh, M(p.mat));
        var w = new Transform[4]; for (int i = 0; i < 4; i++) { w[i] = new GameObject("Wheel" + i).transform; w[i].SetParent(root, false); w[i].localPosition = k.hub[i]; } foreach (var p in k.parts) if (p.at > 0) Add(w[p.at - 1], p.mesh, M(p.mat)); var s = root.gameObject.AddComponent<Wheels>(); s.w = w; (s.wheel, s.seat) = Grip[n]; if (n == "ep9") { s.lean = -44; s.feet = 0.24f; s.reach = 0.98f; } else if (n == "rs" || n == "rev" || n == "sf90" || n == "f8") { s.lean = -36; s.feet = 0.25f; } else if (n == "tur" || n == "gt3") { s.lean = -28; s.feet = 0.25f; } else if (n == "g63") { s.lean = -12; s.feet = 0.55f; s.reach = 0.8f; } else if (n == "ghost") { s.lean = -16; s.feet = 0.36f; s.reach = 0.9f; } else if (n == "su7" || n == "m3" || n == "ms") s.lean = -26; return root;
    }
    /// 开局先把模型读进来，免得开车时顿
    /// 前大灯在哪（右侧，左侧对称），画光晕用
    static readonly Dictionary<string, Vector3> Lamps = new Dictionary<string, Vector3> { { "su7", new Vector3(0.74f, 0.64f, 2.10f) }, { "yu7", new Vector3(0.76f, 0.74f, 2.12f) }, { "et7", new Vector3(0.72f, 0.66f, 2.25f) }, { "es7", new Vector3(0.74f, 0.74f, 2.15f) }, { "ep9", new Vector3(0.74f, 0.58f, 1.95f) }, { "m9", new Vector3(0.76f, 0.84f, 2.25f) }, { "m3", new Vector3(0.60f, 0.65f, 2.0f) }, { "my", new Vector3(0.70f, 0.76f, 2.1f) }, { "ms", new Vector3(0.72f, 0.68f, 2.1f) }, { "mx", new Vector3(0.71f, 0.78f, 2.12f) }, { "ct", new Vector3(0.51f, 0.66f, 2.7f) }, { "rs", new Vector3(0.61f, 0.52f, 1.95f) }, { "z009", new Vector3(0.80f, 0.80f, 2.35f) }, { "dolphin", new Vector3(0.62f, 0.79f, 1.78f) }, { "mini", new Vector3(0.52f, 0.72f, 1.25f) }, { "rs6", new Vector3(0.74f, 0.70f, 2.10f) }, { "ghost", new Vector3(0.7f, 0.76f, 2.45f) }, { "tur", new Vector3(0.72f, 0.66f, 1.8f) }, { "gt3", new Vector3(0.72f, 0.66f, 1.8f) }, { "f8", new Vector3(0.7f, 0.62f, 1.75f) }, { "sf90", new Vector3(0.7f, 0.58f, 1.75f) }, { "rev", new Vector3(0.72f, 0.55f, 1.85f) }, { "bent", new Vector3(0.72f, 0.76f, 2.2f) }, { "g63", new Vector3(0.7f, 1.0f, 2.0f) } };
    public static Vector3 LampAt(int kind) => kind >= Life.Base && Lamps.TryGetValue(Life.RealFile[kind - Life.Base], out var v) ? v : new Vector3(0.66f, 0.66f, 2.1f);
    public static IEnumerable<int> Warm() { foreach (var n in Life.RealFile.Concat(new[] { "bus", "bike" })) if (HasReal(n)) { LoadReal(n, true); yield return 0; LoadReal(n, false); yield return 0; } foreach (var n in new[] { "sedan3", "suv5", "suv5_far", "pack_sedan", "pack_hatchback", "pack_wagon", "pack_compact", "pack_minivan" }) { Load(n); yield return 0; } }
    /// 近看用的两厢车、旅行车、面包车、SUV：透明车窗、深色内壁、座椅中控、精细轮毂
    public static Transform Near(string kind, string paint)
    {
        if (kind == "suv") return Suv(paint); if (kind.StartsWith("real:")) return Real(kind.Substring(5), paint);
        var k = Load("pack_" + kind); var root = new GameObject("Near").transform; Mesh glass = null, body = null; float rad = 0.33f;
        foreach (var p in k.parts) { if (p.at > 0) { rad = p.mesh.bounds.extents.y; continue; } if (p.mat == "Glass") glass = p.mesh; if (p.mat == "Body") body = p.mesh; }
        var lod = Pack(kind, paint, true, true); foreach (var r in lod.GetComponentsInChildren<MeshRenderer>()) if (r.GetComponent<MeshFilter>().sharedMesh == glass) r.sharedMaterial = NearGlass ? NearGlass : NearGlass = Glass(0.42f);
        // 内壁：车身翻个面，涂成深色
        if (!inner.TryGetValue(kind, out var sh)) { sh = Object.Instantiate(body); sh.name = "Inner"; var t = sh.triangles; System.Array.Reverse(t); sh.triangles = t; sh.normals = sh.normals.Select(n => -n).ToArray(); inner[kind] = sh; } Add(lod, sh, Prop0("1B1C1E"));
        var g = glass.bounds; float belt = g.min.y, top = g.max.y, w = g.extents.x * 0.86f, seatY = top - 0.90f, z0 = Mathf.Max(k.hub[0].z, k.hub[2].z) - 1.16f; var s = new Shape(); Material cloth = Models.Mat("2A2C30", 0.15f), dash = Models.Mat("141517", 0.3f), trim = Models.Mat("8E9296", 0.6f, 0, 0.6f), scr = Models.Mat("5FA8D8", 0.6f, 0.8f);
        s.Box(dash, new Vector3(0, seatY - 0.16f, g.center.z - 0.1f), new Vector3(w * 1.8f, 0.06f, g.size.z * 0.86f)); s.Box(dash, new Vector3(0, belt - 0.05f, z0 + 0.72f), new Vector3(w * 1.8f, 0.20f, 0.34f)); s.Box(scr, new Vector3(0, belt + 0.07f, z0 + 0.56f), new Vector3(0.30f, 0.17f, 0.015f));
        for (int row = 0; row < (kind == "minivan" ? 3 : 2); row++) foreach (int q in new[] { -1, 1 }) { float z = z0 - row * 0.85f; s.Box(cloth, new Vector3(q * w * 0.5f, seatY - 0.08f, z), new Vector3(0.50f, 0.13f, 0.48f)).Box(cloth, new Vector3(q * w * 0.5f, seatY + 0.24f, z - 0.27f), new Vector3(0.48f, 0.56f, 0.11f)).Box(cloth, new Vector3(q * w * 0.5f, seatY + 0.60f, z - 0.29f), new Vector3(0.25f, 0.15f, 0.08f)); }
        var c0 = new Vector3(-w * 0.5f, seatY + 0.28f, z0 + 0.42f); for (int a = 0; a < 14; a++) { Vector3 R(int i) { float f = i / 14f * Mathf.PI * 2; return c0 + new Vector3(Mathf.Cos(f) * 0.18f, Mathf.Sin(f) * 0.17f, -Mathf.Sin(f) * 0.06f); } s.Rod(dash, R(a), R(a + 1), 0.014f, -1, 5); }
        s.Make("Cabin", lod);
        // 轮子换成轿车的精细轮毂
        var ws = lod.GetComponent<Wheels>(); var fine = Load("sedan3"); float fr = fine.parts.Where(p => p.at == 1).Max(p => p.mesh.bounds.extents.y); foreach (var h in ws.w) foreach (Transform o in h) o.gameObject.SetActive(false);
        foreach (var p in fine.parts) if (p.at > 0) { Add(ws.w[p.at - 1], p.mesh, SedanMat(p.mat, paint)); var o = ws.w[p.at - 1]; o.GetChild(o.childCount - 1).localScale = Vector3.one * (rad / fr); }
        Object.Destroy(root.gameObject); ws.seat = new Vector3(-w * 0.5f, seatY + 0.03f, z0 - 0.04f); ws.wheel = c0; lod.name = "Car" + kind; return lod;
    }
    static Material NearGlass, dark0; static Material Prop0(string h) => dark0 ? dark0 : dark0 = Prop(h, 0.15f); static readonly Dictionary<string, Mesh> inner = new Dictionary<string, Mesh>();
    public static Transform Sedan(string paint)
    {
        var k = Load("sedan3"); var root = new GameObject("Gull3").transform;
        Material M(string n) => SedanMat(n, paint);
        foreach (var p in k.parts) if (p.at == 0 && p.mat != "honeycomb-grill-pattern-small") Add(root, p.mesh, M(p.mat));
        k.Door(root, M);
        // 江鸥自己的脸：封闭前脸、海鸥展翅形的灯带、贯穿尾灯、绿牌
        var s = new Shape(); Material skin = Models.Mat(paint, 0.85f, 0, 0.3f), gloss = Models.Mat("08090A", 0.92f), lamp = Models.Mat("EAF3FF", 0.4f, 6), tail = Models.Mat("FF1A10", 0.4f, 3), plate = Models.Mat("5FB882", 0.45f, 0.3f); const int N = 12; float Z(float x) => 2.452f - 0.30f * x * x; Vector3 F(float x, float y, float o) => new Vector3(x, y, Z(x) + o - Mathf.Max(0, y - 0.66f) * 0.55f);
        for (int i = 0; i < N; i++)
        {
            float a = Mathf.Lerp(-0.60f, 0.60f, i / (float)N), b = Mathf.Lerp(-0.60f, 0.60f, (i + 1f) / N); s.Poly(skin, F(b, 0.55f, 0), F(b, 0.66f, 0.006f), F(a, 0.66f, 0.006f), F(a, 0.55f, 0)); s.Poly(gloss, F(b, 0.66f, 0.006f), F(b, 0.765f, 0), F(a, 0.765f, 0), F(a, 0.66f, 0.006f));
            float Wing(float x) => 0.695f + 0.035f * Mathf.Sin(Mathf.Abs(x) / 0.60f * Mathf.PI); s.Rod(lamp, F(a, Wing(a), 0.012f), F(b, Wing(b), 0.012f), 0.008f, -1, 6);
            float t0 = a * 0.9f, t1 = b * 0.9f; float B(float x) => -2.440f + 0.09f * x * x; s.Rod(tail, new Vector3(t0, 0.885f, B(t0)), new Vector3(t1, 0.885f, B(t1)), 0.013f, -1, 6);
        }
        s.Box(plate, new Vector3(0, 0.47f, 2.505f), new Vector3(0.44f, 0.13f, 0.012f)).Box(plate, new Vector3(0, 0.50f, -2.50f), new Vector3(0.44f, 0.13f, 0.012f)); s.Make("Face", root); foreach (int d in new[] { 0, 1 }) { var q = Signs.Text("江鸥·3", 0.085f, new Color(0.01f, 0.03f, 0.02f), 1, root); q.localPosition = d == 0 ? new Vector3(0, 0.50f, -2.51f) : new Vector3(0, 0.47f, 2.515f); q.localRotation = Quaternion.Euler(0, d * 180, 0); }
        var w = Hubs(root, k, M); w.seat = new Vector3(-0.39f, 0.56f, 0.22f); w.wheel = new Vector3(-0.38f, 0.92f, 0.62f); return root;
    }
}
