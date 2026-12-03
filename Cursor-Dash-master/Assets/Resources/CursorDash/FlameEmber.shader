Shader "CursorDash/FlameEmber"
{
 // Flame shards: flat alpha-blended dot, or a square when _Square is 1 (blast shards), no glow, no texture asset.
 SubShader {Tags {"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"} Cull Off ZWrite Off ZTest Always
  Blend SrcAlpha OneMinusSrcAlpha
  Pass {CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct V {float4 vertex:POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;};
   struct F {float4 vertex:SV_POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;};
   float _Square;
   F vert(V i){F o;o.vertex=UnityObjectToClipPos(i.vertex);o.color=i.color;o.uv=i.uv;return o;}
   fixed4 frag(F i):SV_Target{
    float2 d=i.uv*2-1;float r=_Square>.5?max(abs(d.x),abs(d.y)):length(d),aa=max(fwidth(r),.02);
    return fixed4(i.color.rgb,(1-smoothstep(1-aa*1.5,1,r))*i.color.a); // Solid shape with a one-pixel soft edge.
   }
  ENDCG}
 } Fallback Off
}
