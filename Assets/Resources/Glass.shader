Shader "Hupiao/Glass"
{
    // 透明玻璃：能看进去，斜着看反光变强
    Properties { _Tint("", Color) = (0.02,0.03,0.03,0.15) }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" } Blend One OneMinusSrcAlpha ZWrite Off Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"
            float4 _Tint; struct v2f { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; };
            v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.w = mul(unity_ObjectToWorld, v.vertex).xyz; o.n = UnityObjectToWorldNormal(v.normal); return o; }
            float4 frag(v2f i) : SV_Target { float3 V = normalize(i.w - _WorldSpaceCameraPos), n = normalize(i.n); if (dot(V, n) > 0) n = -n; float fr = 0.04 + 0.80 * pow(1 - saturate(dot(-V, n)), 4.5); float3 r = UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0, reflect(V, n), 0.5).rgb * unity_SpecCube0_HDR.x; float a = saturate(_Tint.a + fr); return float4(_Tint.rgb * _Tint.a + r * fr, a); }
            ENDCG
        }
    }
}
