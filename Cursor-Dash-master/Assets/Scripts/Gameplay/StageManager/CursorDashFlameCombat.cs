using System.Collections.Generic;
using UnityEngine;

/// <summary>Flame combat tuning (D-096). Values marked "user decision" are fixed by the user; the rest are prototype
/// proposals to be tuned in review. Edit live in the Inspector on the runtime CursorDashFever component.</summary>
[System.Serializable]
public sealed class FlameCombatSettings
{
    [Tooltip("불꽃 박자(초). 사각형 리듬과 같은 기준.")] public float beatSeconds=.48f;
    [UnityEngine.Serialization.FormerlySerializedAs("aimBeats")]
    [Min(1),Tooltip("첫 십자 예고 전에 테두리가 자유롭게 회전하는 박자")] public int rotationBeats=2;
    [Tooltip("공격 묶음 사이 휴식 박자. 단계마다 1박씩 줄고 동시 발사 뒤에는 생략한다.")] public int restBeats=2;
    public int minimumRestBeats=0;
    [Header("십자 테두리 방출")]
    [Min(0),Tooltip("방출 순간의 화면 흔들림")] public float fireShake=.09f;
    [Min(0),Tooltip("십자 방향으로 반응하는 회로의 파동 폭(월드)")] public float waveCircuitWidth=2.4f;
    [Header("불꽃 전투 진행")]
    [Tooltip("불꽃 전환 직후 첫 공격까지 쉬는 박자(제안)")] public float startGraceBeats=2;
    [Min(1),Tooltip("불꽃 득점 노드를 이 수만큼 깰 때마다 연속 레이저, 시간차, 동시 발사를 차례로 연다.")] public int dotsPerTier=8;
    [Header("불꽃 득점 노드 (커서 머리로 파괴)")]
    [Tooltip("새 점이 나오는 간격(초)")] public float dotInterval=.9f;
    [Tooltip("동시에 있을 수 있는 점 수")] public int dotLimit=3;
    [Tooltip("점 수명(초). 끝 0.3초 동안 줄어들어 사라지며 보상은 없다.")] public float dotLife=2.8f;
    [Tooltip("점 반지름(월드)")] public float dotRadius=.17f;
    [Tooltip("판정 반지름(월드). 머리 충돌 상자와 이 원이 닿으면 파괴")] public float dotHitRadius=.20f;
    [Tooltip("파괴 조각 크기 기준 반지름(월드). 피버 검은 원 파괴와 같은 움직임")] public float dotBreakRadius=.205f;
    [Header("커서 추적 레이저")]
    [UnityEngine.Serialization.FormerlySerializedAs("guardChargeBeats")]
    [Min(1),Tooltip("사각 링의 네 변을 채우는 박자 수. 완충 후 반 박 동안 조준하고 발사한다.")] public int laserWarningBeats=FlameCombatMath.LaserPhraseBeats;
    [Min(0),Tooltip("머리와 꼬리의 첫 접촉을 비교할 때 사용하는 반경(월드)")] public float laserHitRadius=.06f;
    [Tooltip("꼬리 방어 기본 점수. 현재 배율을 곱한다.")] public int guardDefensePoints=2;
    [Header("사망 연출")]
    [Min(0)] public float deathHold=.18f;
    [Min(.05f)] public float deathBurnSeconds=1.1f;
}

// Keep the existing background sweep. Work backwards from the moment its last visible edge leaves this viewport.
internal readonly struct FlameDeathTiming
{
    internal readonly float Hold, AbsorbStart, AbsorbEnd, Blast, End;
    private readonly float burnSeconds, reach;

    internal FlameDeathTiming(FlameCombatSettings settings, Camera camera, Vector2 origin, Vector2 nexus, float coreRadius)
    {
        Hold = Mathf.Max(0, settings.deathHold);
        burnSeconds = Mathf.Max(.05f, settings.deathBurnSeconds);
        float farthest = Mathf.Max(1, Vector2.Distance(origin, nexus) + coreRadius * 1.05f);
        float lastEdge = 0;
        if (camera != null) {
            float depth = camera.WorldToViewportPoint(nexus).z;
            Vector2 Corner(float x, float y) => camera.ViewportToWorldPoint(new Vector3(x, y, depth));
            Vector2 low = Corner(0, 0), right = Corner(1, 0), high = Corner(1, 1), left = Corner(0, 1);
            // Include the thin orange lip of LivingBackground.shader and its anti-aliased edge.
            float lip = .025f + 2 * Vector2.Distance(low, left) / Mathf.Max(1, camera.pixelHeight);
            void MeasureEdge(Vector2 a, Vector2 b) {
                farthest = Mathf.Max(farthest, Vector2.Distance(a, origin));
                for (int i = 0; i <= 64; i++) {
                    Vector2 p = Vector2.Lerp(a, b, i / 64f) - origin;
                    float wave = FlameCombatMath.BurnEdge(Mathf.Atan2(p.y, p.x), 1);
                    lastEdge = Mathf.Max(lastEdge, (p.magnitude + lip) / wave);
                }
            }
            MeasureEdge(low, right); MeasureEdge(right, high); MeasureEdge(high, left); MeasureEdge(left, low);
        }
        reach = Mathf.Max(farthest * 1.15f, lastEdge);
        float endFraction = 1;
        if (lastEdge > 0) {
            float lo = 0, hi = 1;
            for (int i = 0; i < 16; i++) {
                float mid = .5f * (lo + hi);
                if (reach * FlameCombatMath.Smootherstep(mid) < lastEdge) lo = mid;
                else hi = mid;
            }
            endFraction = hi;
        }
        End = Mathf.Max(FlameCrossPose.ReleaseSeconds, Hold + burnSeconds * endFraction);
        // The rings can start after the cursor's initial impact, before the background starts to burn.
        AbsorbStart = Mathf.Min(Hold, .08f);
        float earliestBlast = AbsorbStart + Mathf.Min(.08f, (End - AbsorbStart) * .25f);
        Blast = Mathf.Max(FlameCrossPose.ReleaseSeconds, earliestBlast, End - NexusImpactVfx.FinaleDuration);
        AbsorbEnd = Blast - Mathf.Min(.065f, (Blast - AbsorbStart) * .4f);
    }

    internal float BurnRadius(float age) => reach * FlameCombatMath.Smootherstep((age - Hold) / burnSeconds);
    internal float FinaleAge(float age) => age >= End ? NexusImpactVfx.FinaleDuration :
        Mathf.InverseLerp(Blast, End, age) * NexusImpactVfx.FinaleDuration;
}

/// <summary>Pure Flame combat geometry. No Unity scene access, so it stays testable.</summary>
public static class FlameCombatMath
{
    /// <summary>Burnt-paper edge radius at a world angle. Shared by C# and LivingBackground.shader.</summary>
    public static float BurnEdge(float angle,float radius)=>radius*(1+.07f*Mathf.Sin(5*angle+1.3f)+.04f*Mathf.Sin(11*angle-.7f));
    public static bool Burned(Vector2 point,Vector2 center,float radius)
    {
        if(radius<=0)return false;Vector2 d=point-center;return d.magnitude<BurnEdge(Mathf.Atan2(d.y,d.x),radius);
    }
    public static float Smootherstep(float x){x=Mathf.Clamp01(x);return x*x*x*(x*(x*6-15)+10);}

    // The first three corners land one beat apart, and the final corner lands on the half beat.
    public const int LaserPhraseBeats=4;
    private const float FirstEdgeEndBeat=LaserPhraseBeats-2.5f;
    private static float LaserBeats(float progress)=>LaserPhraseBeats*Mathf.Clamp01(progress);
    private static float LaserEdgeEndBeat(int edge)=>edge==3?LaserPhraseBeats:FirstEdgeEndBeat+edge;

    private static float LaserEdgeProgress(float beats,out int edge)
    {
        edge=Mathf.Clamp(Mathf.CeilToInt(beats-FirstEdgeEndBeat),0,3);
        float duration=edge<2?.5f:.3125f;
        return Mathf.Clamp01(1f-(LaserEdgeEndBeat(edge)-beats)/duration);
    }

    public static float LaserWarningPulse(float warningProgress)
    {
        float beats=LaserBeats(warningProgress);
        float phase=LaserEdgeProgress(beats,out int edge);
        float lastAccent=edge==0?0:LaserEdgeEndBeat(edge-1);
        float afterglow=Mathf.Clamp01(1f-(beats-lastAccent)/.22f);
        return Mathf.SmoothStep(0,1,Mathf.Max(afterglow,phase*phase));
    }

    public static float LaserRailCharge(float warningProgress)
    {
        float phase=LaserEdgeProgress(LaserBeats(warningProgress),out int edge);
        return (edge+phase)*.25f;
    }

    public static float LaserChargeKick(float warningProgress)
    {
        float phase=LaserEdgeProgress(LaserBeats(warningProgress),out int edge);
        return phase>=1?0:(.70f+.10f*edge)*Mathf.Sin(Mathf.PI*phase);
    }

    public static float LaserReach(float distance,float muzzleSetback,float flightProgress)
        =>Mathf.Lerp(Mathf.Clamp(muzzleSetback,0,distance),distance,flightProgress);

    public static bool TailFirst(bool tailHit,float tailAlong,bool headHit,float headAlong)
        =>tailHit&&(!headHit||tailAlong<headAlong);
}

/// <summary>Amber face geometry in units of the locked half-side. The shader stroke and the floor wipe share it.</summary>
public readonly struct FlameCrossPose
{
    public const float GatherSeconds=.12f,ReleaseSeconds=.125f,NearTrailSeconds=.010f,FarTrailSeconds=.022f;
    public const int RevealBeats=2, TurnBeats=2, WarningBeats=RevealBeats+TurnBeats+1, LaunchBeats=WarningBeats+1;
    internal const int FlightSteps=50;
    internal const float FlightStep=ReleaseSeconds/FlightSteps;
    private const float Packed=.76f;
    private readonly float half,fold,center,travel;
    public readonly float Opacity;
    public float HalfSpan=>half;
    public float StrokeScale=>1+.30f*fold;
    private FlameCrossPose(float half,float fold,float center,float travel,float opacity)
    {this.half=half;this.fold=fold;this.center=center;this.travel=travel;Opacity=opacity;}

    public static void WarningLengths(float age,float secondsToLaunch,out float floor,out float charge)
    {
        // Reveal in a quarter-beat, then keep filling through the fold until the pieces launch.
        float spread=Mathf.Min(.12f,secondsToLaunch/(4*LaunchBeats));
        float u=Mathf.InverseLerp(0,spread,age);
        floor=u*(2-u);
        charge=Mathf.InverseLerp(spread,secondsToLaunch,age);
    }

    public static float ClosedScale(float age,float beat)
    {
        if(beat<=0)return 1;
        float warning=3*beat,t=Mathf.Min(age,warning)*(.48f/beat),kick=0;
        for(int n=0;n<3;n++){
            float local=t-n*.48f;
            kick+=(.09658f+.01248f*n)*(CursorDashOverdrive.Beat(local,.05f,.098f)+.42f*CursorDashOverdrive.Beat(local-.26f,.03f,.055f));
        }
        return 1+kick*(1-Mathf.SmoothStep(0,1,(age-warning)/.12f));
    }
    public static FlameCrossPose At(float sinceOpen,float beat)
    {
        if(sinceOpen<0){
            float f=Mathf.SmoothStep(0,1,1+sinceOpen/Mathf.Min(GatherSeconds,beat));
            float h=Mathf.Lerp(1,Packed,f);
            return new FlameCrossPose(h,f,h*(1-.25f*f),0,1);
        }
        float frame=Mathf.Clamp01(sinceOpen/ReleaseSeconds)*FlightSteps;
        int index=Mathf.Min(FlightSteps-1,Mathf.FloorToInt(frame));
        var a=FlightKey(index);var b=FlightKey(index+1);float t=frame-index;
        return new FlameCrossPose(Mathf.Lerp(a.half,b.half,t),1,.75f*Packed,Mathf.Lerp(a.travel,b.travel,t),Mathf.Lerp(a.Opacity,b.Opacity,t));
    }
    internal static FlameCrossPose FlightKey(int index)
    {
        float u=index/(float)FlightSteps;
        float size=Mathf.Lerp(Packed,1,Mathf.SmoothStep(0,1,u*ReleaseSeconds/.025f));
        return new FlameCrossPose(size,1,.75f*Packed,1-(1-u)*(1-.85f*u),1-Mathf.SmoothStep(0,1,(u-.85f)/.15f));
    }
    public float Center(float reach)=>Mathf.Lerp(center,reach+.85f,travel);
    public static float ReleaseHeat(float sinceOpen)=>Mathf.SmoothStep(0,1,sinceOpen/(ReleaseSeconds*.40f));
    internal const float BendFraction=-.60f;
    public float Kink=>BendFraction*half;
    public float Offset(float y)
    {
        float u=Mathf.Clamp(y/half,-1,1);
        // Slopes 2 and -1/2 meet at 90 degrees. The longer arm is twice the shorter arm.
        return half*fold*(Mathf.Min(2*(u+1),.5f*(1-u))-.30f);
    }
    public Vector4 StrokeY=>new Vector4(-half,Kink,half,Opacity);
    public Vector4 StrokeX=>new Vector4(Offset(-half),Offset(Kink),Offset(half),3);
}

/// <summary>The trailing boundary of the remaining floor on one face, in local half-side units.</summary>
public readonly struct FlameCrossFront
{
    public readonly Vector2 Low,Bend,High;
    private FlameCrossFront(Vector2 low,Vector2 bend,Vector2 high){Low=low;Bend=bend;High=high;}
    private static FlameCrossFront Key(int index,float reach)
    {
        var pose=FlameCrossPose.FlightKey(index);var x=pose.StrokeX;float center=pose.Center(reach);
        float end=Mathf.Clamp(center+x.x,1,reach),tip=Mathf.Clamp(center+x.y,1,reach);
        return new FlameCrossFront(new Vector2(end,-pose.HalfSpan),new Vector2(tip,pose.Kink),new Vector2(end,pose.HalfSpan));
    }
    private static FlameCrossFront Lerp(FlameCrossFront a,FlameCrossFront b,float t)=>
        new FlameCrossFront(Vector2.Lerp(a.Low,b.Low,t),Vector2.Lerp(a.Bend,b.Bend,t),Vector2.Lerp(a.High,b.High,t));
    public static FlameCrossFront At(float age,float reach)
    {
        float frame=Mathf.Clamp01(age/FlameCrossPose.ReleaseSeconds)*FlameCrossPose.FlightSteps;
        int index=Mathf.Min(FlameCrossPose.FlightSteps-1,Mathf.FloorToInt(frame));
        return Lerp(Key(index,reach),Key(index+1,reach),frame-index);
    }
    private static double Cross(Vector2 a,Vector2 b)=>(double)a.x*b.y-(double)a.y*b.x;
    private static bool InsideQuad(Vector2 p,Vector2 a,Vector2 b,Vector2 c,Vector2 d)=>
        Cross(b-a,p-a)<=0 && Cross(c-b,p-b)<=0 && Cross(d-c,p-c)<=0 && Cross(a-d,p-d)<=0;
    public static Vector2 FarBend(float reach)=>new Vector2(reach,FlameCrossPose.BendFraction);
    public bool Contains(Vector2 p,float reach)
    {
        if(Low.x>=reach||p.x>reach||p.x<Low.x)return false;
        var mid=FarBend(reach);
        return InsideQuad(p,Low,Bend,mid,new Vector2(reach,-1))||InsideQuad(p,Bend,High,new Vector2(reach,1),mid);
    }
    // A point and both ends of an edge move linearly between the same floor poses used by the mesh.
    // Collinearity is quadratic in time. Checking the roots catches a crossing even if both frame ends are safe.
    private static double EdgeContact(Vector2 p,Vector2 next,Vector2 a,Vector2 b,Vector2 nextA,Vector2 nextB)
    {
        Vector2 edge=b-a,relative=p-a,edgeDelta=(nextB-nextA)-edge,delta=(next-nextA)-relative;
        double c=Cross(edge,relative),k=Cross(edge,delta)+Cross(edgeDelta,relative),q=Cross(edgeDelta,delta);
        double Contact(double t){
            if(t<0||t>1)return double.PositiveInfinity;
            Vector2 e=edge+edgeDelta*(float)t,v=relative+delta*(float)t;float dot=Vector2.Dot(v,e);
            return e.sqrMagnitude>1e-12f&&dot>=-1e-7f&&dot<=e.sqrMagnitude+1e-7f?t:double.PositiveInfinity;
        }
        if(System.Math.Abs(q)<1e-12)return System.Math.Abs(k)<1e-12?double.PositiveInfinity:Contact(-c/k);
        double disc=k*k-4*q*c;
        if(disc<0)return double.PositiveInfinity;
        double root=-.5*(k+(k>=0?1:-1)*System.Math.Sqrt(disc));
        return root==0?Contact(0):System.Math.Min(Contact(root/q),Contact(c/root));
    }
    private static bool SegmentsTouch(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
    {
        if (Mathf.Max(a.x,b.x)<Mathf.Min(c.x,d.x) || Mathf.Max(c.x,d.x)<Mathf.Min(a.x,b.x) ||
            Mathf.Max(a.y,b.y)<Mathf.Min(c.y,d.y) || Mathf.Max(c.y,d.y)<Mathf.Min(a.y,b.y)) return false;
        return Cross(b-a,c-a)*Cross(b-a,d-a)<=0 && Cross(d-c,a-c)*Cross(d-c,b-c)<=0;
    }

    // The two rendered strips share an internal seam. Only their five outside edges can be a first contact.
    private void Boundary(System.Span<Vector2> vertices, float reach)
    {
        vertices[0]=Low; vertices[1]=Bend; vertices[2]=High;
        vertices[3]=new Vector2(reach,1); vertices[4]=new Vector2(reach,-1);
    }

    private double FirstContact(FlameCrossFront next, float reach, Vector2[] start, Vector2[] end,
        int[] nextVertex, float from, float to)
    {
        if (Low.x>=reach) return double.PositiveInfinity;
        System.Span<Vector2> floor=stackalloc Vector2[5], nextFloor=stackalloc Vector2[5];
        Boundary(floor,reach);
        next.Boundary(nextFloor,reach);
        bool enclosesFloor=false;
        double first=double.PositiveInfinity;
        for (int i=0; i<start.Length; i++) {
            int j=nextVertex[i];
            Vector2 a=Vector2.Lerp(start[i],end[i],from), b=Vector2.Lerp(start[j],end[j],from);
            if (Contains(a,reach)) return 0;
            // Also catch a remnant of floor entirely inside the head, including sprites with an inner contour.
            if ((a.y>Low.y)!=(b.y>Low.y) && Low.x<a.x+(Low.y-a.y)*(b.x-a.x)/(b.y-a.y))
                enclosesFloor=!enclosesFloor;
            Vector2 nextA=Vector2.Lerp(start[i],end[i],to), nextB=Vector2.Lerp(start[j],end[j],to);
            for (int k=0; k<floor.Length; k++) {
                int l=(k+1)%floor.Length;
                if (SegmentsTouch(a,b,floor[k],floor[l])) return 0;
                if (to==from) continue;
                // Either a cursor vertex reaches a floor edge or a floor corner reaches a cursor edge.
                first=System.Math.Min(first,EdgeContact(a,nextA,floor[k],floor[l],nextFloor[k],nextFloor[l]));
                first=System.Math.Min(first,EdgeContact(floor[k],nextFloor[k],a,b,nextA,nextB));
            }
        }
        if (enclosesFloor) return 0;
        return first<=1 && Mathf.Lerp(Low.x,next.Low.x,(float)first)<reach ? first : double.PositiveInfinity;
    }

    public static bool Sweep(Vector2[] start, Vector2[] end, int[] nextVertex, float age0, float age1, float reach, out float along)
    {
        along=1;
        if (reach<=1 || age1<0 || age0>=FlameCrossPose.ReleaseSeconds) return false;
        Vector2 min=start[0], max=start[0];
        for (int i=0; i<start.Length; i++) {
            min=Vector2.Min(min,Vector2.Min(start[i],end[i]));
            max=Vector2.Max(max,Vector2.Max(start[i],end[i]));
        }
        if (min.x>reach || max.x<1 || min.y>1 || max.y< -1) return false;
        float fromAge=Mathf.Max(0,age0), toAge=Mathf.Min(FlameCrossPose.ReleaseSeconds,age1);
        float from=Mathf.InverseLerp(age0,age1,fromAge);
        int key=Mathf.Min(FlameCrossPose.FlightSteps-1,Mathf.FloorToInt(fromAge/FlameCrossPose.FlightStep));
        var front=At(fromAge,reach);
        for (; key<FlameCrossPose.FlightSteps; key++) {
            float endAge=Mathf.Min(toAge,(key+1)*FlameCrossPose.FlightStep);
            float to=Mathf.InverseLerp(age0,age1,endAge);
            var next=At(endAge,reach);
            if (max.x>=Mathf.Min(front.Low.x,next.Low.x)) {
                double hit=front.FirstContact(next,reach,start,end,nextVertex,from,to);
                if (hit<=1) {
                    along=Mathf.Lerp(from,to,(float)hit);
                    return Mathf.Lerp(age0,age1,along)<FlameCrossPose.ReleaseSeconds;
                }
            }
            if (endAge>=toAge) break;
            front=next;
            from=to;
        }
        return false;
    }
}

/// <summary>
/// The amber square blocks four lanes and the red square tracks the head with a laser.
/// The player breaks score dots between attacks. Both attacks feed the same death presentation.
/// </summary>
public sealed class CursorDashFlameCombat : MonoBehaviour
{
    public enum State {Idle,Grace,Running,Dying,Done}
    public enum DeathCause {None,Zone,Laser}
    private enum ZonePhase {Idle,Warning,Holding,Releasing}
    private enum LaserPhase {Idle,Warning,Outgoing,Blocked}
    private static readonly Color ZoneFloor=new Color32(220,103,69,37),ZoneCharge=new Color32(228,98,60,29);
    internal static readonly Color EmissionColor=new Color32(132,233,234,255);
    private static readonly Color DotColor=new Color32(0xC6,0xF3,0xDE,0xFF);
    // Guard sparks read as the laser breaking on the tail: longer-lived, longer, white-hot at birth (.16 s, 3.1 widths before).
    private const float SparkLife=.24f,SparkInterval=.05f;
    private const float RedReformDelay=.095f;
    private CursorDashFever fever;private StageManager stage;private FlameCombatSettings settings;
    private Material material;private FlameMesh zoneView,laserView,overlayView,dotView;
    public State Current {get;private set;}=State.Idle;
    public bool Running=>Current==State.Running;
    public bool Dying=>Current==State.Dying;
    public DeathCause LastCause {get;private set;}
    public int Tier=>settings==null?0:Mathf.Min(FlamePatternBag.MaxTier,DotsCollected/Mathf.Max(1,settings.dotsPerTier));
    public float CombatSeconds=>clock;
    public int Attacks {get;private set;}
    public int GuardsDefended {get;private set;}
    public int DotsCollected {get;private set;}
    private float clock,graceAge;
    private int lastBeat=-1,nextPatternBeat;
    private readonly FlamePatternBag patternBag=new FlamePatternBag();
    private FlameAttackPattern? pattern;
    private int patternTier,patternChargeBeats,pendingCrossBeat=-1;
    private float patternBeatSeconds,pendingLaserBeat=float.PositiveInfinity;
    private bool waitingForRings,secondLaserPending;
    private float Beat=>Mathf.Max(.05f,settings.beatSeconds);
    private float AttackBeat=>pattern.HasValue?patternBeatSeconds:Beat;
    private ZonePhase zonePhase;
    private Vector2 zoneCenter;
    private readonly FlameCrossHead zoneHead=new FlameCrossHead();
    private float zoneAngle,zoneEntryAngle,zoneHalfSide,zoneBeat,zoneWarningClock,zoneHoldClock;
    private int zoneLaunchBeat=-1;
    private float ZoneLaunchClock=>zoneLaunchBeat*zoneBeat;
    private float ZoneClock=>clock+(Dying?deathAge:0);
    public bool ZoneReleasing=>zonePhase==ZonePhase.Releasing;
    public float ZoneReleaseAge=>ZoneClock-ZoneLaunchClock;
    private bool ShowingPieces=>ZoneReleasing||zonePhase==ZonePhase.Holding&&ZoneLaunchClock-clock<Mathf.Min(FlameCrossPose.GatherSeconds,zoneBeat);
    public float ZoneRingScale=>ShowingPieces?1:FlameCrossPose.ClosedScale(clock-zoneWarningClock-FlameCrossPose.RevealBeats*zoneBeat,zoneBeat);
    public float ZoneRingAngle=>zoneAngle;
    private Vector2 ZoneAxis {
        get {float angle=ZoneRingAngle;return new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));}
    }
    public float CrossReleaseHeat=>ZoneReleasing?FlameCrossPose.ReleaseHeat(ZoneReleaseAge):0;
    private Vector4 crossX,crossY,crossStroke,crossNearLag,crossFarLag,crossCenters=Vector4.zero;
    public void ApplyZone(Material target)
    {
        target.SetVector("_CrossX",crossX);
        if(crossX.w==3){
            target.SetVector("_CrossY",crossY);
            target.SetVector("_CrossCenters",crossCenters);
            target.SetVector("_CrossStroke",crossStroke);
            target.SetVector("_CrossNearLag",crossNearLag);
            target.SetVector("_CrossFarLag",crossFarLag);
        }
    }
    private LaserPhase laserPhase;
    private float laserChargeClock,laserChargeEndClock,laserFireClock,laserFlightSeconds;
    private float circuitTravelAtFinalBeat;
    private Vector2 laserHeading=Vector2.right,beamDirection=Vector2.right,trackedHead,laserTip;
    private Vector2 blockPoint,blockTangent;
    private float blockClock,redReformAt=-1;
    private float FeedEndClock=>Mathf.Max(blockClock,laserFireClock+laserFlightSeconds);
    private float RedReadyClock=>redReformAt<0?0:redReformAt+OverdriveSquareMotion.SpasmSeconds(0);
    public float RedEntryAge=>redReformAt<0?-1:clock-redReformAt;
    public bool HasLaserHeading=>laserPhase!=LaserPhase.Idle&&RedEntryAge<0;
    public float LaserAngle=>Mathf.Atan2(laserHeading.y,laserHeading.x);
    private float CornerRadius=>Mathf.Max(.01f,fever.Overdrive.SquareCornerDistance);
    private float WarningProgress=>Mathf.InverseLerp(laserChargeClock,laserChargeEndClock,clock);
    private static float CircuitTravel(float progress)=>Mathf.Lerp(progress,FlameCombatMath.LaserRailCharge(progress),.30f);
    // Distance down the circuit feeds, and how much of their base tint remains.
    internal Vector2 LaserCircuitCharge {
        get {
            if(Running&&laserPhase==LaserPhase.Warning){
                float fill=circuitTravelAtFinalBeat>0?Mathf.Clamp01(CircuitTravel(WarningProgress)/circuitTravelAtFinalBeat):1;
                return new Vector2(fill,1);
            }
            bool laserDeath=Dying&&LastCause==DeathCause.Laser;
            if(!laserDeath&&!(Running&&(laserPhase==LaserPhase.Outgoing||laserPhase==LaserPhase.Blocked)))return Vector2.zero;
            float age=clock-laserFireClock+(laserDeath?deathAge:0);
            if(age>=.12f)return Vector2.zero;
            return new Vector2(1,1-Mathf.SmoothStep(0,1,age/.12f));
        }
    }
    private float LaserWidth=>stage.NexusRadius*fever.Overdrive.StrokeRatio;
    public float LaserChargeKick {
        get {
            if(laserPhase!=LaserPhase.Warning)return 0;
            float kick=FlameCombatMath.LaserChargeKick(WarningProgress);
            float age=(clock-laserChargeClock)/AttackBeat;
            if(!secondLaserPending||age<0||age>=1)return kick;
            float pulse=Mathf.Sin(2*Mathf.PI*age);
            return Mathf.Max(kick,.8f*pulse*pulse);
        }
    }
    public float LaserCharge=>laserPhase==LaserPhase.Warning?FlameCombatMath.LaserRailCharge(WarningProgress):
        laserPhase==LaserPhase.Idle?0:1;
    public float LaserFlash {
        get {
            if(laserPhase!=LaserPhase.Warning)return 0;
            if(clock<=laserChargeEndClock)return FlameCombatMath.LaserWarningPulse(WarningProgress);
            return Mathf.SmoothStep(1,0,Mathf.InverseLerp(laserChargeEndClock,laserFireClock,clock));
        }
    }
    public float LaserSpent=>laserPhase==LaserPhase.Outgoing||laserPhase==LaserPhase.Blocked?
        Mathf.Clamp01((clock-laserFireClock)/laserFlightSeconds):0;
    public float LaserRecoil {
        get {
            bool laserDeath=Dying&&DeathBeamVisible;
            if(!laserDeath&&laserPhase!=LaserPhase.Outgoing&&laserPhase!=LaserPhase.Blocked)return 0;
            float age=clock-laserFireClock+(laserDeath?deathAge:0);
            const float peak=.025f,settle=.20f;
            if(age<0||age>=settle)return 0;
            float kick=age<peak?Mathf.Sin(age/peak*Mathf.PI*.5f):Mathf.Pow((settle-age)/(settle-peak),2);
            return CornerRadius*.38f*kick;
        }
    }
    private Vector2 LaserMuzzle=>stage.NexusPosition+laserHeading*(CornerRadius-LaserRecoil);
    // The frame pulls away from an outward shot. Its trailing end stays on the moving muzzle
    // while energy is feeding, but the leading end has already left the firing corner.
    private float MuzzleSetback=>LaserRecoil*Mathf.Max(0,Vector2.Dot(laserHeading,beamDirection));
    // Flame score dots break on contact with the real cursor head.
    private struct Dot {public Vector2 position;public float age;}
    private readonly List<Dot> dots=new List<Dot>();private readonly List<FeverBonusBurst> dotBreaks=new List<FeverBonusBurst>();
    private float dotTimer;private bool sweepOpen,sampledHead;private Vector2 previousHead;private int dotSerial;
    // Death
    private float deathAge;private Vector2 deathOrigin;private bool blasted;
    private FlameDeathTiming deathTiming;
    internal bool DeathBeamVisible {get;private set;}
    internal bool DeathCrossReleased {get;private set;}
    private Vector2 deathBeamEnd;
    internal bool DeathCoreVisible=>Dying&&(!blasted||deathTiming.FinaleAge(deathAge)<NexusImpactVfx.BreakAt);
    private SpriteRenderer shatteredCursor;
    private FlameCursorShatter cursorBreak;
    private float cursorImpactFrameTime;
    private int impactFrame;

    public void Initialize(CursorDashFever owner,StageManager game,FlameCombatSettings tuning)
    {
        fever=owner;stage=game;settings=tuning??new FlameCombatSettings();
        var shader=Shader.Find("Sprites/Default");
        if(shader==null){Debug.LogWarning("CursorDash Flame combat: Sprites/Default unavailable; combat visuals skipped.");return;}
        material=new Material(shader){hideFlags=HideFlags.DontSave};int layer=game.gameObject.layer;
        // Translucent floor under the circuits and score dots. The board shader draws the actual ring.
        zoneView=new FlameMesh("Flame zone",material,-960,layer);
        laserView=new FlameMesh("Flame tracking laser",material,30,layer);overlayView=new FlameMesh("Flame death focus",material,40,layer);
        dotView=new FlameMesh("Flame score dots",material,15,layer);
    }

    // ---------------------------------------------------------------- gameplay (scaled, pause-aware)
    public void Advance(float step)
    {
        if(Current==State.Dying||Current==State.Done||settings==null)return;
        sweepOpen=false;AdvanceDotBreaks(step);
        var m=fever.Model;bool flame=m.Overdriven&&m.Current==FeverState.Phase.Normal&&!stage.IsDeath;
        if(!flame){if(Current!=State.Idle)ClearCombat();Current=State.Idle;return;}
        if(Current==State.Idle){Current=State.Grace;graceAge=0;}
        if(step>0){
            if(Current==State.Grace){graceAge+=step;if(graceAge>=settings.startGraceBeats*Beat)StartRunning();}
            else if(Current==State.Running){
                float previousClock=clock;
                clock+=step;int now=Mathf.FloorToInt(clock/Beat);
                while(lastBeat<now&&Current==State.Running)OnBeat(++lastBeat);
                StartDueWarnings();
                AdvanceRunning(previousClock);
                if(Running){FinishPattern();AdvanceDots(step);sweepOpen=true;}
            }
        }
        Draw();
    }
    private void StartRunning()
    {
        Current=State.Running;clock=0;lastBeat=-1;
        Attacks=GuardsDefended=DotsCollected=0;
        ResetPatterns();
        nextPatternBeat=Mathf.Max(1,settings.rotationBeats);
        ClearDots();dotTimer=0;
    }
    private void ResetPatterns()
    {
        patternBag.Reset();
        pattern=null;waitingForRings=secondLaserPending=false;
        nextPatternBeat=0;pendingCrossBeat=-1;pendingLaserBeat=float.PositiveInfinity;
    }

    private void OnBeat(int beat)
    {
        if(!pattern.HasValue&&beat>=nextPatternBeat){
            patternTier=Tier;
            pattern=patternBag.Next(patternTier);
            waitingForRings=true;
        }
        if(waitingForRings){
            bool cross=pattern!=FlameAttackPattern.Laser&&pattern!=FlameAttackPattern.DoubleLaser;
            bool laser=pattern!=FlameAttackPattern.Cross;
            if((cross&&fever.Overdrive.AmberEntering)||(laser&&beat*Beat<RedReadyClock))return;
            waitingForRings=false;
            SchedulePattern(beat,cross,laser);
        }
        int elapsed=beat-(zoneLaunchBeat-FlameCrossPose.LaunchBeats);
        if(zonePhase==ZonePhase.Warning&&elapsed>=FlameCrossPose.RevealBeats&&elapsed<FlameCrossPose.WarningBeats)
            fever.Overdrive.Thump(.35f);
    }

    private void SchedulePattern(int beat,bool cross,bool laser)
    {
        patternBeatSeconds=Beat;
        patternChargeBeats=Mathf.Max(1,settings.laserWarningBeats);
        pendingCrossBeat=cross?beat:-1;
        pendingLaserBeat=laser?beat:float.PositiveInfinity;
        secondLaserPending=pattern==FlameAttackPattern.DoubleLaser;
        if(!cross||!laser)return;

        // Work backwards from the two releases. Even a longer custom charge gets its full warning.
        float releaseGap=pattern==FlameAttackPattern.Staggered?2.5f:0;
        float laserOffset=FlameCrossPose.LaunchBeats+releaseGap-(patternChargeBeats+.5f);
        pendingCrossBeat+=Mathf.Max(0,Mathf.CeilToInt(-laserOffset));
        pendingLaserBeat=pendingCrossBeat+laserOffset;
    }

    private void StartDueWarnings()
    {
        if(!pattern.HasValue||waitingForRings)return;
        if(pendingCrossBeat>=0&&clock>=pendingCrossBeat*patternBeatSeconds){
            LockZone(pendingCrossBeat);
            pendingCrossBeat=-1;
        }
        if(clock>=pendingLaserBeat*patternBeatSeconds){
            StartLaserWarning(pendingLaserBeat);
            pendingLaserBeat=float.PositiveInfinity;
        }
    }

    private void FinishPattern()
    {
        if(!pattern.HasValue||waitingForRings||pendingCrossBeat>=0||!float.IsPositiveInfinity(pendingLaserBeat)
            ||zonePhase!=ZonePhase.Idle||laserPhase!=LaserPhase.Idle)return;
        if(secondLaserPending){
            secondLaserPending=false;
            pendingLaserBeat=Mathf.CeilToInt(Mathf.Max(clock,RedReadyClock)/patternBeatSeconds);
            return;
        }
        int rest=pattern==FlameAttackPattern.Simultaneous?0:
            Mathf.Max(0,Mathf.Max(settings.minimumRestBeats,settings.restBeats-patternTier));
        nextPatternBeat=Mathf.CeilToInt(clock/Beat)+rest;
        pattern=null;
    }
    private Vector2 PlayerPosition(out bool valid)
    {
        var player=PlayerCharacterController.instance;valid=player!=null;if(!valid)return Vector2.zero;
        var box=player.GetComponent<BoxCollider2D>();return box!=null?(Vector2)player.transform.TransformPoint(box.offset):(Vector2)player.transform.position;
    }
    private void LockZone(int beat)
    {
        zoneHead.Reset();
        fever.Overdrive.LockZoneSquare(out zoneAngle,out zoneHalfSide);
        zoneEntryAngle=zoneAngle;
        zoneCenter=stage.NexusPosition;
        zoneBeat=AttackBeat;zoneWarningClock=beat*zoneBeat;
        zoneHoldClock=(beat+FlameCrossPose.WarningBeats)*zoneBeat;
        zoneLaunchBeat=beat+FlameCrossPose.LaunchBeats;
        zonePhase=ZonePhase.Warning;
        fever.Overdrive.Thump(.6f);
        CursorDashAudio.Play(SoundCue.Danger);
    }
    private int zoneTick=-1,laserTick=-1;
    /// <summary>One warning tick per attack beat while a cross or laser charges; the last beat before the shot is accented.</summary>
    private void AdvanceTelegraphTicks()
    {
        static void Tick(float from,float until,float beat,float now,ref int last)
        {
            if(beat<=0){last=-1;return;}
            // Beats that start before the shot: 6 for the cross (2.88 s), 5 for the laser (fires half a beat later).
            int total=Mathf.FloorToInt((until-from)/beat-.0001f)+1,i=Mathf.FloorToInt((now-from)/beat+.0001f);
            if(i<0||i>=total||i==last)return;
            last=i;CursorDashAudio.Play(i==total-1?SoundCue.FlameTickHi:SoundCue.FlameTick);
        }
        if(zonePhase==ZonePhase.Warning||zonePhase==ZonePhase.Holding)Tick(zoneWarningClock,ZoneLaunchClock,zoneBeat,clock,ref zoneTick);else zoneTick=-1;
        if(laserPhase==LaserPhase.Warning)Tick(laserChargeClock,laserFireClock,AttackBeat,clock,ref laserTick);else laserTick=-1;
    }
    private void HoldZone()
    {
        zonePhase=ZonePhase.Holding;
        if(clock>=ZoneLaunchClock)return;
        fever.Overdrive.Thump(.55f);
    }
    private void ReleaseZone(float previousClock)
    {
        zonePhase=ZonePhase.Releasing;Attacks++;
        bool ejecting=clock<ZoneLaunchClock+FlameCrossPose.ReleaseSeconds;
        if(!ejecting&&previousClock<zoneHoldClock)return;
        fever.Overdrive.Thump(1);
        if(!CursorDashTuning.Toggle("fx.enabled",true))return;
        stage.GetComponent<CameraShake>()?.Viberate(settings.fireShake*CursorDashTuning.EffectGain("user.shake"),.16f,2);
        stage.Feedback?.EmitNodeRipple(zoneCenter);
        if(ejecting){
            float speed=(ZoneReach()-zoneHalfSide)/FlameCrossPose.ReleaseSeconds;
            fever.Circuits?.FlameCrossWave(zoneCenter,ZoneAxis,zoneHalfSide,speed,settings.waveCircuitWidth,FlameCrossPose.ReleaseSeconds,ZoneLaunchClock-previousClock);
        }
        CursorDashAudio.Play(SoundCue.Overheat,.9f);
    }
    private void AdvanceRunning(float previousClock)
    {
        AdvanceTelegraphTicks();
        if(zonePhase!=ZonePhase.Idle){
            Vector2 head=PlayerPosition(out bool hasPlayer);
            bool visible=zoneHead.Sample(hasPlayer?PlayerCharacterController.instance.CursorVisual:null,head);
            if(zonePhase==ZonePhase.Warning){
                zoneAngle=OverdriveSquareMotion.CrossWarningAngle(zoneEntryAngle,Attacks,clock-zoneWarningClock,zoneBeat);
                if(clock>=zoneHoldClock)HoldZone();
            }
            bool launching=zonePhase==ZonePhase.Holding&&clock>=ZoneLaunchClock;
            if(launching||ZoneReleasing){
                if(visible&&CrossHit(previousClock,out Vector2 hit,out float hitClock)){
                    clock=hitClock;
                    if(launching)ReleaseZone(previousClock);
                    // Resolve a beam already in flight by this contact time. Only one injury can end the run.
                    AdvanceLaser();
                    if(Running)BeginDeath(hit,DeathCause.Zone);
                    return;
                }
                if(launching)ReleaseZone(previousClock);
            }
        }
        float returnAge=clock-(ZoneLaunchClock+FlameCrossPose.ReleaseSeconds);
        if(zonePhase==ZonePhase.Releasing&&returnAge>=0){
            zonePhase=ZonePhase.Idle;
            fever.Overdrive.ReformAmber(returnAge);
        }
        AdvanceLaser();
    }
    private bool CrossHit(float previousClock,out Vector2 hit,out float hitClock)
    {
        hit=default;hitClock=clock;
        float launch=ZoneLaunchClock;
        if(clock<launch||previousClock>=launch+FlameCrossPose.ReleaseSeconds||zoneHalfSide<=0)return false;
        Vector2 axis=ZoneAxis;
        float best=float.PositiveInfinity;var camera=Camera.main;
        for(int face=0;face<4;face++){
            if(zoneHead.SweepFace(zoneCenter,axis,zoneHalfSide,FaceReach(camera,axis),previousClock-launch,clock-launch,out float along))
                best=Mathf.Min(best,along);
            axis=new Vector2(axis.y,-axis.x);
        }
        if(float.IsPositiveInfinity(best))return false;
        hit=zoneHead.HeadAt(best);hitClock=Mathf.Max(launch,Mathf.Lerp(previousClock,clock,best));return true;
    }
    // ---------------------------------------------------------------- score dots
    private void AdvanceDots(float step)
    {
        float life=Mathf.Max(.4f,settings.dotLife);
        for(int i=dots.Count-1;i>=0;i--){var d=dots[i];d.age+=step;if(d.age>=life)dots.RemoveAt(i);else dots[i]=d;}
        // At most one per opportunity. Full or no safe place only waits; a live dot is never evicted.
        dotTimer+=step;float interval=Mathf.Max(.1f,settings.dotInterval);
        if(dotTimer>=interval){if(dots.Count>=Mathf.Max(1,settings.dotLimit)||!SpawnDot())dotTimer=interval;else dotTimer-=interval;}
    }
    private bool SpawnDot()
    {
        var camera=Camera.main;if(camera==null)return false;
        float r=Mathf.Max(settings.dotRadius,settings.dotHitRadius);
        Vector2 low=camera.ViewportToWorldPoint(new Vector3(.10f,.14f)),high=camera.ViewportToWorldPoint(new Vector3(.90f,.84f));
        float nexusClear=Mathf.Max(stage.NexusRadius,fever.Overdrive?.SquareCornerDistance??0)+r+.25f;
        Vector2 player=PlayerPosition(out bool valid);int serial=++dotSerial;
        for(int attempt=0;attempt<48;attempt++){
            Vector2 point=new Vector2(Mathf.Lerp(low.x,high.x,(float)FeverScatter.Unit(serial,attempt,0)),Mathf.Lerp(low.y,high.y,(float)FeverScatter.Unit(serial,attempt,1)));
            if(Vector2.Distance(point,stage.NexusPosition)<nexusClear)continue;
            if(valid&&Vector2.Distance(point,player)<r+.55f)continue;
            if(fever.OverlapsHud(point,r,camera))continue;
            bool free=true;foreach(var other in dots)if(Vector2.Distance(point,other.position)<2*r+.22f){free=false;break;}
            if(!free)continue;
            dots.Add(new Dot{position=point,age=0});return true;
        }
        return false;
    }
    // After movement: the rendered head this frame, swept from where it was last frame (the fever reward sweep's rule).
    private void LateUpdate()
    {
        var player=PlayerCharacterController.instance;
        if(!sweepOpen||!stage.IsPlaying||player==null||dots.Count==0){sampledHead=false;return;}
        Vector2 current=player.transform.position;SweepDots(player,sampledHead?previousHead:current,current);previousHead=current;sampledHead=true;
    }
    private void SweepDots(PlayerCharacterController player,Vector2 start,Vector2 end)
    {
        var box=player.GetComponent<BoxCollider2D>();if(box==null||!box.enabled)return;
        Quaternion inverse=Quaternion.Inverse(player.transform.rotation);
        Vector2 offset=player.transform.TransformVector(box.offset),scale=player.transform.lossyScale;
        Vector2 half=new Vector2(Mathf.Abs(box.size.x*scale.x),Mathf.Abs(box.size.y*scale.y))*.5f;
        Vector2 motion=end-start,incoming=motion.sqrMagnitude>.000001f?motion.normalized:player.ContactMotionDirection;
        for(int i=dots.Count-1;i>=0;i--){
            Vector2 center=dots[i].position,a=inverse*(Vector3)(center-start-offset),b=inverse*(Vector3)(center-end-offset);
            if(!FeverContactMath.Sweep(a.x,a.y,b.x,b.y,half.x,half.y,Mathf.Max(.01f,settings.dotHitRadius),out double along))continue;
            Vector2 local=Vector2.Lerp(a,b,(float)along),closest=new Vector2(Mathf.Clamp(local.x,-half.x,half.x),Mathf.Clamp(local.y,-half.y,half.y));
            Vector2 toward=player.transform.rotation*(Vector3)(closest-local);
            Vector2 contact=center+(toward.sqrMagnitude>.000001f?toward.normalized:-incoming)*settings.dotRadius;
            dots.RemoveAt(i);BreakDot(center,contact,incoming);
        }
    }
    private void BreakDot(Vector2 center,Vector2 contact,Vector2 incoming)
    {
        if(!fever.AwardFlameDot())return;
        DotsCollected++;
        // Use the fever circle's directional fragments in the dot's color and the Cyberpunk circle's impact.
        if(CursorDashTuning.Toggle("fx.enabled",true)&&CursorDashTuning.Toggle("fx.particles",true)){
            dotBreaks.RemoveAll(b=>b==null);foreach(var previous in dotBreaks)previous.SettleResidue();
            var burst=new GameObject("Flame score dot break"){hideFlags=HideFlags.DontSave}.AddComponent<FeverBonusBurst>();
            try{burst.Initialize(center,contact,incoming,Mathf.Max(.04f,settings.dotBreakRadius),fever.BonusImpactGain,fever.Visuals==null?.48f:fever.Visuals.feverFragmentLife,DotColor);dotBreaks.Add(burst);}
            catch{Destroy(burst.gameObject);throw;}
        }
        stage.Feedback?.EmitCircleFeel(contact,incoming);
    }
    private void AdvanceDotBreaks(float step)
    {
        if(step<=0)return;
        for(int i=dotBreaks.Count-1;i>=0;i--){if(dotBreaks[i]==null)dotBreaks.RemoveAt(i);else dotBreaks[i].Advance(step);}
    }
    private void ClearDots()
    {
        dots.Clear();sampledHead=sweepOpen=false;dotView?.Hide();
        foreach(var b in dotBreaks)if(b!=null)Destroy(b.gameObject);dotBreaks.Clear();
    }
    private static float DotScale(float age,float life)
    {
        float pop=Mathf.Clamp01(age/.12f),grow=pop<1?1+2.4f*Mathf.Pow(pop-1,3)+1.4f*Mathf.Pow(pop-1,2):1;
        return grow*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(life-.3f,life,age)));
    }

    private void StartLaserWarning(float beat)
    {
        laserPhase=LaserPhase.Warning;
        fever?.Circuits?.BeginLaserCharge(Mathf.FloorToInt(beat));
        float beatSeconds=AttackBeat;
        float chargeEndBeat=beat+(pattern.HasValue?patternChargeBeats:Mathf.Max(1,settings.laserWarningBeats));
        float fireBeat=chargeEndBeat+.5f; // The shot follows the last two flashes at the same half-beat interval.
        laserChargeClock=beat*beatSeconds;
        laserChargeEndClock=chargeEndBeat*beatSeconds;
        laserFireClock=fireBeat*beatSeconds;
        // The background is full one beat before the shot, while the ring still has its last side to fill.
        float finalBeatStart=(fireBeat-1)*beatSeconds;
        circuitTravelAtFinalBeat=CircuitTravel(Mathf.InverseLerp(laserChargeClock,laserChargeEndClock,finalBeatStart));
        laserFlightSeconds=CursorDashTuning.HexFlightSeconds;
        redReformAt=-1;
    }

    private void AdvanceLaser()
    {
        if(laserPhase==LaserPhase.Idle)return;
        if(laserPhase==LaserPhase.Blocked){
            if(clock>=FeedEndClock+Mathf.Max(ArrowNode.DefaultBeamAfterglow,SparkLife))
                laserPhase=LaserPhase.Idle;
            return;
        }
        var player=PlayerCharacterController.instance;
        var box=player!=null?player.GetComponent<BoxCollider2D>():null;
        if(box==null||!box.isActiveAndEnabled){laserPhase=LaserPhase.Idle;return;}
        trackedHead=box.transform.TransformPoint(box.offset);
        Vector2 fromCenter=trackedHead-stage.NexusPosition;
        if(fromCenter.sqrMagnitude>.000001f)laserHeading=fromCenter.normalized;
        if(laserPhase==LaserPhase.Warning){
            if(clock<laserFireClock)return;
            laserPhase=LaserPhase.Outgoing;
            fever.Overdrive.Thump(.65f);
            if(CursorDashTuning.Toggle("fx.enabled",true))CursorDashAudio.Play(SoundCue.LaserFire);
        }
        Vector2 muzzle=LaserMuzzle,toHead=trackedHead-muzzle;
        float distance=toHead.magnitude;
        beamDirection=distance>.00001f?toHead/distance:laserHeading;
        // The full beam remains live from the recoiling corner to the advancing tip, even at long range.
        float reach=FlameCombatMath.LaserReach(distance,MuzzleSetback,LaserSpent);
        laserTip=muzzle+beamDirection*reach;
        float radius=Mathf.Max(0,settings.laserHitRadius);
        var tail=player.GetComponent<PlayerCharacterAfterImage>();
        var contact=FirstLaserContact(box,tail,muzzle,trackedHead,radius,LaserWidth,out bool guarded);
        if(!contact.hit||reach<distance*contact.along)return;
        if(guarded){
            blockPoint=contact.surface;
            blockTangent=Vector2.Dot(contact.tangent,beamDirection)>0?-contact.tangent:contact.tangent;
            blockClock=clock;
            laserPhase=LaserPhase.Blocked;
            // The tail pins this shot. The new ring starts at the nexus after the last energy leaves.
            redReformAt=FeedEndClock+RedReformDelay;
            GuardsDefended++;
            fever.AwardFlameDefense(settings.guardDefensePoints);
            stage.Feedback?.EmitFlameLaserBlock(blockPoint,beamDirection);
        }else BeginDeath(contact.surface,DeathCause.Laser);
    }

    private static CursorLaserContact FirstLaserContact(BoxCollider2D box,PlayerCharacterAfterImage tail,
        Vector2 muzzle,Vector2 target,float headRadius,float beamWidth,out bool guarded)
    {
        bool headHit=SweepHead(box,muzzle,target,headRadius,out float headAlong);
        CursorLaserContact block=default;
        bool rearFacesBeam=false;
        bool tailHit=tail!=null&&tail.TryGetLaserBlock(muzzle,target,Mathf.Max(headRadius,beamWidth*.5f),out block,out rearFacesBeam);
        // The head box overhangs the rear wings. A ray entering through the rear must reach
        // the actual wing (or any ribbon in front of it) before it resolves.
        guarded=FlameCombatMath.TailFirst(tailHit,block.along,headHit&&!rearFacesBeam,headAlong);
        if(guarded)return block;
        return new CursorLaserContact{hit=headHit,along=headAlong,surface=Vector2.Lerp(muzzle,target,headAlong)};
    }
    private static bool SweepHead(BoxCollider2D box,Vector2 start,Vector2 tip,float radius,out float along)
    {
        var pose=box.transform;
        Vector2 center=pose.TransformPoint(box.offset),scale=pose.lossyScale;
        Quaternion inverse=Quaternion.Inverse(pose.rotation);
        Vector2 a=inverse*(Vector3)(start-center),b=inverse*(Vector3)(tip-center);
        bool hit=FeverContactMath.Sweep(a.x,a.y,b.x,b.y,Mathf.Abs(box.size.x*scale.x)*.5f,
            Mathf.Abs(box.size.y*scale.y)*.5f,radius,out double fraction);
        along=(float)fraction;return hit;
    }

    // ---------------------------------------------------------------- death (unscaled; gameplay is already frozen)
    private void BeginDeath(Vector2 origin,DeathCause cause)
    {
        if(Current==State.Dying||Current==State.Done)return;
        DeathCrossReleased=ZoneReleasing;
        DeathBeamVisible=cause==DeathCause.Laser||laserPhase==LaserPhase.Outgoing||laserPhase==LaserPhase.Blocked;
        deathBeamEnd=cause==DeathCause.Laser?origin:blockPoint;
        if(cause==DeathCause.Zone&&laserPhase==LaserPhase.Outgoing){
            var player=PlayerCharacterController.instance;
            var box=player!=null?player.GetComponent<BoxCollider2D>():null;
            deathBeamEnd=trackedHead;
            if(box!=null){
                var contact=FirstLaserContact(box,player.GetComponent<PlayerCharacterAfterImage>(),LaserMuzzle,
                    trackedHead,Mathf.Max(0,settings.laserHitRadius),LaserWidth,out _);
                if(contact.hit)deathBeamEnd=contact.surface;
            }
        }
        Current=State.Dying;LastCause=cause;deathOrigin=origin;deathAge=0;cursorImpactFrameTime=0;impactFrame=Time.frameCount;blasted=false;
        stage.FlameDying=true;PlayerCharacterController.instance?.MoveStop();
        var board=stage.NexusPresentation?.GameboardCamera;
        deathTiming=new FlameDeathTiming(settings,board!=null?board:Camera.main,origin,stage.NexusPosition,stage.NexusRadius);
        var od=fever.Overdrive;if(od!=null){od.BeginDeath(deathTiming.AbsorbStart,deathTiming.AbsorbEnd);od.CancelAttack();}
        if(!DeathCrossReleased)zonePhase=ZonePhase.Idle;
        if(DeathBeamVisible&&laserView!=null)laserView.Renderer.sortingOrder=45;
        laserPhase=LaserPhase.Idle;
        ShatterCursor();
        Draw();
    }
    private void Update()
    {
        if(!Dying||(LastCause==DeathCause.Zone&&Time.frameCount==impactFrame))return;
        AdvanceDeath(Mathf.Min(.05f,Time.unscaledDeltaTime));
    }
    private void AdvanceDeath(float dt)
    {
        deathAge+=dt;var od=fever.Overdrive;AdvanceDotBreaks(dt);
        // Laser afterglow can tick on the impact frame. Keep that first cursor silhouette at contact for both attacks.
        if(Time.frameCount==impactFrame)cursorImpactFrameTime=deathAge;
        float cursorAge=FlameCursorShatter.MotionAge(deathAge-cursorImpactFrameTime);
        var sparks=od?.CursorSparks;
        cursorBreak?.Advance(cursorAge,sparks);
        sparks?.SimulateTo(cursorAge);
        if(cursorBreak!=null&&cursorAge>=FlameCursorShatter.Lifetime)ClearCursorBreak();
        if(od!=null){od.DeathAge=deathAge;od.AdvanceDeathShards(dt);}
        if(ZoneReleasing&&ZoneClock>=ZoneLaunchClock+FlameCrossPose.ReleaseSeconds)zonePhase=ZonePhase.Idle;
        float radius=deathTiming.BurnRadius(deathAge);
        od?.SetDeathBurn(deathOrigin,radius,deathAge>=deathTiming.Hold);
        // Dots under the burnt-paper edge go with it (no reward).
        if(radius>0)for(int i=dots.Count-1;i>=0;i--)if(FlameCombatMath.Burned(dots[i].position,deathOrigin,radius))dots.RemoveAt(i);
        if(!blasted&&!ZoneReleasing&&deathAge>=deathTiming.Blast){
            blasted=true;stage.FlameDeath(deathOrigin);
        }
        if(blasted)stage.SampleFlameFinale(deathTiming.FinaleAge(deathAge));
        if(deathAge>=deathTiming.End){
            od?.Extinguish();Current=State.Done;HideCombat();overlayView?.Hide();
            stage.FinishFlameDeath();return;
        }
        Draw();
    }
    private void ShatterCursor()
    {
        bool effects=CursorDashTuning.Toggle("fx.enabled",true);
        float gain=CursorDashTuning.VfxIntensity;
        Vector2 incoming=beamDirection;
        if(LastCause==DeathCause.Zone){
            Vector2 axis=ZoneAxis,side=new Vector2(axis.y,-axis.x),contact=deathOrigin-zoneCenter;
            float forward=Vector2.Dot(contact,axis),across=Vector2.Dot(contact,side);
            incoming=Mathf.Abs(forward)>=Mathf.Abs(across)?axis*Mathf.Sign(forward):side*Mathf.Sign(across);
        }
        var sprite=PlayerCharacterController.instance?.CursorVisual;
        if(sprite!=null&&!sprite.forceRenderingOff){
            if(effects&&gain>0&&sprite.enabled&&sprite.sprite!=null&&material!=null){
                // A swept cross can catch the head before the end of a long movement frame.
                Vector2 offset=LastCause==DeathCause.Zone?deathOrigin-PlayerPosition(out _):Vector2.zero;
                cursorBreak=new FlameCursorShatter(sprite,material,stage.gameObject.layer,offset,incoming,gain);
            }
            shatteredCursor=sprite;sprite.forceRenderingOff=true;
        }
        PlayerCharacterAfterImage.instance?.ClearTrail();
        if(!effects)return;
        if(cursorBreak==null&&gain>0)fever.Overdrive?.CursorSparks.Explode(deathOrigin,.20f,Mathf.RoundToInt(24*gain));
        stage.Feedback?.EmitFlameCursorImpact(deathOrigin,incoming);
        CursorDashAudio.Play(SoundCue.Death);
    }

    // ---------------------------------------------------------------- drawing
    private float ZoneReach()
    {
        var camera=Camera.main;if(camera==null)return 12;
        Vector2 offset=(Vector2)camera.transform.position-zoneCenter;
        float h=camera.orthographicSize,w=h*camera.aspect;
        return new Vector2(Mathf.Abs(offset.x)+w,Mathf.Abs(offset.y)+h).magnitude+.5f;
    }
    private float FaceReach(Camera camera,Vector2 axis,bool toViewportEdge=false)
    {
        if(camera==null)return Mathf.Max(2,12/zoneHalfSide);
        Vector2 offset=(Vector2)camera.transform.position-zoneCenter,right=camera.transform.right,up=camera.transform.up;
        float x=Vector2.Dot(axis,right),y=Vector2.Dot(axis,up),height=camera.orthographicSize;
        float rx=Mathf.Abs(x)<.00001f?Mathf.Infinity:(height*camera.aspect+Mathf.Sign(x)*Vector2.Dot(offset,right)+zoneHalfSide*Mathf.Abs(y))/Mathf.Abs(x);
        float ry=Mathf.Abs(y)<.00001f?Mathf.Infinity:(height+Mathf.Sign(y)*Vector2.Dot(offset,up)+zoneHalfSide*Mathf.Abs(x))/Mathf.Abs(y);
        float edge=Mathf.Min(rx,ry);
        if(toViewportEdge){
            // An angled strip can leave through a corner. Its last visible point must still be inside the viewport.
            float farCorner=Vector2.Dot(offset,axis)+height*(camera.aspect*Mathf.Abs(x)+Mathf.Abs(y));
            return Mathf.Max(1,Mathf.Min(edge,farCorner)/zoneHalfSide);
        }
        return Mathf.Max(1,edge/zoneHalfSide+.15f);
    }
    private void WipeStrip(Vector2 forward,Vector2 side,Vector2 low,Vector2 high,Vector2 farLow,Vector2 farHigh,Color floor,Color charge)
    {
        Vector2 World(Vector2 p)=>zoneCenter+forward*p.x+side*p.y;
        Vector2 a=World(low),b=World(high),c=World(farHigh),d=World(farLow);
        zoneView.Quad(a,b,c,d,floor);zoneView.Quad(a,b,c,d,charge);
    }
    private void DrawCross(Camera camera)
    {
        if(zoneHalfSide<=0)return;
        bool pieces=ShowingPieces,releasing=zonePhase==ZonePhase.Releasing;
        FlameCrossPose.WarningLengths(ZoneClock-zoneWarningClock,ZoneLaunchClock-zoneWarningClock,out float floorLength,out float chargeLength);
        float sinceOpen=ZoneReleaseAge;
        var pose=pieces?FlameCrossPose.At(sinceOpen,zoneBeat):default;
        var nearPose=releasing?FlameCrossPose.At(Mathf.Max(0,sinceOpen-FlameCrossPose.NearTrailSeconds),zoneBeat):pose;
        var farPose=releasing?FlameCrossPose.At(Mathf.Max(0,sinceOpen-FlameCrossPose.FarTrailSeconds),zoneBeat):pose;
        crossX=pieces?pose.StrokeX:new Vector4(0,0,0,Dying?0:zonePhase==ZonePhase.Warning?1:2);
        crossY=pieces?pose.StrokeY:Vector4.zero;
        if(pieces)crossStroke=new Vector4(pose.StrokeScale,nearPose.HalfSpan/pose.HalfSpan,farPose.HalfSpan/pose.HalfSpan,0);
        Color floor=ZoneFloor,charge=ZoneCharge;
        Vector2 axis=ZoneAxis;
        crossNearLag=crossFarLag=Vector4.zero;
        for(int face=0;face<4;face++){
            Vector2 side=new Vector2(axis.y,-axis.x),forward=axis*zoneHalfSide;
            float reach=FaceReach(camera,axis,toViewportEdge:!releasing);
            if(pieces)crossCenters[face]=pose.Center(reach);
            if(releasing){
                float center=crossCenters[face];var front=FlameCrossFront.At(sinceOpen,reach);var mid=FlameCrossFront.FarBend(reach);
                crossNearLag[face]=Mathf.Clamp(center-nearPose.Center(reach),0,.46f);
                crossFarLag[face]=Mathf.Clamp(center-farPose.Center(reach),0,.96f);
                WipeStrip(forward,side*zoneHalfSide,front.Low,front.Bend,new Vector2(reach,-1),mid,floor,charge);
                WipeStrip(forward,side*zoneHalfSide,front.Bend,front.High,mid,new Vector2(reach,1),floor,charge);
            }else{
                Vector2 start=zoneCenter+forward,end=zoneCenter+forward*reach;
                zoneView.Line(start,Vector2.Lerp(start,end,floorLength),zoneHalfSide*2,floor);
                zoneView.Line(start,Vector2.Lerp(start,end,chargeLength),zoneHalfSide*2,charge);
            }
            axis=side;
        }
    }
    private void Draw()
    {
        if(zoneView==null)return;
        bool dying=Dying;
        // Zone
        crossX=Vector4.zero;
        zoneView.Begin();
        if(zonePhase!=ZonePhase.Idle)DrawCross(Camera.main);
        else if(Running&&fever.Overdrive.AmberEntering)crossX.w=1;
        zoneView.End();
        DrawLaser();
        // Death focus: everything but the cause dims briefly.
        overlayView.Begin();
        if(dying){
            float dim=deathAge<settings.deathHold?.5f:.5f*Mathf.Clamp01(1-(deathAge-settings.deathHold)/.15f);
            var camera=Camera.main;
            if(dim>0&&camera!=null){float h=camera.orthographicSize+1,w=h*camera.aspect+1;Vector2 c=camera.transform.position;overlayView.Quad(c+new Vector2(-w,-h),c+new Vector2(-w,h),c+new Vector2(w,h),c+new Vector2(w,-h),new Color(0,0,0,dim));}
        }
        overlayView.End();
        // Score dots pop in and shrink away at the end of their life.
        dotView.Begin();
        float dotLife=Mathf.Max(.4f,settings.dotLife);
        foreach(var d in dots){float r=settings.dotRadius*DotScale(d.age,dotLife);if(r>.002f)dotView.Sector(d.position,0,Mathf.PI,0,r,DotColor,20);}
        dotView.End();
    }
    private void DrawLaser()
    {
        laserView.Begin();
        Vector2 muzzle=LaserMuzzle;
        float width=LaserWidth;
        if(laserPhase!=LaserPhase.Idle){
            if(laserPhase==LaserPhase.Warning){
                float pulse=LaserFlash;
                Color sight=Color.Lerp(EmissionColor,Color.white,.16f*pulse);
                sight.a=Mathf.Lerp(.18f,1,pulse);
                laserView.Line(muzzle,trackedHead,width,sight);
            }else if(laserPhase==LaserPhase.Outgoing){
                laserView.Line(muzzle,laserTip,width,EmissionColor);
            }else{
                Color beam=EmissionColor;
                beam.a*=1-Mathf.Clamp01((clock-FeedEndClock)/ArrowNode.DefaultBeamAfterglow);
                if(beam.a>0)DrawBlockedBeam(muzzle,width,beam);
                DrawGuardSparks(width);
            }
        }else if(Dying&&DeathBeamVisible){
            // A shot already discharged keeps its contact flash while either attack shatters the cursor.
            float age=Time.frameCount==impactFrame?0:deathAge;
            if(age<ArrowNode.DefaultBeamAfterglow){
                Color beam=EmissionColor;
                beam.a*=1-age/ArrowNode.DefaultBeamAfterglow;
                if((deathBeamEnd-muzzle).sqrMagnitude<.00000001f)
                    laserView.Sector(deathBeamEnd,0,Mathf.PI,0,width*.5f,beam,8);
                else laserView.Line(muzzle,deathBeamEnd,width,beam);
            }
        }
        laserView.End();
    }

    private void DrawBlockedBeam(Vector2 muzzle,float width,Color beam)
    {
        Vector2 ray=blockPoint-muzzle;
        float distance=ray.magnitude;
        if(distance<=.00001f)return;
        Vector2 forward=ray/distance,side=new Vector2(-forward.y,forward.x)*(width*.5f);
        Vector2 normal=new Vector2(-blockTangent.y,blockTangent.x);
        if(Vector2.Dot(normal,forward)>0)normal=-normal;
        // Trim the half of the flat tip which would cross an oblique ribbon. The center ends on its surface.
        float bevel=Vector2.Dot(side,normal)/Mathf.Max(.001f,-Vector2.Dot(forward,normal));
        for(int sign=-1;sign<=1;sign+=2){
            float end=Mathf.Max(0,distance+Mathf.Min(0,sign*bevel));
            Vector2 edge=muzzle+sign*side;
            laserView.Quad(muzzle,edge,edge+forward*end,blockPoint,beam);
        }
    }

    private void DrawGuardSparks(float width)
    {
        if(!CursorDashTuning.Toggle("fx.enabled",true)||!CursorDashTuning.Toggle("fx.particles",true))return;
        float age=Mathf.Max(0,clock-blockClock);
        Vector2 normal=new Vector2(-blockTangent.y,blockTangent.x);
        if(Vector2.Dot(normal,beamDirection)>0)normal=-normal;
        float gain=CursorDashTuning.VfxIntensity;
        if(gain<=0)return;
        // The hex destruction supplies the first impact. Only later sparks come from the remaining feed.
        float feedAge=Mathf.Min(age,FeedEndClock-blockClock);
        int last=Mathf.FloorToInt(feedAge/SparkInterval);
        int first=Mathf.Max(1,Mathf.FloorToInt((age-SparkLife)/SparkInterval));
        // The contact point itself stays lit while the beam is held there, flickering with each burst.
        float hold=age<=FeedEndClock-blockClock?1:Mathf.Clamp01(1-(age-(FeedEndClock-blockClock))/SparkLife);
        if(hold>0){
            float flicker=.75f+.25f*Mathf.Cos(age/SparkInterval*Mathf.PI*2);
            float r=width*(1.05f+.35f*flicker);
            Color core=Color.Lerp(EmissionColor,Color.white,.75f);core.a=gain*hold;
            laserView.Quad(blockPoint+blockTangent*r,blockPoint+normal*r*.8f,blockPoint-blockTangent*r,blockPoint-normal*r*.8f,core);
        }
        for(int burst=first;burst<=last;burst++){
            float t=Mathf.Max(0,age-burst*SparkInterval)/SparkLife;
            if(t>=1)continue;
            for(int i=0;i<3;i++){
                // Repeatable, sharply bent streaks slide along the struck ribbon, on the incoming side; the third kicks straight back.
                float seed=Mathf.Repeat((burst*3+i)*.618034f,1);
                float glide=i==1?-.62f:i==2?(seed-.5f)*.5f:1;
                float lift=i==2?1.4f:.32f+.92f*seed;
                Vector2 direction=(blockTangent*glide+normal*lift).normalized;
                float reach=width*5.6f*(.82f+.42f*seed);
                Vector2 root=blockPoint+direction*(reach*t);
                float length=reach*(1-t)*(.80f+.24f*Mathf.Sin(t*Mathf.PI));
                Vector2 bend=root+direction*length*.46f+normal*length*.19f;
                Vector2 tip=root+direction*length;
                float stroke=width*.42f*(1-t*.7f);
                Color spark=Color.Lerp(EmissionColor,Color.white,.15f+.55f*(1-t));spark.a=gain*(1-t*t);
                laserView.Line(root,bend,stroke,spark);
                Vector2 lastLeg=tip-bend;
                Vector2 edge=new Vector2(-lastLeg.y,lastLeg.x).normalized*(stroke*.5f);
                laserView.Quad(bend-edge,bend+edge,tip,tip,spark);
            }
        }
    }
    private void ClearCursorBreak()
    {
        cursorBreak?.Dispose();
        cursorBreak=null;
    }
    private void RestoreCursor()
    {
        ClearCursorBreak();
        fever?.Overdrive?.CursorSparks.Clear();
        if(shatteredCursor!=null)shatteredCursor.forceRenderingOff=false;
        shatteredCursor=null;
    }

    // ---------------------------------------------------------------- lifecycle
    private void ClearCombat()
    {
        ResetPatterns();DeathCrossReleased=DeathBeamVisible=false;
        zonePhase=ZonePhase.Idle;crossX=Vector4.zero;zoneHead.Reset();zoneLaunchBeat=-1;redReformAt=-1;
        laserPhase=LaserPhase.Idle;laserChargeClock=laserChargeEndClock=laserFireClock=blockClock=circuitTravelAtFinalBeat=0;
        laserHeading=beamDirection=Vector2.right;
        fever?.Overdrive?.CancelAttack();ClearDots();RestoreCursor();
    }
    private void HideCombat(){ClearCursorBreak();zonePhase=ZonePhase.Idle;crossX=Vector4.zero;laserPhase=LaserPhase.Idle;ClearDots();zoneView?.Hide();laserView?.Hide();}
    public void ResetCombat()
    {
        ClearCombat();Current=State.Idle;LastCause=DeathCause.None;clock=graceAge=deathAge=0;lastBeat=-1;
        Attacks=GuardsDefended=DotsCollected=0;blasted=false;dotTimer=0;
        if(stage!=null)stage.FlameDying=false;
        if(zoneView!=null)zoneView.Renderer.sortingOrder=-960;
        if(laserView!=null)laserView.Renderer.sortingOrder=30;
        zoneView?.Hide();laserView?.Hide();overlayView?.Hide();
    }
    private void OnDestroy(){RestoreCursor();ClearDots();zoneView?.Dispose();laserView?.Dispose();overlayView?.Dispose();dotView?.Dispose();if(material!=null)Destroy(material);}
}

/// <summary>One dynamic flat-color mesh (vertex colors, Sprites/Default). Lives outside the stage hierarchy.</summary>
public sealed class FlameMesh
{
    private readonly List<Vector3> vertices=new List<Vector3>();private readonly List<Color> colors=new List<Color>();private readonly List<int> triangles=new List<int>();
    private readonly Mesh mesh;private readonly GameObject root;
    public MeshRenderer Renderer {get;}
    public FlameMesh(string name,Material material,int order,int layer)
    {
        root=new GameObject(name){hideFlags=HideFlags.DontSave,layer=layer};mesh=new Mesh{hideFlags=HideFlags.DontSave};mesh.MarkDynamic();
        root.AddComponent<MeshFilter>().sharedMesh=mesh;Renderer=root.AddComponent<MeshRenderer>();Renderer.sharedMaterial=material;Renderer.sortingOrder=order;root.SetActive(false);
    }
    public void Begin(){vertices.Clear();colors.Clear();triangles.Clear();}
    public void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color color)
    {
        int i=vertices.Count;vertices.Add(a);vertices.Add(b);vertices.Add(c);vertices.Add(d);for(int k=0;k<4;k++)colors.Add(color);
        triangles.Add(i);triangles.Add(i+1);triangles.Add(i+2);triangles.Add(i);triangles.Add(i+2);triangles.Add(i+3);
    }
    public void Line(Vector2 p,Vector2 q,float width,Color color)
    {
        Vector2 d=q-p;if(d.sqrMagnitude<1e-10f)return;Vector2 n=new Vector2(-d.y,d.x).normalized*width*.5f;Quad(p-n,p+n,q+n,q-n,color);
    }
    public void Sector(Vector2 apex,float direction,float half,float r0,float r1,Color color,int segments)
    {
        if(r1<=r0)return;
        for(int i=0;i<segments;i++){
            float a0=direction-half+2*half*i/segments,a1=direction-half+2*half*(i+1)/segments;
            Vector2 u0=new Vector2(Mathf.Cos(a0),Mathf.Sin(a0)),u1=new Vector2(Mathf.Cos(a1),Mathf.Sin(a1));
            Quad(apex+u0*r0,apex+u0*r1,apex+u1*r1,apex+u1*r0,color);
        }
    }
    public void End()
    {
        mesh.Clear();if(vertices.Count==0){root.SetActive(false);return;}
        mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetTriangles(triangles,0);root.SetActive(true);
    }
    public void Hide(){Begin();End();}
    public void Dispose(){if(root!=null)Object.Destroy(root);if(mesh!=null)Object.Destroy(mesh);}
}
