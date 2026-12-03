using System.Collections.Generic;
using UnityEngine;

/// <summary>Flame combat tuning (D-096). Values marked "user decision" are fixed by the user; the rest are prototype
/// proposals to be tuned in review. Edit live in the Inspector on the runtime CursorDashFever component.</summary>
[System.Serializable]
public sealed class FlameCombatSettings
{
    [Tooltip("불꽃 박자(초). 사각형 리듬과 같은 기준.")] public float beatSeconds=.48f;
    [Tooltip("사용자 결정: 8방향")] public int directions=8;
    [Tooltip("사용자 결정: 구역 폭 45도")] public float zoneDegrees=45;
    [Tooltip("추적 박자(제안)")] public int aimBeats=2;
    [Tooltip("사용자 결정: 예고 3박")] public int telegraphBeats=3;
    [Tooltip("발사 뒤 쉬는 박자(제안). 단계마다 1박씩 줄어든다.")] public int restBeats=2;
    public int minimumRestBeats=0;
    [Tooltip("사용자 결정(추천안): 발사 후 판정 시간")] public float activeSeconds=.12f;
    [Tooltip("사용자 결정(추천안): 보이는 경계보다 안쪽 여유(월드)")] public float hitInset=.10f;
    [Tooltip("발사 뒤 피해 없는 잔상")] public float afterglowSeconds=.30f;
    [Header("범위공격 연출 (사각형 B안·음파)")]
    [Tooltip("발사 직전 사각형 발작 시간(초). 끝나는 순간 두 꼭짓점이 구역 양끝을 가리킨다.")] public float attackSpasmSeconds=.30f;
    [Tooltip("발사 뒤 사각형이 벌어진 채 머무는 시간(초)")] public float attackHoldSeconds=.36f;
    [Tooltip("평소 회전으로 돌아가는 시간(초)")] public float attackReleaseSeconds=.22f;
    [Tooltip("음파 겹 수. 첫 겹은 판정 시간 동안 구역 끝까지 간다.")] public int waveCount=3;
    [Tooltip("음파 겹 사이 간격(초)")] public float waveGapSeconds=.06f;
    [Tooltip("음파 선 두께(월드)")] public float waveWidth=.09f;
    [Tooltip("회로 빛 파동 폭(월드). 사이버펑크 성공 파동과 같은 방식, 구역 안에서만.")] public float waveCircuitWidth=2.4f;
    [Tooltip("발사 순간 정지(초)")] public float fireStop=.035f;
    [Tooltip("발사 흔들림(공격 방향)")] public float fireShake=.09f;
    [Tooltip("발사 공간 왜곡: 세기, 반경, 시간")] public float fireDistortion=.022f,fireDistortionRadius=.32f,fireDistortionSeconds=.34f;
    [Tooltip("불꽃 전환 직후 첫 공격까지 쉬는 박자(제안)")] public float startGraceBeats=2;
    [Tooltip("사용자 결정: 30초마다 단계 상승")] public float tierSeconds=30;
    [Header("득점 원 (Flame)")]
    [Header("득점 점 (흰 점, 커서 머리로 파괴)")]
    [Tooltip("새 점이 나오는 간격(초)")] public float dotInterval=.9f;
    [Tooltip("동시에 있을 수 있는 점 수")] public int dotLimit=3;
    [Tooltip("점 수명(초). 끝 0.3초 동안 줄어들어 사라지며 보상은 없다.")] public float dotLife=2.8f;
    [Tooltip("점 반지름(월드)")] public float dotRadius=.17f;
    [Tooltip("판정 반지름(월드). 머리 충돌 상자와 이 원이 닿으면 파괴")] public float dotHitRadius=.20f;
    [Tooltip("파괴 조각 크기 기준 반지름(월드). 피버 검은 원 파괴와 같은 움직임")] public float dotBreakRadius=.205f;
    [Header("노란 노드")]
    [Tooltip("생성부터 발사까지 박자. 이 시간 동안 테두리가 12시부터 시계방향으로 부드럽게 사라진다. 5박(약 2.4초)은 사이버펑크 육각 노드의 생성→발사(3.15회전박 × 0.8초 = 약 2.52초)에 맞춘 값.")] public int guardChargeBeats=5;
    [Tooltip("주기 안에서 노드가 생기는 박자")] public int guardSpawnBeat=4;
    public float guardHalfSize=.26f,guardMinDistance=1.6f,guardMaxDistance=3.0f;
    [Tooltip("테두리가 다 사라진 뒤 남는 가운데 사각형의 반크기(월드)")] public float guardCoreHalfSize=.09f;
    public float laserFlightSeconds=.06f,laserVisualWidth=.08f,laserHitRadius=.06f;
    [Tooltip("노드 방어 기본 점수(미정·조정값). 현재 배율을 곱한다.")] public int guardDefensePoints=2;
    [Header("사망 연출 (임시 시간표)")]
    public float deathHold=.18f,deathBurnSeconds=1.1f,deathSuckEnd=.80f,deathBlast=.88f;
}

/// <summary>Pure Flame combat geometry. No Unity scene access, so it stays testable.</summary>
public static class FlameCombatMath
{
    public static float SectorRadians(int sector,int directions)=>Mathf.Repeat(sector,Mathf.Max(1,directions))*Mathf.PI*2/Mathf.Max(1,directions);
    public static int Sector(Vector2 offset,int directions)
    {
        int n=Mathf.Max(1,directions);float a=Mathf.Atan2(offset.y,offset.x);
        return ((Mathf.RoundToInt(a/(Mathf.PI*2/n))%n)+n)%n;
    }
    /// <summary>Inside the zone only when the point is at least <paramref name="inset"/> inside both visible edges.</summary>
    public static bool InZone(Vector2 point,Vector2 apex,float direction,float halfAngle,float inset)
    {
        Vector2 d=point-apex;float r=d.magnitude;if(r<1e-4f)return false;
        float off=Mathf.Abs(Mathf.DeltaAngle(Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg,direction*Mathf.Rad2Deg))*Mathf.Deg2Rad;
        if(off>=halfAngle)return false;
        return r*Mathf.Sin(halfAngle-off)>=inset;
    }
    /// <summary>Same sector three times in a row is replaced by the neighbor nearer the player.</summary>
    public static int AvoidRepeat(int chosen,int last,int beforeLast,float playerAngle,int directions)
    {
        if(chosen!=last||last!=beforeLast)return chosen;int n=Mathf.Max(1,directions);
        int left=(chosen+1)%n,right=(chosen-1+n)%n;
        float dl=Mathf.Abs(Mathf.DeltaAngle(playerAngle*Mathf.Rad2Deg,SectorRadians(left,n)*Mathf.Rad2Deg));
        float dr=Mathf.Abs(Mathf.DeltaAngle(playerAngle*Mathf.Rad2Deg,SectorRadians(right,n)*Mathf.Rad2Deg));
        return dl<=dr?left:right;
    }
    /// <summary>Burnt-paper edge radius at a world angle. Shared by C# and LivingBackground.shader.</summary>
    public static float BurnEdge(float angle,float radius)=>radius*(1+.07f*Mathf.Sin(5*angle+1.3f)+.04f*Mathf.Sin(11*angle-.7f));
    public static bool Burned(Vector2 point,Vector2 center,float radius)
    {
        if(radius<=0)return false;Vector2 d=point-center;return d.magnitude<BurnEdge(Mathf.Atan2(d.y,d.x),radius);
    }
    public static float Smootherstep(float x){x=Mathf.Clamp01(x);return x*x*x*(x*(x*6-15)+10);}
}

/// <summary>
/// Flame final stage combat (D-096): the overdriven nexus tracks the player, locks one of eight 45-degree zones, fills it
/// on three beats and fires; white score dots; one yellow guard node whose laser the tail must block; and the shared
/// death presentation (burnt-paper reveal, squares sucked in, then the existing Cyberpunk finale and result).
/// </summary>
public sealed class CursorDashFlameCombat : MonoBehaviour
{
    public enum State {Idle,Grace,Running,Dying,Done}
    public enum DeathCause {None,Zone,Guard}
    // Flat opaque colors, like every other board element. No outlines.
    private static readonly Color ZoneFill=new Color(.40f,.10f,.06f,1),ZoneWave=new Color(1,.58f,.36f,1);
    private static readonly Color GuardColor=new Color(1,.83f,.4f,1),LaserColor=new Color(1,.62f,.38f,1),DotColor=Color.white;
    private CursorDashFever fever;private StageManager stage;private FlameCombatSettings settings;
    private Material material;private FlameMesh zoneView,waveView,guardView,laserView,overlayView,dotView;
    private readonly System.Random random=new System.Random(20261203);
    public State Current {get;private set;}=State.Idle;
    public bool Running=>Current==State.Running;
    public bool Dying=>Current==State.Dying;
    public DeathCause LastCause {get;private set;}
    public int Tier=>Mathf.FloorToInt(clock/Mathf.Max(1,settings.tierSeconds));
    public float CombatSeconds=>clock;
    public int Attacks {get;private set;}
    public int GuardsDefended {get;private set;}
    public int DotsCollected {get;private set;}
    private float clock,graceAge;private int lastBeat=-1,cycleStart,cycleLength,cycleIndex;
    private float Beat=>Mathf.Max(.05f,settings.beatSeconds);
    private float HalfAngle=>Mathf.Clamp(settings.zoneDegrees,5,170)*.5f*Mathf.Deg2Rad;
    // Aim: the tracked sector until the lock. The squares show nothing until the attack itself.
    private int aimSector,lastLocked=-1,beforeLocked=-2;
    // Zone: smooth fill from the lock to the fire clock, then the wave.
    private bool zoneActive,zoneFiring,attackStarted;private int zoneSector;private float zoneFill,zoneFireAge,zoneLockClock,zoneFireClock;
    // Guard
    private bool guardActive,guardDefended,laserActive,guardAimed;private int guardSpawnBeat;private Vector2 guardPosition;
    private float guardAge,guardShrink,laserAge;private Vector2 laserOrigin,laserTarget;
    private int GuardChargeBeats=>Mathf.Max(1,settings.guardChargeBeats);
    private float GuardChargeSeconds=>GuardChargeBeats*Beat;
    private Vector2 GuardDirection {get{Vector2 d=guardPosition-stage.NexusPosition;return d.sqrMagnitude>.0001f?d.normalized:Vector2.right;}}
    // Score dots: Flame's own white points (not the fever reward pool). Only the real head sweep breaks one.
    private struct Dot {public Vector2 position;public float age;}
    private readonly List<Dot> dots=new List<Dot>();private readonly List<FeverBonusBurst> dotBreaks=new List<FeverBonusBurst>();
    private float dotTimer;private bool sweepOpen,sampledHead;private Vector2 previousHead;private int dotSerial;
    // Death
    private float deathAge;private Vector2 deathOrigin;private bool broken,blasted;private float burnReach;

    public void Initialize(CursorDashFever owner,StageManager game,FlameCombatSettings tuning)
    {
        fever=owner;stage=game;settings=tuning??new FlameCombatSettings();
        var shader=Shader.Find("Sprites/Default");
        if(shader==null){Debug.LogWarning("CursorDash Flame combat: Sprites/Default unavailable; combat visuals skipped.");return;}
        material=new Material(shader){hideFlags=HideFlags.DontSave};int layer=game.gameObject.layer;
        // Zone fill under the circuits (-950), wave just over them; both under the nodes.
        zoneView=new FlameMesh("Flame zone",material,-960,layer);waveView=new FlameMesh("Flame zone wave",material,-940,layer);
        guardView=new FlameMesh("Flame guard node",material,20,layer);
        laserView=new FlameMesh("Flame guard laser",material,30,layer);overlayView=new FlameMesh("Flame death focus",material,40,layer);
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
                clock+=step;int now=Mathf.FloorToInt(clock/Beat);
                while(lastBeat<now&&Current==State.Running)OnBeat(++lastBeat);
                if(Current==State.Running){AdvanceRunning(step);if(Current==State.Running){AdvanceDots(step);sweepOpen=true;}}
            }
        }
        Draw();
    }
    private void StartRunning()
    {
        Current=State.Running;clock=0;lastBeat=-1;cycleStart=0;cycleIndex=0;cycleLength=CycleLength();
        ClearDots();dotTimer=0;
    }
    private int CycleLength()=>Mathf.Max(1,settings.aimBeats)+Mathf.Max(1,settings.telegraphBeats)+Mathf.Max(settings.minimumRestBeats,settings.restBeats-Tier);
    private void OnBeat(int beat)
    {
        int aim=Mathf.Max(1,settings.aimBeats),tele=Mathf.Max(1,settings.telegraphBeats),rel=beat-cycleStart;
        if(rel>=cycleLength){cycleStart=beat;rel=0;cycleIndex++;cycleLength=CycleLength();}
        if(rel<aim)AimAt(PlayerSector(aimSector));
        else if(rel==aim)Lock(beat);
        else if(rel<aim+tele)fever.Overdrive?.Thump(.35f); // Heartbeat only; the fill itself is continuous.
        else if(rel==aim+tele)Fire();
        if(!guardActive&&cycleIndex>=1&&rel==Mathf.Clamp(settings.guardSpawnBeat,0,cycleLength-1))SpawnGuard(beat);
        if(guardActive&&!guardDefended&&!laserActive&&beat-guardSpawnBeat>=GuardChargeBeats)FireLaser();
    }
    private int PlayerSector(int fallback)
    {
        var p=PlayerPosition(out bool valid);if(!valid)return fallback;Vector2 d=p-stage.NexusPosition;
        return d.sqrMagnitude<.0001f?fallback:FlameCombatMath.Sector(d,settings.directions);
    }
    private Vector2 PlayerPosition(out bool valid)
    {
        var player=PlayerCharacterController.instance;valid=player!=null;if(!valid)return Vector2.zero;
        var box=player.GetComponent<BoxCollider2D>();return box!=null?(Vector2)player.transform.TransformPoint(box.offset):(Vector2)player.transform.position;
    }
    private void AimAt(int sector)=>aimSector=sector;
    private float ZoneDirection=>FlameCombatMath.SectorRadians(zoneSector,settings.directions);
    private void Lock(int beat)
    {
        Vector2 p=PlayerPosition(out bool valid);float playerAngle=valid?Mathf.Atan2(p.y-stage.NexusPosition.y,p.x-stage.NexusPosition.x):0;
        int sector=FlameCombatMath.AvoidRepeat(aimSector,lastLocked,beforeLocked,playerAngle,settings.directions);
        beforeLocked=lastLocked;lastLocked=sector;
        zoneActive=true;zoneFiring=attackStarted=false;zoneSector=sector;zoneFill=0;zoneFireAge=0;
        zoneLockClock=beat*Beat;zoneFireClock=(beat+Mathf.Max(1,settings.telegraphBeats))*Beat;
        fever.Overdrive?.Thump(.6f);
    }
    private void StartAttack(float lead)
    {
        attackStarted=true;fever.Overdrive?.BeginAttack(ZoneDirection,HalfAngle,lead,settings.attackHoldSeconds,settings.attackReleaseSeconds);
    }
    private void Fire()
    {
        if(!zoneActive)return;zoneFiring=true;zoneFireAge=0;zoneFill=1;Attacks++;
        if(!attackStarted)StartAttack(.05f); // A long frame skipped the lead-in: still open the squares at the shot.
        fever.Overdrive?.Thump(1);FireFeel();
    }
    /// <summary>Cyberpunk/fever hit language, launched from the nexus mouth: stop, directional kick, local space
    /// distortion and the circuit success wave (kept inside the zone).</summary>
    private void FireFeel()
    {
        if(!CursorDashTuning.Toggle("fx.enabled",true))return;
        Vector2 u=U(ZoneDirection),mouth=stage.NexusPosition+u*stage.NexusRadius*1.2f;
        stage.RequestFeedbackStop(Mathf.Clamp(settings.fireStop,0,.08f));
        stage.GetComponent<CameraShake>()?.Kick(u,settings.fireShake*CursorDashTuning.EffectGain("user.shake"),.16f,2,26,.30f);
        Camera.main?.GetComponent<LocalImpactDistortion>()?.AddSuccess(mouth,settings.fireDistortion,settings.fireDistortionRadius,settings.fireDistortionSeconds,2);
        float r0=stage.NexusRadius*1.05f;
        fever.Circuits?.FlameZoneWave(stage.NexusPosition,u,HalfAngle,(ZoneReach()-r0)/Mathf.Max(.02f,settings.activeSeconds),settings.waveCircuitWidth);
        GameManager.instance?.soundManager?.PlaySFX(ClipTag.nodeExplosion,.55f,.62f);
    }
    private static float WaveTravel(float u){u=Mathf.Clamp01(u);return u*(2-u);}
    private void AdvanceRunning(float step)
    {
        if(zoneActive){
            if(!zoneFiring){
                // One continuous ease-out fill over the three beats; it is all but full when the squares start to convulse.
                float u=Mathf.InverseLerp(zoneLockClock,zoneFireClock,clock);zoneFill=1-(1-u)*(1-u)*(1-u);
                float lead=Mathf.Clamp(settings.attackSpasmSeconds,.05f,Mathf.Max(.05f,zoneFireClock-zoneLockClock));
                if(!attackStarted&&clock>=zoneFireClock-lead)StartAttack(Mathf.Max(.05f,zoneFireClock-clock));
            }else{
                if(zoneFireAge<settings.activeSeconds){
                    Vector2 p=PlayerPosition(out bool valid);
                    if(valid&&FlameCombatMath.InZone(p,stage.NexusPosition,FlameCombatMath.SectorRadians(zoneSector,settings.directions),HalfAngle,settings.hitInset)){BeginDeath(p,DeathCause.Zone);return;}
                }
                zoneFireAge+=step;if(zoneFireAge>=settings.activeSeconds+settings.afterglowSeconds){zoneActive=zoneFiring=false;}
            }
        }
        if(guardActive){
            guardAge+=step;
            // The nexus convulses into one square, a corner on the node, landing exactly on the shot (as the zone attack).
            float lead=Mathf.Clamp(settings.attackSpasmSeconds,.05f,GuardChargeSeconds);
            if(!guardDefended&&!laserActive&&!guardAimed&&guardAge>=GuardChargeSeconds-lead)AimAtGuard(Mathf.Max(.05f,GuardChargeSeconds-guardAge));
            if(guardDefended){guardShrink+=step;if(guardShrink>=.25f)guardActive=false;}
            else if(laserActive){
                laserAge+=step;Vector2 tip=Vector2.Lerp(laserOrigin,laserTarget,Mathf.Clamp01(laserAge/Mathf.Max(.001f,settings.laserFlightSeconds)));
                var trail=PlayerCharacterAfterImage.instance;
                if(trail!=null&&trail.TryBlockBeam(laserOrigin,tip,settings.laserHitRadius,out Vector2 contact)){Defend(contact);return;}
                if(laserAge>=settings.laserFlightSeconds){BeginDeath(guardPosition,DeathCause.Guard);return;}
            }
        }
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
            if(guardActive&&Vector2.Distance(point,guardPosition)<settings.guardHalfSize+r+.25f)continue;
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
        // Break: the fever black circle's directional break, in white. Feel: the Cyberpunk circle-node kill.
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

    private void SpawnGuard(int beat)
    {
        var camera=Camera.main;if(camera==null)return;
        float nexusClear=Mathf.Max(stage.NexusRadius,fever.Overdrive?.SquareCornerDistance??0)+settings.guardHalfSize+.45f; // Clear of the square corner the laser leaves from.
        float lo=Mathf.Max(settings.guardMinDistance,nexusClear),hi=Mathf.Max(lo+.01f,settings.guardMaxDistance);
        Vector2 low=camera.ViewportToWorldPoint(new Vector3(.10f,.14f)),high=camera.ViewportToWorldPoint(new Vector3(.90f,.82f));
        Vector2 player=PlayerPosition(out bool valid);
        for(int attempt=0;attempt<64;attempt++){
            float angle=(float)random.NextDouble()*Mathf.PI*2,distance=Mathf.Lerp(lo,hi,(float)random.NextDouble());
            Vector2 point=stage.NexusPosition+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*distance;
            if(point.x<low.x||point.x>high.x||point.y<low.y||point.y>high.y)continue;
            if(fever.OverlapsHud(point,settings.guardHalfSize*1.5f,camera))continue;
            // Not inside the zone on screen right now, and not on top of the player.
            if(zoneActive&&FlameCombatMath.InZone(point,stage.NexusPosition,FlameCombatMath.SectorRadians(zoneSector,settings.directions),HalfAngle+.2f,0))continue;
            if(valid&&Vector2.Distance(point,player)<.6f)continue;
            guardActive=true;guardDefended=laserActive=guardAimed=false;guardSpawnBeat=beat;guardAge=guardShrink=laserAge=0;guardPosition=point;return;
        }
    }
    private void AimAtGuard(float lead)
    {
        guardAimed=true;Vector2 u=GuardDirection;
        fever.Overdrive?.BeginAim(Mathf.Atan2(u.y,u.x),lead,settings.attackHoldSeconds,settings.attackReleaseSeconds);
    }
    private void FireLaser()
    {
        if(!guardAimed)AimAtGuard(.05f); // A long frame skipped the lead-in: still turn the corner at the shot.
        Vector2 u=GuardDirection;var od=fever.Overdrive;
        // No aim line: the laser leaves from the corner of the merged nexus square that points at the node.
        laserOrigin=stage.NexusPosition+u*(od!=null?od.SquareCornerDistance:stage.NexusRadius);laserTarget=guardPosition-u*settings.guardCoreHalfSize;
        laserActive=true;laserAge=0;od?.Thump(.8f);
    }
    private void Defend(Vector2 contact)
    {
        // User decision: the score is awarded at the moment the laser meets the tail, times the current multiplier.
        laserActive=false;guardDefended=true;guardShrink=0;GuardsDefended++;
        fever.AwardFlameDefense(settings.guardDefensePoints);
        // The same event as blocking a Cyberpunk hex laser: its own stop, shake, flash, sound, yellow fragments and the
        // local circuit reaction (HitFeedback checks fx.enabled itself).
        stage.Feedback?.Emit("hexBlock",contact,null,null,GuardDirection);
    }

    // ---------------------------------------------------------------- death (unscaled; gameplay is already frozen)
    private void BeginDeath(Vector2 origin,DeathCause cause)
    {
        if(Current==State.Dying||Current==State.Done)return;
        Current=State.Dying;LastCause=cause;deathOrigin=origin;deathAge=0;broken=blasted=false;
        stage.FlameDying=true;PlayerCharacterController.instance?.MoveStop();
        var camera=Camera.main;burnReach=1;
        if(camera!=null){
            float h=camera.orthographicSize,w=h*camera.aspect;Vector2 c=camera.transform.position;
            foreach(var corner in new[]{new Vector2(-w,-h),new Vector2(w,-h),new Vector2(w,h),new Vector2(-w,h)})burnReach=Mathf.Max(burnReach,Vector2.Distance(origin,c+corner));
        }
        burnReach*=1.15f; // Covers the wobble of the burnt edge.
        var od=fever.Overdrive;if(od!=null){od.BeginDeath(settings.deathHold,settings.deathSuckEnd);od.CancelAttack();}
        if(zoneView!=null){zoneView.Renderer.sortingOrder=cause==DeathCause.Zone?45:-960;waveView.Renderer.sortingOrder=cause==DeathCause.Zone?46:-940;}
        if(guardView!=null){guardView.Renderer.sortingOrder=cause==DeathCause.Guard?45:20;laserView.Renderer.sortingOrder=cause==DeathCause.Guard?46:30;}
        if(cause==DeathCause.Guard){laserActive=true;laserAge=settings.laserFlightSeconds;}
        Draw();
    }
    private void Update()
    {
        if(Current!=State.Dying&&Current!=State.Done)return;
        if(Current==State.Done)return;
        float dt=Mathf.Min(.05f,Time.unscaledDeltaTime);deathAge+=dt;var od=fever.Overdrive;AdvanceDotBreaks(dt);
        if(od!=null){od.DeathAge=deathAge;od.AdvanceDeathShards(dt);}
        if(!broken&&deathAge>=settings.deathHold)Break();
        float u=FlameCombatMath.Smootherstep((deathAge-settings.deathHold)/Mathf.Max(.05f,settings.deathBurnSeconds));
        float radius=deathAge<settings.deathHold?0:burnReach*u;
        if(od!=null){
            od.SetDeathBurn(deathOrigin,radius,deathAge>=settings.deathHold);
            // The red core turns back into the Cyberpunk nexus once the burnt edge has crossed all of it.
            Vector2 toNexus=stage.NexusPosition-deathOrigin;float edge=FlameCombatMath.BurnEdge(Mathf.Atan2(toNexus.y,toNexus.x),radius);
            if(radius>0&&edge>=toNexus.magnitude+stage.NexusRadius*1.05f)od.CoreFlame=Mathf.MoveTowards(od.CoreFlame,0,dt/.06f);
        }
        // Dots under the burnt-paper edge go with it (no reward).
        if(radius>0)for(int i=dots.Count-1;i>=0;i--)if(FlameCombatMath.Burned(dots[i].position,deathOrigin,radius))dots.RemoveAt(i);
        if(!blasted&&deathAge>=settings.deathBlast&&(od==null||od.CoreFlame<=.001f)){
            blasted=true;HideCombat();stage.FlameDeath(deathOrigin);
        }
        if(blasted&&u>=1){od?.Extinguish();Current=State.Done;HideCombat();overlayView?.Hide();return;}
        Draw();
    }
    private void Break()
    {
        broken=true;var od=fever.Overdrive;
        if(LastCause==DeathCause.Guard){guardActive=false;laserActive=false;od?.Embers.Explode(guardPosition,settings.guardHalfSize,24);}
        else{PlayerCharacterAfterImage.instance?.ClearTrail();od?.Embers.Explode(deathOrigin,.14f,18);}
        if(!CursorDashTuning.Toggle("fx.enabled",true))return;
        Vector2 incoming=(deathOrigin-stage.NexusPosition).sqrMagnitude>.0001f?(deathOrigin-stage.NexusPosition).normalized:Vector2.up;
        stage.GetComponent<CameraShake>()?.Kick(incoming,.14f*CursorDashTuning.EffectGain("user.shake"),.22f,3,26,.32f);
        GameManager.instance?.soundManager?.PlaySFX(ClipTag.nodeExplosion,.9f,.8f);
    }

    // ---------------------------------------------------------------- drawing
    private float Stroke=>fever.Overdrive==null?.12f:Mathf.Clamp(fever.Overdrive.StrokeRatio*stage.NexusRadius*.5f,.04f,.16f);
    private float ZoneReach()
    {
        var camera=Camera.main;if(camera==null)return 12;float h=camera.orthographicSize,w=h*camera.aspect;Vector2 c=camera.transform.position;float best=0;
        foreach(var corner in new[]{new Vector2(-w,-h),new Vector2(w,-h),new Vector2(w,h),new Vector2(-w,h)})best=Mathf.Max(best,Vector2.Distance(stage.NexusPosition,c+corner));
        return best+.5f;
    }
    private void Draw()
    {
        if(zoneView==null)return;
        bool dying=Current==State.Dying;float fade=dying&&broken?Mathf.Clamp01(1-(deathAge-settings.deathHold)/.15f):1;
        bool focusZone=dying&&LastCause==DeathCause.Zone,focusGuard=dying&&LastCause==DeathCause.Guard;
        float zoneAlpha=focusZone?(broken?fade:1):dying?fade*.5f:1;
        // Zone
        zoneView.Begin();waveView.Begin();
        if(zoneActive&&zoneAlpha>0){
            Vector2 apex=stage.NexusPosition;float dir=ZoneDirection,half=HalfAngle,r0=stage.NexusRadius*1.05f,r1=ZoneReach(),travel=Mathf.Max(.02f,settings.activeSeconds);
            var fill=ZoneFill;fill.a=zoneAlpha;
            if(!zoneFiring)zoneView.Sector(apex,dir,half,r0,r0+(r1-r0)*zoneFill,fill,24);
            else{
                // The first wave crosses the zone in the hit window and pushes the charge out ahead of it.
                if(zoneFireAge<travel)zoneView.Sector(apex,dir,half,r0+(r1-r0)*WaveTravel(zoneFireAge/travel),r1,fill,24);
                int count=Mathf.Clamp(settings.waveCount,1,6);
                for(int i=0;i<count;i++){
                    float age=zoneFireAge-i*Mathf.Max(0,settings.waveGapSeconds);if(age<0||age>travel)continue;float u=age/travel;
                    var c=ZoneWave;c.a=zoneAlpha;waveView.Arc(apex,dir,half,r0+(r1-r0)*WaveTravel(u),settings.waveWidth*(i==0?1:.7f)*(1-.55f*u),c,24);
                }
            }
        }
        zoneView.End();waveView.End();
        // Guard node: a solid core square, and an outline that is the timer: it drains clockwise from 12 o'clock with
        // nothing left where it has gone. Defended: only the core is left, and it shrinks away.
        guardView.Begin();laserView.Begin();
        if(guardActive){
            float pop=Mathf.Clamp01(guardAge/.12f);float scale=pop<1?1+2.4f*Mathf.Pow(pop-1,3)+1.4f*Mathf.Pow(pop-1,2):1;
            if(guardDefended)scale*=1-Mathf.SmoothStep(0,1,guardShrink/.25f);
            float alpha=focusGuard?1:dying?fade:1;
            if(scale>0&&alpha>0){
                float h=settings.guardHalfSize*scale,s=Mathf.Min(Stroke,h*.5f),left=1-Mathf.Clamp01(guardAge/GuardChargeSeconds);var c=GuardColor;c.a=alpha;
                if(!guardDefended&&!laserActive&&left>0)DrainingSquare(guardView,guardPosition,h,s,left,c);
                Fill(guardView,guardPosition,settings.guardCoreHalfSize*scale,c);
            }
            if(laserActive){
                Vector2 tip=Vector2.Lerp(laserOrigin,laserTarget,Mathf.Clamp01(laserAge/Mathf.Max(.001f,settings.laserFlightSeconds)));
                var c=LaserColor;c.a=focusGuard?1:alpha;laserView.Line(laserOrigin,tip,settings.laserVisualWidth,c);
            }
        }
        guardView.End();laserView.End();
        // Death focus: everything but the cause dims briefly.
        overlayView.Begin();
        if(dying){
            float dim=deathAge<settings.deathHold?.5f:.5f*Mathf.Clamp01(1-(deathAge-settings.deathHold)/.15f);
            var camera=Camera.main;
            if(dim>0&&camera!=null){float h=camera.orthographicSize+1,w=h*camera.aspect+1;Vector2 c=camera.transform.position;overlayView.Quad(c+new Vector2(-w,-h),c+new Vector2(-w,h),c+new Vector2(w,h),c+new Vector2(w,-h),new Color(0,0,0,dim));}
        }
        overlayView.End();
        // Score dots: plain white discs that pop in and shrink away at the end of their life.
        dotView.Begin();
        float dotLife=Mathf.Max(.4f,settings.dotLife);
        foreach(var d in dots){float r=settings.dotRadius*DotScale(d.age,dotLife);if(r>.002f)dotView.Sector(d.position,0,Mathf.PI,0,r,DotColor,20);}
        dotView.End();
    }
    private static Vector2 U(float a)=>new Vector2(Mathf.Cos(a),Mathf.Sin(a));
    /// <summary>Square outline band (outer edge at h, width s) from the drained point to 12 o'clock, clockwise.
    /// Sides in order: top-right half, right, bottom, left, top-left half (lengths h, 2h, 2h, 2h, h).</summary>
    private static void DrainingSquare(FlameMesh mesh,Vector2 c,float h,float s,float left,Color color)
    {
        float drained=(1-Mathf.Clamp01(left))*8*h,at=0;
        Band(mesh,c,new Vector2(0,h),new Vector2(h,h),Vector2.down,s,ref at,drained,color);
        Band(mesh,c,new Vector2(h,h),new Vector2(h,-h),Vector2.left,s,ref at,drained,color);
        Band(mesh,c,new Vector2(h,-h),new Vector2(-h,-h),Vector2.up,s,ref at,drained,color);
        Band(mesh,c,new Vector2(-h,-h),new Vector2(-h,h),Vector2.right,s,ref at,drained,color);
        Band(mesh,c,new Vector2(-h,h),new Vector2(0,h),Vector2.down,s,ref at,drained,color);
    }
    private static void Band(FlameMesh mesh,Vector2 c,Vector2 from,Vector2 to,Vector2 inward,float s,ref float at,float drained,Color color)
    {
        float length=Vector2.Distance(from,to),begin=at;at+=length;
        float start=Mathf.Max(begin,drained);if(at-start<=1e-5f||length<=1e-6f)return;
        Vector2 a=Vector2.Lerp(from,to,(start-begin)/length);
        mesh.Quad(c+a,c+a+inward*s,c+to+inward*s,c+to,color);
    }
    private static void Fill(FlameMesh mesh,Vector2 c,float h,Color color)=>mesh.Quad(c+new Vector2(-h,-h),c+new Vector2(-h,h),c+new Vector2(h,h),c+new Vector2(h,-h),color);

    // ---------------------------------------------------------------- lifecycle
    private void ClearCombat()
    {
        zoneActive=zoneFiring=attackStarted=guardActive=laserActive=guardDefended=guardAimed=false;
        fever?.Overdrive?.CancelAttack();ClearDots();
    }
    private void HideCombat(){zoneActive=zoneFiring=guardActive=laserActive=false;dots.Clear();zoneView?.Hide();waveView?.Hide();guardView?.Hide();laserView?.Hide();dotView?.Hide();}
    public void ResetCombat()
    {
        ClearCombat();Current=State.Idle;LastCause=DeathCause.None;clock=graceAge=deathAge=0;lastBeat=-1;cycleStart=cycleIndex=0;
        lastLocked=-1;beforeLocked=-2;Attacks=GuardsDefended=DotsCollected=0;broken=blasted=false;ClearDots();dotTimer=0;
        if(stage!=null)stage.FlameDying=false;
        if(zoneView!=null){zoneView.Renderer.sortingOrder=-960;waveView.Renderer.sortingOrder=-940;guardView.Renderer.sortingOrder=20;laserView.Renderer.sortingOrder=30;}
        zoneView?.Hide();waveView?.Hide();guardView?.Hide();laserView?.Hide();overlayView?.Hide();
    }
    private void OnDestroy(){ClearDots();zoneView?.Dispose();waveView?.Dispose();guardView?.Dispose();laserView?.Dispose();overlayView?.Dispose();dotView?.Dispose();if(material!=null)Destroy(material);}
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
    public void Arc(Vector2 apex,float direction,float half,float r,float width,Color color,int segments)
    {
        for(int i=0;i<segments;i++){
            float a0=direction-half+2*half*i/segments,a1=direction-half+2*half*(i+1)/segments;
            Line(apex+new Vector2(Mathf.Cos(a0),Mathf.Sin(a0))*r,apex+new Vector2(Mathf.Cos(a1),Mathf.Sin(a1))*r,width,color);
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
