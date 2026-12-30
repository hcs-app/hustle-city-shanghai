using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// 驾驶座的门：模型自带车门的直接转它（Leaf）；没有的，上下车时从车身上切下来，绕着前边的铰链打开；关上以后换回整块车身
public class CarDoor : MonoBehaviour
{
    /// 门的前缝、后缝（车头方向为正）、前柱往后倒的斜度。没写的按座椅和方向盘估
    public static readonly Dictionary<string, (float front, float back, float slope)> Seams = new Dictionary<string, (float, float, float)>
    {
        { "su7", (0.89f, -0.32f, 1.5f) }, { "yu7", (0.84f, -0.42f, 1.4f) }, { "et7", (0.98f, -0.24f, 1.5f) }, { "es7", (0.95f, -0.28f, 1.2f) }, { "ep9", (0.75f, -0.45f, 1.5f) }, { "m9", (1.05f, -0.08f, 1.2f) }, { "m3", (1.01f, -0.11f, 1.5f) }, { "my", (0.98f, -0.18f, 1.4f) }, { "ms", (1f, -0.2f, 1.5f) }, { "mx", (1f, -0.23f, 1.4f) }, { "ct", (1.33f, 0.22f, 1.6f) }, { "rs", (1f, -0.4f, 1.5f) }, { "Gull3", (1.08f, -0.21f, 1.4f) }, { "Gull7", (0.94f, -0.4f, 1.1f) }, { "GullR", (0.95f, -0.55f, 1.5f) }, { "Carhatchback", (0.88f, -0.33f, 1.3f) }, { "Carwagon", (0.96f, -0.34f, 1.3f) }, { "Carcompact", (0.725f, -0.33f, 1.2f) }, { "Carminivan", (1.2f, 0.21f, 1.1f) }
    };
    public string key = ""; public float front, back, slope, sill = 0.34f, belt, roof; public string by = ""; int dents = -1; Transform hinge; readonly List<(MeshFilter f, Mesh old, Mesh rest)> cuts = new List<(MeshFilter, Mesh, Mesh)>(); readonly List<Mesh> own = new List<Mesh>(); readonly List<GameObject> rims = new List<GameObject>(); bool on;
    // 切门用的草稿纸，所有车共用一份、反复用，不再每次新建；所以同一时间只切一辆
    static CarDoor busy; static readonly List<Vector3> sv = new List<Vector3>(), sn = new List<Vector3>(); static readonly List<Vector4> sg = new List<Vector4>(); static readonly List<Vector2> su = new List<Vector2>(); static readonly List<Color> sc = new List<Color>(); static readonly List<int> st = new List<int>(), st2 = new List<int>(), keep = new List<int>(); static Vector3[] sq = new Vector3[0]; static readonly Bag door = new Bag(), extra = new Bag(), lining = new Bag(); static List<P> part = new List<P>(), inn = new List<P>(), ot = new List<P>(); /// 切门一共产生多少内存垃圾，检查用
    public static long Trash;
    static void Tris(Mesh m) { m.GetTriangles(st, 0); for (int k = 1; k < m.subMeshCount; k++) { m.GetTriangles(st2, k); st.AddRange(st2); } }
    bool Away(Mesh m, Matrix4x4 x) { var b = m.bounds; Vector3 lo = Vector3.one * 1e9f, hi = -lo; for (int k = 0; k < 8; k++) { var p = x.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3((k & 1) * 2 - 1, (k & 2) - 1, (k & 4) / 2 - 1))); lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p); } return lo.x > -0.3f || lo.z > front || hi.z < back; }
    const float Bin = 0.05f; readonly float[] outer = new float[48];
    struct P { public Vector3 p, n; public Vector4 t; public Vector2 u; public Color c; public Vector3 q; }
    static P Mix(P a, P b, float k) => new P { p = Vector3.Lerp(a.p, b.p, k), n = Vector3.Lerp(a.n, b.n, k).normalized, t = Vector4.Lerp(a.t, b.t, k), u = Vector2.Lerp(a.u, b.u, k), c = Color.Lerp(a.c, b.c, k), q = Vector3.Lerp(a.q, b.q, k) };
    class Bag { public List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); public List<Vector4> t = new List<Vector4>(); public List<Vector2> u = new List<Vector2>(); public List<Color> c = new List<Color>(); public List<int> i = new List<int>(); public void Clear() { v.Clear(); n.Clear(); t.Clear(); u.Clear(); c.Clear(); i.Clear(); } public void Add(List<P> l) { int b = v.Count; foreach (var p in l) { v.Add(p.p); n.Add(p.n); t.Add(p.t); u.Add(p.u); c.Add(p.c); } for (int k = 2; k < l.Count; k++) { i.Add(b); i.Add(b + k - 1); i.Add(b + k); } } }
    static Mesh Make(Bag b, Mesh like, bool tangents, bool colors) { var m = new Mesh { name = like.name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; m.SetVertices(b.v); m.SetNormals(b.n); if (tangents) m.SetTangents(b.t); m.SetUVs(0, b.u); if (colors) m.SetColors(b.c); m.SetTriangles(b.i, 0); m.RecalculateBounds(); return m; }
    float Out(float y) { float f = Mathf.Clamp(y / Bin - 0.5f, 0, outer.Length - 1.01f); int k = (int)f; return Mathf.Lerp(outer[k], outer[k + 1], f - k); }

    Leaf leaf; bool asked; bool Own { get { if (!asked) { asked = true; leaf = GetComponentInChildren<Leaf>(true); } return leaf; } }
    public static CarDoor Of(Transform car, string key) { var d = car.GetComponent<CarDoor>(); if (!d) { d = car.gameObject.AddComponent<CarDoor>(); d.key = key; } return d; }

    /// 切门。车身没变过就用上次切好的
    public void Begin()
    {
        if (on) return; if (Own) { by = "原装"; on = true; return; } Ready(); while (job != null) { if (busy && busy != this && busy.job != null) busy.Go(); else Go(); }
        foreach (var c in cuts) c.f.sharedMesh = c.rest; foreach (var g in rims) g.SetActive(true); if (hinge) hinge.gameObject.SetActive(true); on = true;
    }
    /// 先切好放着，上下车时就不会顿；撞出新凹痕才重切。活分到很多帧里慢慢做
    public void Ready() { if (on || Own) return; int n = GetComponent<Dents>() is Dents d && d ? d.hits : 0; if (n == dents) { if (job != null) return; bool same = done; foreach (var c in cuts) same &= c.f && c.f.sharedMesh == c.old; if (same) return; } Clear(); dents = n; job = Cut().GetEnumerator(); }
    IEnumerator<int> job; bool done; float again;
    void Go() { long h = System.GC.GetTotalMemory(false); busy = this; if (!job.MoveNext()) { job = null; done = true; busy = null; } Trash += System.Math.Max(0, System.GC.GetTotalMemory(false) - h); }
    void Update() { if (on || Own) return; if (job != null) { if (busy && busy != this && busy.job != null) return; double t0 = Time.realtimeSinceStartupAsDouble; do Go(); while (job != null && Time.realtimeSinceStartupAsDouble - t0 < 0.0015); return; } if ((again -= Time.deltaTime) > 0) return; again = 1; Ready(); }
    public void Open(float k) { if (leaf) { leaf.Set(62 * k); return; } if (hinge) hinge.localRotation = Quaternion.Euler(0, 62 * k, 0); }
    public void End() { if (!on) return; on = false; if (leaf) { leaf.Set(0); return; } foreach (var c in cuts) if (c.f && c.f.sharedMesh == c.rest) c.f.sharedMesh = c.old; foreach (var g in rims) if (g) g.SetActive(false); if (hinge) hinge.gameObject.SetActive(false); }
    void Clear() { if (busy == this) busy = null; foreach (var g in rims) if (g) { if (Application.isPlaying) Destroy(g); else DestroyImmediate(g); } rims.Clear(); job = null; done = false; cuts.Clear(); foreach (var m in own) if (m) { if (Application.isPlaying) Destroy(m); else DestroyImmediate(m); } own.Clear(); if (hinge) { if (Application.isPlaying) Destroy(hinge.gameObject); else DestroyImmediate(hinge.gameObject); } hinge = null; }
    void OnDestroy() => Clear();

    IEnumerable<int> Cut()
    {
        var ws = GetComponent<Wheels>(); if (!ws || ws.seat.y <= 0) yield break; if (Seams.TryGetValue(key, out var s)) (front, back, slope) = s; else (front, back, slope) = (ws.wheel.z + 0.48f, ws.seat.z - 0.40f, 1.3f); belt = ws.wheel.y - 0.02f;
        var fs = new List<(MeshFilter f, Matrix4x4 m)>(); foreach (var f in GetComponentsInChildren<MeshFilter>()) { if (!f.sharedMesh || !f.sharedMesh.isReadable || f.GetComponent<TextMesh>() || f.name == "Shade" || f.name == "Stop" || f.name == "Left" || f.name == "Right" || ws.w.Any(w => f.transform.IsChildOf(w)) || !f.GetComponent<MeshRenderer>()) continue; fs.Add((f, transform.worldToLocalMatrix * f.transform.localToWorldMatrix)); }
        // 每个高度上车身最外面在哪，用来分开门板和里面的座椅
        float pane = 0; System.Array.Clear(outer, 0, outer.Length); foreach (var (f, m) in fs) { if (Away(f.sharedMesh, m)) continue; var v = sv; f.sharedMesh.GetVertices(sv); var t = st; Tris(f.sharedMesh); var mt = f.GetComponent<MeshRenderer>().sharedMaterial; bool glass = mt && mt.shader.name == "Hupiao/Glass"; void See(Vector3 q) { if (q.x > -0.3f || q.z > front - 0.42f || q.z < back + 0.08f || q.y < 0) return; int k = (int)(q.y / Bin); if (k < outer.Length) outer[k] = Mathf.Max(outer[k], -q.x); } for (int i = 0; i < v.Count; i++) v[i] = m.MultiplyPoint3x4(v[i]); yield return 0; for (int i = 0; i < t.Count; i += 3) { if (i % 15000 == 14997) yield return 0; Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]]; if (a.x > -0.3f && b.x > -0.3f) continue; if (glass) { var g = (a + b + c) / 3; var gn = Vector3.Cross(b - a, c - a).normalized; if (g.x < -0.3f && g.z < front - 0.42f && g.z > back + 0.08f && g.y > belt && Mathf.Abs(gn.x) > 0.55f) pane = Mathf.Max(pane, Mathf.Max(a.y, Mathf.Max(b.y, c.y))); } See(a); See(b); See(c); See((a + b) / 2); See((b + c) / 2); See((c + a) / 2); See((a + b + c) / 3); } }
        for (int k = 1; k < outer.Length; k++) if (outer[k] == 0) { int e = k; while (e < outer.Length && outer[e] == 0) e++; if (e == outer.Length) break; for (int j = k; j < e; j++) outer[j] = Mathf.Lerp(outer[k - 1], outer[e], (j - k + 1f) / (e - k + 1f)); }
        float half = outer.Max(); roof = belt + 0.1f; for (int k = 0; k < outer.Length; k++) if (outer[k] > half * (key == "ep9" || key == "rs" || key == "GullR" ? 0.48f : 0.62f)) roof = Mathf.Max(roof, (k + 1) * Bin); roof -= 0.02f; by = "宽度";
        // 门顶不能切进车顶：有侧窗玻璃就按玻璃上沿加一道窗框；没有就找侧面开始往里倒平的地方
        if (pane > belt + 0.12f) { if (pane + 0.035f < roof) { roof = pane + 0.035f; by = "玻璃"; } }
        else for (int k = Mathf.CeilToInt((belt + 0.15f) / Bin); k + 1 < outer.Length; k++) if (outer[k] - outer[k + 1] > Bin * 1.1f) { if ((k + 0.5f) * Bin < roof) { roof = (k + 0.5f) * Bin; by = "弯折"; } break; }
        hinge = new GameObject("Hinge").transform; hinge.gameObject.SetActive(false); hinge.SetParent(transform, false); var pivot = new Vector3(-Out(belt - 0.25f) + 0.04f, 0, front); hinge.localPosition = pivot;
        lining.Clear(); Func plane(Vector3 n, float d) => q => Vector3.Dot(q, n) - d; var planes = new[] { plane(Vector3.forward, front), plane(new Vector3(0, slope, 1), front + slope * belt), plane(Vector3.back, -back), plane(Vector3.down, -sill), plane(Vector3.up, roof) };
        foreach (var (f, m) in fs)
        {
            var me = f.sharedMesh; if (Away(me, m)) continue; me.GetVertices(sv); me.GetNormals(sn); me.GetTangents(sg); me.GetUVs(0, su); me.GetColors(sc); Tris(me); var v = sv; var n = sn; var tg = sg; var u = su; var c = sc; var t = st; bool T = tg.Count == v.Count, C = c.Count == v.Count, U = u.Count == v.Count, N = n.Count == v.Count; if (sq.Length < v.Count) sq = new Vector3[v.Count + 1024]; var q = sq; for (int i = 0; i < v.Count; i++) q[i] = m.MultiplyPoint3x4(v[i]); yield return 0;
            door.Clear(); extra.Clear(); keep.Clear(); var r = f.GetComponent<MeshRenderer>(); bool solid = r.sharedMaterial && r.sharedMaterial.shader.name != "Hupiao/Glass"; P V(int i) => new P { p = v[i], n = N ? n[i] : Vector3.up, t = T ? tg[i] : Vector4.zero, u = U ? u[i] : Vector2.zero, c = C ? c[i] : Color.white, q = q[i] };
            for (int i = 0; i < t.Count; i += 3)
            {
                if (i % 9000 == 8997) yield return 0; Vector3 a = q[t[i]], b = q[t[i + 1]], d = q[t[i + 2]], mid = (a + b + d) / 3; bool no = mid.x > -0.3f || -mid.x < Out(mid.y) - 0.17f; if (!no) foreach (var pl in planes) if (pl(a) >= 0 && pl(b) >= 0 && pl(d) >= 0) { no = true; break; }
                if (no) { keep.Add(t[i]); keep.Add(t[i + 1]); keep.Add(t[i + 2]); continue; }
                part.Clear(); part.Add(V(t[i])); part.Add(V(t[i + 1])); part.Add(V(t[i + 2])); foreach (var pl in planes) { inn.Clear(); ot.Clear(); for (int k = 0; k < part.Count; k++) { P x = part[k], y = part[(k + 1) % part.Count]; float dx = pl(x.q), dy = pl(y.q); if (dx <= 0) inn.Add(x); else ot.Add(x); if (dx <= 0 != dy <= 0) { var z = Mix(x, y, dx / (dx - dy)); inn.Add(z); ot.Add(z); } } if (ot.Count > 2) extra.Add(ot); (part, inn) = (inn, part); if (part.Count < 3) break; }
                if (part.Count < 3) continue; door.Add(part);
                // 门里面的饰板：把外皮翻个面，往里收一点
                if (solid && mid.y < belt + 0.04f && -mid.x > Out(mid.y) - 0.06f) { var back2 = ot; back2.Clear(); for (int k = part.Count - 1; k >= 0; k--) { var z = part[k]; z.p = z.q + new Vector3(0.05f, 0, 0) - pivot; z.n = -m.MultiplyVector(z.n); back2.Add(z); } lining.Add(back2); }
            }
            if (door.i.Count == 0) continue;
            var rest = Instantiate(me); rest.name = me.name; rest.subMeshCount = 1; rest.SetTriangles(keep, 0, false); var dm = Make(door, me, T, C); own.Add(rest); own.Add(dm); cuts.Add((f, me, rest));
            if (extra.i.Count > 0) { var rim = Make(extra, me, T, C); own.Add(rim); var e = new GameObject("Rim"); e.SetActive(false); e.layer = f.gameObject.layer; e.transform.SetParent(f.transform, false); e.AddComponent<MeshFilter>().sharedMesh = rim; var er = e.AddComponent<MeshRenderer>(); er.sharedMaterials = r.sharedMaterials; if (r.HasPropertyBlock()) { var pb = new MaterialPropertyBlock(); r.GetPropertyBlock(pb); er.SetPropertyBlock(pb); } rims.Add(e); }
            var g = new GameObject("Leaf"); g.layer = f.gameObject.layer; g.transform.SetParent(hinge, false); var lm = Matrix4x4.Translate(-pivot) * m; g.transform.localPosition = lm.GetColumn(3); g.transform.localRotation = lm.rotation; g.transform.localScale = lm.lossyScale; g.AddComponent<MeshFilter>().sharedMesh = dm; var gr = g.AddComponent<MeshRenderer>(); gr.sharedMaterials = r.sharedMaterials; if (r.HasPropertyBlock()) { var pb = new MaterialPropertyBlock(); r.GetPropertyBlock(pb); gr.SetPropertyBlock(pb); } yield return 0;
        }
        if (lining.i.Count > 0) { var lm = Make(lining, new Mesh { name = "Lining" }, false, false); own.Add(lm); var g = new GameObject("Lining"); g.layer = cuts[0].f.gameObject.layer; g.transform.SetParent(hinge, false); g.AddComponent<MeshFilter>().sharedMesh = lm; g.AddComponent<MeshRenderer>().sharedMaterial = Models.Mat("1E1F22", 0.2f); }
    }
    delegate float Func(Vector3 q);
}
