using System.Collections.Generic;
using UnityEngine;

/// <summary>Concurrent real practice and independent autonomous demonstration, owned by the existing practice component.</summary>
public sealed partial class CursorDashPractice
{
    public bool Guided {get;private set;}
    public bool IsReplay {get;private set;}
    public CursorDashGuideFlow Flow {get;private set;}
    public CursorDashGhostDemonstration Ghost=>ghost;
    public bool Resetting=>Guided&&Flow!=null&&Flow.Current==CursorDashGuideFlow.Phase.Reset;
    public bool Completing=>Guided&&Flow!=null&&(Flow.Current==CursorDashGuideFlow.Phase.Settling||Flow.Current==CursorDashGuideFlow.Phase.Fading);
    public float ResetProgress=>Flow==null?0:Mathf.Clamp01((float)Flow.ResetAge/ResetSeconds);
    public string GuideInstruction=>Flow==null?"":stage.GuidanceView!=null?stage.GuidanceView.Checklist(Flow.CircleWins,Flow.HexWins):$"원형노드 파괴 {Flow.CircleWins}/2{(Flow.CircleWins==2?"  [완료]":"")}\n육각노드로부터 수비 {Flow.HexWins}/2{(Flow.HexWins==2?"  [완료]":"")}";
    public IReadOnlyList<string> BeamTrace=>beamTrace;
    public IReadOnlyDictionary<Node,ulong> PracticeTargets=>targets;
    private readonly List<string> beamTrace=new List<string>();
    private readonly Dictionary<Node,ulong> targets=new Dictionary<Node,ulong>();private readonly List<Node> expired=new List<Node>();
    private readonly float[] footprints=new float[2];private System.Random practiceRandom,demoRandom;
    private CursorDashGhostDemonstration ghost;
    // Chapters: move (hand loop until the cursor has travelled enough), circles, hexes, then "Ready" into the real round.
    public CursorDashTutorialOverlay.Chapter Chapter {get;private set;}
    public float MoveProgress=>Mathf.Clamp01(moved/MoveGoal);
    private CursorDashTutorialOverlay overlay;private float moved,chapterAge;private Vector2 lastPlayer;
    private float MoveGoal{get{var camera=Camera.main;return camera!=null&&camera.orthographic?camera.orthographicSize*1.6f:8f;}}
    // Each node chapter: the ghost keeps demonstrating throughout. Its first strike eases into a freeze and is explained;
    // one tap on the check plays the strike in slow motion to its end, then the world eases back to speed. Practice
    // nodes start after that first example. Every speed change is a short eased tween.
    private bool demoRunning,holding,lessonPlaying,holdDone;private float demoEndAt=-1,lessonClock,lessonEndAt=-1;private int killsAtDemo;
    private Node lessonNode;private ulong lessonExecution;
    private float scaleFrom=1,scaleTo=1,scaleAge,scaleSeconds,scaleDelay;private bool scaleTweening;
    /// <summary>World speed while the explained strike plays.</summary>
    private const float LessonSlow=.25f;
    /// <summary>Ghost strength while the player practises after the explained strike.</summary>
    private const float GhostRestOpacity=.42f;
    public bool DemoRunning=>demoRunning;
    public bool Holding=>holding;
    public bool LessonPlaying=>lessonPlaying;
    private void TweenGuideScale(float to,float seconds,float delay=0)
    {
        scaleFrom=stage.GuideTimeScale;scaleTo=to;scaleAge=0;scaleSeconds=Mathf.Max(.01f,seconds);scaleDelay=delay;scaleTweening=true;
    }
    private void PresentGuideScale(float dt)
    {
        if(!scaleTweening)return;
        if(scaleDelay>0){scaleDelay-=dt;return;}
        scaleAge+=dt;float k=Mathf.Clamp01(scaleAge/scaleSeconds);k=k*k*(3-2*k);
        stage.SetGuideTimeScale(Mathf.Lerp(scaleFrom,scaleTo,k));if(scaleAge>=scaleSeconds)scaleTweening=false;
    }
    private float guideClock,nextSpawn;private int nextPracticeKind;private bool guideInitialized,resetStarted,dataReset,restoredRing,guideCancelled;
    private float ResetSeconds=>stage?.Fever?.Visuals==null?2.2f:Mathf.Max(1f,stage.Fever.Visuals.tutorialResetSeconds);
    private float PracticeGap=>stage?.Fever?.Visuals==null?1.2f:Mathf.Max(.3f,stage.Fever.Visuals.tutorialPracticeSupplySeconds);
    public void Initialize(StageManager owner)
    {
        if(guideInitialized)return;guideInitialized=true;stage=owner;Guided=CursorDashSession.CurrentMode==CursorDashSession.Mode.Tutorial;IsReplay=CursorDashSession.ReplayTutorial;
        movementOrigin=PlayerCharacterController.instance.transform.position;Step=Guided?1:3;
        if(!Guided){Flow=new CursorDashGuideFlow();return;}
        stage.PracticeInvulnerable=true;stage.Fever.Model.PracticeOnly=true;
        PlayerCharacterAfterImage.instance?.ClearTrail();
        if(!IsReplay&&!CursorDashSession.FirstGuideNeeded)CursorDashSession.ReplayTutorial=IsReplay=true;
        var previous = IsReplay ? default : CursorDashSession.SavedChecklist;
        Flow = new CursorDashGuideFlow(previous.CircleWins, previous.HexWins);
        practiceRandom=new System.Random(unchecked(System.Environment.TickCount^GetInstanceID()));demoRandom=new System.Random(practiceRandom.Next());
        footprints[0]=(stage.NodeCreator.PracticeTemplate(0) as NormalNode)?.TutorialFootprint??.45f;
        footprints[1]=(stage.NodeCreator.PracticeTemplate(1) as ArrowNode)?.TutorialFootprint??.45f;
        nextSpawn=PracticeGap;nextPracticeKind=Flow.CircleWins>Flow.HexWins?1:0;
        Chapter=Flow.CircleWins>=2?(Flow.HexWins>=2?CursorDashTutorialOverlay.Chapter.Ready:CursorDashTutorialOverlay.Chapter.Hex):
            Flow.CircleWins==0&&Flow.HexWins==0?CursorDashTutorialOverlay.Chapter.Move:CursorDashTutorialOverlay.Chapter.Circle;
        lastPlayer=movementOrigin;
        overlay=new CursorDashTutorialOverlay(stage.Fever.GuideView?.Root);
        if(Chapter==CursorDashTutorialOverlay.Chapter.Circle||Chapter==CursorDashTutorialOverlay.Chapter.Hex)ShowGhost();
        stage.Fever.GuideView?.ShowHint("",false);
    }
    private void UpdateGuide()
    {
        if(!guideInitialized||stage==null||guideCancelled)return;
        if(Completing){AdvanceGuideFinish();return;}
        if(Flow.Current==CursorDashGuideFlow.Phase.Reset||Flow.Current==CursorDashGuideFlow.Phase.Done){AdvanceGuideReset();return;}
        if(!stage.IsPlaying||Time.deltaTime<=0)return;guideClock+=Time.deltaTime;chapterAge+=Time.deltaTime;
        if(Chapter==CursorDashTutorialOverlay.Chapter.Move){AdvanceMove();return;}
        if(Chapter==CursorDashTutorialOverlay.Chapter.Circle&&Flow.CircleWins>=2)Begin(CursorDashTutorialOverlay.Chapter.Hex);
        // The ghost fades in with its chapter; once its strike has been explained it steps back to a lighter tint while the
        // player practises, and comes back to full strength when the next chapter starts.
        if(ghost!=null&&!Completing){
            float want=overlay!=null&&overlay.LessonDone?GhostRestOpacity:1;
            ghost.Opacity=Mathf.MoveTowards(ghost.Opacity,want,Time.deltaTime/(want<ghost.Opacity?.9f:.6f));
        }
        expired.Clear();
        foreach(var pair in targets){
            var node=pair.Key;var hex=node as ArrowNode;
            bool active=node!=null&&node.gameObject.activeSelf&&node.ExecutionId==pair.Value;
            if(CursorDashGuideRules.NeedsRecovery(active,hex!=null,node!=null&&node.Phase==Node.NodePhase.Resolving,hex!=null&&hex.ReflectedReturnPending,hex!=null&&hex.AfterglowOnly)){
                if(active){TraceBeam(node,"practice failed recovery",node.transform.position);node.ResetObject();}expired.Add(node);
            }
        }
        foreach(var node in expired)targets.Remove(node);if(expired.Count>0&&targets.Count==0)nextSpawn=guideClock+PracticeGap;RefreshLastTarget();
        ghost?.Tick(Time.deltaTime);
        if(demoRunning&&ghost!=null)AdvanceDemo();
        if(!demoRunning&&CursorDashGuideRules.SupplyDue(guideClock,nextSpawn,targets.Count,1)){
            nextSpawn=guideClock+.3f; // No safe position: wait instead of evicting another target.
            int kind=Chapter==CursorDashTutorialOverlay.Chapter.Circle?0:1;SpawnGuide(kind);
        }
    }
    private void LateUpdate()
    {
        if(!Guided||stage==null||overlay==null)return;
        if(Completing&&Chapter!=CursorDashTutorialOverlay.Chapter.Ready)Chapter=CursorDashTutorialOverlay.Chapter.Ready;
        PresentGuideScale(Time.unscaledDeltaTime);ghost?.PresentHighlight(Time.unscaledDeltaTime);
        bool pressed=Input.touchCount>0||Input.GetMouseButton(0);
        float fade=guideCancelled?0:Resetting?1-(float)CursorDashGuideFlow.Smooth((ResetProgress-.7f)/.3f):1;
        overlay.Present(Chapter,MoveProgress,Flow.CircleWins,Flow.HexWins,pressed,stage.IsPlaying&&!stage.IsUserPaused,ghost,fade,Time.unscaledDeltaTime);
    }
    private void AdvanceMove()
    {
        var player=PlayerCharacterController.instance;if(player==null)return;
        Vector2 now=player.transform.position;moved+=Mathf.Min(Vector2.Distance(now,lastPlayer),.5f);lastPlayer=now;
        if(moved>=MoveGoal)Begin(CursorDashTutorialOverlay.Chapter.Circle);
    }
    private void Begin(CursorDashTutorialOverlay.Chapter chapter)
    {
        Chapter=chapter;chapterAge=0;nextSpawn=guideClock+PracticeGap;
        if(chapter==CursorDashTutorialOverlay.Chapter.Circle||chapter==CursorDashTutorialOverlay.Chapter.Hex)ShowGhost();
    }
    // The ghost demonstrates the current chapter's node continuously; practice nodes wait for its first example.
    private void ShowGhost()
    {
        int kind=Chapter==CursorDashTutorialOverlay.Chapter.Hex?1:0;
        if(ghost==null){ghost=new CursorDashGhostDemonstration(stage,this);ghost.Opacity=0;}
        ghost.Demonstrate(kind);ghost.WatchMoment=true;
        demoRunning=true;holdDone=false;demoEndAt=-1;killsAtDemo=kind==0?ghost.CircleKills:ghost.HexKills;
        if(overlay!=null)overlay.LessonDone=false;
    }
    private void AdvanceDemo()
    {
        int kind=Chapter==CursorDashTutorialOverlay.Chapter.Hex?1:0;
        if(!holdDone&&ghost.MomentDue){
            holdDone=true;holding=true;lessonPlaying=false;ghost.WatchMoment=false;TweenGuideScale(0,.2f);ghost.Highlight(true);
            lessonClock=0;lessonEndAt=-1;lessonNode=ghost.MomentNode;lessonExecution=lessonNode==null?0:lessonNode.ExecutionId;
            overlay?.ShowMoment(kind,ghost.MomentFocus,ghost.MomentRadius,PlayLesson);
        }
        bool killed=(kind==0?ghost.CircleKills:ghost.HexKills)>killsAtDemo;
        // A strike that was never explained (no clear freeze moment) does not count: wait for the next example.
        if(killed&&!holdDone){killsAtDemo=kind==0?ghost.CircleKills:ghost.HexKills;killed=false;}
        if(holding&&lessonPlaying){
            lessonClock+=Time.deltaTime;
            // The check completes once the strike has finished: the kill plus a short tail for the break.
            if(killed&&lessonEndAt<0)lessonEndAt=lessonClock+CursorDashGhostDemonstration.LessonTail;
            if(lessonEndAt>=0&&lessonClock>=lessonEndAt)FinishLesson();
            // If the example misses after all, end the lesson instead of leaving the check button with nothing to finish.
            else if(!killed&&(lessonNode==null||!lessonNode.gameObject.activeSelf||lessonNode.ExecutionId!=lessonExecution))FinishLesson();
        }
        if(demoEndAt<0&&killed){demoEndAt=guideClock+.9f;ghost.WatchMoment=false;}
        if(demoEndAt>=0&&guideClock>=demoEndAt){demoRunning=false;demoEndAt=-1;nextSpawn=guideClock+.4f;overlay?.YourTurn();}
    }
    /// <summary>The check was tapped: after its short feedback the strike plays in slow motion.</summary>
    public void PlayLesson()
    {
        if(!holding||lessonPlaying)return;lessonPlaying=true;TweenGuideScale(LessonSlow,.35f,.12f);
    }
    /// <summary>The strike has finished: the veil fades and the world eases back to speed.</summary>
    private void FinishLesson()
    {
        if(!holding)return;holding=false;lessonPlaying=false;ghost?.Highlight(false);overlay?.HideMoment();if(overlay!=null)overlay.LessonDone=true;
        TweenGuideScale(1,.6f);
    }
    public bool CanAccept(Node source,int kind)=>!Guided||!guideCancelled&&Flow.Current==CursorDashGuideFlow.Phase.Practicing&&source!=null&&source.Demonstration==null&&targets.TryGetValue(source,out var execution)&&source.ExecutionId==execution&&kind==(source is ArrowNode?1:0);
    public void Confirm(Node source,int kind)
    {
        if(!Guided||!CanAccept(source,kind))return;
        bool accepted=Flow.Accept(kind,source.GetInstanceID(),source.ExecutionId);
        if (accepted && !IsReplay) CursorDashSession.SaveChecklist(Flow.CircleWins, Flow.HexWins);
        TraceBeam(source,accepted?"practice credited":"practice already complete",source.transform.position);
        targets.Remove(source);if(targets.Count==0)nextSpawn=guideClock+PracticeGap;RefreshLastTarget();
    }
    private void RefreshLastTarget(){LastSpawned=null;foreach(var pair in targets)if(pair.Key!=null&&pair.Key.gameObject.activeSelf)LastSpawned=pair.Key;WaitingForAction=targets.Count>0;}
    private Node SpawnGuide(int kind)
    {
        if(stage==null||stage.IsDeath||!stage.IsPlaying||Resetting||Completing||guideCancelled||targets.Count>=1||kind<0||kind>1)return null;
        if(!TryPosition(kind,null,out var position))return null;
        var node=stage.NodeCreator.SpawnPreviewAt(kind,position);
        if(node!=null){targets[node]=node.ExecutionId;nextPracticeKind=1-kind;nextSpawn=float.PositiveInfinity;LastSpawned=node;WaitingForAction=true;TraceBeam(node,"practice spawn",position);}
        return node;
    }
    public bool TryPosition(int kind,CursorDashGhostDemonstration demonstration,out Vector2 result)
    {
        var camera=Camera.main;result=Vector2.zero;if(camera==null||stage==null||kind<0||kind>1)return false;
        var random=demonstration==null?practiceRandom:demoRandom;float radius=footprints[kind],gap=stage.Fever.Visuals==null?.28f:stage.Fever.Visuals.tutorialNodeGap;
        var player=PlayerCharacterController.instance;
        for(int attempt=0;attempt<48;attempt++){
            var p=(Vector2)camera.ViewportToWorldPoint(new Vector3(Mathf.Lerp(.13f,.87f,(float)random.NextDouble()),Mathf.Lerp(.18f,.86f,(float)random.NextDouble()),0));
            var low=camera.WorldToViewportPoint(p-Vector2.one*radius);var high=camera.WorldToViewportPoint(p+Vector2.one*radius);
            if(low.x<.08f||high.x>.92f||low.y<.12f||high.y>.88f)continue;
            float clearance=stage.Fever.Visuals==null?.85f:stage.Fever.Visuals.tutorialNexusClearance;
            // A hex needs room for its laser path to be read; relax to the normal clearance if the board is too small.
            if(kind==1&&attempt<32)clearance=Mathf.Max(clearance,1.9f);
            if(Vector2.Distance(p,stage.NexusPosition)<stage.NexusRadius+radius+clearance||stage.Fever.OverlapsHud(p,radius,camera)||stage.Fever.GuideView?.BlocksSpawn(p,radius,camera)==true)continue;
            if(player!=null&&Vector2.Distance(player.transform.position,p)<radius+.30f||ghost!=null&&Vector2.Distance(ghost.Head,p)<radius+.30f)continue;
            bool free=true;
            foreach(var other in stage.NodeCreator.TutorialPool){
                if(other==null||!other.gameObject.activeSelf)continue;
                if(!CursorDashGuideRules.Separated(p.x,p.y,radius,other.transform.position.x,other.transform.position.y,footprints[other is ArrowNode?1:0],gap)){free=false;break;}
            }
            if(!free)continue;result=p;return true;
        }
        return false;
    }
    public void TraceBeam(Node source,string action,Vector2 point)
    {
        if(!Guided)return;if(beamTrace.Count>=64)beamTrace.RemoveAt(0);
        beamTrace.Add($"{Time.time:F3} {source.GetInstanceID()}:{source.ExecutionId} {action} ({point.x:F2},{point.y:F2})");
    }
    private void AdvanceGuideReset()
    {
        if(stage.IsUserPaused)return;
        if(!resetStarted){resetStarted=true;Step=4;ghost?.Clear();stage.NodeCreator.StopNodes();targets.Clear();LastSpawned=null;WaitingForAction=false;PlayerCharacterAfterImage.instance?.ClearTrail();stage.Feedback.Clear();stage.SetSpaceState(StageManager.RoundState.TutorialReset);}
        Flow.AdvanceReset(Time.unscaledDeltaTime,false,ResetSeconds);
        if(ResetProgress>=.45f&&!dataReset){dataReset=true;stage.ResetTutorialData();}
        stage.Fever.DrawTutorialReset(ResetProgress,Time.unscaledDeltaTime);
        if(ResetProgress>=.57f&&!restoredRing){restoredRing=true;stage.Fever.StartRingPulse(800,.30f);}
        if(Flow.Current!=CursorDashGuideFlow.Phase.Done)return;
        if(!IsReplay)CursorDashSession.SetTutorialStatus("completed");
        CursorDashSession.ReplayTutorial=false;stage.Fever.GuideView?.ShowHint("",false);stage.FinishTutorial();guideCancelled=true;enabled=false;Destroy(this);
    }
    private void AdvanceGuideFinish()
    {
        if(stage.IsUserPaused)return;
        if(ghost!=null&&!ghost.Outro){ghost.BeginOutro();stage.NodeCreator.StopNodes();targets.Clear();LastSpawned=null;WaitingForAction=false;}
        var v=stage.Fever.Visuals;float settle=v==null?.35f:v.tutorialFinishSettle,fade=v==null?.4f:v.tutorialGhostFade;
        Flow.AdvanceFinish(Time.unscaledDeltaTime,false,stage.Feedback==null||!stage.Feedback.HasLiveFragments,settle,fade);
        if(ghost!=null)ghost.Opacity=Flow.Current==CursorDashGuideFlow.Phase.Settling?1:1-(float)CursorDashGuideFlow.Smooth(Flow.FinishAge/fade);
        if(Resetting)AdvanceGuideReset();
    }
    public double CircuitFront(double length)=>length*CursorDashGuideFlow.ResetCircuit(ResetProgress);
    public void Cancel(){holding=false;lessonPlaying=false;scaleTweening=false;ghost?.Highlight(false,true);stage?.SetGuideTimeScale(1);overlay?.HideMoment();guideCancelled=true;Flow?.Cancel();ghost?.Clear();targets.Clear();LastSpawned=null;WaitingForAction=false;stage?.Fever?.GuideView?.ShowHint("",false);overlay?.Dispose();overlay=null;}
    private void OnDisable(){if(guideInitialized)Cancel();}
    private void OnDestroy(){if(stage!=null)stage.SetGuideTimeScale(1);ghost?.Dispose();overlay?.Dispose();overlay=null;}
}
