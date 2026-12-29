Shader "Hupiao/Text"
{
    Properties { _MainTex("", 2D) = "white" {} _Boost("", Float) = 1 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" } Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Back Offset -1, -1
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            sampler2D _MainTex; float _Boost; struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 c : COLOR; UNITY_FOG_COORDS(1) };
            v2f vert(appdata_full v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; o.c = v.color; UNITY_TRANSFER_FOG(o, o.pos); return o; }
            float4 frag(v2f i) : SV_Target { float4 c = float4(i.c.rgb * _Boost, tex2D(_MainTex, i.uv).a * i.c.a); UNITY_APPLY_FOG(i.fogCoord, c); return c; }
            ENDCG
        }
    }
}
