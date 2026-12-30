using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;

/// 后台搭街区：计算都在自己的线程里跑；必须由主线程做的（造物体、传网格和贴图）排队，主线程每帧处理一小会儿
public class Yard
{
    class Stop : Exception { }
    [ThreadStatic] static Yard mine; readonly Queue<(Action a, string tag, bool wait)> jobs = new Queue<(Action, string, bool)>(); readonly Thread th; volatile bool dead, done; volatile string at = ""; public Exception Fault; public string Slow = ""; public int Jobs; public readonly Dictionary<string, long> Bytes = new Dictionary<string, long>(); public double Spent;
    public Yard(IEnumerator<string> steps)
    {
        th = new Thread(() => { mine = this; try { long b0 = GC.GetTotalMemory(false); while (!dead && steps.MoveNext()) { at = steps.Current; if (Prof.On) { long b1 = GC.GetTotalMemory(false); Bytes.TryGetValue(at, out long q); Bytes[at] = q + Math.Max(0, b1 - b0); b0 = b1; } } } catch (Stop) { } catch (Exception e) { Fault = e; } finally { mine = null; lock (jobs) { done = true; Monitor.PulseAll(jobs); } } }, 8 << 20) { IsBackground = true, Priority = System.Threading.ThreadPriority.BelowNormal, Name = "Yard" }; th.Start();
    }
    /// 主线程上直接做；后台线程上排队，不等结果
    public static void Do(Action a) { var c = mine; if (c == null) { a(); return; } lock (c.jobs) { if (c.dead) throw new Stop(); c.jobs.Enqueue((a, c.at, false)); Monitor.PulseAll(c.jobs); } }
    /// 要等它做完才能往下走的
    public static void Wait(Action a)
    {
        var c = mine; if (c == null) { a(); return; } bool ok = false; Exception err = null;
        lock (c.jobs) { if (c.dead) throw new Stop(); c.jobs.Enqueue((() => { try { a(); } catch (Exception e) { err = e; } lock (c.jobs) { ok = true; Monitor.PulseAll(c.jobs); } }, c.at, true)); Monitor.PulseAll(c.jobs); while (!ok && !c.dead) Monitor.Wait(c.jobs); }
        if (!ok) throw new Stop(); if (err != null) throw new Exception("主线程那一步出错", err);
    }
    public static T Get<T>(Func<T> f) { if (mine == null) return f(); T r = default; Wait(() => r = f()); return r; }
    /// 主线程每帧叫一次，最多干 ms 毫秒；全部搭完返回 true
    public bool Pump(double ms)
    {
        double t0 = Prof.Tick; bool idle = false, last = false;
        try
        {
            while (true)
            {
                (Action a, string tag, bool wait) j;
                lock (jobs)
                {
                    if (jobs.Count == 0) { if (done) return true; if (!last || idle || Prof.Tick - t0 > ms - 1) return false; idle = true; Monitor.Wait(jobs, 1); continue; }
                    j = jobs.Dequeue();
                }
                double t = Prof.Tick; try { j.a(); } catch (Exception e) { Debug.LogException(e); } t = Prof.Tick - t; if (t > 6) Slow += $"{j.tag}{t:0} "; Jobs++; last = j.wait; idle = false; if (Prof.Tick - t0 >= ms) return false;
            }
        }
        finally { Spent += Prof.Tick - t0; }
    }
    /// 来不及了：主线程陪着做完
    public void Finish() { while (!Pump(50)) lock (jobs) if (jobs.Count == 0 && !done) Monitor.Wait(jobs, 2); }
    /// 不要了：叫停，等它真的停下
    public void Kill() { lock (jobs) { dead = true; jobs.Clear(); Monitor.PulseAll(jobs); } th.Join(); }
}
