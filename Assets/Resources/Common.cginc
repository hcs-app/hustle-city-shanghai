// 全城灯光烤在一张俯视图里：路灯、店铺、招牌的光都从这里取，所有材质共用
sampler2D _CityLight; float4 _CityRect; // 左下角 xz，边长
float3 lightAt(float2 p) { float3 l = tex2Dlod(_CityLight, float4((p - _CityRect.xy) / _CityRect.z, 0, 0)).rgb; return l / (1 + 0.28 * max(l.r, max(l.g, l.b))) + float3(0.030, 0.034, 0.050); }
float3 cityLight(float3 p, float3 n) { float3 a = lightAt(p.xz + n.xz * 0.6), b = lightAt(p.xz + n.xz * 3.2); float up = 0.62 + 0.38 * n.y; return lerp(a, b, 0.6 * length(n.xz)) * up * saturate(1.12 - p.y / 11) * saturate(1.12 - p.y / 11); }
float h21(float2 p) { p = frac(p * float2(123.34, 345.45)); p += dot(p, p + 34.345); return frac(p.x * p.y); }
float vnoise(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(h21(i), h21(i + float2(1, 0)), f.x), lerp(h21(i + float2(0, 1)), h21(i + 1), f.x), f.y); }
float fbm(float2 p) { return vnoise(p) * 0.5 + vnoise(p * 2.03 + 7) * 0.27 + vnoise(p * 4.1 + 3) * 0.15 + vnoise(p * 8.3) * 0.08; }
// 假室内：从窗口往里看到的后墙、侧墙、天花板。q 窗内位置(米)，s 房间尺寸，d 视线方向(墙面坐标)
float3 room(float2 q, float3 s, float3 d, out float3 hit) { float3 inv = 1 / (abs(d) + 1e-4); float tx = (d.x > 0 ? s.x - q.x : q.x) * inv.x, ty = (d.y > 0 ? s.y - q.y : q.y) * inv.y, tz = s.z * inv.z, t = min(tx, min(ty, tz)); hit = float3(q, 0) + d * t; return t == tz ? float3(1, 0, 0) : t == tx ? float3(0, 1, 0) : float3(0, 0, 1); }
