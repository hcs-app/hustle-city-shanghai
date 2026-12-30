using System.Diagnostics;
/// 测卡顿用：记下这一帧每一步花了多久
public static class Prof
{
    public static bool On; static readonly Stopwatch w = Stopwatch.StartNew(); static readonly System.Text.StringBuilder s = new System.Text.StringBuilder();
    // 黑匣子：记下每帧走到哪一步的时间；另有一条后台线程一直在跳，它也停了就说明整个程序被按住
    static readonly (string n, double t)[] ring = new (string, double)[64]; static int at; static double beat; static double held;
    public static void Mark(string n) { ring[at++ & 63] = (n, Tick); }
    public static void Heart() { new System.Threading.Thread(() => { beat = Tick; while (true) { System.Threading.Thread.Sleep(10); double n = Tick, d = n - beat; beat = n; if (d > 40 && d > held) held = d; } }) { IsBackground = true, Name = "Heart" }.Start(); }
    /// 刚才这次停顿卡在哪两步之间
    public static string Why(double ms)
    {
        string a = "", b = ""; double most = 0, now = Tick; for (int k = at - 1; k > 0 && k > at - 60; k--) { var q = ring[k & 63]; if (now - q.t > ms + 60) break; var p = ring[(k - 1) & 63]; if (q.t - p.t > most) { most = q.t - p.t; a = p.n; b = q.n; } }
        double h = held; held = 0; return $"卡在 {a}→{b} {most:0} 毫秒，后台心跳最长断了 {h:0} 毫秒";
    }
    /// 一直走的钟，用来控制每帧干多久
    public static double Tick => w.Elapsed.TotalMilliseconds;
    public static double Now => On ? w.Elapsed.TotalMilliseconds : 0;
    public static void End(string n, double t) { if (!On) return; double d = w.Elapsed.TotalMilliseconds - t; if (d > 2) s.Append(n).Append(d.ToString("0")).Append(' '); }
    public static string Take() { var r = s.ToString(); s.Clear(); return r; }
}
