using System;
using System.Collections;
using System.IO;
using UnityEngine;

/// 检查用：样板街固定机位拍照。-shot 文件夹 -scene [-plain]
public class StreetShots : MonoBehaviour
{
    public Game g;
    /// 绝对坐标：站在哪、看向哪、眼睛多高
    static readonly (string n, float x, float z, float tx, float tz, float y)[] Spots = { ("bund-walk", 20, -64, 200, 5, 1.7f), ("bund-back", 160, -10, -20, -79, 1.7f), ("bund-high", 60, -48, 240, 21, 9), ("wukang-walk", -4560, -2905, -4660, -3110, 1.7f), ("wukang-high", -4600, -2985, -4700, -3190, 7), ("wukang-corner", -4806, -3372, -4745, -3305, 1.7f) };
    IEnumerator Start()
    {
        var a = Environment.GetCommandLineArgs(); string dir = a[Array.IndexOf(a, "-shot") + 1], tag = World.Plain ? "before-" : "after-"; yield return new WaitForSeconds(3);
        g.me.travel(new Vector2(60, -48), "样板街"); yield return new WaitForSeconds(4);
        string at = "bund"; foreach (float hour in new[] { 14f, 17.6f, 20f }) { Weather.Hour = hour; foreach (var s in Spots) { if (!s.n.StartsWith(at)) { at = s.n.Split('-')[0]; g.free = false; g.me.travel(at == "bund" ? new Vector2(60, -48) : new Vector2(-4650, -3080), at); yield return new WaitForSeconds(4); } g.free = true; var o = g.city.org; g.cam.transform.position = new Vector3(s.x - o.x, s.y, s.z - o.y); g.cam.transform.LookAt(new Vector3(s.tx - o.x, s.y + 2.5f, s.tz - o.y)); g.cam.fieldOfView = 60; yield return new WaitForSeconds(0.8f); ScreenCapture.CaptureScreenshot(Path.Combine(dir, tag + s.n + "-" + (int)hour + ".png")); yield return new WaitForSeconds(0.4f); } }
        Debug.Log("SHOT 完"); Application.Quit();
    }
}
