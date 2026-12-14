using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Flame prototype: run-level heat from collected fever bonuses, the overheat beat that ends the fever early,
/// and the Flame hold state (dark-red board, burning circuits, embers). Rules live in FeverState; this class
/// only times the presentation and hands shader inputs to FeverWorldTransition.
/// </summary>
public sealed class CursorDashOverdrive
{
    public const float SparkSeconds=.30f,BeatSeconds=.30f; // Spark .22 -> .30 s: the node's own shards ride it in, warming to red. // 16th pass: drain beat .52 -> .30 s.
    /// <summary>Charge (10th pass): after the drain beat the overheated nexus trembles harder and harder for this long,
    /// sucks in for the last <see cref="Inhale"/> seconds, then the exit starts and the blast goes out.</summary>
    public const float ChargeSeconds=.55f,Inhale=.12f; // 15th pass: 1.8 -> 1.0 -> 0.55 s.
    /// <summary>Flame heartbeat (11th pass): slow, and it squeezes in rather than swelling. A strong "dum" contraction,
    /// a lighter "chit" right after it, then a rest until the next period.</summary>
    public const float HeartPeriod=.92f,HeartStart=.45f,HeartChit=.26f;
    private const int MaxSparks=6;
    private readonly CursorDashFever fever;private readonly StageManager stage;
    private readonly List<Vector2> sparkFrom=new List<Vector2>();private readonly List<float> sparkAge=new List<float>();
    private readonly Vector4[] sparkUniforms=new Vector4[MaxSparks];
    private int arrived;private float displayed,pulse,beatAge=-1,gaugeAtBeat,squaresAge=-1,flameAge=-1,burstAge=-1;
    private bool respasm;private float respasmA,respasmB,chargeAge=-1,rumbleWait;
    public bool Charging=>chargeAge>=0; // Square angles (degrees) at the blast; the replayed spasm starts there.
    /// <summary>The ignition blast: fires once when the outward burn has nearly cleared the white (spread 0.9).
    /// Same screen ripple a Cyberpunk success hit uses, much stronger and wider, plus a hit-stop, a shake and an ember burst.</summary>
    public const float BurstDistortion=.03f,BurstRadius=.50f,BurstSeconds=.50f,BurstPunch=.24f,BurstStop=.05f;
    public const int BurstShards=36;
    public bool Burst=>burstAge>=0;
    private readonly FlameEmbers embers;
    public float DisplayedHeat=>displayed;
    public bool Beating=>beatAge>=0;
    public bool Erupted=>squaresAge>=0;
    /// <summary>1 from the first exit frame: the board under the receding white is already dark red.</summary>
    public float BackgroundWeight {get;private set;}
    public bool Burning=>flameAge>=0;
    public float FlameSeconds=>flameAge;
    public int Arrived=>arrived;
    public FlameEmbers Embers=>embers;
    internal FlameEmbers CursorSparks {get;}

    /// <summary>Heat ring center as a fraction of the core radius; squares' half size likewise.</summary>
    public const float RingRadius=.64f,SquareHalfSize=1.34f;
    internal static readonly Color CoreColor=new Color(.93f,.44f,.26f);
    internal static readonly Color HotCoreColor=new Color(1f,.58f,.36f);
    /// <summary>Above this many collections the ring is one continuous arc instead of separate pieces.</summary>
    public const int MaxSegments=12;
    /// <summary>Gauge stroke width relative to the nexus radius (gauge radius ratio x gauge thickness).</summary>
    /// <summary>Outward burn of the Flame-route exit (0 = all white, 1 = all burnt). Finishes a little before the phase ends.
    /// The red bursts out of the nexus together with the blast (9th pass). 11th pass: it sweeps the screen in about half a
    /// second with only a mild ease, so it never crawls to a stop at the edges.</summary>
    public static double BurnSpread(double progress){double p=FeverFlowMath.Clamp(progress/.55);return p*(1.6-.6*p);}
    public float StrokeRatio=>stage.NexusView==null?1.86f*.14f:stage.NexusView.GaugeRadiusRatio*stage.NexusView.GaugeThickness;

    // ---- Flame combat hooks (D-096). Driven by CursorDashFlameCombat; neutral when unused.
    // Only the amber square takes the zone attack pose. The red one has its own laser bearing.
    private float amberEntryStart=float.NaN,lastAmberScale=1,lockedAmberScale;
    public bool Attacking {get;private set;}
    /// <summary>World distance from the nexus center to a square corner at rest scale.</summary>
    public float SquareCornerDistance=>stage.NexusRadius*SquareHalfSize*1.41421356f;
    private float AmberClock=>respasm&&burstAge>=0?burstAge:squaresAge;
    public bool AmberEntering=>!float.IsNaN(amberEntryStart)&&AmberClock-amberEntryStart<OverdriveSquareMotion.Stagger+OverdriveSquareMotion.SpasmSeconds(1);
    private void FreeAmberPose(out float angle,out float scale)
    {
        float clock=AmberClock;
        float age=Mathf.Max(0,clock);
        if(!float.IsNaN(amberEntryStart))OverdriveSquareMotion.Evaluate(clock-amberEntryStart,1,out angle,out scale);
        else if(respasm&&burstAge>=0)OverdriveSquareMotion.Evaluate(age,1,respasmB,false,out angle,out scale);
        else OverdriveSquareMotion.Evaluate(age,1,out angle,out scale);
    }
    public void LockZoneSquare(out float angle,out float halfSide)
    {
        if(!float.IsNaN(LastSquareB)){
            angle=LastSquareB;lockedAmberScale=lastAmberScale;
        }else{
            FreeAmberPose(out angle,out lockedAmberScale);
            if(lockedAmberScale<=0)lockedAmberScale=1;
            lastAmberScale=lockedAmberScale;
        }
        Attacking=true;
        halfSide=stage.NexusRadius*SquareHalfSize*lockedAmberScale;
    }
    public void CancelAttack()=>Attacking=false;
    public void ReformAmber(float elapsed)
    {
        Attacking=false;LastSquareB=float.NaN;
        // Start on the exact end of the wipe, even when this frame crossed the boundary.
        amberEntryStart=AmberClock-Mathf.Max(0,elapsed);
    }
    /// <summary>Last drawn square angles, so the attack and the death spasm start from what is on screen.</summary>
    public float LastSquareA {get;private set;}=float.NaN;
    public float LastSquareB {get;private set;}=float.NaN;
    private float thumpAge=-1,thumpGain;
    /// <summary>A short squeeze of the red core on each telegraph beat.</summary>
    public void Thump(float strength)
    {
        // Both rings can release on this frame. Keep the stronger of their two core accents.
        thumpGain=Mathf.Clamp01(thumpAge==0?Mathf.Max(thumpGain,strength):strength);
        thumpAge=0;
    }
    /// <summary>Seconds since the Flame death started (-1 = none). Squares spasm, shrink and are sucked into the core.</summary>
    public float DeathAge=-1;
    private float deathHold,deathSuckEnd,deathBaseA,deathBaseB;
    private Vector4 deathStartPose;
    private float DeathProgress=>Mathf.InverseLerp(deathHold,deathSuckEnd,DeathAge);
    private float PressedScale=>(1+deathStartPose.z)*(1-NexusImpactVfx.FinalCompression);
    internal float FractureRadius {
        get {
            var view=stage.NexusPresentation;
            return stage.NexusRadius*PressedScale*(view==null?1:view.EntryBodyScale*view.FinaleScale);
        }
    }
    public bool DeathBurnActive {get;private set;}
    public Vector2 DeathBurnCenter {get;private set;}
    public float DeathBurnRadius {get;private set;}
    public bool DeathBurned(Vector2 world)=>DeathBurnActive&&FlameCombatMath.Burned(world,DeathBurnCenter,DeathBurnRadius);
    public void BeginDeath(float hold,float suckEnd)
    {
        CursorSparks.Clear();
        deathStartPose=NexusMotion().Shader;
        DeathAge=0;deathHold=hold;deathSuckEnd=suckEnd;
        deathBaseA=float.IsNaN(LastSquareA)?0:LastSquareA*Mathf.Rad2Deg;deathBaseB=float.IsNaN(LastSquareB)?45:LastSquareB*Mathf.Rad2Deg;
        if(Attacking)deathBaseB=fever.Flame.ZoneRingAngle*Mathf.Rad2Deg;
        if(fever.Flame!=null&&fever.Flame.HasLaserHeading)deathBaseA=fever.Flame.LaserAngle*Mathf.Rad2Deg-45;
    }
    public void SetDeathBurn(Vector2 center,float radius,bool active){DeathBurnCenter=center;DeathBurnRadius=Mathf.Max(0,radius);DeathBurnActive=active;}
    public void AdvanceDeathShards(float step){if(step>0)embers.Advance(step,0);}
    /// <summary>End of the death burn: the board is fully Cyberpunk again and no Flame visual remains for the result/main.</summary>
    public void Extinguish()
    {
        BackgroundWeight=0;squaresAge=flameAge=burstAge=beatAge=chargeAge=-1;respasm=false;displayed=pulse=0;arrived=0;sparkFrom.Clear();sparkAge.Clear();
        Attacking=false;amberEntryStart=float.NaN;DeathAge=-1;DeathBurnActive=false;DeathBurnRadius=0;thumpAge=-1;
        fever.Circuits?.ClearFlame();embers.Clear();CursorSparks.Clear();
    }
    private static float ClosingRingScale(float progress)
    {
        float snap=Mathf.Clamp01((progress-.8f)/.2f);
        return progress<.8f?Mathf.Lerp(1,.62f,Mathf.SmoothStep(0,1,progress/.8f)):.62f*(1-snap*snap);
    }
    private Vector4 PressedCorePose(float ringScale,float halfStroke)
    {
        float initial=1+deathStartPose.z;
        // Compression starts at the first inner face contact and ends when the last outer corner slips behind the disc.
        float firstContact=initial+halfStroke;
        float lastCorner=PressedScale/Mathf.Sqrt(2)-halfStroke;
        float pressure=Mathf.SmoothStep(0,1,Mathf.InverseLerp(firstContact,lastCorner,SquareHalfSize*ringScale));
        Vector4 pose=deathStartPose*(1-pressure);
        pose.z=Mathf.Lerp(initial,PressedScale,pressure)-1;
        return pose;
    }
    private void DeathSquares(float scale,out float a1,out float s1,out float a2,out float s2)
    {
        float t=Mathf.Max(0,DeathAge-deathHold),u=DeathProgress;
        // Accelerating convulsion from the angles on screen; the last fifth is a sharp suck into the core.
        float clock=t*(1+2.5f*t);
        OverdriveSquareMotion.Evaluate(clock,0,deathBaseA,false,out a1,out _);OverdriveSquareMotion.Evaluate(clock,1,deathBaseB,false,out a2,out _);
        float jitter=Mathf.Lerp(3,12,u)*Mathf.Deg2Rad*(1-u);a1+=jitter*Mathf.Sin(t*67.3f);a2+=jitter*Mathf.Sin(t*59.1f+1.7f);
        s1=s2=scale;
    }
    private float GapDegrees=>stage.NexusView==null?4:stage.NexusView.GaugeGapDegrees;

    public CursorDashOverdrive(CursorDashFever owner,StageManager game)
    {
        fever=owner;stage=game;embers=new FlameEmbers(game,owner);
        CursorSparks=new FlameEmbers(game,useCursorClock:true);
    }
    /// <summary>The next collection will add heat (same conditions as FeverState.AddHeat).</summary>
    internal bool TakesHeat{get{var m=fever.Model;return m!=null&&!m.Overdriven&&!m.PracticeOnly&&m.Current==FeverState.Phase.Fever;}}
    internal Vector2 HeatTarget=>stage.NexusPosition;
    public void Collected(Vector2 origin)
    {
        var m=fever.Model;int before=m.Heat;bool trigger=m.AddHeat();
        if(m.Heat==before)return;
        if(sparkFrom.Count>=MaxSparks){sparkFrom.RemoveAt(0);sparkAge.RemoveAt(0);Arrive();}
        sparkFrom.Add(origin);sparkAge.Add(0);
        if(trigger){beatAge=0;gaugeAtBeat=(float)m.Gauge;}
    }
    private void Arrive()
    {
        arrived++;pulse=1;
    }
    private void Erupt()
    {
        squaresAge=0;pulse=1;
        if(!CursorDashTuning.Toggle("fx.enabled",true))return;
        stage.RequestFeedbackStop(.06f);
        stage.GetComponent<CameraShake>()?.Kick(Vector2.up,.16f*CursorDashTuning.EffectGain("user.shake"),.22f,3,30,.32f);
        GameManager.instance?.soundManager?.PlaySFX(ClipTag.nodeExplosion,.85f,.72f);
    }
    public void Advance(float step)
    {
        embers.Pause(stage.IsUserPaused||stage.IsDeath&&DeathAge<0); // The Flame death keeps its shards moving.
        if(step<=0)return;
        if(thumpAge>=0){thumpAge+=step;if(thumpAge>.6f)thumpAge=-1;}
        for(int i=sparkAge.Count-1;i>=0;i--){sparkAge[i]+=step;if(sparkAge[i]>=SparkSeconds){sparkAge.RemoveAt(i);sparkFrom.RemoveAt(i);Arrive();}}
        float target=Mathf.Clamp01(arrived/(float)fever.Model.OverdriveThreshold);
        // Several sparks landing together still fill in about 0.1 s, so the eruption follows the full disc closely.
        displayed=Mathf.MoveTowards(displayed,target,step*Mathf.Max(4.5f,Mathf.Abs(target-displayed)*12));
        pulse=Mathf.Max(0,pulse-step/.30f);
        // The squares erupt on the frame the core is visibly full, not before.
        if(fever.Model.Overdriven&&arrived>=fever.Model.OverdriveThreshold&&displayed>=.999f&&squaresAge<0)Erupt();
        if(squaresAge>=0)squaresAge+=step;
        if(beatAge>=0){
            beatAge+=step;
            // The outer drain and the fever circuits retreat together while the disc reaches full heat.
            fever.Model.DrainForOverdrive(Mathf.Lerp(gaugeAtBeat,0,Mathf.SmoothStep(0,1,beatAge/BeatSeconds)));
            if(beatAge>=BeatSeconds){
                beatAge=-1;
                while(sparkAge.Count>0){sparkAge.RemoveAt(0);sparkFrom.RemoveAt(0);Arrive();}
                displayed=Mathf.Max(displayed,Mathf.Clamp01(arrived/(float)fever.Model.OverdriveThreshold));
                if(squaresAge<0)Erupt();
                chargeAge=0;rumbleWait=0; // Hold the explosion: the nexus shakes first.
            }
        }
        if(chargeAge>=0){
            chargeAge+=step;float k=Mathf.Clamp01(chargeAge/ChargeSeconds);
            // A rumble that keeps growing; it stops just before the inhale so the blast lands on a still frame.
            rumbleWait-=step;
            if(rumbleWait<=0&&chargeAge<ChargeSeconds-Inhale){
                rumbleWait=.10f;
                if(CursorDashTuning.Toggle("fx.enabled",true))stage.GetComponent<CameraShake>()?.Viberate(Mathf.Lerp(.012f,.10f,k*k)*CursorDashTuning.EffectGain("user.shake"),.12f,0);
            }
            if(chargeAge>=ChargeSeconds){chargeAge=-1;fever.Model.FinishOverdrive();}
        }
        var model=fever.Model;
        // One shot on the first exit frame: the blast, the shards and the red burn all leave the nexus together.
        if(flameAge<0&&model.Overdriven&&model.Current==FeverState.Phase.Exiting)Ignite();
        if(flameAge>=0){
            flameAge+=step;if(burstAge>=0)burstAge+=step;
            embers.Advance(step,flameAge);
        }
    }
    private void FireBurst()
    {
        burstAge=0;fever.Circuits?.FlameBurst();
        // The squares convulse again from their current angles, as when they first appeared (no second pop).
        // Still popping in (the blast can follow the eruption closely): keep the pop and only add the punch.
        respasm=squaresAge>=OverdriveSquareMotion.Stagger+OverdriveSquareMotion.Pop;
        if(respasm){
            OverdriveSquareMotion.Evaluate(squaresAge,0,out float a,out _);OverdriveSquareMotion.Evaluate(squaresAge,1,out float b,out _);
            respasmA=a*Mathf.Rad2Deg;respasmB=b*Mathf.Rad2Deg;
        }
        if(!CursorDashTuning.Toggle("fx.enabled",true))return;
        stage.RequestFeedbackStop(BurstStop);
        Camera.main?.GetComponent<LocalImpactDistortion>()?.AddSuccess(stage.NexusPosition,BurstDistortion,BurstRadius,BurstSeconds,2);
        stage.GetComponent<CameraShake>()?.Kick(Vector2.up,.20f*CursorDashTuning.EffectGain("user.shake"),.30f,2,22,.30f);
        embers.Explode(stage.NexusPosition,stage.NexusRadius,BurstShards);
        GameManager.instance?.soundManager?.PlaySFX(ClipTag.nodeExplosion,.95f,.55f);
    }
    public void BeginReveal()=>BackgroundWeight=1;
    /// <summary>Ignites once: normally from Advance near the end of the burn; the exit-complete call is only a fallback.</summary>
    public void Ignite()
    {
        if(flameAge>=0)return;
        BackgroundWeight=1;flameAge=0;burstAge=-1;
        fever.Circuits?.BeginFlame();embers.Begin();FireBurst();
    }
    public void Reset()
    {
        sparkFrom.Clear();sparkAge.Clear();arrived=0;displayed=pulse=0;beatAge=squaresAge=flameAge=burstAge=chargeAge=-1;respasm=false;BackgroundWeight=0;
        LastSquareA=LastSquareB=amberEntryStart=float.NaN;Attacking=false;thumpAge=-1;DeathAge=-1;DeathBurnActive=false;DeathBurnRadius=0;
        fever.Circuits?.ClearFlame();embers.Clear();CursorSparks.Clear();
    }
    public void Dispose(){embers.Dispose();CursorSparks.Dispose();}

    private struct NexusFx {public Vector4 Shader;public float SquareJitter,SquareScale,Clock;}
    /// <summary>Charge tremble and Flame heartbeat. Pure functions of the overdrive clocks, so pause freezes them.</summary>
    private NexusFx NexusMotion()
    {
        var fx=new NexusFx{SquareScale=1};bool effects=CursorDashTuning.Toggle("fx.enabled",true);
        if(chargeAge>=0){
            float t=chargeAge,k=Mathf.Clamp01(t/ChargeSeconds),build=k*k;
            float hush=Mathf.SmoothStep(0,1,(t-(ChargeSeconds-Inhale))/Inhale);
            float gain=effects?Mathf.Clamp01(CursorDashTuning.EffectGain("user.shake")):0;
            // Irregular jitter (incommensurate sines) plus occasional harder jolts, growing with the charge.
            float jolt=1+1.4f*Mathf.Pow(Mathf.Max(0,Mathf.Sin(t*9.7f+.4f)),14);
            float amp=Mathf.Lerp(.025f,.15f,build)*jolt*(1-hush)*gain;
            float x=(Mathf.Sin(t*71.3f)+.5f*Mathf.Sin(t*113.7f+.9f))/1.5f,y=(Mathf.Sin(t*83.1f+1.3f)+.5f*Mathf.Sin(t*131.9f+2.1f))/1.5f;
            float flicker=.5f+.5f*Mathf.Sin(t*41f)*Mathf.Sin(t*17.3f+.6f);
            // The core throbs faster as it overheats, then sucks in before the blast; the ring heats toward white.
            float throb=.035f*build*Mathf.Sin(t*Mathf.Lerp(14,34,k));
            fx.Shader=new Vector4(x*amp,y*amp,throb*(1-hush)-.20f*hush,Mathf.Max(build*(.25f+.45f*flicker),hush));
            fx.SquareJitter=Mathf.Lerp(2,11,build)*Mathf.Deg2Rad*(1-hush)*gain;fx.SquareScale=1-.12f*hush;fx.Clock=t;
        }else if(flameAge>=0&&burstAge>=HeartStart){
            // "Dum-chit": the core squeezes in hard, eases back, squeezes lightly once more, then rests.
            float t=burstAge-HeartStart,phase=t%HeartPeriod;
            float dum=Beat(phase,.05f,.15f),chit=Beat(phase-HeartChit,.03f,.08f);
            fx.Shader=new Vector4(0,0,-.13f*dum-.055f*chit,effects?.45f*dum+.20f*chit:0);
            fx.SquareScale=1-.02f*dum;
        }
        if(thumpAge>=0&&DeathAge<0){float k=Beat(thumpAge,.04f,.12f)*thumpGain;fx.Shader.z-=.10f*k;if(effects)fx.Shader.w=Mathf.Max(fx.Shader.w,.35f*k);}
        return fx;
    }
    internal static float Beat(float t,float attack,float decay)=>t<0?0:t<attack?Mathf.Sin(t/attack*Mathf.PI*.5f):Mathf.Exp(-(t-attack)/decay);

    /// <summary>Shader inputs for the gameboard pass. Colors are drawn after the monochrome mask, so they survive fever.</summary>
    public void Apply(Material material,Camera board)
    {
        var m=fever.Model;bool show=m!=null&&!stage.IsDeath&&m.Current!=FeverState.Phase.Stopped;var fx=NexusMotion();
        material.SetFloat("_Heat",show?displayed:0);
        material.SetFloat("_HeatPulse",show?pulse:0);
        bool deathCore=fever.Flame!=null&&fever.Flame.DeathCoreVisible;
        bool hotCore=deathCore||(show&&squaresAge>=0&&DeathAge<0);
        material.SetFloat("_HeatFlame",hotCore?1:0);
        material.SetVector("_FlameCoreColor",CoreColor);
        material.SetVector("_FlameCoreHot",HotCoreColor);
        float closingScale=DeathAge>=0?ClosingRingScale(DeathProgress):1;
        Vector2 center=stage.NexusPosition;
        for(int i=0;i<MaxSparks;i++){
            sparkUniforms[i]=Vector4.zero;if(!show||i>=sparkAge.Count)continue;
            float t=Mathf.Clamp01(sparkAge[i]/SparkSeconds),eased=t*t*(3-2*t);
            // Slight outward bow so the spark reads as thrown into the core, not slid in a straight ruler line.
            Vector2 from=sparkFrom[i],line=center-from,bow=new Vector2(-line.y,line.x)*.18f*Mathf.Sin(t*Mathf.PI);
            Vector2 uv=board.WorldToViewportPoint(Vector2.Lerp(from,center,eased)+bow);
            sparkUniforms[i]=new Vector4(uv.x,uv.y,1-.35f*t,0);
        }
        material.SetVectorArray("_HeatSparks",sparkUniforms);
        // One stroke weight for the heat ring, the Flame rim and both squares: the outer gauge's own thickness.
        float half=StrokeRatio*.5f;int threshold=m==null?FeverSettings.DefaultBonusesToFlame:m.OverdriveThreshold;
        material.SetVector("_HeatRing",new Vector4(RingRadius,half,GapDegrees/360f,threshold<=MaxSegments?threshold:0));
        if(show&&squaresAge>=0){
            float a1,s1,a2,s2;
            var combat=fever.Flame;
            bool split=combat!=null&&(combat.Running||combat.Dying);
            float redAge=split&&combat.Running?combat.RedEntryAge:-1;
            if(redAge>=0)OverdriveSquareMotion.Evaluate(redAge,0,out a1,out s1);
            else if(respasm&&burstAge>=0)OverdriveSquareMotion.Evaluate(burstAge,0,respasmA,false,out a1,out s1);
            else OverdriveSquareMotion.Evaluate(squaresAge,0,out a1,out s1);
            FreeAmberPose(out a2,out s2);
            if(burstAge>=0){
                float punch=1+BurstPunch*Mathf.Exp(-burstAge/.10f);
                if(redAge<0)s1*=punch;
                if(float.IsNaN(amberEntryStart))s2*=punch;
            }
            // Charge: the squares jitter with the nexus and pull in with the inhale; in Flame they nudge on each "dum".
            a1+=fx.SquareJitter*Mathf.Sin(fx.Clock*67.3f);a2+=fx.SquareJitter*Mathf.Sin(fx.Clock*59.1f+1.7f);
            if(redAge<0||redAge>=OverdriveSquareMotion.SpasmSeconds(0))s1*=fx.SquareScale;
            if(!AmberEntering)s2*=fx.SquareScale;
            if(DeathAge>=0){
                DeathSquares(closingScale,out a1,out s1,out a2,out s2);
                if(split&&combat.DeathBeamVisible)s1=0;
                if(split&&combat.DeathCrossReleased){
                    a2=combat.ZoneRingAngle;
                    s2=combat.ZoneReleasing?lockedAmberScale:0;
                }
            }
            else{
                if(Attacking){a2=combat.ZoneRingAngle;s2=lockedAmberScale*combat.ZoneRingScale;}
                else lastAmberScale=s2;
                if(split&&combat.HasLaserHeading){a1=combat.LaserAngle-Mathf.PI*.25f;s1=1;}
                LastSquareA=a1;LastSquareB=a2;
            }
            material.SetVector("_Squares",new Vector4(a1,s1,a2,s2));
            material.SetVector("_SquareShape",new Vector4(SquareHalfSize,half,1,split?1:0));
            if(split){
                combat.ApplyZone(material);
                material.SetVector("_LaserRail",combat.HasLaserHeading?
                    new Vector4(combat.LaserRecoil/Mathf.Max(.001f,stage.NexusRadius),combat.LaserCharge,combat.LaserSpent,combat.LaserFlash):Vector4.zero);
                material.SetVector("_FlameMotion",new Vector4(combat.LaserChargeKick,combat.CrossReleaseHeat,0,0));
                material.SetColor("_FlameEmission",CursorDashFlameCombat.EmissionColor);
            }
        }else material.SetVector("_SquareShape",Vector4.zero);
        material.SetVector("_NexusFx",deathCore?PressedCorePose(closingScale,half):show?fx.Shader:Vector4.zero);
    }
}

/// <summary>Two square outlines around the nexus: staggered pop, convulsive spin/catch/reverse, then a beat-stepped rotation.</summary>
public static class OverdriveSquareMotion
{
    // (seconds, degrees) segments. Zero degrees = a "catch": the square stalls and trembles.
    private static readonly float[,] SpasmA={{.11f,210},{.08f,0},{.09f,-140},{.05f,0},{.07f,95},{.12f,0},{.05f,-35},{.14f,0}};
    private static readonly float[,] SpasmB={{.10f,-190},{.06f,0},{.10f,160},{.09f,0},{.06f,-70},{.07f,0},{.05f,25},{.16f,0}};
    public const float Pop=.16f,Stagger=.09f,RestMin=.18f,RestMax=.75f,OffsetB=.21f;
    /// <summary>Turn sizes (degrees) for the restless rotation after the spasm; sign and pick are random per move.</summary>
    private static readonly float[] Turns={12,22,35,50,65,90,120,160};
    private static float Hash(int square,int move,int salt)
    {
        unchecked{uint h=(uint)move*2654435761u^(uint)(square*40503+salt*9973+1);h^=h>>15;h*=2246822519u;h^=h>>13;h*=3266489917u;h^=h>>16;return (h&0xFFFFFF)/16777216f;}
    }
    private static float TurnEase(float progress)
    {
        float q=Mathf.Clamp01(progress)-1;
        return 1+2.2f*q*q*q+1.2f*q*q;
    }
    public static float CrossWarningAngle(float entryRadians,int attack,float age,float beat)
    {
        // A stationary reveal, then at most one short turn on each of the next two beats.
        float elapsed=age-FlameCrossPose.RevealBeats*beat;
        if(elapsed<=0)return entryRadians;
        int count=Hash(1,attack,4)<.5f?1:FlameCrossPose.TurnBeats;
        float degrees=0;
        for(int i=0;i<count;i++){
            float since=elapsed-i*beat;
            if(since<=0)break;
            int move=attack*FlameCrossPose.TurnBeats+i;
            float turn=Turns[1+(int)(Hash(1,move,2)*3)%3]; // 22, 35 or 50 degrees: each opens a different set of lanes.
            float duration=Mathf.Min(beat*.38f,.08f+turn/1000f);
            degrees+=(Hash(1,move,3)<.5f?-turn:turn)*TurnEase(since/duration);
        }
        return entryRadians+degrees*Mathf.Deg2Rad;
    }
    public static float SpasmSeconds(int square){var s=square==0?SpasmA:SpasmB;float total=0;for(int i=0;i<s.GetLength(0);i++)total+=s[i,0];return total;}
    public static void Evaluate(float age,int square,out float radians,out float scale)=>Evaluate(age,square,square==0?0:45,true,out radians,out scale);
    /// <summary>Same motion from a given starting angle; without the pop the square stays full size (blast replay).</summary>
    public static void Evaluate(float age,int square,float baseAngle,bool pop,out float radians,out float scale)
    {
        float t=age-(square==0?0:Stagger);
        if(t<=0){radians=baseAngle*Mathf.Deg2Rad;scale=pop?0:1;return;}
        // Back-out pop from the core.
        float p=pop?Mathf.Clamp01(t/Pop):1;scale=p>=1?1:1+2.4f*Mathf.Pow(p-1,3)+1.4f*Mathf.Pow(p-1,2);
        var s=square==0?SpasmA:SpasmB;float angle=baseAngle,clock=t;
        for(int i=0;i<s.GetLength(0);i++){
            float seconds=s[i,0],turn=s[i,1];
            if(clock<seconds){
                float u=clock/seconds;
                if(turn!=0)angle+=turn*(1-Mathf.Pow(1-u,3));
                else{angle+=Mathf.Sin(u*38)*4*(1-u);scale*=1+.07f*(1-u);} // Stalled: tremble and a small jolt.
                radians=angle*Mathf.Deg2Rad;return;
            }
            angle+=turn;clock-=seconds;
        }
        // Restless base rotation (9th pass): each square rests a random while, then turns by a random angle in a random
        // direction with a small overshoot. Bigger turns take a little longer. A pure function of age, so pause and the
        // blast replay stay exact.
        float c=clock-(square==0?0:OffsetB);
        for(int k=0;c>0&&k<8192;k++){
            float rest=Mathf.Lerp(RestMin,RestMax,Hash(square,k,1));
            if(c<rest)break;c-=rest;
            float turn=Turns[(int)(Hash(square,k,2)*Turns.Length)%Turns.Length]*(Hash(square,k,3)<.5f?-1:1);
            float move=.08f+Mathf.Abs(turn)/1000f;
            if(c<move){
                float q=c/move;
                angle+=turn*TurnEase(q);scale*=1+.06f*Mathf.Sin(q*Mathf.PI);break;
            }
            angle+=turn;c-=move;
        }
        radians=angle*Mathf.Deg2Rad;
    }
}

/// <summary>Blast shards (D-095, 8th pass): small flat squares thrown out from the nexus rim at the ignition blast,
/// turning in 45-degree snaps. There are no continuous embers or circuit sparks (removed in the 9th pass).
/// Lives outside the stage hierarchy so it never enters the fever silhouette mask.</summary>
public sealed class FlameEmbers
{
    private readonly StageManager stage;
    private readonly bool useCursorClock;
    private float simulatedAge;
    private ParticleSystem system;private Material material;private GameObject root;private ParticleSystem.Particle[] buffer;
    private const int MaxShards=64;public const float SnapSeconds=.06f,SnapDegrees=45;
    private static readonly Color ShardHot=new Color(1,.64f,.38f),ShardDeep=new Color(.88f,.30f,.15f);
    private readonly System.Random random=new System.Random(20261203);
    public int Alive=>system==null?0:system.particleCount;
    public bool Supported=>system!=null;
    public FlameEmbers(StageManager game,CursorDashFever owner):this(game,useCursorClock:false){}
    internal FlameEmbers(StageManager game,bool useCursorClock){stage=game;this.useCursorClock=useCursorClock;}
    private bool Ensure()
    {
        if(system!=null)return true;
        var shader=Resources.Load<Shader>("CursorDash/FlameEmber");
        if(shader==null||!shader.isSupported){Debug.LogWarning("CursorDash Flame: ember shader unavailable; shards skipped.");return false;}
        root=new GameObject(useCursorClock?"Flame cursor sparks":"Flame shards"){hideFlags=HideFlags.DontSave,layer=stage.gameObject.layer};
        if(root.scene!=stage.gameObject.scene)UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root,stage.gameObject.scene);
        system=root.AddComponent<ParticleSystem>();system.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=system.main;main.playOnAwake=false;main.loop=true;main.duration=5;main.simulationSpace=ParticleSystemSimulationSpace.World;main.maxParticles=MaxShards;main.startSpeed=0;main.gravityModifier=0;main.scalingMode=ParticleSystemScalingMode.Hierarchy;main.startRotation3D=false;
        var emission=system.emission;emission.enabled=false;
        var shape=system.shape;shape.enabled=false;
        // No drag (11th pass): slowing down read as drifting debris, not a blast. Shards keep their speed and fly off screen.
        var color=system.colorOverLifetime;color.enabled=true;var gradient=new Gradient();
        // Hot first, then a deeper ember red; fully opaque from the first frame, fading only at the end.
        gradient.SetKeys(new[]{new GradientColorKey(ShardHot,0),new GradientColorKey(ShardHot,.25f),new GradientColorKey(ShardDeep,.4f),new GradientColorKey(ShardDeep,1)},
            new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(1,.65f),new GradientAlphaKey(0,1)});
        color.color=gradient;
        var size=system.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,1),new Keyframe(1,.5f)));
        var renderer=root.GetComponent<ParticleSystemRenderer>();
        material=new Material(shader){hideFlags=HideFlags.DontSave};material.SetFloat("_Square",1);renderer.sharedMaterial=material;renderer.renderMode=ParticleSystemRenderMode.Billboard;renderer.sortingOrder=-900; // Flat squares.
        buffer=new ParticleSystem.Particle[MaxShards];
        system.Play();
        if(useCursorClock)system.Pause(false);
        return true;
    }
    private static float Unit(){var camera=Camera.main;return camera==null?10:2*camera.orthographicSize*Mathf.Min(1,camera.aspect);}
    public void Begin(){if(!Ensure())return;system.Clear();system.Play();}
    // Advance existing sparks to the instant of emission or to the end of the frame, including their native lifetime and fade.
    internal void SimulateTo(float age)
    {
        float step=age-simulatedAge;
        if(step<=0)return;
        simulatedAge=age;
        if(Alive==0)return;
        system.Simulate(step,withChildren:false,restart:false,fixedTimeStep:false);
        Advance(step,age);
    }
    /// <summary>Snaps each shard's turn to 45-degree steps (its own start angle and direction from its random seed).</summary>
    public void Advance(float step,float age)
    {
        if(system==null||step<=0||system.particleCount==0)return;
        int count=system.GetParticles(buffer);
        for(int i=0;i<count;i++){
            var p=buffer[i];float life=p.startLifetime-p.remainingLifetime;uint seed=p.randomSeed;
            p.rotation=((seed&1)==0?0:45)+((seed&2)==0?-1:1)*SnapDegrees*Mathf.Floor(life/SnapSeconds);buffer[i]=p;
        }
        system.SetParticles(buffer,count);
    }
    /// <summary>Blast: square shards thrown outward from the nexus rim at full speed from the first frame; they do not slow
    /// down and most leave the screen before fading.</summary>
    public void Explode(Vector2 center,float radius,int count)
    {
        if(!Ensure()||!CursorDashTuning.Toggle("fx.particles",true))return;float unit=Unit();
        float R(float lo,float hi)=>lo+(float)random.NextDouble()*(hi-lo);
        for(int i=0;i<count;i++){
            float angle=R(0,Mathf.PI*2);var direction=new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),0);
            var p=new ParticleSystem.EmitParams{position=(Vector3)center+direction*radius*R(.95f,1.2f),velocity=direction*unit*R(1.0f,1.9f),
                startLifetime=R(.45f,.8f),startSize=unit*R(.012f,.026f),startColor=Color.white,applyShapeToPosition=false};
            system.Emit(p,1);
        }
    }
    internal void ShedCursorSparks(Vector2 point,Vector2 direction,float span,int count)
    {
        if(count<=0||!CursorDashTuning.Toggle("fx.particles",true)||!Ensure())return;
        Vector2 side=new Vector2(-direction.y,direction.x);
        float Range(float min,float max)=>Mathf.Lerp(min,max,(float)random.NextDouble());
        for(int i=0;i<count;i++){
            var spark=new ParticleSystem.EmitParams{
                position=point+span*(side*Range(-.075f,.075f)-direction*.06f),
                velocity=span*(direction*Range(1.4f,3.8f)+side*Range(-2.5f,2.5f)),
                startSize=span*Range(.055f,.11f),startLifetime=Range(.15f,.28f),startColor=Color.white,applyShapeToPosition=false
            };
            system.Emit(spark,1);
        }
    }
    public void Pause(bool paused){if(system==null)return;if(paused&&!system.isPaused)system.Pause();else if(!paused&&system.isPaused)system.Play();}
    public void Clear(){simulatedAge=0;if(system!=null)system.Clear();}
    public void Dispose()
    {
        if(Application.isPlaying){if(root!=null)Object.Destroy(root);if(material!=null)Object.Destroy(material);}
        else{if(root!=null)Object.DestroyImmediate(root);if(material!=null)Object.DestroyImmediate(material);}
    }
}
