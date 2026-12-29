Shader "Hupiao/Sky"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" } Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"
            #include "Common.cginc"
            struct v2f { float4 pos : SV_POSITION; float3 d : TEXCOORD0; };
            v2f vert(float4 v : POSITION) { v2f o; o.pos = UnityObjectToClipPos(v); o.d = v.xyz; return o; }
            float4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.d); float h = saturate(d.y); float3 c = skyBase(d); float2 p = d.xz / (d.y + 0.12) * 1.1 + _Time.y * 0.003; float n = fbm(p), up = smoothstep(0, 0.12, d.y), k = smoothstep(lerp(0.46, 0.20, _Rain), lerp(0.78, 0.62, _Rain), n) * up;
                c += lerp(float3(0.085, 0.055, 0.065), 0.02, h) * smoothstep(0.42, 0.75, n) * up * (1 - _Day); float side = fbm(p + _SunDir.xz * 0.18); float3 cloud = lerp(float3(0.92, 0.93, 0.95), float3(0.55, 0.60, 0.68), saturate((side - n) * 3 + 0.45)); cloud = lerp(cloud, float3(0.40, 0.42, 0.45) * lerp(0.75, 1.2, n), _Rain); c = lerp(c, cloud, k * 0.85 * _Day); c += _Dusk * float3(0.75, 0.28, 0.14) * k * 0.7;
                float s = dot(d, _SunDir); c += float3(9, 7.4, 5.2) * smoothstep(0.99985, 0.99993, s) * _Day * (1 - _Rain) * (1 - k); return float4(c, 1);
            }
            ENDCG
        }
    }
}
