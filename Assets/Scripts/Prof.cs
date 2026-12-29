using System.Diagnostics;
/// 测卡顿用：记下这一帧每一步花了多久
public static class Prof
{
    public static bool On; static readonly Stopwatch w = Stopwatch.StartNew(); static readonly System.Text.StringBuilder s = new System.Text.StringBuilder();
    public static double Now => On ? w.Elapsed.TotalMilliseconds : 0;
    public static void End(string n, double t) { if (!On) return; double d = w.Elapsed.TotalMilliseconds - t; if (d > 2) s.Append(n).Append(d.ToString("0")).Append(' '); }
    public static string Take() { var r = s.ToString(); s.Clear(); return r; }
}
