Shader "Hupiao/Hole"
{
    // 隧道口：在地面上挖个洞，后面画地面时跳过这块
    SubShader { Tags { "Queue"="Geometry+5" } Pass { ColorMask 0 ZWrite Off Cull Off Stencil { Ref 1 Comp Always Pass Replace }
        CGPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #include "UnityCG.cginc"
        float4 vert(float4 v : POSITION) : SV_POSITION { return UnityObjectToClipPos(v); } float4 frag() : SV_Target { return 0; }
        ENDCG } }
}
