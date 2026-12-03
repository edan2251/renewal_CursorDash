Shader "CursorDash/LivingBackground"
{
 Properties {_Navy("Navy",Color)=(.010,.021,.070,1) _Teal("Teal",Color)=(.012,.210,.260,1) _Violet("Violet",Color)=(.200,.035,.280,1)
  [HideInInspector]_Clock("Sample clock",Float)=0 [HideInInspector]_FlowSpeed("Flow speed",Float)=.22 [HideInInspector]_Mix("Palette mix",Float)=.84 [HideInInspector]_Bend("Boundary bend",Float)=.30
  [HideInInspector]_HitColor("Hit",Float)=0 [HideInInspector]_HitDrift("Hit drift",Vector)=(0,0,0,0)
  [HideInInspector]_FlameNavy("Flame navy",Color)=(0,0,0,1) [HideInInspector]_FlameTeal("Flame teal",Color)=(0,0,0,1) [HideInInspector]_FlameViolet("Flame violet",Color)=(0,0,0,1)
  [HideInInspector]_Burn("Flame death burn (world xy, radius, on)",Vector)=(0,0,0,0)}
 SubShader {Tags {"Queue"="Background" "RenderType"="Opaque"} Cull Off ZWrite Off ZTest Always
  Pass { CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct V{float4 vertex:POSITION;};struct F{float4 vertex:SV_POSITION;float2 p:TEXCOORD0;float2 w:TEXCOORD1;};float _Clock,_FlowSpeed,_Mix,_Bend,_HitColor;float4 _HitDrift,_Navy,_Teal,_Violet,_FlameNavy,_FlameTeal,_FlameViolet,_Burn;
   F vert(V i){F o;o.vertex=UnityObjectToClipPos(i.vertex);o.p=i.vertex.xy;o.w=mul(unity_ObjectToWorld,i.vertex).xy;return o;}
   float3 Palette(float3 navy,float3 teal,float3 violet,float a,float b){float3 c=lerp(navy,teal,smoothstep(-.55,.95,a)*_Mix);return lerp(c,violet,smoothstep(-.45,.95,b)*_Mix*.88);}
   fixed4 frag(F i):SV_Target{
    float t=_Clock*_FlowSpeed;float2 p=i.p+_HitDrift.xy;
    float hit=saturate(_HitColor);
    float2 q=p+(_Bend+hit*.28)*float2(sin(p.y*.95+t*.39),cos(p.x*1.05-t*.27));
    float a=sin(q.x*1.35+q.y*.65+t*.73)+.42*sin(q.y*1.7-q.x*.58-t*.43);
    float b=cos(q.y*1.12-q.x*.76-t*.52)+.30*sin(q.x*2.0+q.y*1.15+t*.31);
    // A bounded palette redistribution, not a full-screen flash or unrelated hue jump.
    a+=hit*.65*sin(q.y*1.3+t*.31+.8);b-=hit*.55*cos(q.x*1.1-t*.23);
    float3 c=Palette(_Navy.rgb,_Teal.rgb,_Violet.rgb,a,b);
    if(_Burn.w>.5){
     // Flame death (D-096): a burnt-paper hole grows from the death point. Inside: the base (Cyberpunk) palette.
     // Outside: Flame, scorched brown just ahead of a thin orange burning line. Edge wobble matches FlameCombatMath.BurnEdge.
     float2 d=i.w-_Burn.xy;float ang=atan2(d.y,d.x);float edge=_Burn.z*(1+.07*sin(5*ang+1.3)+.04*sin(11*ang-.7));
     float s=length(d)-edge,aa=max(fwidth(s),.002);
     float3 flame=Palette(_FlameNavy.rgb,_FlameTeal.rgb,_FlameViolet.rgb,a,b);
     float scorch=(1-smoothstep(0,.32,s))*step(0,s);
     flame=lerp(flame,float3(.10,.045,.020),scorch*.85);
     c=lerp(flame,c,1-smoothstep(-aa,aa,s));
     float burnLine=(1-smoothstep(.0,.045+aa,abs(s-.02)))*step(.0001,_Burn.z);
     c=lerp(c,float3(1,.55,.18),burnLine);
    }
    c*=.82+.18*saturate(1-dot(p*.45,p*.45));return fixed4(c,1);
   }
  ENDCG }
 } Fallback Off
}
