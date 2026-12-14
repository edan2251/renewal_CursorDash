Shader "CursorDash/FeverWorld"
{
 Properties {_MainTex("Composed board",2D)="black"{} _ElementsTex("Actual element alpha",2D)="black"{} _CircuitTex("Preserved circuit",2D)="black"{} _DotTex("Existing dotted ring",2D)="black"{}
  [HideInInspector]_FlameCoreColor("Flame core",Vector)=(.93,.44,.26,1)
  [HideInInspector]_FlameCoreHot("Hot core",Vector)=(1,.58,.36,1)}
 SubShader {Cull Off ZWrite Off ZTest Always
  Pass {CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"
   #include "FeverFlow.cginc"
   #include "WorldImpact.cginc"
   sampler2D _MainTex,_ElementsTex,_CircuitTex,_DotTex,_DynamicCircuits;
   float4 _FeverCenterAspect,_FeverFlow,_Pulses[6],_CircuitImage,_CircuitSprite,_DotU,_DotV,_DotRect,_CoreTint;
   float _CoreRadius,_CoreVisible,_Level,_Press,_HasElements,_CircuitVisible,_DotVisible,_Light,_Warp,_FlowClock,_VisualBodyScale,_BonusGain,_DynamicCircuitVisible;
   // Flame prototype (option C): a flat segmented heat ring inside the black core, same thickness/gap as the outer gauge;
   // the overheated nexus is flat (dark core, red HP level, red rim) and two equal-weight squares erupt around it.
   float4 _NexusFx; // xy nexus tremble (core radii), z core scale - 1, w heat glow (ring and Flame core). Zero = neutral.
   float _Heat,_HeatPulse,_HeatFlame;float4 _HeatSparks[6],_HeatRing,_Squares,_SquareShape; // _Clock comes from WorldImpact.cginc.
   float4 _LaserRail; // Recoil in core radii, charged edges / 4, released fraction, warning flash.
   float4 _FlameEmission;
   float4 _FlameMotion; // Laser squeeze, cross release heat.
   float4 _FlameCoreColor,_FlameCoreHot;
   // x/y of the three points on a face, with mode in X.w and opacity in Y.w. Centers follow the four face normals.
   float4 _CrossX,_CrossY,_CrossCenters,_CrossStroke,_CrossNearLag,_CrossFarLag;
   static const float3 FlameRed=float3(.86,.18,.11);
   // One heat ramp in the background's own hue: the nexus is the hottest (light coral), square A mid red, square B deep red.
   // They separate by brightness, not by foreign hues, so they sit in the dark-red board instead of on top of it.
   static const float3 SquareA=float3(.66,.17,.10),SquareB=float3(.42,.08,.06);
   static const float3 Scorch=float3(.42,.16,.08),BurnEdge=float3(.95,.42,.16);
   float band(float d,float halfWidth,float aa){return 1-smoothstep(halfWidth-aa,halfWidth+aa,abs(d));}
   float squareLine(float2 p,float angle,float halfSize,float halfWidth,float aa){
    float c=cos(angle),s=sin(angle);float2 q=float2(c*p.x+s*p.y,-s*p.x+c*p.y);
    return band(max(abs(q.x),abs(q.y))-halfSize,halfWidth,aa); // Flat stroke: fixed width, no glow halo.
   }
   float elbowCoverage(float2 p,float2 bend,float2 ends,float2 firstNormal,float2 secondNormal,float width,float aa){
    float2 d=p-bend;
    float side=max(dot(d,firstNormal),dot(d,secondNormal));
    float cap=max(ends.x-p.y,p.y-ends.y);
    return 1-smoothstep(-aa,aa,max(abs(side)-width,cap));
   }
   float crossPieces(float2 p,float angle,float halfSize,float width,float aa){
    halfSize=max(halfSize,.00001);width/=halfSize;aa/=halfSize;
    float2 n=float2(cos(angle),sin(angle)),q=float2(dot(p,n),dot(p,float2(n.y,-n.x)))/halfSize;
    float2 a=float2(_CrossX.x,_CrossY.x),b=float2(_CrossX.y,_CrossY.y),c=float2(_CrossX.z,_CrossY.z);
    float2 ab=b-a,bc=c-b,ends=float2(a.y,c.y);
    float2 firstNormal=float2(ab.y,-ab.x)*rsqrt(max(dot(ab,ab),1e-8));
    float2 secondNormal=float2(bc.y,-bc.x)*rsqrt(max(dot(bc,bc),1e-8));
    float bodyWidth=width*_CrossStroke.x,pad=2*bodyWidth+aa,ink=0;
    [unroll]for(int i=0;i<4;i++){
     float2 local=q-float2(_CrossCenters[i],0);
     float nearLag=_CrossNearLag[i],farLag=_CrossFarLag[i];
     if(local.x>min(a.x,c.x)-farLag-pad && local.x<b.x+pad && abs(local.y)<c.y+aa){
      float cover=elbowCoverage(local,b,ends,firstNormal,secondNormal,bodyWidth,aa);
      if(nearLag>0){
       float ratio=_CrossStroke.y;
       float echo=elbowCoverage(local+float2(nearLag,0),b*ratio,ends*ratio,firstNormal,secondNormal,bodyWidth*.78,aa);
       cover=max(cover,.32*echo*smoothstep(0,width,nearLag));
      }
      if(farLag>0){
       float ratio=_CrossStroke.z;
       float echo=elbowCoverage(local+float2(farLag,0),b*ratio,ends*ratio,firstNormal,secondNormal,bodyWidth*.62,aa);
       cover=max(cover,.14*echo*smoothstep(0,width,farLag));
      }
      ink=max(ink,cover);
     }
     q=float2(q.y,-q.x);
    }
    return ink*_CrossY.w;
   }
   float circuit(float2 uv){
    float2 local=(uv-_CircuitImage.xy)/max(.0001,_CircuitImage.zw);float inside=step(0,local.x)*step(local.x,1)*step(0,local.y)*step(local.y,1);
    float4 c=tex2D(_CircuitTex,_CircuitSprite.xy+saturate(local)*_CircuitSprite.zw);return saturate(max(max(c.r,c.g),c.b)*c.a*2*_CircuitVisible*inside);
   }
   float dotRing(float2 uv){
    float2 d=uv-_DotU.xy,u=_DotU.zw,v=_DotV.xy;float det=u.x*v.y-u.y*v.x;if(abs(det)<1e-10)return 0;
    float2 local=float2(d.x*v.y-d.y*v.x,u.x*d.y-u.y*d.x)/det;float inside=step(0,local.x)*step(local.x,1)*step(0,local.y)*step(local.y,1);
    float bodyDistance=length((uv-_FeverCenterAspect.xy)*_FeverCenterAspect.zw)-_CoreRadius;
    return tex2D(_DotTex,_DotRect.xy+saturate(local)*_DotRect.zw).a*inside*_DotVisible*smoothstep(-.001,.001,bodyDistance);
   }
   fixed4 frag(v2f_img i):SV_Target{
    float2 sampleUV=clamp(i.uv+CDFContactOffset(i.uv,_FeverCenterAspect,_FeverFlow),.001,.999);
    float3 impact=CDWorldResponse(sampleUV);float2 boardUV=clamp(sampleUV+impact.xy,.001,.999);
    float2 aspect=_FeverCenterAspect.zw,p=(boardUV-_FeverCenterAspect.xy)*aspect;float mono=CDFMask(i.uv,_FeverCenterAspect,_FeverFlow);
    float inkPulse=0;
    [unroll]for(int j=0;j<6;j++)if(_Pulses[j].w>0){float2 d=(i.uv-_Pulses[j].xy)*aspect;float r=length(d),age=_Pulses[j].z;float pressure=exp(-r*r/.00028)*pow(1-age,3);inkPulse=max(inkPulse,pressure*.10);}
    fixed4 source=tex2D(_MainTex,sampleUV); // Same bounded local displacement as the actual foreground head.
    // The nexus (core, heat ring, squares) is drawn around a trembling center; burn and exit fields keep the steady one.
    float2 pn=p-_NexusFx.xy*_CoreRadius;
    float radius=max(.001,_CoreRadius*_VisualBodyScale*(1+_NexusFx.z)),r=length(pn),aa=max(fwidth(r),.0001);float3 color=source.rgb;
    if(_FeverFlow.x>.5){
    float4 elementSample=tex2D(_ElementsTex,boardUV);float element=elementSample.a*_HasElements;
    float3 whiteWorld=lerp(float3(1,1,1),float3(.80,.82,.84),_FeverFlow.x>=3?0:circuit(i.uv)); // PNG comparison stays static; no legacy circuit intake on exit.
    if(_DynamicCircuitVisible>.5){float4 circuitUnion=tex2D(_DynamicCircuits,boardUV);whiteWorld=whiteWorld*(1-circuitUnion.a)+circuitUnion.rgb;}
    // Elements are black ink, except red-dominant ink (bonus shards carrying heat into the nexus) keeps its own color.
    float3 elementColor=saturate(elementSample.rgb/max(elementSample.a,.001));
    float ember=saturate((elementColor.r-max(elementColor.g,elementColor.b))*2.5);
    whiteWorld=lerp(whiteWorld,lerp(float3(.008,.010,.014),elementColor,ember),element);
    float body=(1-smoothstep(radius-aa,radius+aa,r))*_CoreVisible;
    // Solid black core in the fever world: no HP level or waterline (12th pass, user decision; replaces D-030's level).
    // _Level/_Press stay declared because the C# side still sets them.
    float3 core=float3(.006,.008,.011);
    whiteWorld=lerp(whiteWorld,core,body);whiteWorld=lerp(whiteWorld,float3(.008,.010,.014),dotRing(i.uv));
    whiteWorld*=1-min(.24,inkPulse*_BonusGain*_Light); // Bounded ink pressure, no white-on-white flashes.
    color=lerp(source.rgb,whiteWorld,mono);
    }
    float disc=(1-smoothstep(radius-aa,radius+aa,r))*_CoreVisible;
    float3 underSquares=color;
    if(_SquareShape.z>0){
     float lineB=squareLine(pn,_Squares.z,_CoreRadius*_SquareShape.x*_Squares.w,_CoreRadius*_SquareShape.y,aa)*saturate(_Squares.w*5);
     float halfA=_CoreRadius*_SquareShape.x*_Squares.y;
     if(_SquareShape.w>.5){
      if(_CrossX.w<.5)color=lerp(color,SquareB,saturate(lineB)*_SquareShape.z);
      float bearing=_Squares.x+.7853981634;
      float2 axis=float2(cos(bearing),sin(bearing)),side=float2(-axis.y,axis.x);
      float2 local=p+axis*(_LaserRail.x*_CoreRadius);
      float corner=1.4142135624*halfA;
      // Invert the charge squeeze about the firing corner. The muzzle and sight stay joined.
      float2 stretch=float2(1-.11*_FlameMotion.x,1+.065*_FlameMotion.x);
      float2 q=float2(corner+(dot(local,axis)-corner)/stretch.x,dot(local,side)/stretch.y);
      float dist=(abs(q.x)+abs(q.y)-corner)/length(1/stretch);
      float width=_CoreRadius*_SquareShape.y;
      // Fill the two rear edges on separate beats, then the two front edges. Both paths drain toward the muzzle.
      float span=max(.00001,2*corner),u=saturate(.5+q.x/span),soft=max(.001,aa/span);
      float lower=step(q.y,0),front=step(0,q.x),sideSign=1-2*lower;
      float2 edgeStart=float2((front-1)*corner,front*sideSign*corner);
      // Project onto the actual stretched side so the color boundary stays square across its stroke.
      float2 tangent=stretch*float2(1,sideSign*(1-2*front));
      float edgeLength=max(.00001,corner*length(tangent));
      float along=dot((q-edgeStart)*stretch,normalize(tangent))/edgeLength;
      float edgeAA=.5*aa/edgeLength;
      float charge=_LaserRail.y,spent=_LaserRail.z;
      float edgeCharge=saturate(4*charge-(2*front+lower));
      float filled=edgeCharge<=0?0:edgeCharge>=1?1:1-smoothstep(edgeCharge-edgeAA,edgeCharge+edgeAA,along);
      float remaining=spent<=0?1:spent>=1?0:smoothstep(spent-soft,spent+soft,u);
      // Both the red base and the charged stroke leave through the muzzle.
      float railOpacity=remaining*saturate(_Squares.y*5)*_SquareShape.z;
      float railMask=band(dist,width,aa)*railOpacity;
      float3 energy=lerp(_FlameEmission.rgb,float3(1,1,1),.16*_LaserRail.w);
      color=lerp(color,lerp(float3(.94,.24,.20),energy,filled),railMask);
      if(_CrossX.w>.5){
       float mask=_CrossX.w>2.5?crossPieces(p,_Squares.z,_CoreRadius*_SquareShape.x*_Squares.w,_CoreRadius*_SquareShape.y,aa):lineB;
       float heat=_FlameMotion.y;
       float3 hot=lerp(SquareB,float3(1,.84,.60),saturate(heat*3));
       float3 crossInk=lerp(hot,_FlameEmission.rgb,smoothstep(.24,1,heat));
       color=lerp(color,crossInk,mask*_SquareShape.z*(1-railMask*filled));
      }
     }else{
      float lineA=squareLine(pn,_Squares.x,halfA,_CoreRadius*_SquareShape.y,aa)*saturate(_Squares.y*5);
      color=lerp(color,SquareB,saturate(lineB)*_SquareShape.z);
      color=lerp(color,SquareA,saturate(lineA)*_SquareShape.z);
     }
    }
    // Both squares are behind the circular body, including their entry, recoil and death contraction.
    color=lerp(color,underSquares,mono*disc);
    float3 coreInk=lerp(_FlameCoreColor.rgb,_FlameCoreHot.rgb,saturate(_NexusFx.w));
    float flameNexus=_HeatFlame*(1-mono)*disc;
    float outline=(1-smoothstep(radius*.025-aa,radius*.025+aa,abs(r-radius*.975)))*_CoreVisible*(1-_HeatFlame*(1-mono));
    color=lerp(color,lerp(CDWorldLight(_CoreTint.rgb,impact.z),float3(.006,.008,.011),mono),outline);
    color=lerp(color,coreInk,flameNexus);
    float ringShow=mono*disc*step(.0001,_Heat);
    if(ringShow>.0001){
     float turn=frac(atan2(pn.x,pn.y)/6.2831853+1),angularAA=aa/max(r,radius*.1)/6.2831853;
     float ring=band(r-radius*_HeatRing.x,radius*_HeatRing.y,aa);
     float fill=_Heat>=.9999?1:1-smoothstep(_Heat-angularAA,_Heat+angularAA,turn);
     float gaps=1,slot=_HeatRing.w>.5?1/_HeatRing.w:.06;
     if(_HeatRing.w>.5){float local=fmod(turn,slot),g=_HeatRing.z*.5;gaps=smoothstep(g-angularAA,g+angularAA,local)*(1-smoothstep(slot-g-angularAA,slot-g+angularAA,local));}
     float fresh=smoothstep(_Heat-slot-angularAA,_Heat-slot+angularAA,turn)*_HeatPulse;
     color=lerp(color,lerp(FlameRed,_FlameCoreHot.rgb,max(fresh,saturate(_NexusFx.w))),ring*fill*gaps*ringShow);
    }
    [unroll]for(int s=0;s<6;s++)if(_HeatSparks[s].z>0){
     float2 d=(i.uv-_HeatSparks[s].xy)*aspect;float size=radius*.13;
     color=lerp(color,FlameRed,saturate((1-smoothstep(size*.8,size,length(d)))*_HeatSparks[s].z));
    }
    if(_FeverFlow.x==4&&_FeverFlow.y>.00001&&_FeverFlow.y<.99999){
     // Burning paper: white scorches brown just ahead of a thin orange edge; behind it the dark board is already exposed.
     float field=CDFFlow(p,_FeverFlow.y,_FeverFlow.z),w=max(.003,_FeverFlow.z*.010);
     float scorch=field>0?exp(-field/(w*3.5)):0,glow=exp(-abs(field)/w);
     color=lerp(color,Scorch,saturate(scorch*.65));color=lerp(color,BurnEdge,saturate(glow*.85*max(.35,_Light)));
    }
    if(_FeverFlow.x>.5&&_FeverFlow.x!=2&&_FeverFlow.x!=4){
     float field=_FeverFlow.x==3?CDFExitFlow(p,_FeverFlow.w,_FeverFlow.z):CDFFlow(p,_FeverFlow.y,_FeverFlow.z),edge=exp(-abs(field)/max(.006,_FeverFlow.z*.018));
     float gather=_FeverFlow.x==1?(smoothstep(.10,.52,_FeverFlow.w)*(1-smoothstep(.61,.67,_FeverFlow.w))):sin(saturate(_FeverFlow.w)*3.141592654);
     float compressed=exp(-dot(p,p)/max(.00001,radius*radius*.36))*gather;
     color=lerp(color,lerp(float3(1,1,1),float3(.02,.025,.03),mono),saturate((edge*.34+compressed*.52)*_Light));
     // Visible inward curved streaks on exit, distinct from just shrinking a mask.
     if(_FeverFlow.x==3){
      [unroll]for(int k=0;k<7;k++){
       float u=saturate((CDFRecallProgress(_FeverFlow.w)-k*.012)/(1-k*.012)),distanceIn=_FeverFlow.z*1.12*(1-CDFRecallTravel(u));
       float angle=k*2.399963+1.8*u+.18*sin(u*3.141592654+k),size=_FeverFlow.z*(.018+.055*sin(u*3.141592654));
       float2 axis=float2(cos(angle),sin(angle)),side=float2(-axis.y,axis.x),q=p-axis*distanceIn;
       float2 curved=float2(dot(q,axis)*.85,dot(q,side)*1.2)/max(.003,size);
       float packet=exp(-dot(curved,curved)*2)*sin(u*3.141592654);
       color=lerp(color,float3(.98,.99,1),packet*.75*_Light);
      }
     }
    }
    // The solid Flame core also covers translucent sparks beneath it until the body breaks.
    return fixed4(color,lerp(source.a,1,saturate(mono+flameNexus)));
   }
  ENDCG}
 } Fallback Off
}
