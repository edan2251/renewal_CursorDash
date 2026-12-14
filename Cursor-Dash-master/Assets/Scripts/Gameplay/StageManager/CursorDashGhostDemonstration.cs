using System.Collections.Generic;
using UnityEngine;

/// <summary>Analog input planner for one cloned real player. Real pooled Nodes, Physics and trail reflection own all kills.</summary>
public sealed class CursorDashGhostDemonstration
{
    private readonly StageManager stage;private readonly CursorDashPractice practice;private readonly GameObject root;
    private readonly PlayerCharacterController actor;private readonly Material particleSource;
    private readonly Dictionary<Node,ulong> owned=new Dictionary<Node,ulong>();private readonly List<Node> expired=new List<Node>();
    private readonly List<CircularBreakVfx> circles=new List<CircularBreakVfx>();private readonly List<ImpactFragments> hexes=new List<ImpactFragments>();
    private readonly Dictionary<int,ulong> collected=new Dictionary<int,ulong>();
    private Node target,plannedTarget;private ulong plannedExecution;private Vector2 approach,cross,steering;
    private Vector2 routeStart,routeC1,routeC2,routeEnd;private float routeAt,routeSeconds,idleAngle;
    private readonly float[] routeLengths=new float[33];private float routeLength,routeTravel;
    private bool crossing,stopped,outro;private float clock,nextSpawn,chooseAfter,steerDelta;private int nextKind;
    public bool Outro=>outro;
    /// <summary>What the ghost is doing now, for the caption beside it.</summary>
    public enum Action { Idle, Approach, Wait, Strike, Defend, Cross, Blocked, Kill }
    public Action Current=>clock-killedAt<.9f?Action.Kill:clock-reflectedAt<.9f?Action.Blocked:action;
    /// <summary>The only node kind demonstrated, or -1 to alternate.</summary>
    public int Kind {get;private set;}=-1;
    private Action action=Action.Idle;private float killedAt=-9,reflectedAt=-9,speed,turnVelocity;
    public float Opacity {get;set;}=1;
    public float LastCircleContactCharge {get;private set;}
    public float LastDefenseDistance {get;private set;}
    public float CruiseInput=>InputLimit;
    public PlayerCharacterAfterImage Trail {get;}
    public bool Running=>!stopped&&!outro&&stage!=null&&stage.IsPlaying&&practice!=null&&!practice.Resetting;
    public Vector2 Head=>actor==null?Vector2.zero:(Vector2)actor.transform.position;
    public Vector2 Facing=>steering.sqrMagnitude>.0001f?steering.normalized:Vector2.up;
    public int CircleKills {get;private set;}
    public int HexKills {get;private set;}
    public int Reflections {get;private set;}
    public int Misses {get;private set;}
    public int ActiveCount=>owned.Count;
    /// <summary>The ghost must be the most visible moving thing on screen: a bright ice-blue, never background grey.</summary>
    public static readonly Color GhostInk=new Color(.62f,.84f,1f,1f);
    // Dimming mixes the ink toward the board instead of lowering alpha: the ghost stays opaque, so where the tail runs
    // under the head nothing doubles up. Alpha only takes over at the very start of a fade-in and the end of a fade-out.
    private static readonly Color BoardTone=new Color(.11f,.035f,.19f,1);
    public Color InkColor {get{float o=Mathf.Clamp01(Opacity);var color=Color.Lerp(BoardTone,GhostInk,o);color.a=Mathf.Clamp01(o/.3f);return color;}}
    public float SketchAmount=>0f;
    /// <summary>Circle strikes land while the ring is still filling, so the freeze shows "before it fills".</summary>
    public const float StrikeCharge=.6f;
    /// <summary>Set by the guide: report the explained moment once (circle contact / tail across the laser path).</summary>
    public bool WatchMoment {get;set;}
    public bool MomentDue {get;private set;}
    public Vector2 MomentFocus {get;private set;}
    public float MomentRadius {get;private set;}
    /// <summary>World seconds the explained moment keeps playing after the kill, so the break itself is seen.</summary>
    public const float LessonTail=.18f;
    /// <summary>The node of the explained moment.</summary>
    public Node MomentNode {get;private set;}
    public CursorDashGhostDemonstration(StageManager owner,CursorDashPractice guide)
    {
        stage=owner;practice=guide;var real=PlayerCharacterController.instance;
        root=new GameObject("Tutorial autonomous player only"){hideFlags=HideFlags.DontSave};root.SetActive(false);root.transform.SetParent(stage.transform,false);
        var copy=Object.Instantiate(real.gameObject,root.transform);copy.name="Gray ghost — real player movement";
        actor=copy.GetComponent<PlayerCharacterController>();actor.SetDemonstration(this);
        Trail=copy.GetComponent<PlayerCharacterAfterImage>();
        var pool=new GameObject("Ghost trail collider pool");pool.transform.SetParent(root.transform,false);Trail.ConfigureDemonstration(this,pool);
        actor.transform.position=Camera.main.ViewportToWorldPoint(new Vector3(.5f,.24f,-Camera.main.transform.position.z));
        root.SetActive(true);
        actor.WearDefaultCursor(real.BaseArtwork);
        var realBody=real.GetComponent<Collider2D>();var ghostBody=actor.GetComponent<Collider2D>();if(realBody!=null&&ghostBody!=null)Physics2D.IgnoreCollision(realBody,ghostBody,true);
        var style=copy.AddComponent<CursorDashGuideStyle>();style.Bind(this);
        steering=Vector2.right*InputLimit;actor.transform.LookAt2D(Head+Vector2.right);Trail.SeedVisualTail(Vector2.right);
        particleSource=real.transform.Find("CursorVisual").GetComponent<SpriteRenderer>().sharedMaterial;
        nextSpawn=.38f;
    }
    public void Tick(float delta)
    {
        if(!Running||delta<=0)return;clock+=delta;steerDelta=delta;expired.Clear();
        foreach(var pair in owned)if(pair.Key==null||!pair.Key.gameObject.activeSelf||pair.Key.Demonstration!=this||pair.Key.ExecutionId!=pair.Value)expired.Add(pair.Key);
        foreach(var node in expired)owned.Remove(node);
        var visual=stage.Fever.Visuals;int cap=visual==null?2:visual.tutorialGhostLimit;if(Kind>=0)cap=1;
        if(CursorDashGuideRules.SupplyDue(clock,nextSpawn,owned.Count,cap)){
            nextSpawn=clock+(visual==null?3.1f:Mathf.Max(.4f,visual.tutorialGhostSupplySeconds));
            if(Kind>=0)nextKind=Kind;
            if(practice.TryPosition(nextKind,this,out var position)){
                var node=stage.NodeCreator.SpawnDemonstrationAt(nextKind,position,this);
                // Demonstration nodes wear the ghost's colour, apart from the player's own practice nodes.
                if(node!=null){owned[node]=node.ExecutionId;var style=node.GetComponent<CursorDashGuideStyle>();if(style==null)style=node.gameObject.AddComponent<CursorDashGuideStyle>();style.Bind(this);nextKind=1-nextKind;}
            }
        }
        if(target==null||!target.gameObject.activeSelf||target.Demonstration!=this||target.Phase==Node.NodePhase.Inactive||target.Phase==Node.NodePhase.Resolving&&!((target as ArrowNode)?.ReflectedReturnPending??false))target=null;
        if(clock<chooseAfter){action=Action.Idle;Steer(steering,0);return;}
        ArrowNode urgent=null;float soon=float.PositiveInfinity;NormalNode nearest=null;float distance=float.PositiveInfinity;
        foreach(var pair in owned){var node=pair.Key;
            if(node is ArrowNode arrow&&(arrow.Phase==Node.NodePhase.Preparing||arrow.Phase==Node.NodePhase.Warning)){
                float remaining=UntilFire(arrow);if(remaining<soon){soon=remaining;urgent=arrow;}
            }else if(node is NormalNode circle&&(circle.Phase==Node.NodePhase.Preparing||circle.Phase==Node.NodePhase.Warning)){
                float d=Vector2.Distance(Head,circle.transform.position);if(d<distance){distance=d;nearest=circle;}
            }
        }
        if(target==null)target=urgent!=null&&(nearest==null||soon<1.1f)?(Node)urgent:nearest;
        else if(urgent!=null&&soon<Mathf.Max(.85f,Vector2.Distance(Head,stage.NexusPosition)/MotionSpeed+.6f)&&!(target is ArrowNode))target=urgent;
        if(target is ArrowNode hex){
            // A real return is already autonomous. Release this target once, then keep the cruise
            // route instead of re-planning an expired approach every frame while the return flies.
            if(hex.Phase==Node.NodePhase.Resolving){target=plannedTarget=null;routeSeconds=0;action=Action.Idle;Cruise();return;}
            if(hex!=plannedTarget||hex.ExecutionId!=plannedExecution){
                plannedTarget=hex;plannedExecution=hex.ExecutionId;crossing=false;PlanCrossing(hex);
                PlanRoute(approach,Mathf.Max(.1f,UntilFire(hex)-DefenseLead),(cross-approach).normalized);
            }
            if(!crossing&&UntilFire(hex)<=DefenseLead){
                crossing=true;Vector2 tangent=(cross-approach).normalized;
                PlanRoute(cross+tangent*.45f,0,tangent);
            }
            action=crossing?Action.Cross:Action.Defend;
            if(!crossing&&RouteFinished)Steer((approach-cross).normalized+(approach-stage.NexusPosition).normalized*.12f,.7f);else FollowRoute(crossing?1.15f:1);
        }else if(target is NormalNode circle){
            if(circle!=plannedTarget||circle.ExecutionId!=plannedExecution){
                plannedTarget=circle;plannedExecution=circle.ExecutionId;crossing=false;
                Vector2 away=(Head-(Vector2)circle.transform.position).normalized;if(away.sqrMagnitude<.1f)away=Vector2.down;
                var own=actor.GetComponent<BoxCollider2D>();
                float clearance=circle.RestContactRadius+(own==null?.1f:own.bounds.extents.magnitude)+.14f;
                approach=(Vector2)circle.transform.position+away*clearance;
                PlanRoute(approach,Mathf.Max(.1f,(StrikeCharge-.12f-circle.PreparationProgress)*circle.PreparationSeconds),-away,circle,clearance);
            }
            if(!crossing&&circle.PreparationProgress>=StrikeCharge-.12f){
                crossing=true;Vector2 inward=((Vector2)circle.transform.position-Head).normalized;
                PlanRoute((Vector2)circle.transform.position+inward*.7f,0,inward);
            }
            // If a bounded curve finishes a little early, keep coasting past its side. Never
            // stop, crawl at an anchor or switch to a higher-speed contact/defense dash.
            action=crossing?Action.Strike:RouteFinished||Vector2.Distance(Head,approach)<.6f?Action.Wait:Action.Approach;
            if(!crossing&&RouteFinished){
                Vector2 away=(approach-(Vector2)circle.transform.position).normalized;
                Vector2 tangent=new Vector2(-away.y,away.x);if(Vector2.Dot(tangent,steering)<0)tangent=-tangent;
                Steer(tangent+away*.12f,.75f);
            }else FollowRoute(crossing?1.15f:1);
        }else {action=Action.Idle;if(plannedTarget!=null){plannedTarget=null;routeSeconds=0;}Cruise();}
        DetectMoment();
        RefreshHighlight();
    }
    private void DetectMoment()
    {
        MomentDue=false;if(!WatchMoment||target==null)return;
        if(target is NormalNode circle&&crossing&&circle.Phase==Node.NodePhase.Preparing){
            Vector2 center=circle.transform.position;float d=Vector2.Distance(Head,center);
            // Shortly before contact: the freeze eases in over ~0.1 s of world time, leaving a short slow-motion approach.
            float untilContact=Mathf.Max(0,d-circle.RestContactRadius)/Mathf.Max(.1f,MotionSpeed*1.45f);
            if(untilContact<=.38f){MomentFocus=(Head+center)*.5f;MomentRadius=Mathf.Max(.75f,d*.5f+circle.TutorialFootprint+.15f);MomentNode=circle;MomentDue=true;}
        }else if(target is ArrowNode hex&&crossing&&(hex.Phase==Node.NodePhase.Preparing||hex.Phase==Node.NodePhase.Warning)&&Trail!=null){
            Vector2 origin=hex.transform.position;
            Vector2 end=LaserEnd(hex);float length=Mathf.Max(.01f,Vector2.Distance(origin,end));
            // Only the planned pass across the middle of the path counts, and only just before firing, so the slow motion is short.
            if(Trail.TryBlockBeam(origin,end,.05f,out var contact)&&Vector2.Distance(origin,contact)>=length*.2f&&Vector2.Distance(origin,contact)<=length*.9f
                &&UntilFire(hex)<=.3f&&UntilFire(hex)>.1f){
                // Frame the hex, the blocking point and the ghost's head, so the call sits clear of all three.
                Vector2 min=Vector2.Min(Vector2.Min(origin,contact),Head),max=Vector2.Max(Vector2.Max(origin,contact),Head);
                MomentFocus=(min+max)*.5f;MomentRadius=Mathf.Max(.75f,Mathf.Max(Vector2.Distance(MomentFocus,origin),Mathf.Max(Vector2.Distance(MomentFocus,contact),Vector2.Distance(MomentFocus,Head)))+.4f);MomentNode=hex;MomentDue=true;
            }
        }
        // Fallback so the first hex is always the explained one: if the ghost crossed too late for the window before
        // firing, freeze while the beam heads for the tail, or just after it reflects.
        if(!MomentDue&&target is ArrowNode late&&Trail!=null){
            Vector2 origin=late.transform.position;Vector2 end=LaserEnd(late),contact;bool due=false;
            if(late.Phase==Node.NodePhase.Fired&&Trail.TryBlockBeam(origin,end,.05f,out contact))due=true;
            else if(late.ReflectedReturnPending&&late.ReturnProgress<.3f){contact=late.LastBlockPoint;due=true;}
            else contact=end;
            if(due){
                Vector2 min=Vector2.Min(Vector2.Min(origin,contact),Head),max=Vector2.Max(Vector2.Max(origin,contact),Head);
                MomentFocus=(min+max)*.5f;MomentRadius=Mathf.Max(.75f,Mathf.Max(Vector2.Distance(MomentFocus,origin),Mathf.Max(Vector2.Distance(MomentFocus,contact),Vector2.Distance(MomentFocus,Head)))+.4f);MomentNode=late;MomentDue=true;
            }
        }
    }
    /// <summary>Where the hex's laser will end: the Nexus rim facing the node.</summary>
    public static Vector2 LaserEnd(ArrowNode node){var stage=StageManager.instance;Vector2 o=node.transform.position;return stage.NexusPosition+(o-stage.NexusPosition).normalized*stage.NexusRadius;}
    public static float SecondsToFire(ArrowNode node)=>UntilFire(node);
    private float InputLimit=>Mathf.Clamp(stage.Fever.Visuals==null?.375f:stage.Fever.Visuals.tutorialGhostInput,.15f,.85f);
    private float MotionSpeed=>Mathf.Max(.1f,actor.MoveSpeed*InputLimit);
    private float DefenseLead=>Mathf.Clamp(.65f*.50f/InputLimit,.35f,(Trail==null?.6782609f:Trail.Lifetime)+.20f); // Ghost route only; the actual shot clock is unchanged.
    private bool RouteFinished=>routeLength<=.001f||Vector2.Distance(Head,routeEnd)<.23f||routeTravel>=routeLength-.05f;
    private static Vector2 OutsideTarget(Vector2 p,Vector2 center,Vector2 away,float clearance,Vector2 lo,Vector2 hi)
    {
        float along=Vector2.Dot(p-center,away);if(along>=clearance)return p;
        // Project inside the intersection of the viewport and the target's safe half-plane.
        // An unrestricted push could put a control beyond the screen and strand the real cursor.
        Vector2 corner=new Vector2(away.x>=0?hi.x:lo.x,away.y>=0?hi.y:lo.y);
        return Vector2.Lerp(p,corner,(clearance-along)/Mathf.Max(.0001f,Vector2.Dot(corner-center,away)-along));
    }
    private static float UntilFire(ArrowNode node)=>node.Timeline==null?float.PositiveInfinity:node.SpawnedAt+(float)(node.Timeline.FireAt*node.BeatSeconds)-Time.time;
    private void PlanCrossing(ArrowNode node)
    {
        // One straight pass across the middle of the laser's path, slightly slanted toward the Nexus.
        Vector2 origin=node.transform.position,end=LaserEnd(node),along=(end-origin).normalized;
        var middle=Vector2.Lerp(origin,end,.5f);var normal=new Vector2(-along.y,along.x);
        Vector2 slant=(normal+along*.45f).normalized,other=(-normal+along*.45f).normalized;
        // Enter from the side the ghost is already on, so the pass needs no loop.
        var side=Vector2.Dot(Head-middle,normal)<0?slant:other;
        approach=middle-side*1.25f;cross=middle+side*1.25f;
    }
    private void PlanRoute(Vector2 end,float seconds,Vector2 arrival=default,NormalNode avoid=null,float clearance=0)
    {
        var camera=Camera.main;Vector2 lo=camera.ViewportToWorldPoint(new Vector3(.1f,.14f,0)),hi=camera.ViewportToWorldPoint(new Vector3(.9f,.86f,0));
        Vector2 away=avoid==null?Vector2.zero:(Head-(Vector2)avoid.transform.position).normalized;
        end=PlayerCharacterController.ClampPosition(end,lo,hi);if(avoid!=null)end=OutsideTarget(end,avoid.transform.position,away,clearance,lo,hi);
        routeStart=Head;routeEnd=end;routeAt=clock;routeTravel=0;
        Vector2 d=end-Head,tangent=steering.sqrMagnitude>.002f?steering.normalized:d.normalized;
        if(tangent.sqrMagnitude<.1f)tangent=Vector2.up;if(arrival.sqrMagnitude<.1f)arrival=d.normalized;
        float reach=Mathf.Clamp(d.magnitude*.34f,.18f,.9f),wanted=Mathf.Max(d.magnitude,seconds*MotionSpeed);
        Vector2 side=new Vector2(-d.y,d.x).normalized;if(side.sqrMagnitude<.1f)side=new Vector2(-tangent.y,tangent.x);
        if(Vector2.Dot(side,tangent)<0)side=-side;
        float error=float.PositiveInfinity;Vector2 best1=Head,best2=end;
        // Fit one bounded broad curve to the available wait, rather than varying speed along it.
        for(int sign=0;sign<2;sign++)for(int n=0;n<=12;n++){
            float bow=n/12f*Mathf.Min(wanted,Vector2.Distance(lo,hi))*(sign==0?1:-1);
            routeC1=PlayerCharacterController.ClampPosition(Head+tangent*reach+side*bow,lo,hi);
            routeC2=PlayerCharacterController.ClampPosition(end-arrival.normalized*reach+side*bow,lo,hi);
            if(avoid!=null){routeC1=OutsideTarget(routeC1,avoid.transform.position,away,clearance,lo,hi);routeC2=OutsideTarget(routeC2,avoid.transform.position,away,clearance,lo,hi);}
            float length=0;Vector2 previous=routeStart;
            for(int j=1;j<routeLengths.Length;j++){Vector2 p=Route(j/(float)(routeLengths.Length-1));length+=Vector2.Distance(previous,p);previous=p;}
            float difference=Mathf.Abs(length-wanted);if(difference<error){error=difference;best1=routeC1;best2=routeC2;}
        }
        routeC1=best1;routeC2=best2;routeLengths[0]=0;Vector2 prior=routeStart;
        for(int i=1;i<routeLengths.Length;i++){Vector2 p=Route(i/(float)(routeLengths.Length-1));routeLengths[i]=routeLengths[i-1]+Vector2.Distance(prior,p);prior=p;}
        routeLength=routeLengths[routeLengths.Length-1];routeSeconds=routeLength/MotionSpeed;
    }
    private Vector2 Route(float t){t=Mathf.Clamp01(t);float q=1-t;return q*q*q*routeStart+3*q*q*t*routeC1+3*q*t*t*routeC2+t*t*t*routeEnd;}
    private void FollowRoute(float pace=1)
    {
        float closest=float.PositiveInfinity,along=routeTravel;
        for(int i=1;i<routeLengths.Length;i++){
            if(routeLengths[i]<routeTravel)continue;
            Vector2 a=Route((i-1)/(float)(routeLengths.Length-1)),b=Route(i/(float)(routeLengths.Length-1)),ab=b-a;
            float t=Mathf.Clamp01(Vector2.Dot(Head-a,ab)/Mathf.Max(.00001f,ab.sqrMagnitude));float arc=Mathf.Lerp(routeLengths[i-1],routeLengths[i],t);
            float distance=(Vector2.Lerp(a,b,t)-Head).sqrMagnitude;
            if(arc>=routeTravel&&distance<closest){closest=distance;along=arc;}
        }
        routeTravel=Mathf.Max(routeTravel,along);float look=Mathf.Min(routeLength,routeTravel+.3f+MotionSpeed*.12f);Vector2 ahead=routeEnd;
        for(int i=1;i<routeLengths.Length;i++)if(routeLengths[i]>=look){
            float t=(i-1+Mathf.InverseLerp(routeLengths[i-1],routeLengths[i],look))/(routeLengths.Length-1);ahead=Route(t);break;
        }
        Steer(ahead-Head,pace);
    }
    // Heading eases in and out of turns (damped, no snap), and speed eases between waiting, travel and the strike
    // instead of one constant pace: closer to a person steering with a thumb.
    private const float MaxTurn=280f,MaxTurnStrike=420f; // Degrees per second: wide, readable arcs instead of snapping loops.
    private void Steer(Vector2 input,float pace=1)
    {
        var v=stage.Fever.Visuals;float rate=v==null?7:v.tutorialGhostSteering;
        if(input.sqrMagnitude<.00001f)input=steering.sqrMagnitude>.001f?steering:Vector2.up;
        float current=steering.sqrMagnitude>.001f?Mathf.Atan2(steering.y,steering.x)*Mathf.Rad2Deg:Mathf.Atan2(input.y,input.x)*Mathf.Rad2Deg;
        float wanted=Mathf.Atan2(input.y,input.x)*Mathf.Rad2Deg,dt=Mathf.Max(.0001f,steerDelta);
        float angle=Mathf.SmoothDampAngle(current,wanted,ref turnVelocity,Mathf.Clamp(1.1f/Mathf.Max(3,rate),.08f,.3f),pace>1?MaxTurnStrike:MaxTurn,dt)*Mathf.Deg2Rad;
        speed=Mathf.Lerp(speed,InputLimit*pace,1-Mathf.Exp(-4f*dt));
        var heading=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
        steering=heading*InputLimit; // Heading memory for route planning; the actual pace is `speed`.
        actor.MoveVector=heading*speed;
    }
    /// <summary>Demonstrate only one kind from now on; the current demonstration nodes are put away.</summary>
    public void Demonstrate(int kind)
    {
        if(Kind==kind)return;Kind=kind;nextKind=kind;MomentDue=false;
        foreach(var pair in owned)if(pair.Key!=null&&pair.Key.gameObject.activeSelf&&pair.Key.Demonstration==this)pair.Key.ResetObject();
        owned.Clear();target=plannedTarget=null;crossing=false;routeSeconds=0;action=Action.Idle;nextSpawn=clock+.6f;
    }
    private void Cruise()
    {
        if(routeSeconds<=0||RouteFinished){
            idleAngle+=1.65f;var camera=Camera.main;
            Vector2 end=camera.ViewportToWorldPoint(new Vector3(.5f+.28f*Mathf.Cos(idleAngle),.49f+.25f*Mathf.Sin(idleAngle),0));
            float period=stage.Fever.Visuals==null?8:stage.Fever.Visuals.tutorialGhostCruiseSeconds;
            PlanRoute(end,Vector2.Distance(Head,end)/MotionSpeed*Mathf.Clamp(period/8,1,1.25f));
        }
        FollowRoute();
    }
    public void Reflected(ArrowNode node,Vector2 point)
    {
        if(!Owns(node))return;Reflections++;reflectedAt=clock;LastDefenseDistance=Vector2.Distance(point,stage.NexusPosition);practice.TraceBeam(node,"ghost reflected",point);
    }
    private bool Owns(Node node)=>!stopped&&node!=null&&node.Demonstration==this&&owned.TryGetValue(node,out var execution)&&execution==node.ExecutionId;
    public void Killed(Node node,int kind,Vector2 point,Vector2 incoming,Vector3[] silhouette)
    {
        if(!Owns(node)||collected.TryGetValue(node.GetInstanceID(),out var old)&&old>=node.ExecutionId)return;
        collected[node.GetInstanceID()]=node.ExecutionId;killedAt=clock;if(kind==0){CircleKills++;LastCircleContactCharge=((NormalNode)node).LastRemovalCharge;}else HexKills++;
        practice.TraceBeam(node,kind==0?"ghost contact kill":"ghost returned kill",point);target=null;chooseAfter=clock;
        if(!CursorDashTuning.Toggle("fx.particles",true))return;
        if(kind==0){
            var burst=circles.Find(x=>!x.gameObject.activeSelf);
            if(burst==null&&circles.Count<3){var go=new GameObject("Ghost local circular break"){hideFlags=HideFlags.DontSave};go.transform.SetParent(root.transform,false);burst=go.AddComponent<CircularBreakVfx>();burst.GuidePool=true;circles.Add(burst);}
            if(burst!=null){burst.gameObject.SetActive(true);burst.Initialize(point,silhouette,incoming,12,.05f,1.5f,.32f,InkColor,particleSource,65,180);}
        }else{
            var burst=hexes.Find(x=>!x.gameObject.activeSelf);
            if(burst==null&&hexes.Count<3){var go=new GameObject("Ghost local hex break"){hideFlags=HideFlags.DontSave};go.transform.SetParent(root.transform,false);burst=go.AddComponent<ImpactFragments>();burst.GuidePool=true;hexes.Add(burst);}
            if(burst!=null){burst.gameObject.SetActive(true);burst.InitializeDirectional(point,silhouette,incoming,8,1,1.5f,.30f,InkColor,particleSource,65,180,false);}
        }
    }
    public void Missed(Node node){if(!Owns(node))return;Misses++;practice.TraceBeam(node,"ghost missed",node.transform.position);node.ResetObject();if(target==node)target=null;}
    public void BeginOutro(){outro=true;actor?.MoveStop();}
    // Freeze-frame focus: the whole frame darkens; only the ghost (with its trail) and the node it is striking stay lit.
    // The Nexus and the player cursor are composited by the board camera's image effect, so the veil is drawn by the
    // later overlay camera, first in its pass. For the explained moment the ghost and the node (beam and break effects
    // included, also those created while it plays) move onto that camera's layer and draw over the veil. Physics is
    // unaffected: every layer collides with every layer and no gameplay query filters by layer. The HUD is a
    // screen-space overlay and stays on top.
    private readonly Dictionary<GameObject,int> lifted=new Dictionary<GameObject,int>();private readonly List<GameObject> liftOwners=new List<GameObject>();
    private int liftLayer=-1;private bool highlightOn;private float veilShown;
    private SpriteRenderer veil;private Sprite veilSprite;private Material veilMaterial;
    private const float VeilAlpha=.76f;
    public bool Highlighted=>liftLayer>=0;
    /// <summary>Darken around the ghost and its node (fades in), or let go (fades out, then everything returns to its layer).
    /// <paramref name="immediate"/> restores at once, for pooling and cancel.</summary>
    public void Highlight(bool on,bool immediate=false)
    {
        if(!on){highlightOn=false;if(immediate){veilShown=0;RestoreLift();}return;}
        if(stopped)return;
        var camera=Camera.main;int layer=OverlayLayer();if(camera==null||layer<0)return;
        if(liftLayer>=0&&liftLayer!=layer)RestoreLift();
        highlightOn=true;liftLayer=layer;
        if(!liftOwners.Contains(root))liftOwners.Add(root);if(target!=null&&target.gameObject.activeSelf&&!liftOwners.Contains(target.gameObject))liftOwners.Add(target.gameObject);
        RefreshHighlight();
        if(veil==null){
            veilSprite=Sprite.Create(Texture2D.whiteTexture,new Rect(0,0,4,4),new Vector2(.5f,.5f),4);veilSprite.hideFlags=HideFlags.DontSave;
            veilMaterial=new Material(Shader.Find("Sprites/Default")){hideFlags=HideFlags.DontSave,renderQueue=1000};
            // Scene root, so no parent scale can shrink it; sized in world units each frame.
            var go=new GameObject("Tutorial freeze veil"){hideFlags=HideFlags.DontSave};
            veil=go.AddComponent<SpriteRenderer>();veil.sprite=veilSprite;veil.sharedMaterial=veilMaterial;veil.sortingOrder=-32000;veil.enabled=false;
        }
        veil.gameObject.layer=layer;PresentHighlight(0);
    }
    /// <summary>Per frame, unscaled (the world may be stopped): the veil fades in 0.3 s and out 0.45 s.</summary>
    public void PresentHighlight(float unscaledDelta)
    {
        if(liftLayer<0)return;
        veilShown=Mathf.MoveTowards(veilShown,highlightOn?1:0,unscaledDelta/(highlightOn?.3f:.45f));
        if(!highlightOn&&veilShown<=0){RestoreLift();return;}
        var camera=Camera.main;if(veil==null||camera==null)return;
        float a=veilShown*veilShown*(3-2*veilShown);
        veil.color=new Color(.02f,.014f,.05f,VeilAlpha*a);
        float h=camera.orthographicSize*2.4f,w=h*Mathf.Max(1,camera.aspect)*1.2f;
        veil.transform.position=new Vector3(camera.transform.position.x,camera.transform.position.y,0);veil.transform.localScale=new Vector3(w,h,1);veil.enabled=true;
    }
    private void RestoreLift()
    {
        if(liftLayer>=0){
            foreach(var pair in lifted)if(pair.Key!=null)pair.Key.layer=pair.Value;
            // Children created during the moment inherited the overlay layer: give them their owner's layer back.
            foreach(var owner in liftOwners)if(owner!=null)foreach(var t in owner.GetComponentsInChildren<Transform>(true))if(t.gameObject.layer==liftLayer)t.gameObject.layer=t.parent!=null&&t.parent.gameObject.layer!=liftLayer?t.parent.gameObject.layer:owner.layer;
        }
        lifted.Clear();liftOwners.Clear();liftLayer=-1;highlightOn=false;veilShown=0;if(veil!=null)veil.enabled=false;
    }
    /// <summary>Lift anything new under the highlighted owners (break bursts, beam pieces spawned while the moment plays).</summary>
    private void RefreshHighlight()
    {
        if(liftLayer<0||!highlightOn)return;
        foreach(var owner in liftOwners){
            if(owner==null)continue;
            foreach(var t in owner.GetComponentsInChildren<Transform>(true)){var go=t.gameObject;if(go.layer==liftLayer)continue;if(!lifted.ContainsKey(go))lifted.Add(go,go.layer);go.layer=liftLayer;}
        }
    }
    private static int OverlayLayer()
    {
        Camera best=null;var main=Camera.main;
        foreach(var c in Camera.allCameras)if(c!=main&&c.orthographic&&c.clearFlags==CameraClearFlags.Depth&&c.cullingMask!=0&&(main==null||c.depth>main.depth)&&(best==null||c.depth>best.depth))best=c;
        if(best==null)return -1;
        for(int i=0;i<32;i++)if((best.cullingMask&(1<<i))!=0&&(main==null||(main.cullingMask&(1<<i))==0))return i;
        return -1;
    }
    public void Clear()
    {
        if(stopped)return;Highlight(false,true);stopped=true;actor?.MoveStop();Trail?.ClearTrail();
        foreach(var pair in owned)if(pair.Key!=null&&pair.Key.gameObject.activeSelf&&pair.Key.Demonstration==this)pair.Key.ResetObject();
        owned.Clear();target=null;if(root!=null)root.SetActive(false);
    }
    public void Dispose(){Clear();if(root!=null)Object.Destroy(root);if(veil!=null)Object.Destroy(veil.gameObject);if(veilSprite!=null)Object.Destroy(veilSprite);if(veilMaterial!=null)Object.Destroy(veilMaterial);}
}
