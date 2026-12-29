using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// 一个人：播放走、跑、坐、看手机的动作；骑车时手脚用反向运动学放到车把和踏板上
public class Person : MonoBehaviour
{
    public string sex = "m"; Animation anim; Transform bip, hips; Transform[] armL, armR, legL, legR; string now; public Vehicles.Ebike bike; public Transform cabin; public bool seated; public Vector3 seat, wheel; public float speed, fall; public bool phone; Transform shade; Transform bagT, phoneT; public bool bag, box; Transform boxT; Material body; Texture casual, uniform; Renderer[] skins; bool shown = true;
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

    void Play(string c, float rate) { if (now != c) { anim.CrossFade(c, 0.22f); now = c; } anim[c].speed = rate; }

    void Update()
    {
        if (fall > 0) Play("idle_neutral_01", 0.3f); else if (bike != null || cabin || seated) Play("sit_chair_idle_neutral_01", 0.6f); else if (speed > 2.4f) Play("run_neutral_01", speed / 3.4f); else if (speed > 0.12f) Play("walk_neutral_01", Mathf.Max(0.5f, speed / 1.25f)); else Play(phone ? "cell_phone_textmessage" : "idle_neutral_01", 1);
    }

    void LateUpdate()
    {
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
            var r = bike.root; bip.position += r.TransformPoint(new Vector3(0, 0.86f, -0.26f)) - hips.position; var tilt = Quaternion.AngleAxis(9, r.right); hips.rotation = tilt * hips.rotation;
            IK(armL, bike.GripL + r.up * 0.045f - r.forward * 0.05f, armL[0].position - r.right * 0.5f - r.up * 0.6f); IK(armR, bike.GripR + r.up * 0.045f - r.forward * 0.05f, armR[0].position + r.right * 0.5f - r.up * 0.6f);
            foreach (int k in new[] { -1, 1 }) IK(k < 0 ? legL : legR, r.TransformPoint(new Vector3(k * 0.105f, 0.43f, 0.16f)), r.TransformPoint(new Vector3(k * 0.32f, 0.9f, 0.9f)));
        }
        if (cabin)
        {
            // 半躺着坐进跑车，手扶方向盘
            var r = cabin; hips.rotation = Quaternion.AngleAxis(-20, r.right) * hips.rotation; bip.position += r.TransformPoint(seat) - hips.position;
            foreach (int k in new[] { -1, 1 }) { var arm = k < 0 ? armL : armR; IK(arm, r.TransformPoint(wheel + Vector3.right * k * 0.15f), arm[0].position + r.right * k * 0.3f - r.up * 0.6f); IK(k < 0 ? legL : legR, r.TransformPoint(new Vector3(seat.x + k * 0.10f, 0.28f, seat.z + 1.0f)), r.TransformPoint(new Vector3(seat.x + k * 0.2f, 1.2f, seat.z + 0.6f))); }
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
