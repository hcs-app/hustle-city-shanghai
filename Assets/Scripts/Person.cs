using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// 一个人：播放走、跑、坐、看手机的动作；骑车时手脚用反向运动学放到车把和踏板上
public class Person : MonoBehaviour
{
    public string sex = "m"; Animation anim; Transform bip, hips, skull; Transform[] armL, armR, legL, legR; string now; public Vehicles.Ebike bike; public Transform cabin; public bool seated; public float lean = -20, feet = 0.28f, reach = 1.0f; public Vector3 seat, wheel; /// 坐下了多少（0 站在车边，1 坐好），stand 是站着时脚的位置（车的坐标）
    public float settle = 1; public Vector3 stand; public float speed, fall; public bool phone; Transform shade; Transform bagT, phoneT; public bool bag, box; Transform boxT; Material body; Texture casual, uniform; Renderer[] skins; bool shown = true;
    static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();

    public static Person Make(string who, Transform parent)
    {
        var g = Instantiate(Resources.Load<GameObject>("People/" + who), parent); var p = g.AddComponent<Person>(); p.sex = who[0] == 'M' ? "m" : "f"; p.anim = g.GetComponent<Animation>(); p.anim.cullingType = AnimationCullingType.AlwaysAnimate;
        foreach (var c in new[] { "idle_neutral_01", "walk_neutral_01", "run_neutral_01", "sit_chair_idle_neutral_01", "cell_phone_textmessage" }) { var clip = Resources.Load<AnimationClip>($"Clips/{p.sex}_{c}"); p.anim.AddClip(clip, c); p.anim[c].wrapMode = WrapMode.Loop; p.anim[c].time = Random.value * clip.length; }
        var all = g.GetComponentsInChildren<Transform>(); Transform B(string n) => all.First(t => t.name == "Bip01" + n); p.bip = B(""); p.hips = B(" Pelvis"); Transform[] L(string a, string b, string c) => new[] { B(a), B(b), B(c) };
        p.armL = L(" L UpperArm", " L Forearm", " L Hand"); p.armR = L(" R UpperArm", " R Forearm", " R Hand"); p.legL = L(" L Thigh", " L Calf", " L Foot"); p.legR = L(" R Thigh", " R Calf", " R Foot");
        foreach (var r in g.GetComponentsInChildren<SkinnedMeshRenderer>()) { r.updateWhenOffscreen = true; r.quality = SkinQuality.Bone4; }
        var s = new Shape(); s.Prism(Models.Mat("C79A62", 0.15f), new Vector3(0, -0.24f, 0), new Vector3(0.24f, 0.28f, 0.16f), 1.03f, 1.03f).Rod(Models.Mat("A67C48"), new Vector3(-0.06f, -0.1f, 0), new Vector3(0, 0.0f, 0), 0.006f).Rod(Models.Mat("A67C48"), new Vector3(0.06f, -0.1f, 0), new Vector3(0, 0.0f, 0), 0.006f); p.bagT = s.Make("Bag", g.transform).transform; p.bagT.gameObject.SetActive(false);
        s = new Shape(); s.Box(Models.Mat("111214", 0.6f), Vector3.zero, new Vector3(0.075f, 0.155f, 0.009f)).Box(Models.Mat("A9CCFF", 0.5f, 1.8f), new Vector3(0, 0, -0.006f), new Vector3(0.066f, 0.14f, 0.002f)); p.phoneT = s.Make("Phone", g.transform).transform; p.phoneT.gameObject.SetActive(false); return p;
    }

    public void Dress(bool rider) { if (!body) { foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>()) foreach (var m in r.materials) if (m.name.Contains("body")) body = m; casual = Resources.Load<Texture>("Tex/casual"); uniform = Resources.Load<Texture>("Tex/uniform"); } var t = rider ? uniform : casual; if (body && t && body.mainTexture != t) body.mainTexture = t; }
    public void Show(bool on) { if (on == shown) return; shown = on; skins ??= GetComponentsInChildren<Renderer>(true); foreach (var r in skins) r.enabled = on; }

    /// 镜头外：不画、不算动作。Far：远处不投影子，骨骼算得粗一点
    bool doze, distant; public bool Dozing => doze; public void Doze(bool on) { if (on == doze) return; doze = on; Show(!on); anim.enabled = !on; enabled = !on; if (!on) now = null; }
    public void Far(bool on) { if (on == distant) return; distant = on; foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>()) { r.shadowCastingMode = on ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On; r.quality = on ? SkinQuality.Bone2 : SkinQuality.Bone4; } }
    void Play(string c, float rate) { if (now != c) { if (now == null) anim.Play(c); else anim.CrossFade(c, 0.22f); now = c; } anim[c].speed = rate; }

    /// 立刻摆成坐姿，拍照用
    public void Sit(float t) { const string c = "sit_chair_idle_neutral_01"; anim.Play(c); anim[c].time = t * anim[c].length; anim.Sample(); var l = transform.InverseTransformPoint(bip.position); l.x = l.z = 0; bip.position = transform.TransformPoint(l); }
    void Update()
    {
        if (fall > 0) Play("idle_neutral_01", 0.3f); else if ((bike != null || cabin) && settle > 0.4f || seated) Play("sit_chair_idle_neutral_01", 0.6f); else if (speed > 2.4f) Play("run_neutral_01", speed / 3.4f); else if (speed > 0.12f) Play("walk_neutral_01", Mathf.Max(0.5f, speed / 1.25f)); else Play(phone ? "cell_phone_textmessage" : "idle_neutral_01", 1);
    }

    /// 脚落地时叫一声：两脚前后分得最开的那一刻，就是前脚跟着地
    public System.Action onStep; float gap, gapWas; int lead; void Feet() { if (onStep == null || speed < 0.12f || bike != null || cabin || seated || fall > 0) { gap = gapWas = 0; lead = 0; return; } var f = transform.forward; float g = Vector3.Dot(legL[2].position - legR[2].position, f); int side = gap > 0 ? 1 : -1; if (Mathf.Abs(gap) > 0.10f && side != lead && (gap - gapWas) * side >= 0 && (g - gap) * side < 0) { lead = side; onStep(); } gapWas = gap; gap = g; }

    void LateUpdate()
    {
        Feet();
        if (fall > 0 || shade && !shade.gameObject.activeSelf) { if (!shade) shade = transform.Find("Shade"); if (shade) shade.gameObject.SetActive(fall <= 0.05f); }
        if (fall > 0)
        {
            // 倒地和爬起来：身体放平，中途屈膝、撑手
            float k = Mathf.SmoothStep(0, 1, fall), mid = Mathf.Sin(k * Mathf.PI); var b = transform; var r0 = b.right; bip.localPosition = new Vector3(0, bip.localPosition.y, 0); bip.RotateAround(b.position, r0, -86 * k); bip.position += Vector3.up * (0.13f * k - 0.12f * mid);
            foreach (var leg in new[] { legL, legR }) { float a = 70 * mid + (leg == legL ? 28 : 8) * k; leg[0].RotateAround(leg[0].position, r0, -a); leg[1].RotateAround(leg[1].position, r0, a * 1.5f); } foreach (int s in new[] { -1, 1 }) { var arm = s < 0 ? armL : armR; arm[0].RotateAround(arm[0].position, bip.position - b.position + Vector3.up * 0.01f, s * 35 * k); } return;
        }
        // 动作自带位移，这里把人固定在原地，由程序决定走到哪
        var l = transform.InverseTransformPoint(bip.position); l.x = 0; l.z = 0; bip.position = transform.TransformPoint(l);
        if (bike != null)
        {
            var r = bike.root; float st = settle; Vector3 Way(Vector3 a, Vector3 b) => r.TransformPoint(Vector3.Lerp(a, b, st)); bip.position += Way(stand + Vector3.up * 0.93f, bike.sit) - hips.position; var tilt = Quaternion.AngleAxis(9, r.right); hips.rotation = tilt * hips.rotation;
            IK(armL, bike.GripL + r.up * 0.045f - r.forward * 0.05f, armL[0].position - r.right * 0.5f - r.up * 0.6f); IK(armR, bike.GripR + r.up * 0.045f - r.forward * 0.05f, armR[0].position + r.right * 0.5f - r.up * 0.6f);
            foreach (int k in new[] { -1, 1 }) IK(k < 0 ? legL : legR, Way(stand + new Vector3(k * 0.1f, 0.09f, 0), new Vector3(k * bike.foot.x, bike.foot.y, bike.foot.z)) + r.up * (k > 0 ? 0.45f * Mathf.Sin(st * Mathf.PI) : 0), r.TransformPoint(new Vector3(k * 0.32f, 0.9f, 0.9f)));
        }
        if (cabin)
        {
            // 半躺着坐进跑车，手扶方向盘
            var r = cabin; float st = settle; Vector3 Way(Vector3 a, Vector3 b, float k) => Vector3.Lerp(a, b, Mathf.SmoothStep(0, 1, Mathf.Clamp01(k))); hips.rotation = Quaternion.AngleAxis(lean * st + 34 * Mathf.Sin(st * Mathf.PI), r.right) * hips.rotation; if (lean < -22) { if (!skull) skull = GetComponentsInChildren<Transform>().First(t => t.name == "Bip01 Head"); skull.rotation = Quaternion.AngleAxis(-(lean + 20) * 0.8f, r.right) * skull.rotation; } { var hp = Way(stand + Vector3.up * 0.93f, seat, st); hp.y = Way(stand + Vector3.up * 0.93f, seat, st * 1.9f).y - 0.10f * Mathf.Sin(st * Mathf.PI); bip.position += r.TransformPoint(hp) - hips.position; }
            foreach (int k in new[] { -1, 1 }) { var arm = k < 0 ? armL : armR; if (st >= 0.25f) IK(arm, r.TransformPoint(Way(new Vector3(Mathf.Sign(stand.x) * 0.72f, 1.25f, seat.z + 0.35f), wheel + Vector3.right * k * 0.15f, st)), arm[0].position + r.right * k * 0.3f - r.up * 0.6f); IK(k < 0 ? legL : legR, r.TransformPoint(Way(stand + new Vector3(k * 0.1f, 0.09f, 0), new Vector3(seat.x + k * 0.10f, feet, seat.z + reach), st * 1.5f - (k * Mathf.Sign(stand.x) > 0 ? 0.5f : 0)) + Vector3.up * 0.25f * Mathf.Sin(st * Mathf.PI)), r.TransformPoint(new Vector3(seat.x + k * 0.2f, 1.2f, seat.z + 0.6f))); }
        }
        bagT.gameObject.SetActive(bag && bike == null); if (bag) { bagT.position = armR[2].position + Vector3.down * 0.08f; bagT.rotation = transform.rotation; }
        if (box && !boxT) { var s = new Shape(); s.Box(Models.Mat("B0834C", 0.12f), Vector3.zero, new Vector3(0.46f, 0.32f, 0.34f)).Box(Models.Mat("D9C9A0", 0.3f), Vector3.zero, new Vector3(0.07f, 0.325f, 0.345f)); boxT = s.Make("Box", transform).transform; boxT.localPosition = new Vector3(0, 1.08f, 0.42f); } if (boxT) boxT.gameObject.SetActive(box);
        if (box) foreach (int k in new[] { -1, 1 }) { var arm = k < 0 ? armL : armR; IK(arm, transform.TransformPoint(new Vector3(k * 0.22f, 0.97f, 0.36f)), arm[0].position + transform.right * k * 0.4f - transform.up * 0.6f - transform.forward * 0.3f); }
        bool ph = phone && speed < 0.1f && bike == null; phoneT.gameObject.SetActive(ph); if (ph) { phoneT.position = armR[2].position + transform.forward * 0.09f + Vector3.up * 0.05f; phoneT.rotation = transform.rotation * Quaternion.Euler(40, 0, 0); }
    }

    static void IK(Transform[] j, Vector3 t, Vector3 pole)
    {
        Vector3 a = j[0].position, to = t - a; float A = (j[1].position - a).magnitude, B = (j[2].position - j[1].position).magnitude, L = Mathf.Clamp(to.magnitude, 0.05f, A + B - 0.002f); var dir = to.normalized; var axis = Vector3.Cross(dir, pole - a).normalized; float ang = Mathf.Acos(Mathf.Clamp((A * A + L * L - B * B) / (2 * A * L), -1, 1)) * Mathf.Rad2Deg;
        var elbow = a + Quaternion.AngleAxis(ang, axis) * dir * A; var keep = j[2].rotation; j[0].rotation = Quaternion.FromToRotation(j[1].position - a, elbow - a) * j[0].rotation; j[1].rotation = Quaternion.FromToRotation(j[2].position - j[1].position, a + dir * L - j[1].position) * j[1].rotation; j[2].rotation = Quaternion.Slerp(j[2].rotation, keep, 0.4f);
    }
}
