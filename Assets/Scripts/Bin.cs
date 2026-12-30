using System.Collections.Generic;

/// 列表回收箱：搭街区要用几万个列表，用完收回来，下一块接着用。按容量分格放，装不下时换一个大一号的，也不留垃圾
public static class Bin<T>
{
    static readonly Stack<List<T>>[] box = new Stack<List<T>>[32];
    static int Log(int n) { int k = 0; while (n > 1) { n >>= 1; k++; } return k; }
    public static List<T> Get(int need = 0)
    {
        int k = 6; while (1 << k < need) k++;
        lock (box) for (int j = k; j < 32 && j < k + 3; j++) if (box[j] != null && box[j].Count > 0) return box[j].Pop();
        return new List<T>(1 << k);
    }
    public static void Put(List<T> l) { if (l == null || l.Capacity < 64) return; l.Clear(); int k = Log(l.Capacity); lock (box) (box[k] ??= new Stack<List<T>>()).Push(l); }
    /// 保证还能再放 n 个
    public static void Room(ref List<T> l, int n) { if (l.Capacity - l.Count >= n) return; var b = Get(System.Math.Max(l.Count + n, l.Capacity * 2)); b.AddRange(l); Put(l); l = b; }
}
