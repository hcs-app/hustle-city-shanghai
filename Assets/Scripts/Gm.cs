using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

/// GM 面板（G 或 F1）：去哪、换车、调时间天气、改钱、测流畅度、记问题。只给自己测试用
/// F2：不开面板，直接把眼前的画面、位置、帧率记下来
public class Gm : MonoBehaviour
{
    public Game g; public static bool Open, Meter;
    static readonly string[] Tabs = { "去哪", "车", "天气时间", "人物", "测试" };
    static readonly (string n, float x, float z)[] Spots = { ("外滩后街", 60, -48), ("武康路", -4560, -2905), ("武康大楼", -4745, -3305), ("老城厢", 250, -1300), ("曹杨新村", -7470, 334), ("虹桥 T2", -15100, -4800), ("汽车创新港", -27994, 4835) };
    int tab; Vector2 roll; bool typing, hide, full, calm; string find = "", found = null, word = ""; (string n, float x, float z)[] hits = { };
    readonly List<(string n, float x, float z)> marks = new List<(string, float, float)>(); (string n, float x, float z)? last;
    Vector2 Abs => g.me.pos + g.city.org; static string Folder => Path.Combine(Application.persistentDataPath, "反馈");
    static string F(float v) => v.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture); static float N(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);

    void Start() { foreach (var l in PlayerPrefs.GetString("gm.marks", "").Split('\n')) { var q = l.Split('|'); if (q.Length == 3 && float.TryParse(q[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var x) && float.TryParse(q[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var z)) marks.Add((q[0], x, z)); } }
    void Update()
    {
        if (g.bot != null) return; Tape();
        if (full) g.me.energy = 100; if (calm) g.me.wanted = 0;
        if (Input.GetKeyDown(KeyCode.F2)) StartCoroutine(Note(""));
        if (Input.GetKeyDown(KeyCode.F1) || Input.GetKeyDown(KeyCode.G) && !typing || Open && Input.GetKeyDown(KeyCode.Escape)) Show(!Open);
    }
    void Show(bool on) { Open = on; typing = false; if (on && !kept) Keep(); Cursor.lockState = on ? CursorLockMode.None : CursorLockMode.Locked; Cursor.visible = on; }

    // ───── 还原 ─────
    float money, energy, clock, harm; int day, bike, car, model, home; Tune mod; bool kept;
    void Keep() { var m = g.me; kept = true; (money, energy, clock, harm, day, bike, car, model, home) = (m.money, m.energy, m.clock, m.harm, m.day, m.bike, m.car, m.model, m.homeAt); mod = JsonUtility.FromJson<Tune>(JsonUtility.ToJson(m.mod)); }
    void Back() { var m = g.me; if (m.riding) { m.say("先下车再还原"); return; } (m.money, m.energy, m.clock, m.harm, m.day, m.bike, m.car, m.model, m.homeAt) = (money, energy, clock, harm, day, bike, car, model, home); m.mod = JsonUtility.FromJson<Tune>(JsonUtility.ToJson(mod)); full = calm = false; Weather.Hour = Weather.Pour = null; m.looks++; m.say("已还原到第一次打开面板时"); }

    // ───── 去哪 ─────
    string Near(Vector2 p) { string n = "未知"; float b = 1e18f; foreach (var s in Spots.Concat(Life.Stops).Concat(World.Metro)) { float d = (new Vector2(s.x, s.z) - p).sqrMagnitude; if (d < b) { b = d; n = s.n; } } return n; }
    void Go((string n, float x, float z) s) { var p = Abs; last = ("刚才的位置（" + Near(p) + "）", p.x, p.y); skip = 120; Show(false); g.me.travel(new Vector2(s.x, s.z), s.n); }
    void SaveMarks() { PlayerPrefs.SetString("gm.marks", string.Join("\n", marks.Select(q => $"{q.n}|{F(q.x)}|{F(q.z)}"))); PlayerPrefs.Save(); }
    void Where()
    {
        GUILayout.BeginHorizontal(); GUILayout.Label("搜地铁站", GUILayout.Width(66)); find = GUILayout.TextField(find, 12, GUILayout.Height(26)); if (GUILayout.Button("清空", GUILayout.Width(52), GUILayout.Height(26))) { find = ""; GUIUtility.keyboardControl = 0; } GUILayout.EndHorizontal();
        if (Event.current.type == EventType.Layout && find != found) { found = find; string t = find.Trim(); hits = t == "" ? new (string, float, float)[0] : World.Metro.Where(s => s.n.Contains(t)).GroupBy(s => s.n).Select(q => q.First()).Take(16).ToArray(); }
        if (found != "" && found != null) { Grid(hits.Length > 0 ? "找到的站" : "没有这个站", 3, hits.Select(s => (s.n, false, (Action)(() => Go(s)))).ToArray()); }
        if (last is (string, float, float) w) Grid("返回", 1, (w.Item1, false, () => Go(w)));
        Grid("重点街景", 3, Spots.Select(s => (s.n, false, (Action)(() => Go(s)))).ToArray());
        Grid("商圈", 4, Life.Stops.Select(s => (s.n, false, (Action)(() => Go(s)))).ToArray());
        Head("我的地点"); for (int i = 0; i < marks.Count; i++) { int k = i; var s = marks[i]; GUILayout.BeginHorizontal(); if (GUILayout.Button(s.n, GUILayout.Height(28))) later = () => Go(s); if (GUILayout.Button("删", GUILayout.Width(36), GUILayout.Height(28))) later = () => { marks.RemoveAt(k); SaveMarks(); }; GUILayout.EndHorizontal(); }
        if (GUILayout.Button("＋ 收藏现在的位置", GUILayout.Height(28))) later = () => { var p = Abs; marks.Add(($"{Near(p)}附近 {marks.Count + 1}", p.x, p.y)); SaveMarks(); };
    }

    // ───── 车 ─────
    void Car(int k) { var m = g.me; if (m.riding) { m.say("先下车再换"); return; } m.model = k; m.car = 2; m.mod = new Tune(); m.harm = 0; m.looks++; Bring(); }
    void Bring() { var m = g.me; if (m.riding) { m.say("你已经在车上了"); return; } if (m.car == 0) { m.say("还没有车，先挑一辆"); return; } m.carAlt = m.carGrade = 0; m.carPos = g.city.RoadSpot(m.pos, out m.carYaw); m.say("车停在旁边路上了"); }
    void Mod(Action<Tune> f) { var m = g.me; if (m.car == 0) { m.say("还没有车，先挑一辆"); return; } f(m.mod); m.looks++; }
    void Garage()
    {
        var m = g.me; Grid(m.car > 0 ? "现在：" + Life.Cars[m.model].name : "现在：没有车", 3, ("叫到身边", false, Bring), ("修好", false, () => { m.harm = m.hotHarm = 0; m.looks++; }), ("性能拉满", m.mod.power == 3 && m.mod.brake == 2, () => Mod(t => { t.power = 3; t.brake = 2; t.low = 2; })));
        Grid("换一辆", 3, Enumerable.Range(0, Life.Cars.Length).Where(i => i < Life.Base || Life.Has(i)).Select(i => (Life.Cars[i].name, m.car > 0 && m.model == i, (Action)(() => Car(i)))).ToArray());
        Grid("车漆", 4, Enumerable.Range(0, Tune.Paints.Length).Select(i => (Tune.Paints[i].name, m.car > 0 && m.mod.paint == i, (Action)(() => Mod(t => t.paint = i)))).ToArray());
    }

    // ───── 天气时间 ─────
    void Sky()
    {
        var m = g.me; Head($"时间：第 {m.day} 天 {m.Clock}（会影响打工）"); float c = GUILayout.HorizontalSlider(m.clock, Life.Dusk, Life.Night - 5, GUILayout.Height(20)); if (Mathf.Abs(c - m.clock) > 0.5f) m.clock = c;
        Grid(null, 4, ("15:00", false, () => m.clock = 15 * 60), ("18:00", false, () => m.clock = 18 * 60), ("21:00", false, () => m.clock = 21 * 60), ("23:00", false, () => m.clock = 23 * 60));
        float h = Weather.Hour ?? m.clock / 60; Head(Weather.Hour == null ? "天色：跟时间走" : $"天色：固定在 {Mathf.FloorToInt(h) % 24:00}:{Mathf.FloorToInt(h % 1 * 60):00}（不影响打工）"); float q = GUILayout.HorizontalSlider(h, 5, 26, GUILayout.Height(20)); if (Mathf.Abs(q - h) > 0.02f) Weather.Hour = q;
        Grid(null, 4, ("跟时间走", Weather.Hour == null, () => Weather.Hour = null), ("上午", Weather.Hour == 10, () => Weather.Hour = 10), ("黄昏", Weather.Hour == 17.75f, () => Weather.Hour = 17.75f), ("夜晚", Weather.Hour == 21, () => Weather.Hour = 21));
        Grid("天气", 4, ("自动", Weather.Pour == null, () => Weather.Pour = null), ("晴", Weather.Pour == 0, () => Weather.Pour = 0), ("小雨", Weather.Pour == 0.5f, () => Weather.Pour = 0.5f), ("大雨", Weather.Pour == 1, () => Weather.Pour = 1));
    }

    // ───── 人物 ─────
    void Self()
    {
        var m = g.me; Grid($"钱：¥{m.money:N0}", 4, ("+1000", false, () => m.money += 1000), ("+1 万", false, () => m.money += 1e4f), ("+10 万", false, () => m.money += 1e5f), ("+1000 万", false, () => m.money += 1e7f));
        Grid($"体力：{m.energy:0}", 2, ("补满", false, () => m.energy = 100), (full ? "体力不掉：开" : "体力不掉：关", full, () => full = !full));
        Grid("警察", 2, ("甩掉巡逻", false, () => m.wanted = 0), (calm ? "不被追：开" : "不被追：关", calm, () => calm = !calm));
        Grid("改乱了？", 1, ("还原钱、车、时间、天气", false, Back)); GUILayout.Label("面板里的改动会进存档。还原只能回到这次打开游戏后、第一次开面板时的样子。", small);
    }

    // ───── 流畅度：不跑分，只记你自己玩的过程 ─────
    float[] tape; int len; bool rec; float left; Vector2 org; float moved = 99; string report = ""; readonly List<(float ms, Vector2 at, bool cross)> stalls = new List<(float, Vector2, bool)>(); int skip;
    void Tape()
    {
        if (!rec) return; float dt = Time.unscaledDeltaTime; if (Open || hide || !Application.isFocused) { skip = Mathf.Max(skip, 3); return; } if (skip > 0) { skip--; return; } // 开着面板、切出窗口的不算
        if (g.city.org != org) { org = g.city.org; moved = 0; } else moved += dt; if (len < tape.Length) tape[len++] = dt; if (dt > 0.05f) stalls.Add((dt * 1000, Abs, moved < 2)); left -= dt; if (left <= 0 || len == tape.Length) Stop();
    }
    void Begin(float s) { tape ??= new float[60 * 60 * 12]; len = 0; stalls.Clear(); left = s; org = g.city.org; moved = 99; skip = 3; rec = true; report = ""; Show(false); g.me.say($"开始记录 {s / 60:0} 分钟，正常玩就行"); }
    void Stop()
    {
        rec = false; if (len < 60) { report = "时间太短，没有结果"; return; } var a = new float[len]; Array.Copy(tape, a, len); float sum = a.Sum(); Array.Sort(a); int worst = Mathf.Max(1, len / 100); float low = 0; for (int i = len - worst; i < len; i++) low += a[i];
        report = $"平均 {len / sum:0} 帧，最差的 1% 只有 {worst / low:0} 帧\n玩了 {sum:0} 秒，超过 50 毫秒的卡顿 {stalls.Count} 次，其中刚换街区时 {stalls.Count(q => q.cross)} 次，最长 {a[len - 1] * 1000:0} 毫秒";
        foreach (var q in stalls.OrderByDescending(q => q.ms).Take(5)) report += $"\n· {q.ms:0} 毫秒  {Near(q.at)}附近{(q.cross ? "（换街区）" : "")}";
        Write("流畅度 " + report.Replace("\n", "；")); g.me.say("流畅度记好了，按 G 在“测试”里看");
    }

    // ───── 记问题 ─────
    void Write(string s) { try { Directory.CreateDirectory(Folder); var p = Abs; File.AppendAllText(Path.Combine(Folder, "记录.txt"), $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} | {Near(p)}附近 | 位置 {F(p.x)},{F(p.y)} 朝向 {g.me.yaw:0} 高度 {F(g.me.alt)} | 第{g.me.day}天 {g.me.Clock} 雨 {Weather.Rain:0.0} | {Scaler.Fps:0} 帧 最慢 {Scaler.Worst:0} 毫秒 | {s}\n"); } catch (Exception e) { Debug.Log("GM 没写成 " + e.Message); } }
    IEnumerator Note(string text)
    {
        if (hide) yield break; hide = true; yield return null; yield return new WaitForEndOfFrame(); string pic = DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".png", t = text.Trim().Replace("\n", " ");
        Write($"{(t == "" ? "（没写说明）" : t)} | {pic}"); ScreenCapture.CaptureScreenshot(Path.Combine(Folder, pic)); yield return null; yield return null; hide = false; g.me.say("记下了，截图和位置都存好了");
    }
    void Test()
    {
        Head("记问题：写一句，自动带上截图、位置、帧率"); word = GUILayout.TextField(word, 60, GUILayout.Height(28)); Grid(null, 2, ("记下来（随时可按 F2）", false, () => { var t = word; word = ""; GUIUtility.keyboardControl = 0; StartCoroutine(Note(t)); }), ("打开记录文件夹", false, () => { Directory.CreateDirectory(Folder); Application.OpenURL(new Uri(Folder + "/").AbsoluteUri); }));
        if (rec) Grid($"流畅度：正在记录，还剩 {left:0} 秒（开着面板时暂停）", 1, ("现在就结束", true, Stop)); else Grid("流畅度：正常玩，自动记帧率和卡顿地点", 3, ("记 1 分钟", false, () => Begin(60)), ("记 3 分钟", false, () => Begin(180)), ("记 10 分钟", false, () => Begin(600)));
        if (report != "") GUILayout.Label(report, small);
        Grid("画面", 2, (Meter ? "帧率一直显示：开" : "帧率一直显示：关", Meter, () => Meter = !Meter), (g.idleStreet ? "车流：停" : "车流：动", g.idleStreet, () => g.idleStreet = !g.idleStreet));
        var p = Abs; GUILayout.Label($"现在：{Near(p)}附近  位置 {p.x:0}, {p.y:0}", small);
    }

    // ───── 画面 ─────
    GUIStyle head, small, btn, lit, box; Action later; string meterText = ""; float meterAt = -1;
    static Texture2D Tex(float r, float gr, float b, float a) { var t = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave }; t.SetPixel(0, 0, new Color(r, gr, b, a)); t.Apply(); return t; }
    void Styles()
    {
        if (head != null) return; head = new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold }; head.normal.textColor = new Color(1, 0.82f, 0.45f); small = new GUIStyle(GUI.skin.label) { fontSize = 13, wordWrap = true }; small.normal.textColor = new Color(0.82f, 0.85f, 0.88f);
        btn = new GUIStyle(GUI.skin.button) { fontSize = 13, border = new RectOffset(0, 0, 0, 0) }; btn.normal.background = Tex(0.20f, 0.22f, 0.26f, 1); btn.hover.background = Tex(0.29f, 0.32f, 0.38f, 1); btn.active.background = Tex(0.12f, 0.13f, 0.16f, 1); btn.normal.textColor = btn.hover.textColor = btn.active.textColor = new Color(0.95f, 0.96f, 0.97f);
        lit = new GUIStyle(btn) { fontStyle = FontStyle.Bold }; lit.normal.background = lit.hover.background = lit.active.background = Tex(0.90f, 0.62f, 0.20f, 1); lit.normal.textColor = lit.hover.textColor = lit.active.textColor = new Color(0.10f, 0.09f, 0.07f); box = new GUIStyle(); box.normal.background = Tex(0.07f, 0.08f, 0.10f, 0.94f);
    }
    void Head(string t) { GUILayout.Space(8); GUILayout.Label(t, head); }
    void Grid(string t, int wide, params (string n, bool on, Action go)[] b)
    {
        if (t != null) Head(t); float w = (Wide - 48 - (wide - 1) * 4) / wide; for (int i = 0; i < b.Length; i += wide) { GUILayout.BeginHorizontal(); for (int k = i; k < Mathf.Min(b.Length, i + wide); k++) if (GUILayout.Button(b[k].n, b[k].on ? lit : btn, GUILayout.Width(w), GUILayout.Height(30))) later = b[k].go; GUILayout.EndHorizontal(); }
    }
    const float Wide = 430;
    void OnGUI()
    {
        if (hide || !Open && !Meter && !rec) return; Styles(); float k = Mathf.Min(Screen.height / 860f, Screen.width / 1300f), w = Screen.width / k; GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1)); GUI.depth = -10;
        if (Time.unscaledTime - meterAt > 0.5f) { meterAt = Time.unscaledTime; meterText = $"{Scaler.Fps:0} 帧  最慢 {Scaler.Worst:0} 毫秒" + (rec ? $"  记录中 {left:0} 秒" : ""); }
        GUI.Box(new Rect(w / 2 - 170, 6, 340, 24), meterText); if (!Open) return;
        var r = new Rect(w - Wide - 16, 40, Wide, 790); GUI.Box(r, "", box); GUILayout.BeginArea(new Rect(r.x + 14, r.y + 10, r.width - 28, r.height - 20));
        GUILayout.BeginHorizontal(); GUILayout.Label("GM 面板", head); GUILayout.FlexibleSpace(); if (GUILayout.Button("关闭 (G)", btn, GUILayout.Width(80), GUILayout.Height(26))) later = () => Show(false); GUILayout.EndHorizontal(); GUILayout.Space(6);
        GUILayout.BeginHorizontal(); for (int i = 0; i < Tabs.Length; i++) { int q = i; if (GUILayout.Button(Tabs[i], tab == i ? lit : btn, GUILayout.Height(32))) later = () => { tab = q; roll = Vector2.zero; GUIUtility.keyboardControl = 0; }; } GUILayout.EndHorizontal();
        roll = GUILayout.BeginScrollView(roll, false, false); if (tab == 0) Where(); else if (tab == 1) Garage(); else if (tab == 2) Sky(); else if (tab == 3) Self(); else Test(); GUILayout.EndScrollView(); GUILayout.EndArea();
        typing = GUIUtility.keyboardControl != 0; if (later != null) { var f = later; later = null; f(); GUIUtility.ExitGUI(); } // 画完再执行，免得按钮把正在画的列表改了
    }
}
