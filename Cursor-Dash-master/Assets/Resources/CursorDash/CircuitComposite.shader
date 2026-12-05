Shader "CursorDash/CircuitComposite"
{
 Properties {_MainTex("Circuit-only premultiplied union",2D)="black"{} [HideInInspector]_LocalUV("Editor board frame",Float)=0 [HideInInspector]_FlameLaserMask("Laser base and protected ink",2D)="black"{}}
 SubShader {Tags {"Queue"="Transparent" "RenderType"="Transparent"} Cull Off ZWrite Off ZTest LEqual
  Blend One OneMinusSrcAlpha
  Pass {CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"
   sampler2D _MainTex,_FlameLaserMask;float4 _MainTex_TexelSize;float _LocalUV,_FlameLaserStrength;
   struct F {float4 vertex:SV_POSITION;float4 screen:TEXCOORD0;float2 uv:TEXCOORD1;};
   F vert(appdata_base v){F o;o.vertex=UnityObjectToClipPos(v.vertex);o.screen=ComputeScreenPos(o.vertex);o.uv=v.texcoord.xy;return o;}
   fixed4 frag(F i):SV_Target{float2 uv=i.screen.xy/i.screen.w;
    #if UNITY_UV_STARTS_AT_TOP
    if(_MainTex_TexelSize.y<0)uv.y=1-uv.y;
    #endif
    uv=lerp(uv,i.uv,_LocalUV);
    fixed4 ink=tex2D(_MainTex,uv);
    if(_FlameLaserStrength>0 && ink.a>0){
     float2 mask=tex2D(_FlameLaserMask,uv).rg;
     if(mask.g==0){
      float opacity=max(ink.a,min(.30,ink.a*3.6));
      float4 teal=float4(float3(.32,.80,.81)*opacity,opacity);
      ink=lerp(ink,teal,mask.r*_FlameLaserStrength);
     }
    }
    return ink;
   }
  ENDCG}
 } Fallback Off
}
