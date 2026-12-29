Shader "Hupiao/Window"
{
    // 窗玻璃：后面是假房间，外面有反光。uv 米；顶点色 r 种子，g 亮不亮，b 宽/10，a 高/10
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
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 c : COLOR; float3 w : TEXCOORD1; float3 n : TEXCOORD2; UNITY_FOG_COORDS(3) };
            v2f vert(appdata_full v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; o.c = v.color; o.w = mul(unity_ObjectToWorld, v.vertex).xyz; o.n = UnityObjectToWorldNormal(v.normal); UNITY_TRANSFER_FOG(o, o.pos); return o; }
            float4 frag(v2f i) : SV_Target
            {
                float s = i.c.r; float2 S = i.c.ba * 10; S = float2(i.c.b, i.c.a) * 10; float3 n = normalize(i.n), V = normalize(i.w - _WorldSpaceCameraPos), right = normalize(cross(float3(0, 1, 0), n)), d = float3(dot(V, right), V.y, max(0.05, -dot(V, n))), hit;
                float3 rs = float3(3.4, 2.7, 3.6); float2 q = i.uv + float2((3.4 - S.x) / 2, 0.85); float3 side = room(q, rs, d, hit); float3 warm = frac(s * 7) < 0.6 ? float3(1, 0.70, 0.40) : frac(s * 7) < 0.85 ? float3(1, 0.86, 0.68) : float3(0.75, 0.88, 1);
                float3 wall = lerp(float3(0.80, 0.76, 0.68), float3(0.62, 0.72, 0.70), step(0.6, frac(s * 13))); float lamp = 1 / (1 + 0.5 * dot(hit - float3(1.7, 2.5, 1.8), hit - float3(1.7, 2.5, 1.8))); float3 c = wall * (0.35 + 1.1 * lamp);
                if (side.z > 0.5) c = hit.y > 1.4 ? wall * (0.7 + 3 * step(length(hit.xz - float2(1.7, 1.8)), 0.22)) : float3(0.30, 0.20, 0.12) * (0.3 + lamp); if (side.x > 0.5) { float2 p = hit.xy - float2(0.4 + frac(s * 31) * 1.2, 0); if (p.x > 0 && p.x < 1.3 && p.y < 2.0) c = float3(0.34, 0.22, 0.13) * (0.4 + lamp) * (abs(frac(p.x / 0.65) - 0.5) > 0.47 ? 0.4 : 1); if (abs(hit.x - 2.7) < 0.3 && abs(hit.y - 1.6) < 0.22) c = float3(0.25, 0.4, 0.5) * 0.7; }
                c *= warm * 0.62; float cl = frac(s * 57), edge = min(i.uv.x, S.x - i.uv.x); float fold = 0.75 + 0.25 * sin(i.uv.x * 38 + sin(i.uv.y * 2) * 1.2); float3 cur = lerp(float3(0.85, 0.72, 0.52), float3(0.45, 0.55, 0.60), step(0.5, frac(s * 91))) * fold * 0.30 * warm; if (cl < 0.55 && edge < S.x * (0.12 + cl * 0.65)) c = cur;
                c = lerp(float3(0.010, 0.012, 0.018) + cur * (0.03 + 0.7 * _Day), c * (1 - 0.6 * _Day), i.c.g); float3 R = reflect(V, n); float fr = 0.05 + 0.75 * pow(1 - saturate(dot(-V, n)), 4); c = c * (1 - fr) + UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0, R, 1).rgb * unity_SpecCube0_HDR.x * fr; c *= 1 - 0.25 * fbm(i.uv * 3 + s * 9);
                UNITY_APPLY_FOG(i.fogCoord, c); return float4(c, 1);
            }
            ENDCG
        }
    }
    Fallback "VertexLit"
}
