using System.IO;
using UnityEngine;

/// 只量切块要多久，不搭景、不渲染
public static class CutTest
{
    public static void Run()
    {
        var a = new Atlas(File.ReadAllBytes("Assets/Resources/shanghai.bytes")); World.Real = true;
        foreach (var q in new[] { ("热身", 60f, -48f), ("外滩后街", 60f, -48f), ("静安寺", -3894f, -1198f), ("川沙", 20390f, -4935f), ("老城厢", 250f, -1300f), ("新村", -3000f, 5000f), ("陆家嘴", 1766f, 223f) })
        { var w = System.Diagnostics.Stopwatch.StartNew(); var b = a.Cut(new Vector2(q.Item2 - 10, q.Item3 - 20)); long t = w.ElapsedMilliseconds; w.Restart(); var c = new City(b, Vector2.zero, Vector2.zero); Debug.Log($"TEST {q.Item1} 取数据{t} 建格子{w.ElapsedMilliseconds} 楼{c.houses.Count}"); }
        UnityEditor.EditorApplication.Exit(0);
    }
}
