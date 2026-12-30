Shader "Hupiao/Shop"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "Common.cginc"
            sampler2D _Diners;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 c : COLOR; float3 w : TEXCOORD1; float3 n : TEXCOORD2; UNITY_FOG_COORDS(3) };
            v2f vert(appdata_full v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; o.c = v.color; o.w = mul(unity_ObjectToWorld, v.vertex).xyz; o.n = UnityObjectToWorldNormal(v.normal); UNITY_TRANSFER_FOG(o, o.pos); return o; }
            // 货架上的一格：同一种货连着摆几件，瓶、罐、盒、袋四种轮廓。返回颜色，far 越大越只剩平均色
            float3 goods(float2 q, float seed, float far)
            {
                float row = floor(q.y / 0.40), y = frac(q.y / 0.40) * 0.40, bay = floor(q.x / 0.95); float kind = floor(h21(float2(bay, row) + seed * 5.3) * 4);
                float w = kind < 1 ? 0.085 : kind < 2 ? 0.075 : kind < 3 ? 0.15 : 0.19, n = floor(q.x / w), x = (frac(q.x / w) - 0.5) * 2; float run = floor(n / (kind < 2 ? 5 : 3)); float2 id = float2(run + bay * 13, row) + seed * 9.1;
                float a = h21(id), b = h21(id + 3.7), e = h21(id + 8.9), top = kind < 1 ? 0.25 + 0.05 * a : kind < 2 ? 0.13 + 0.04 * a : kind < 3 ? 0.17 + 0.13 * a : 0.22 + 0.07 * a; float v = (y - 0.03) / top;
                float t = frac(a * 7.3); float3 hue = t < 0.24 ? float3(0.72, 0.10, 0.07) : t < 0.42 ? float3(0.85, 0.52, 0.10) : t < 0.58 ? float3(0.12, 0.38, 0.18) : t < 0.74 ? float3(0.10, 0.24, 0.52) : t < 0.88 ? float3(0.42, 0.24, 0.12) : float3(0.75, 0.45, 0.42); hue *= 0.75 + 0.5 * e; float3 base = lerp(lerp(hue, float3(0.86, 0.84, 0.78), step(0.55, b) * 0.85), hue * 0.35, step(0.85, b)); base = lerp(dot(base, 0.33), base, 0.72) * 0.62;
                float half_ = kind < 1 ? (v > 0.72 ? 0.34 : lerp(0.86, 0.34, smoothstep(0.55, 0.72, v))) : kind < 2 ? 0.9 : kind < 3 ? 0.95 : 0.93 - 0.10 * abs(v * 2 - 1) * abs(v * 2 - 1);
                float inside = step(abs(x), half_) * step(0, v) * step(v, 1), curve = kind < 2 ? sqrt(saturate(1 - x * x / (half_ * half_))) * 0.75 + 0.3 : kind < 3 ? 0.95 : 0.8 + 0.25 * vnoise(float2(x * 3 + n, v * 5));
                float band = step(0.22, v) * step(v, 0.55 + 0.15 * e); float3 label = lerp(float3(0.80, 0.78, 0.72), hue.zxy * 0.6, step(0.5, e)); float print = step(0.5, h21(floor(float2(x * 5, v * 14)) + id)) * step(abs(x), 0.62) * step(0.30, v) * step(v, 0.46);
                float3 c = lerp(base, label, band * 0.8); c = lerp(c, base * 0.35, print * 0.7); c = lerp(c, float3(0.7, 0.1, 0.07), step(0.9, v) * step(kind, 0.5)); c *= curve; c += (kind < 2 ? smoothstep(0.16, 0, abs(x + 0.35)) : 0) * 0.16;
                c *= step(0.07, h21(float2(n, row) + seed)) ; float3 back = 0.055; c = lerp(back, c * lerp(0.55, 1, smoothstep(0.40, 0.22, y)), inside * step(0.001, dot(c, 1)));
                c = lerp(c, lerp(back, base * 0.75, 0.62), far); float edge = step(y, 0.03); float tag = step(frac(q.x / 0.24), 0.45); c = lerp(c, lerp(0.42, lerp(float3(0.85, 0.83, 0.75), float3(0.85, 0.65, 0.10), step(0.7, h21(float2(floor(q.x / 0.24), row)))), tag * (1 - far)), edge);
                return c * lerp(1, 0.72, step(abs(frac(q.x / 0.95) - 0.5), 0.5) * step(0.482, abs(frac(q.x / 0.95) - 0.5)));
            }
            // 水果摊：一筐一筐堆起来的圆果子
            float3 fruit(float2 q, float seed, float far)
            {
                float2 g = float2(q.x / 0.62, q.y / 0.34), id = floor(g), f = frac(g); float a = h21(id + seed * 3); float3 col = a < 0.2 ? float3(0.75, 0.10, 0.05) : a < 0.4 ? float3(0.90, 0.38, 0.03) : a < 0.55 ? float3(0.80, 0.62, 0.08) : a < 0.75 ? float3(0.25, 0.45, 0.08) : a < 0.9 ? float3(0.32, 0.06, 0.20) : float3(0.80, 0.45, 0.35);
                float r = 0.055 + 0.03 * h21(id + 5); float2 p = q / (r * 1.8); p.x += 0.5 * fmod(abs(floor(p.y)), 2); float2 o = (frac(p) - 0.5) * 2; float d = dot(o, o); float3 c = col * (0.35 + 0.75 * sqrt(saturate(1 - d))) * (0.8 + 0.4 * h21(floor(p) + 2)) + smoothstep(0.12, 0, dot(o - float2(-0.3, 0.4), o - float2(-0.3, 0.4))) * 0.2; c = lerp(col * 0.12, c, step(d, 1)); c = lerp(c, col * 0.7, far);
                float heap = 0.80 - 0.35 * abs(f.x - 0.5); c = lerp(c, 0.05, step(heap, f.y)); return lerp(c, float3(0.30, 0.19, 0.09), max(step(f.y, 0.22), step(0.47, abs(f.x - 0.5))));
            }
            // 挂着的衣服
            float3 cloth(float2 q, float seed, float far)
            {
                float y = fmod(q.y, 1.08), row = floor(q.y / 1.08), n = floor(q.x / 0.075), x = frac(q.x / 0.075); float a = h21(float2(n, row) + seed), len = 0.62 + 0.25 * a; float3 hue = 0.5 + 0.5 * cos(6.2832 * (h21(float2(n, row) + 2.2) + float3(0, 0.33, 0.67))); float3 c = lerp(dot(hue, 0.33), hue, 0.35) * (0.10 + 0.5 * a) * (1 - far * 0.3) * lerp(0.45 + 0.75 * x, 0.8, far);
                c = lerp(0.10, c, step(0.98 - len, y) * step(y, 0.98)); return lerp(c, 0.5, step(abs(y - 1.0), 0.012));
            }
            float4 frag(v2f i) : SV_Target
            {
                float type = floor(i.c.a / 2), food = type == 1, W = (i.c.a - type * 2) * 12, H = 2.85, seed = i.c.r * 7 + i.c.g * 3; float3 n = normalize(i.n), V = normalize(i.w - _WorldSpaceCameraPos), right = normalize(cross(float3(0, 1, 0), n)); float3 d = float3(dot(V, right), V.y, max(0.06, -dot(V, n))), h;
                seed += floor(dot(i.w - right * i.uv.x, float3(0.31, 0, 0.47))) * 0.01; float deep = type == 3 ? 4 : 5; float3 side = room(i.uv, float3(W, H, deep), d, h); float2 q = side.x > 0.5 ? h.xy : float2(h.z, h.y); float far = saturate((distance(i.w, _WorldSpaceCameraPos) + h.z - 13) / 22);
                float3 wall = float3(0.36, 0.35, 0.32) * lerp(0.75, 1.1, saturate(h.y / 2.8)) * (0.92 + 0.16 * vnoise(q * 1.7 + seed)), c;
                float3 ceil_ = (0.34 + 1.5 * step(frac(h.z / 1.6), 0.10) * step(abs(h.x - W / 2), W * 0.32)); float2 fl = abs(frac(h.xz / 0.6) - 0.5); float3 floor_ = 0.20 * (1 - 0.35 * step(0.485, max(fl.x, fl.y)) * (1 - far)) + 0.07 * smoothstep(0.35, 0, abs(frac(h.z / 1.6) - 0.3));
                if (side.z > 0.5) c = h.y > 1.4 ? ceil_ : floor_;
                else if (type == 2) c = q.y < 1.7 ? fruit(q, seed, far) : wall;
                else if (type == 3) { float2 g = float2(frac(q.x / 0.62) * 0.62, q.y); float pic = step(0.06, g.x) * step(g.x, 0.56) * step(1.05, g.y) * step(g.y, 1.85); float a = h21(float2(floor(q.x / 0.62), side.x) + seed); float lines = step(0.4, frac(g.y / 0.09)) * step(g.y, 1.42) * step(g.x, 0.24 + 0.28 * h21(float2(floor(g.y / 0.09), a))) * (1 - far); c = lerp(wall * (q.y < 0.9 ? 0.6 : 1), lerp(float3(0.52, 0.51, 0.47), lerp(float3(0.12, 0.25, 0.45), float3(0.55, 0.16, 0.10), a), max(step(1.48, g.y), lines * 0.8)), pic); }
                else if (type == 4) c = q.y < 2.16 ? cloth(q, seed, far) : wall;
                else c = q.y < 2.03 ? goods(q, seed + side.y * 2, far) : wall * (0.85 + 0.15 * step(0.02, abs(q.y - 2.2)));
                // 饭店：白瓷砖墙、一排菜单灯箱、灶台和两排桌子
                float tile = max(step(frac(q.x / 0.3), 0.05), step(frac(q.y / 0.3), 0.05)) * (1 - far); float menu = step(1.75, q.y) * step(q.y, 2.45) * step(0.06, frac(q.x / 1.1)); float words = step(0.45, h21(floor(q / float2(0.07, 0.11)) + seed)) * step(0.35, frac(q.y / 0.11)) * step(0.2, frac(q.x / 1.1));
                float3 eat = side.z > 0.5 ? c : lerp(float3(0.62, 0.58, 0.50), 0.36, tile) * (q.y < 1.0 ? 0.45 : 0.8); eat = lerp(eat, lerp(float3(1.0, 0.72, 0.30), float3(0.45, 0.03, 0.02), words), menu * step(side.z, 0.5) * (side.x > 0.5 ? 1 : 0.25)); eat = lerp(eat, float3(0.36, 0.37, 0.38), step(q.y, 0.95) * step(side.z, 0.5) * step(0.5, side.x));
                float tz = 1.7, tt = tz / max(d.z, 0.06); float2 tp = i.uv + d.xy * tt; float in_ = step(0, tp.x) * step(tp.x, W) * step(0, tp.y); float table = step(0.68, tp.y) * step(tp.y, 0.76) * step(0.18, frac(tp.x / 1.5)), leg = step(tp.y, 0.68) * step(abs(frac(tp.x / 1.5) - 0.59), 0.03); eat = lerp(eat, float3(0.40, 0.20, 0.09), saturate(table + leg) * in_);
                // 两排桌子、凳子、碗，和坐着吃饭的人影
                for (int rw = 0; rw < 2; rw++)
                {
                    float z2 = rw == 0 ? 3.1 : 1.25; if (z2 > h.z) continue; float2 e2 = i.uv + d.xy * (z2 / max(d.z, 0.06)); if (e2.x < 0 || e2.x > W || e2.y < 0) continue; float cl = floor(e2.x / 1.5), x2 = frac(e2.x / 1.5) * 1.5 - 0.75, id2 = h21(float2(cl, rw * 7 + seed)); float3 top2 = lerp(float3(0.42, 0.24, 0.12), float3(0.55, 0.50, 0.42), step(0.6, id2));
                    if (abs(x2) < 0.50 && abs(e2.y - 0.73) < 0.025) eat = top2; else if (abs(abs(x2) - 0.44) < 0.022 && e2.y < 0.71) eat = 0.06; else if (abs(e2.y - 0.79) < 0.035 && abs(abs(x2) - 0.18) < 0.085 - (0.82 - e2.y) * 0.6) eat = 0.72; else if (abs(x2 - 0.02) < 0.028 && e2.y > 0.75 && e2.y < 0.92) eat = float3(0.5, 0.06, 0.04);
                    for (int sd = -1; sd <= 1; sd += 2) { float who = h21(float2(cl * 2 + sd, rw * 3 + seed + 1.7)); float2 b2 = float2(x2 - sd * 0.60, e2.y); if (abs(b2.x) < 0.15 && abs(b2.y - 0.44) < 0.025 || abs(abs(b2.x) - 0.12) < 0.014 && b2.y < 0.43) eat = float3(0.45, 0.07, 0.05); if (who < 0.55) { float2 sp = float2(b2.x * -sd / 1.3 + 0.5, b2.y / 1.4); if (sp.x > 0.01 && sp.x < 0.99 && sp.y < 0.99) { float4 man = tex2Dlod(_Diners, float4((floor(who * 9.09) % 5 + sp.x) / 5, sp.y, 0, far * 3)); if (man.a > 0.5) eat = man.rgb * (0.8 + 0.5 * frac(who * 31)); } } }
                } c = lerp(c, eat, food);
                // 别的店：靠一边的收银台，或者中间一排矮货架
                if (type != 1)
                {
                    float left = step(0.5, frac(seed * 3.3)), cx = left > 0.5 ? tp.x : W - tp.x; float desk = in_ * step(cx, W * 0.36) * step(tp.y, 0.98); float3 dc = tp.y > 0.93 ? float3(0.62, 0.60, 0.56) : type == 0 ? goods(float2(tp.x, tp.y * 0.86), seed + 4, far) * 0.8 : float3(0.22, 0.14, 0.08) * (0.9 + 0.1 * step(0.03, frac(tp.x / 0.5))); c = lerp(c, dc, desk);
                    float scr = in_ * step(abs(cx - W * 0.2), 0.19) * step(0.98, tp.y) * step(tp.y, 1.27); c = lerp(c, float3(0.03, 0.035, 0.04), scr);
                    float low = in_ * (type == 0 || type == 2) * step(W * 0.48, cx) * step(cx, W * 0.92) * step(tp.y, 1.18); if (low > 0.5) c = (type == 2 ? fruit(tp, seed + 6, far) : goods(tp, seed + 6, far)) * 1.05;
                }
                if (side.z < 0.5 && type != 1) c *= smoothstep(-0.25, 0.5, q.y) * lerp(0.7, 1, smoothstep(0, 0.6, side.x > 0.5 ? min(h.x, W - h.x) : deep - h.z));
                c *= i.c.rgb * lerp(1, 0.55, saturate(h.z / 5));
                float glass = smoothstep(0.05, 0.07, min(i.uv.x, W - i.uv.x)) * smoothstep(0.02, 0.05, min(i.uv.y, H - i.uv.y)) * smoothstep(0.02, 0.035, abs(i.uv.x - W * 0.62)) * smoothstep(0.02, 0.035, abs(i.uv.x - W * 0.36)); c = lerp(0.05, c * 0.92, glass);
                UNITY_APPLY_FOG(i.fogCoord, c); return float4(c, 1);
            }
            ENDCG
        }
    }
    Fallback "VertexLit"
}
