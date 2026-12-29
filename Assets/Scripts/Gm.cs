using UnityEngine;

/// GM 面板（G 或 F1）：加钱、瞬移、换车、调时间、看帧率。只给自己测试用
public class Gm : MonoBehaviour
{
    public Game g; public static bool Open, Meter; float money, energy, clock, harm; int day, bike, car, model, home; Tune mod; bool kept; Vector2 roll;
    void Update() { if (g.bot != null) return; if (Input.GetKeyDown(KeyCode.G) || Input.GetKeyDown(KeyCode.F1)) { Open = !Open; if (Open && !kept) Keep(); Cursor.lockState = Open ? CursorLockMode.None : CursorLockMode.Locked; Cursor.visible = Open; } }
    void Keep() { var m = g.me; kept = true; (money, energy, clock, harm, day, bike, car, model, home) = (m.money, m.energy, m.clock, m.harm, m.day, m.bike, m.car, m.model, m.homeAt); mod = JsonUtility.FromJson<Tune>(JsonUtility.ToJson(m.mod)); }
    void Back() { var m = g.me; if (m.riding) { m.say("先下车再还原"); return; } (m.money, m.energy, m.clock, m.harm, m.day, m.bike, m.car, m.model, m.homeAt) = (money, energy, clock, harm, day, bike, car, model, home); m.mod = JsonUtility.FromJson<Tune>(JsonUtility.ToJson(mod)); m.looks++; m.say("已还原到第一次打开面板时"); }
    void Car(int k) { var m = g.me; if (m.riding) { m.say("先下车再换"); return; } m.model = k; m.car = 2; m.mod = new Tune(); m.harm = 0; m.looks++; m.carPos = g.city.RoadSpot(m.pos, out m.carYaw); m.say("车停在旁边路上了"); }
    void Row(string t, params (string n, System.Action go)[] b) { GUILayout.Label(t); GUILayout.BeginHorizontal(); for (int i = 0; i < b.Length; i++) { if (i > 0 && i % 4 == 0) { GUILayout.EndHorizontal(); GUILayout.BeginHorizontal(); } if (GUILayout.Button(b[i].n, GUILayout.Height(28))) b[i].go(); } GUILayout.EndHorizontal(); GUILayout.Space(5); }
    void OnGUI()
    {
        float k = Mathf.Min(Screen.height / 860f, Screen.width / 1300f), w = Screen.width / k; GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1)); GUI.depth = -10;
        if (Meter || Open) GUI.Box(new Rect(w / 2 - 170, 6, 340, 24), $"{Scaler.Fps:0} 帧  最慢 {Scaler.Worst:0} 毫秒  清晰度 {Scaler.Scale * 100:0}%");
        if (!Open) return; var m = g.me; var r = new Rect(w - 392, 40, 372, 780); GUI.color = new Color(1, 1, 1, 0.97f); GUI.Box(r, ""); GUI.Box(r, "GM 面板（G 关闭）"); GUILayout.BeginArea(new Rect(r.x + 14, r.y + 28, r.width - 28, r.height - 40)); roll = GUILayout.BeginScrollView(roll);
        Row("钱和状态", ("+1000", () => m.money += 1000), ("+10 万", () => m.money += 100000), ("+1000 万", () => m.money += 1e7f), ("体力满", () => m.energy = 100), ("甩掉巡逻", () => m.wanted = 0), ("修好车", () => { m.harm = 0; m.hotHarm = 0; m.looks++; }));
        Row("给我一辆车", ("二手车", () => Car(0)), ("江鸥轿车", () => Car(1)), ("江鸥 SUV", () => Car(2)), ("江鸥 R", () => Car(3)));
        var go = new (string, System.Action)[Life.Stops.Length]; for (int i = 0; i < go.Length; i++) { var s = Life.Stops[i]; go[i] = (s.n, () => { m.travel(new Vector2(s.x, s.z), s.n); }); } Row("瞬移", go);
        Row($"时间：第 {m.day} 天 {m.Clock}", ("+1 小时", () => m.clock = Mathf.Min(m.clock + 60, Life.Night - 5)), ("15:00", () => m.clock = 15 * 60), ("18:00", () => m.clock = 18 * 60), ("23:00", () => m.clock = 23 * 60));
        Row("天气", ("自动", () => { Weather.Hour = null; Weather.Pour = null; }), ("晴", () => Weather.Pour = 0), ("小雨", () => Weather.Pour = 0.5f), ("大雨", () => Weather.Pour = 1)); Row("只换天色，不动时间", ("下午", () => Weather.Hour = 15.5f), ("黄昏", () => Weather.Hour = 17.75f), ("夜晚", () => Weather.Hour = 21), ("跟时间走", () => Weather.Hour = null));
        Row("画面", (Meter ? "隐藏帧率" : "显示帧率", () => Meter = !Meter), (Eye.Eco ? "省电：开" : "省电：关", () => { g.Eco(!Eye.Eco); PlayerPrefs.SetInt("eco", Eye.Eco ? 1 : 0); }), (Scaler.Auto ? "清晰度自动" : "清晰度固定", () => Scaler.Auto = !Scaler.Auto), (g.idleStreet ? "车流：停" : "车流：动", () => g.idleStreet = !g.idleStreet));
        GUILayout.Label($"清晰度 {Scaler.Scale * 100:0}%"); float q = GUILayout.HorizontalSlider(Scaler.Scale, 0.4f, 1); if (Mathf.Abs(q - Scaler.Scale) > 0.005f) { Scaler.Scale = q; Scaler.Auto = false; } GUILayout.Space(10);
        Row("改乱了？", ("还原钱、车、时间", Back)); GUILayout.Label("面板里的改动会进存档，还原只管这次打开游戏之后的。"); GUILayout.EndScrollView(); GUILayout.EndArea();
    }
}
