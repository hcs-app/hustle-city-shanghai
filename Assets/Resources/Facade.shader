Shader "Hupiao/Facade"
{
    Properties { _Brick("", 2D) = "gray" {} _Plaster("", 2D) = "gray" {} _Concrete("", 2D) = "gray" {} }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard vertex:vert nolightmap
        #pragma target 3.5
        #include "Common.cginc"
        sampler2D _Brick, _Plaster, _Concrete;
        struct Input { float2 wall; float4 info; float3 worldPos; float3 wn; };
        void vert(inout appdata_full v, out Input o) { UNITY_INITIALIZE_OUTPUT(Input, o); o.wall = v.texcoord.xy; o.info = v.color; o.wn = UnityObjectToWorldNormal(v.normal); }
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float seed = IN.info.r, H = IN.info.g * 600, shop = IN.info.b; float3 n = normalize(IN.wn); float2 u = IN.wall;
            bool pal = IN.info.a < 0.75; bool tall = H > 42 && !pal, low = H < 14 && !pal; bool office = tall && frac(seed * 19.7) < (H > 110 ? 0.8 : 0.4); float2 cs = office ? float2(1.5, 3.9) : tall ? float2(3.3, 3.0) : float2(lerp(2.5, 3.5, frac(seed * 7.13)), 3.1); if (pal) cs = float2(3.2, 4.3);
            float2 c = floor(u / cs), f = (u / cs - c); float2 fw = fwidth(u / cs) + 1e-4; float far = saturate(max(fw.x, fw.y) * 1.6 - 0.25);
            float2 hsz = office ? float2(0.475, 0.36) : tall ? float2(0.31, 0.27) : float2(lerp(0.22, 0.34, frac(seed * 3.7)), lerp(0.27, 0.34, frac(seed * 5.1))); if (pal) hsz = float2(0.21, 0.335); float2 ctr = float2(0.5, tall ? 0.52 : 0.55), e = abs(f - ctr);
            float2 a = smoothstep(hsz + fw, hsz - fw, e), g = smoothstep(hsz - 0.028 + fw, hsz - 0.028 - fw, e); float win = a.x * a.y, pane = g.x * g.y; if (!office) pane *= smoothstep(0.008, 0.008 + fw.x * 1.5, abs(f.x - 0.5));
            if (pal && c.y < 0.5) { float2 q = (f - ctr) * cs; float ar = hsz.x * cs.x, yt = hsz.y * cs.y - ar; if (q.y > yt) { float l = length(float2(q.x, q.y - yt)), aw = fwidth(l) + 0.01; win *= smoothstep(ar + aw, ar - aw, l); pane *= smoothstep(ar - 0.09 + aw, ar - 0.09 - aw, l); } }
            float base = step(u.y, shop > 0.5 ? 4.3 : 0.6), top = step(H - (pal ? 2.6 : 0.9), u.y); win *= (1 - base) * (1 - top); pane *= win;
            float r = h21(c + seed * 91.7), r2 = h21(c * 1.7 + seed * 37.1), lit = step(r, 0.27);
            // 写字楼：一层里成片地亮，深夜大多已经关灯；住宅：零星几户，楼梯间一竖条常亮
            float bay = floor(u.x / 13.5), fl = h21(float2(bay, c.y) + seed * 53.1), busy = lerp(0.10, 0.34, frac(seed * 29.3)); if (office) lit = step(fl, busy) * step(r, 0.93); bool stair = tall && !office && fmod(abs(c.x), 9) == 4;
            float3 V = normalize(IN.worldPos - _WorldSpaceCameraPos), right = normalize(cross(float3(0, 1, 0), n)); float3 d = float3(dot(V, right), V.y, -dot(V, n)), hit; if (d.z < 0.05) d.z = 0.05;
            float3 side = room(f * cs, float3(cs, 3.4), d, hit); float3 warm = office ? lerp(float3(1.0, 0.93, 0.82), float3(0.82, 0.92, 1.0), frac(seed * 61.7)) : r2 < 0.62 ? float3(1.0, 0.66, 0.34) : r2 < 0.85 ? float3(1.0, 0.86, 0.66) : float3(0.68, 0.86, 1.0);
            float shade = dot(side, float3(0.75, 0.5, hit.y > 1.5 ? 1.25 : 0.32)) * (0.55 + 0.45 * saturate(1 - hit.z / 6)); shade *= side.x > 0.5 && frac(r2 * 13) < 0.6 && abs(hit.x - cs.x * 0.45) < 0.55 && hit.y < 1.9 ? 0.35 : 1;
            float curtain = step(frac(r * 57.3), 0.68) * step(abs(f.x - 0.5), 0.5); shade = lerp(shade, 0.5 + 0.12 * sin(f.x * cs.x * 34), curtain * step(frac(r2 * 31) * 0.5, abs(f.x - 0.5)));
            if (stair) { lit = 1; warm = float3(0.9, 0.95, 0.85); shade = 0.45; } float3 emit = warm * shade * lit * (office ? lerp(0.34, 0.46, fl / busy) : lerp(0.14, 0.52, frac(r * 311))) * pane;
            // 墙面
            float pick = frac(seed * 11.9); float3 t1 = pick < 0.4 ? tex2D(_Brick, u * 0.42).rgb : pick < 0.75 ? tex2D(_Plaster, u * 0.3).rgb : tex2D(_Concrete, u * 0.28).rgb;
            float3 tint = lerp(float3(0.75, 0.62, 0.52), float3(0.72, 0.74, 0.76), frac(seed * 23.3)); if (office) { t1 = lerp(0.05, 0.16, frac(seed * 77.1)); tint = lerp(float3(0.85, 0.95, 1.05), float3(1.05, 1, 0.92), frac(seed * 13.3)); } else if (tall) { t1 = lerp(t1, 0.42, 0.7); tint = pick < 0.35 ? float3(0.78, 0.66, 0.55) : pick < 0.7 ? float3(0.80, 0.78, 0.74) : float3(0.62, 0.42, 0.36); } float3 wall = t1 * tint * 1.05;
            if (pal) { float2 st = u / float2(1.3, 0.62); st.x += 0.5 * fmod(floor(st.y), 2); float2 sj = abs(frac(st) - 0.5); float jt = max(smoothstep(0.455, 0.49, sj.y), smoothstep(0.475, 0.495, sj.x)); float cv = lerp(0.8, 1.08, h21(floor(st) + seed * 9)); wall = tex2D(_Concrete, u * 0.28).rgb * (seed < 0.5 ? float3(0.86, 0.76, 0.60) : float3(0.80, 0.78, 0.73)) * cv * (1 - jt * (u.y < 5.2 ? 0.5 : 0.16)) * 1.15; }
            if (tall && !office) { float slab = step(frac(u.y / cs.y), 0.06); wall *= 1 + 0.5 * slab; wall *= fmod(abs(c.x), 3) == 1 ? 0.62 : 1; } if (office) wall *= 1 - 0.5 * step(frac(u.x / 6.0), 0.03);
            wall *= lerp(0.62, 1, saturate(u.y / 2.5)) * lerp(0.72, 1.05, fbm(u * float2(1.3, 0.22) + seed * 40)); if (!tall) { float band = step(frac(u.y / cs.y), 0.05); wall *= 1 + band * 0.35; }
            wall *= 1 - 0.55 * saturate(a.x * smoothstep(0.10, 0.0, abs(f.y - (ctr.y - hsz.y) + 0.05))) * (1 - win);
            float3 frame = lerp(wall * 1.25, 0.05, step(0.5, frac(seed * 17))); float3 alb = lerp(wall, frame, win); alb = lerp(alb, 0.015, pane);
            // 远处看不清单扇窗，用平均亮度；写字楼仍按楼层成片
            float area = 4 * hsz.x * hsz.y; float3 mean = office ? warm * 0.34 * area * step(fl, busy) : float3(1.0, 0.80, 0.55) * 0.27 * 0.20 * area * (stair ? 2.5 : 1); emit = lerp(emit, mean * (1 - top) * (1 - base), far); alb = lerp(alb, lerp(wall, 0.03, area * 0.8), far);
            if (H > 70 && frac(seed * 83.9) < 0.28 && H - u.y < 1.4) emit += (frac(seed * 41) < 0.5 ? float3(1, 0.62, 0.25) : float3(0.75, 0.85, 1)) * 0.55; if (tall) emit += alb * float3(0.10, 0.085, 0.10) * (0.6 + 0.4 * saturate(1 - u.y / 120));
            // 老楼的泛光：从底下和檐口往上打
            if (pal) emit += wall * float3(1, 0.66, 0.32) * (1 - win) * (0.95 * exp(-u.y / 7) + 0.75 * step(5.2, u.y) * exp(-(u.y - 5.2) / 8) + 0.8 * step(H - 2.4, u.y));
            // 白天看不出屋里的灯，玻璃映出天色；远处按整面墙的玻璃比例算
            emit *= 1 - 0.93 * _Day; float3 rd = reflect(V, n); float fr = 0.07 + 0.7 * pow(1 - saturate(dot(-V, n)), 4); emit += skyBase(float3(rd.x, abs(rd.y), rd.z)) * fr * area * (office ? 1.1 : 0.7) * far * (1 - top) * (1 - base) * max(_Day, _Dusk);
            o.Albedo = alb; o.Smoothness = lerp(0.12, 0.93, pane * (1 - far)); o.Metallic = 0; o.Emission = emit + alb * cityLight(IN.worldPos, n) * (1 - pane * 0.7);
        }
        ENDCG
    }
    Fallback "VertexLit"
}
