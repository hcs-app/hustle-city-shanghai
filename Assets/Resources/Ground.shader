Shader "Hupiao/Ground"
{
    Properties { _Asph("", 2D) = "gray" {} _AsphN("", 2D) = "bump" {} _Pave("", 2D) = "gray" {} _Grass("", 2D) = "gray" {} }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+10" } Stencil { Ref 1 Comp NotEqual }
        CGPROGRAM
        #pragma surface surf Standard nolightmap
        #pragma target 3.5
        #include "Common.cginc"
        sampler2D _Asph, _AsphN, _Pave, _Grass, _Ground, _Refl, _FarWater;
        struct Input { float3 worldPos; float4 screenPos; };
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float2 p = IN.worldPos.xz, uv = (p - _CityRect.xy) / _CityRect.z; float4 m4 = tex2D(_Ground, uv); float3 m = m4.rgb; float inside = all(abs(uv - 0.5) < 0.498); if (any(abs(uv - 0.5) > 0.498)) m = float3(9, tex2Dlod(_FarWater, float4((p + 4500) / 9000, 0, 0)).r, 3); float3 V = _WorldSpaceCameraPos - IN.worldPos; float dist = length(V); V /= dist;
            float road = smoothstep(0.12, -0.12, m.r), curb = smoothstep(0.17, 0.11, abs(m.r - 0.08)), water = smoothstep(0.45, 0.55, m.g);
            float3 asph = tex2D(_Asph, p * 0.21).rgb * 0.62 * lerp(0.75, 1.1, fbm(p * 0.35)); float zone = saturate((m.r - 4.6) * 1.2); float2 slab = abs(frac(p / float2(0.9, 0.6) + float2(0.5 * fmod(floor(p.y / 0.6), 2), 0)) - 0.5); float joint = smoothstep(0.47, 0.495, max(slab.x, slab.y)) * saturate(1.3 - dist / 26);
            float3 pave = tex2D(_Pave, p * 0.33).rgb * lerp(0.27, 0.37, h21(floor(p / float2(0.9, 0.6)))) * float3(0.94, 0.96, 1.0) * (1 - 0.55 * joint) * lerp(0.72, 1.08, fbm(p * 0.55 + 9));
            // 离马路远的地方不是人行道砖，是旧水泥地，有伸缩缝
            float2 gq = p / float2(1.2, 0.8); gq.x += 0.5 * fmod(floor(gq.y), 2); float2 big = abs(frac(gq) - 0.5); float band = step(0.89, frac(p.y / 11.2)) + step(0.93, frac(p.x / 18)); float3 yard = tex2D(_Pave, p * 0.31).rgb * lerp(0.25, 0.34, h21(floor(gq))) * lerp(0.7, 1.08, fbm(p * 0.28)) * lerp(float3(1, 0.97, 0.92), float3(0.60, 0.60, 0.63), saturate(band)) * (1 - 0.5 * smoothstep(0.47, 0.49, max(big.x, big.y)) * saturate(1.2 - dist / 45)); pave = lerp(pave, yard, zone * inside);
            // 盲道：人行道中间一条黄砖，带凸条
            float blind = smoothstep(0.24, 0.21, abs(m.r - 2.55)) * inside * (1 - water) * smoothstep(0.5, 0.9, m.b); pave = lerp(pave, float3(0.33, 0.23, 0.055) * lerp(0.6, 1.05, fbm(p * 2.1)) * lerp(0.75, 1.1, smoothstep(0.2, 0.4, abs(frac((m.r - 2.55) * 14) - 0.5))), blind * 0.85);
            // 柏油：补过的方块、油渍、裂缝灌的沥青、靠边积的灰
            float2 pc = floor(p / float2(5.5, 3.2)); float2 pf = frac(p / float2(5.5, 3.2)); float patch = step(h21(pc + 4), 0.10) * step(0.12, pf.x) * step(pf.x, 0.9) * step(0.15, pf.y) * step(pf.y, 0.85); float crack = smoothstep(0.018, 0.004, abs(fbm(p * 0.42 + 21) - 0.52)) * smoothstep(0.45, 0.65, fbm(p * 0.09 + 3)) * saturate(1.5 - dist / 40); float oil = smoothstep(0.66, 0.80, fbm(p * 0.8 + 31)); float edge = smoothstep(-0.9, -0.05, m.r);
            asph *= lerp(1, 0.62, patch) * (1 - 0.6 * crack) * (1 - 0.35 * oil); asph = lerp(asph, float3(0.135, 0.125, 0.110) * lerp(0.7, 1.2, fbm(p * 4)), edge * 0.55); float3 alb = lerp(pave, asph, road); alb = lerp(alb, 0.12 * lerp(0.6, 1.1, fbm(p * 3)), curb * 0.75 * (1 - water)); alb *= lerp(0.45, 1, saturate(m.b / 2.2));
            // 草地和园里弯弯的石板路
            float path = smoothstep(0.030, 0.018, abs(vnoise(p * 0.028 + 5) - 0.5)); float grass = inside * smoothstep(0.4, 0.6, m4.a) * (1 - road) * (1 - water) * (1 - path) * smoothstep(0.3, 1.2, m.b); float blade = dot(tex2D(_Grass, p * 0.5).rgb, 0.3333) / 0.246; alb = lerp(alb, float3(0.058, 0.085, 0.029) * clamp(lerp(blade, blade * blade, 0.5), 0.25, 2.4) * lerp(0.7, 1.25, fbm(p * 0.5)), grass);
            float damp = max(_Wet, 1 - _Day); float pud = damp * smoothstep(lerp(0.50, 0.36, _Wet), lerp(0.66, 0.56, _Wet), fbm(p * lerp(0.23, 0.12, road) + 11)) * (1 - grass); float3 nt = UnpackNormal(tex2D(_AsphN, p * 0.21)); float2 nr = nt.xy * lerp(0.9, 0.05, pud);
            // 雨点打出的一圈圈涟漪
            if (_Rain > 0.02 && dist < 22) { float2 rp = 0; for (int q = 0; q < 2; q++) { float2 gp = p * (2.3 + q * 1.1) + q * 17, id = floor(gp), f = frac(gp) - 0.5; float ph = h21(id + q * 9), t = frac(_Time.y * 1.3 + ph); f -= (float2(h21(id + 3), h21(id + 8)) - 0.5) * 0.5; float l = length(f), ring = sin((l - t * 0.42) * 46) * smoothstep(0.07, 0, abs(l - t * 0.42)) * (1 - t); rp += f / (l + 0.02) * ring; } nr += rp * _Rain * lerp(0.25, 0.9, pud) * saturate(1.4 - dist / 16); }
            if (water > 0.5) { float t = _Time.y; nr = float2(vnoise(p * 0.22 + t * 0.5) - 0.5, vnoise(p * 0.22 + 40 - t * 0.4) - 0.5) * 0.9 + (float2(vnoise(p * 0.9 + t), vnoise(p * 0.9 + 9 - t)) - 0.5) * 0.5; nr *= saturate(1.2 - dist / 1500) * 0.7 + 0.25; }
            float2 s = IN.screenPos.xy / IN.screenPos.w; s += nr * float2(0.05, 0.12) * saturate(9 / dist + 0.22); float blur = water > 0.5 ? 0.035 : lerp(0.045, 0.005, pud); float3 R = 0;
            for (int k = -3; k <= 3; k++) R += min(tex2Dlod(_Refl, float4(s + float2((h21(p + k) - 0.5) * blur * 0.25, k * blur * 0.5), 0, 0)).rgb, 6); R /= 7;
            float F = 0.03 + 0.97 * pow(1 - saturate(V.y), 5); float kR = water > 0.5 ? F * 0.85 + 0.03 : F * lerp(0.42, 0.95, pud) + lerp(0.012, 0.05, pud); kR *= lerp(0.55, 1, max(road, pud)) * (1 - grass * 0.96);
            // 远处的陆地：不再像水一样反光，换成暗的街区和一串串路灯
            float land = 1 - water, away = smoothstep(120, 480, dist) * land; kR *= 1 - 0.94 * away; kR *= lerp(1, lerp(0.12, 1, damp), land); float2 g1 = p / float2(34, 210), g2 = p.yx / float2(38, 260); float2 c1 = floor(g1), c2 = floor(g2); float wide = 1 + dist / 260;
            float2 d1 = (frac(g1) - 0.5) * float2(34, 210), d2 = (frac(g2) - 0.5) * float2(38, 260); float spot = exp(-dot(d1, d1) / (5 * wide)) * step(0.35, h21(c1)) + exp(-dot(d2, d2) / (5 * wide)) * step(0.4, h21(c2 + 7));
            float3 town = float3(1, 0.62, 0.28) * spot * 0.55 + float3(0.020, 0.016, 0.018) * lerp(0.5, 1.5, vnoise(p * 0.012)); town *= (1 - inside) * land * saturate(dist / 300) * (1 - _Day);
            alb *= lerp(1, 0.55, pud) * lerp(1.25, 0.8, damp); alb = lerp(alb, lerp(float3(0.006, 0.010, 0.014), float3(0.060, 0.075, 0.062), _Day), water);
            o.Albedo = alb; o.Smoothness = 0.35; o.Emission = alb * lightAt(p) * (1 - water) + R * kR + town;
        }
        ENDCG
    }
    Fallback "VertexLit"
}
