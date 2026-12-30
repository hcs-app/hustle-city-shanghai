Shader "Hupiao/CampusGlass"
{
    // 一扇窗一个面：窗洞往里凹、窗框、窗帘、屋里的家具和灯都在这里算
    Properties { _Wall("", Color) = (0.62,0.61,0.57,1) }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard vertex:vert nolightmap
        #pragma target 3.5
        #include "Common.cginc"
        half4 _Wall; struct Input { float3 worldPos; float3 wn; float4 a; float4 b; };
        // texcoord：离左下角几米、窗宽、窗高；texcoord1：凹多深、随机数、竖框间距、种类(1 大堂和店面 2 凹进去的阳台 3 玻璃幕墙)
        void vert(inout appdata_full v, out Input o) { UNITY_INITIALIZE_OUTPUT(Input, o); o.wn = UnityObjectToWorldNormal(v.normal); o.a = v.texcoord; o.b = v.texcoord1; }
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float3 n = normalize(IN.wn), V = normalize(IN.worldPos - _WorldSpaceCameraPos), R = normalize(cross(float3(0, 1, 0), n)); float2 q = IN.a.xy, sz = IN.a.zw; float dep = IN.b.x, seed = IN.b.y, pitch = IN.b.z; int kind = (int)(IN.b.w + 0.5); bool hall = kind == 1; float3 d = float3(dot(V, R), V.y, max(-dot(V, n), 0.06)), S = float3(dot(_SunDir, R), _SunDir.y, dot(_SunDir, n)); float dist = length(IN.worldPos - _WorldSpaceCameraPos);
            if (kind == 2 && q.y < 1.08) { float a = fwidth(q.x), near = saturate(0.06 / a), bar0 = lerp(0.28, step(abs(frac(q.x / 0.13) - 0.5), 0.09), near); if (q.y > 1.02 || h21(float2(floor(q.x / 0.13), floor(q.y * 400))) < bar0) { o.Albedo = _Wall.rgb * 0.8; o.Smoothness = 0.3; o.Emission = o.Albedo * cityLight(IN.worldPos, n); return; } }
            float2 p = q + d.xy / d.z * dep, out2 = max(-p, p - sz); float px = max(fwidth(q.x), fwidth(q.y));
            if (max(out2.x, out2.y) > 0)
            {
                // 窗洞的四个侧面：上沿最暗，窗台最亮
                float tx = d.x > 0 ? (sz.x - q.x) / d.x : q.x / max(-d.x, 1e-4), ty = d.y > 0 ? (sz.y - q.y) / d.y : q.y / max(-d.y, 1e-4); float in01 = saturate(min(tx, ty) * d.z / max(dep, 0.01)); float sh = ty < tx ? (d.y > 0 ? 0.34 : 0.95) : 0.62; o.Albedo = _Wall.rgb * sh * lerp(1, 0.72, in01); o.Smoothness = 0.12; o.Emission = o.Albedo * cityLight(IN.worldPos, n); return;
            }
            if (kind == 2) { float2 u = p / sz; float3 w = _Wall.rgb * lerp(0.42, 0.62, u.y < 0.5 ? 1 - u.y : 0.5); float dr = step(abs(p.x - sz.x * lerp(0.3, 0.7, seed)), 0.5) * step(p.y, 2.1); o.Albedo = lerp(w, float3(0.03, 0.035, 0.04), dr); o.Smoothness = lerp(0.1, 0.8, dr); o.Emission = o.Albedo * cityLight(IN.worldPos, n) * 0.5 + _Wall.rgb * float3(1, 0.88, 0.7) * 0.10 * (1 - _Day) * step(0.5, frac(seed * 7)); return; }
            // 太阳照不照得到这一点：窗洞上沿和侧边会挡
            float2 e = p + S.xy / max(S.z, 0.05) * dep; float sun = S.z > 0 && all(e > 0) && all(e < sz) ? 1 : 0;
            float edge = min(min(p.x, sz.x - p.x), min(p.y, sz.y - p.y)); if (pitch > 0) { float m = abs(frac(p.x / pitch + 0.5) - 0.5) * pitch; if (p.x > pitch * 0.5 && sz.x - p.x > pitch * 0.5) edge = min(edge, m + 0.022); } else if (sz.x > 1.5) edge = min(edge, abs(p.x - sz.x * 0.62) + 0.022); if (hall) edge = min(edge, abs(p.y - 2.35) + 0.02); float bar = smoothstep(0.05 + px, 0.05 - px * 0.5, edge);
            // 屋里：后墙、侧墙、天花板、地板
            float W = sz.x > 4.5 ? sz.x / max(1, round(sz.x / 4.2)) : sz.x + 1, cell = sz.x > 4.5 ? floor(p.x / W) : 0, sill = hall ? 0.05 : 0.85; float r = h21(float2(seed * 91.3 + cell * 3.7, seed * 17.1 + cell)), r2 = h21(float2(seed * 37.7 + cell, 5.3 + cell * 1.9)), r3 = h21(float2(seed * 13.9 + cell * 2.3, 8.1)); float3 room3 = float3(W, sill + sz.y + 0.5, hall ? 7 : 5.5), hit, side = room(float2(sz.x > 4.5 ? p.x - cell * W : p.x + 0.5, p.y + sill), room3, d, hit);
            float3 inside = side.x > 0.5 ? lerp(float3(0.56, 0.55, 0.52), float3(0.34, 0.42, 0.50), step(0.72, r2)) : side.y > 0.5 ? float3(0.46, 0.46, 0.44) : d.y > 0 ? float3(0.62, 0.62, 0.60) : float3(0.20, 0.19, 0.18); float back = saturate(hit.z / room3.z);
            if (side.x > 0.5) { float u = hit.x * 1.3 + r * 7; if (hit.y < 1.15 && hit.y > (frac(u) < 0.7 ? 0 : 2)) inside = float3(0.09, 0.09, 0.10) * (0.6 + h21(floor(float2(u, 1))) * 1.6); if (hit.y > 1.3 && hit.y < 2.1 && frac(u * 0.5 + 0.2) < 0.35) inside *= float3(0.45, 0.55, 0.7); }
            bool lit = hall || r < 0.34; float strip = side.z > 0.5 && d.y > 0 ? step(abs(frac(hit.x / 1.9) - 0.5), 0.05) * step(abs(frac(hit.z / 1.7) - 0.5), 0.34) : 0; float3 lamp = lerp(float3(1.0, 0.86, 0.68), float3(0.92, 0.97, 1.0), r2); float day = lerp(0.004, 0.20, _Day) * (1 - 0.72 * back); bool lamps = lit || _Day > 0.5 && r < 0.72;
            float3 glow = inside * (day + (lamps ? lamp * lerp(0.42, 0.11, _Day) : 0)) + (lamps ? strip * lamp * lerp(1.3, 0.75, _Day) : 0); 
            // 卷帘：有的放一半，有的拉到底
            float drop = hall ? 0 : r3 < 0.30 ? lerp(0.15, 0.95, frac(r3 * 23.7)) : 0; float blind = step(sz.y * (1 - drop), p.y) * step(0.001, drop); float3 cloth = float3(0.52, 0.50, 0.45) * lerp(0.92, 1, step(0.5, frac(p.y * 9)));
            float3 rd = reflect(V, n); rd.xz += (float2(r, r2) - 0.5) * 0.03; float fr = 0.07 + 0.72 * pow(1 - saturate(dot(-V, n)), 4.2); float3 up = float3(rd.x, abs(rd.y), rd.z), sky = skyBase(normalize(up)); float ang = atan2(rd.x, rd.z), line2 = 0.03 + 0.13 * vnoise(float2(ang * 11, 3)) + 0.07 * vnoise(float2(ang * 37, 9)); sky *= lerp(1, float3(0.26, 0.28, 0.25), smoothstep(line2 + 0.02, line2 - 0.02, rd.y)); 
            float3 emit = lerp(glow, cloth * (day * 0.6 + (lit ? lamp * 0.20 * (1 - _Day * 0.8) : 0)), blind) * (1 - fr) + sky * fr; float3 alb = lerp(0.012, cloth * 0.45 * (0.35 + 0.65 * sun), blind);
            if (kind == 3) { float2 pin = q + d.xy / d.z * 0.7; float band = max(step(p.y, 0.95), step(sz.y - 0.75, p.y)); float tri = abs(frac(pin.x / 7 + seed) * 2 - 1), h = pin.y / sz.y; float brace = smoothstep(0.045, 0.03, abs(h - tri)) * step(0, pin.x) * step(pin.x, sz.x); emit = lerp(emit, float3(0.60, 0.62, 0.62) * (0.30 * _Day + 0.08) * (1 - fr) + sky * fr, brace * 0.8); alb = lerp(alb, float3(0.20, 0.32, 0.38), band); emit = lerp(emit, sky * fr * 0.8, band); }
            o.Albedo = lerp(alb, float3(0.030, 0.032, 0.036) * (0.5 + 0.5 * sun), bar); o.Emission = emit * (1 - bar) + o.Albedo * cityLight(IN.worldPos, n) * 0.6; o.Smoothness = lerp(lerp(0.93, 0.55, blind), 0.45, bar); o.Metallic = 0;
        }
        ENDCG
    }
    Fallback "VertexLit"
}
