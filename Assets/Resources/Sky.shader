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
                float3 d = normalize(i.d); float h = saturate(d.y); float3 c = lerp(float3(0.115, 0.080, 0.098), float3(0.020, 0.024, 0.052), smoothstep(0, 0.42, h)); c = lerp(c, float3(0.008, 0.010, 0.026), smoothstep(0.3, 1, h)); c += float3(0.10, 0.045, 0.06) * pow(saturate(d.x), 3) * (1 - smoothstep(0, 0.35, h));
                float2 p = d.xz / (d.y + 0.12) * 1.1 + _Time.y * 0.003; float n = fbm(p); c += lerp(float3(0.085, 0.055, 0.065), 0.02, h) * smoothstep(0.42, 0.75, n) * smoothstep(0, 0.12, d.y); return float4(c, 1);
            }
            ENDCG
        }
    }
}
