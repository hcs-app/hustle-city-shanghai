using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// 合并：同一小片地方的东西合成一个模型，颜色、光泽、发光写进顶点，几百种材质只剩一种
public class Batch
{
    class Part { public List<Vector3> v = new List<Vector3>(); public List<Color> c = new List<Color>(); public List<Vector4> p = new List<Vector4>(); public List<int> t = new List<int>(); }
    readonly Dictionary<(int, int, Material), Part> parts = new Dictionary<(int, int, Material), Part>(); readonly float Z; readonly System.Diagnostics.Stopwatch lap = System.Diagnostics.Stopwatch.StartNew();
    static Material shared; static Material Shared { get { if (!shared) { shared = new Material(Resources.Load<Shader>("Prop")) { color = Color.white }; shared.SetFloat("_Vert", 1); } return shared; } }
    public Batch(float tile) { Z = tile; }
    static bool Plain(Material m) => m.shader.name == "Hupiao/Prop" && !m.mainTexture && m.GetFloat("_Cut") < 0 && m.GetFloat("_Cull") == 2 && m.GetFloat("_Leaf") == 0 && m.GetFloat("_Lit") == 0 && m.GetFloat("_UseRough") < 0.5f;
    bool Long() { if (lap.ElapsedMilliseconds < 4) return false; return true; }

    public IEnumerable<int> Add(Shape s, float dirt) { foreach (var (m, v, t) in s.Parts) foreach (int _ in Add(m, v, t, Matrix4x4.identity, dirt)) yield return 0; }
    public IEnumerable<int> Add(Material m, IList<Vector3> v, IList<int> t, Matrix4x4 at, float dirt, bool off = false)
    {
        bool plain = Plain(m), move = at != Matrix4x4.identity; var key = plain ? Shared : m; Color col = m.color.linear; float glow = plain ? m.GetFloat("_Glow") * (off ? 0.04f : 1) : 0; var pack = plain ? new Vector4(m.GetFloat("_Gloss"), m.GetFloat("_Metal"), glow, glow > 1 ? 0 : dirt) : default;
        var idx = new int[v.Count]; var own = new Part[v.Count]; Part cur = null; int cx = int.MinValue, cz = 0; lap.Restart();
        for (int i = 0; i < t.Count; i += 3)
        {
            if ((i & 1023) == 0 && Long()) { yield return 0; lap.Restart(); }
            Vector3 a = v[t[i]]; if (move) a = at.MultiplyPoint3x4(a); int x = Mathf.FloorToInt(a.x / Z), z = Mathf.FloorToInt(a.z / Z); if (cur == null || x != cx || z != cz) { cx = x; cz = z; if (!parts.TryGetValue((x, z, key), out cur)) parts[(x, z, key)] = cur = new Part(); }
            for (int j = 0; j < 3; j++) { int q = t[i + j]; if (own[q] != cur) { own[q] = cur; idx[q] = cur.v.Count; cur.v.Add(move ? at.MultiplyPoint3x4(v[q]) : v[q]); if (plain) { cur.c.Add(col); cur.p.Add(pack); } } cur.t.Add(idx[q]); }
        }
    }
    public IEnumerable<int> Build(string name, Transform root, int layer, bool shadow = true)
    {
        foreach (var kv in parts)
        {
            var p = kv.Value; var mesh = new Mesh { indexFormat = p.v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; mesh.SetVertices(p.v); if (p.c.Count > 0) { mesh.SetColors(p.c); mesh.SetUVs(1, p.p); } mesh.SetTriangles(p.t, 0); mesh.RecalculateNormals(); mesh.UploadMeshData(true);
            var g = new GameObject(name) { layer = layer }; g.transform.SetParent(root, false); g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = kv.Key.Item3; if (!shadow) r.shadowCastingMode = ShadowCastingMode.Off; yield return 0;
        }
        parts.Clear();
    }

    // ── 停着的电瓶车：每种样子只做一次，之后都是抄一份 ──
    static readonly Dictionary<string, List<(Material m, Vector3[] v, int[] t)>> bikes = new Dictionary<string, List<(Material, Vector3[], int[])>>();
    public void Bike(string paint, bool courier, Matrix4x4 at)
    {
        string key = paint + courier; if (!bikes.TryGetValue(key, out var l))
        {
            bikes[key] = l = new List<(Material, Vector3[], int[])>(); var b = Vehicles.MakeEbike(paint, courier); b.front.localRotation = Quaternion.Euler(0, 28, 0); var inv = b.root.worldToLocalMatrix;
            foreach (var f in b.root.GetComponentsInChildren<MeshFilter>()) { var m = f.GetComponent<MeshRenderer>().sharedMaterial; if (m.shader.name != "Hupiao/Prop") continue; var mx = inv * f.transform.localToWorldMatrix; var v = f.sharedMesh.vertices; for (int i = 0; i < v.Length; i++) v[i] = mx.MultiplyPoint3x4(v[i]); l.Add((m, v, f.sharedMesh.triangles)); }
            Object.Destroy(b.root.gameObject);
        }
        foreach (var (m, v, t) in l) foreach (int _ in Add(m, v, t, at, 0, true)) { }
    }

    // ── 精细小物的远处版本：把挤在一起的顶点并成一个 ──
    static readonly Dictionary<Mesh, Mesh> low = new Dictionary<Mesh, Mesh>();
    public static Mesh Low(Mesh m)
    {
        if (low.TryGetValue(m, out var q) && q) return q; if (!m.isReadable || m.triangles.Length < 1800) return low[m] = m;
        var v = m.vertices; var n = m.normals; var u = m.uv; var b = m.bounds; float s = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)) / 13; var at = new Dictionary<(int, int, int, int), int>(); var map = new int[v.Length]; var nv = new List<Vector3>(); var nn = new List<Vector3>(); var nu = new List<Vector2>();
        for (int i = 0; i < v.Length; i++) { var a = (v[i] - b.min) / s; var d = n[i]; int face = Mathf.Abs(d.x) > Mathf.Abs(d.y) && Mathf.Abs(d.x) > Mathf.Abs(d.z) ? (d.x > 0 ? 0 : 1) : Mathf.Abs(d.y) > Mathf.Abs(d.z) ? (d.y > 0 ? 2 : 3) : d.z > 0 ? 4 : 5; var k = ((int)(a.x + 0.5f), (int)(a.y + 0.5f), (int)(a.z + 0.5f), face); if (!at.TryGetValue(k, out int j)) { at[k] = j = nv.Count; nv.Add(v[i]); nn.Add(d); nu.Add(u.Length > 0 ? u[i] : Vector2.zero); } map[i] = j; }
        q = new Mesh { name = m.name + "_low", subMeshCount = m.subMeshCount }; q.SetVertices(nv); q.SetNormals(nn); q.SetUVs(0, nu); for (int z = 0; z < m.subMeshCount; z++) { var t = m.GetTriangles(z); var o = new List<int>(); for (int i = 0; i < t.Length; i += 3) { int x = map[t[i]], y = map[t[i + 1]], w = map[t[i + 2]]; if (x != y && y != w && x != w) { o.Add(x); o.Add(y); o.Add(w); } } q.SetTriangles(o, z); } q.RecalculateTangents(); return low[m] = q;
    }
    public static void Lod(GameObject g)
    {
        var near = new List<Renderer>(); var far = new List<Renderer>(); bool any = false; foreach (var f in g.GetComponentsInChildren<MeshFilter>()) { var r = f.GetComponent<MeshRenderer>(); if (!r || !f.sharedMesh) continue; near.Add(r); var m = Low(f.sharedMesh); any |= m != f.sharedMesh; var o = new GameObject("Low") { layer = f.gameObject.layer }; o.transform.SetParent(f.transform, false); o.AddComponent<MeshFilter>().sharedMesh = m; var p = o.AddComponent<MeshRenderer>(); p.sharedMaterials = r.sharedMaterials; p.shadowCastingMode = ShadowCastingMode.Off; far.Add(p); }
        if (!any) { foreach (var r in far) Object.Destroy(r.gameObject); return; } var l = g.AddComponent<LODGroup>(); l.SetLODs(new[] { new LOD(0.22f, near.ToArray()), new LOD(0.012f, far.ToArray()) }); l.RecalculateBounds();
    }
}
