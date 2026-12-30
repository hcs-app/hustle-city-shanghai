using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// 记在远处用的简单车模上：走近时要换成什么样
public class Fine : MonoBehaviour { public Renderer[] far; public string paint, kind; public bool taxi; public string Key => kind + paint + taxi; }

/// 离镜头最近的几辆轿车换成精细模型，车里坐司机；走远了换回来，精细的那几辆反复用
public class Closeup
{
    class Unit { public Transform t; public Wheels w; public Person p; public string key; public Fine on; public Vector3 last; public float yaw; }
    readonly List<Unit> pool = new List<Unit>(); readonly Transform root; float wait; int made; public int Shown => pool.Count(u => u.t && u.on);
    public Closeup(Transform r) { root = r; }
    static readonly string[] Who = { "Male_Adult_01", "Male_Adult_02", "Female_Adult_03" };
    void Free(Unit u) { if (u.on) foreach (var r in u.on.far) if (r) r.enabled = true; u.on = null; if (u.t) { Dents.Fix(u.t); u.t.SetParent(root, false); u.t.gameObject.SetActive(false); } }
    public void Release(Transform car) { foreach (var u in pool) if (u.on && u.on.transform == car) Free(u); }
    /// 换街区前把精细车都收回来，留着下一块接着用
    public void Clear() { foreach (var u in pool) if (u.on) Free(u); }
    Unit Make(Fine f)
    {
        var u = new Unit { key = f.Key, t = f.kind == "sedan" ? CarKit.Sedan(f.paint) : CarKit.Near(f.kind, f.paint) }; u.t.name = Dents.Swap; if (f.taxi) Vehicles.TaxiTop(u.t); u.w = u.t.GetComponent<Wheels>(); World.Layer(u.t, 10); u.p = Person.Make(Who[made++ % Who.Length], u.t); u.p.transform.localPosition = Vector3.zero; u.p.cabin = u.t; u.w.Sit(u.p); World.Layer(u.p.transform, 11); pool.Add(u); return u;
    }
    /// 这一帧要不要重新挑车
    public bool Due(float dt) => wait - dt <= 0;
    // 这些表反复用，不每次新建
    readonly HashSet<Transform> drive = new HashSet<Transform>(), mine = new HashSet<Transform>(); readonly List<(float d, Fine f)> want = new List<(float, Fine)>(); static readonly System.Comparison<(float d, Fine f)> Closer = (a, b) => a.d.CompareTo(b.d); static readonly System.Predicate<Unit> Gone = u => !u.t;
    void Try(Transform t, Vector3 eye) { if (!t || !t.gameObject.activeInHierarchy) return; float d = (t.position - eye).sqrMagnitude; bool m = mine.Contains(t); if (d < (m ? 900 : 625) && t.TryGetComponent<Fine>(out var f)) want.Add((d * (m ? 0.7f : 1), f)); }
    bool Wanted(Fine f) { foreach (var q in want) if (q.f == f) return true; return false; }
    public void Step(Vector3 eye, List<Transform> moving, List<Transform> still, float dt)
    {
        pool.RemoveAll(Gone); foreach (var u in pool) if (!u.on && u.t.gameObject.activeSelf) Free(u);
        if ((wait -= dt) <= 0)
        {
            wait = 0.25f; const int max = 4; drive.Clear(); mine.Clear(); want.Clear(); foreach (var u in pool) if (u.on) mine.Add(u.on.transform);
            foreach (var t in moving) if (drive.Add(t)) Try(t, eye); foreach (var t in still) if (!drive.Contains(t)) Try(t, eye); want.Sort(Closer); if (want.Count > max) want.RemoveRange(max, want.Count - max);
            foreach (var u in pool) if (u.on && !Wanted(u.on)) Free(u);
            // 一次只新做一辆，免得顿一下
            foreach (var (_, f) in want)
            {
                Unit u = null; bool have = false; string key = f.Key; foreach (var q in pool) { if (q.on == f) { have = true; break; } if (!q.on && u == null && q.key == key) u = q; } if (have) continue; bool fresh = u == null;
                if (fresh) { if (pool.Count > 11) foreach (var q in pool) if (!q.on) { pool.Remove(q); Object.Destroy(q.t.gameObject); break; } double pm = Prof.Now; u = Make(f); Prof.End("造车 " + f.kind, pm); }
                u.on = f; u.t.SetParent(f.transform, false); u.t.localPosition = Vector3.zero; u.t.localRotation = Quaternion.identity; u.t.gameObject.SetActive(true); Dents.Copy(f.transform, u.t); u.p.Show(drive.Contains(f.transform)); u.last = f.transform.position; u.yaw = f.transform.eulerAngles.y; foreach (var r in f.far) if (r) r.enabled = false; if (fresh) break;
            }
        }
        if (dt > 0) foreach (var u in pool) if (u.on) { var p = u.t.position; float v = Vector3.Dot(p - u.last, u.t.forward) / dt, yw = u.t.eulerAngles.y; if (Mathf.Abs(v) < 40) u.w.Turn(v, Mathf.Clamp(Mathf.DeltaAngle(u.yaw, yw) / dt / 40, -1, 1), dt); u.last = p; u.yaw = yw; u.p.speed = 0; }
    }
}
