using System;
using TMPro;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Presentation and input handoff inside the existing Cyberpunk scene. No second game manager/camera.</summary>
[DefaultExecutionOrder(60)]
public sealed class CursorDashSpaceFlow : MonoBehaviour
{
    private StageManager stage;private CursorDashVisualProfile profile;private CursorDashStartTimeline timeline;
    private GameObject canvasRoot,pauseButton;private RectTransform logoRect;private Image logo;private TextMeshProUGUI prompt,bestCaption;
    private CursorDashMainLogoView logoView;
    private CursorDashMainMenuView menuView;
    private CursorDashMenuEconomy economy;
    public bool ShopOpen => economy != null && economy.ShopOpen;
    /// <summary>The lobby keeps the cursor at the Nexus point and BEST above it.</summary>
    public bool HasLobby => economy != null;
    /// <summary>Signing out from settings: login returns over the lobby (no scene change).</summary>
    public void OpenLogin() => economy?.OpenLogin();
    /// <summary>World height where BEST's lower edge rests in the lobby.</summary>
    public bool LobbyBestBottomWorld(out float y)
    {
        y=0;var board=Camera.main;
        if(economy==null||board==null||!economy.LobbyBestBottomScreen(out Vector2 screen))return false;
        y=board.ScreenToWorldPoint(new Vector3(screen.x,screen.y,-board.transform.position.z)).y;return true;
    }
    /// <summary>Screen point at the middle of the BEST number (also where login's wordmark sits).</summary>
    public Vector2 BestScreenCenter
    {
        get
        {
            var board = Camera.main;
            if (board == null) return new Vector2(Screen.width * .5f, Screen.height * .7f);
            return BestScoreRenderer != null ? (Vector2)board.WorldToScreenPoint(BestScoreRenderer.bounds.center) : (Vector2)board.ViewportToScreenPoint(new Vector3(.5f, .7f, 0));
        }
    }
    public bool QuickStart => quick;
    private float launchScale = 1;
    private Vector2 launchOrigin;
    public void RequireFreshTap() { releaseToStart = true; releaseToAcknowledge = true; }
    private Vector2 direction=Vector2.up,endpoint;private float age,distance;
    private System.Numerics.BigInteger bestNumber;
    private bool quick,arcLaunch,ringStarted,cursorStarted,pauseWasActive,releaseToStart,newRecord;private string bestValue="0",roundValue="0";
    private float returnMove,returnHold,finalBreathAge;private bool releaseToAcknowledge;
    private bool revealingMain;
    private float revealAge;
    private System.Numerics.BigInteger revealStartScore;
    public float ReturnRevealProgress => revealingMain ? (float)CursorDashStartTimeline.Glide(revealAge / RecordRevealSeconds) : 0;
    /// <summary>Leaving the result for the lobby: the lobby already fades in while the score glides up to BEST.</summary>
    public bool RevealingLobby => IsReturning && revealingMain && economy != null;
    public bool AwaitingReturnClick=>IsReturning&&!revealingMain&&age>=returnMove+returnHold;
    public string RoundText=>roundValue;
    private readonly List<RaycastResult> uiHits=new List<RaycastResult>();private EventSystem pointerSystem;private PointerEventData pointerData;
    public MeshRenderer BestScoreRenderer=>stage.Fever.BackgroundScoreRenderer; // Same numeric text, never a second renderer.
    public float BestMaskWeight=>0;
    public float CurrentScoreAlpha=>1;
    public float LastStartSeconds {get;private set;}
    public bool IsMenu=>stage!=null&&stage.State==StageManager.RoundState.Main;
    public bool IsStarting=>stage!=null&&stage.State==StageManager.RoundState.Starting;
    public bool IsReturning=>stage!=null&&stage.State==StageManager.RoundState.Returning;
    public bool AtmosphereActive=>IsMenu||IsStarting||IsReturning;
    public string BestText=>bestValue;
    public bool UsesBestProjection=>IsMenu||IsReturning||IsStarting&&!quick;
    public float ScoreTravel=>IsMenu?0:IsReturning?1-(float)CursorDashStartTimeline.Cubic(age/returnMove):IsStarting&&!quick?(float)timeline.ScoreTravel:1;
    public float ScoreTintTravel=>IsStarting&&!quick?(float)timeline.ScoreTintProgress:ScoreTravel;
    public float ScoreOpacityTravel=>IsStarting&&!quick?(float)timeline.ScoreOpacityProgress:ScoreTravel;
    public bool ShowingFinal=>IsReturning&&!revealingMain;
    public float FinalScoreScale
    {
        get
        {
            if (!IsReturning || !CursorDashTuning.Toggle("fx.enabled", true)) return 1;
            double breath = FeverFlowMath.FinalScoreBreath(finalBreathAge, profile == null ? .025 : profile.spaceFinalScoreBreath,
                profile == null ? 2.4 : profile.spaceFinalScoreBreathSeconds, 1 - ReturnRevealProgress);
            return (float)breath;
        }
    }
    public string DisplayedPoints
    {
        get
        {
            if (IsMenu) return bestValue;
            if (ShowingFinal) return roundValue;
            if (IsReturning) return CursorDashScoreCountdown.Blend(revealStartScore, bestNumber, ReturnRevealProgress).ToString(System.Globalization.CultureInfo.InvariantCulture);
            if (IsStarting && !quick && TutorialEntry) return bestValue; // The tutorial has no score: BEST only fades.
            if (IsStarting && !quick)
                return CursorDashScoreCountdown.At(bestNumber, timeline.ScoreCountProgress).ToString(System.Globalization.CultureInfo.InvariantCulture);
            return stage.Fever.Model.PointsText;
        }
    }
    public float ScoreFontRelease=>IsStarting?(float)CursorDashStartTimeline.Smooth((StartProgress-.35)/.35):IsMenu?0:1;
    /// <summary>Starting the tutorial: the same lobby launch as a normal round, but no score countdown (BEST only fades).</summary>
    public bool TutorialEntry=>CursorDashSession.CurrentMode==CursorDashSession.Mode.Tutorial;
    // Quick starts (restart, direct launch) form the Nexus in 0.24 s as before; the cursor then takes the same curved
    // glide as the lobby launch, from the Nexus centre at playable size.
    private const float QuickLead=.06f,QuickGlide=.85f;
    public float StartProgress=>quick?Mathf.Clamp01(age/(QuickLead+QuickGlide)):(float)(timeline?.Progress??0);
    public void Initialize(StageManager owner)
    {
        stage=owner;profile=stage.Fever.Visuals;logoView=stage.MainLogoView;menuView=stage.MainMenuView;CreateMenu();
        if(menuView!=null){
            pauseButton=menuView.PauseButton;menuView.BindResultReward(stage.WatchResultAd);
            economy=menuView.gameObject.AddComponent<CursorDashMenuEconomy>();
            economy.Initialize(this,menuView,menuView.PurchaseTestMode);
        }
        else {var hud=GameObject.Find("RemakeHUD");pauseButton=hud==null?null:hud.transform.Find("PauseButton")?.gameObject;}
        if(pauseButton!=null)pauseWasActive=pauseButton.activeSelf;
        bool launch=CursorDashSession.IsPractice||CursorDashSession.EnterGameOnLoad;CursorDashSession.EnterGameOnLoad=false;
        if(launch)Begin(true,Vector2.up);else Home();
    }
    private void CreateMenu()
    {
        if(menuView!=null){menuView.PrepareRendering();canvasRoot=menuView.gameObject;return;}
        canvasRoot=new GameObject("Shared-space main UI",typeof(RectTransform)){hideFlags=HideFlags.DontSave};
        var canvas=canvasRoot.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=25;
        var scaler=canvasRoot.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1080,1920);scaler.matchWidthOrHeight=.5f;
        // Legacy scenes without the explicit view retain their original profile-driven logo.
        // Cyberpunk's scene/prefab placement and Image are the authoritative defaults.
        if(logoView==null){
            var image=new GameObject("Existing title logo",typeof(RectTransform)){hideFlags=HideFlags.DontSave};image.transform.SetParent(canvasRoot.transform,false);
            logo=image.AddComponent<Image>();logo.sprite=profile==null?null:profile.mainLogo;logo.preserveAspect=true;logo.raycastTarget=false;
            logoRect=image.GetComponent<RectTransform>();logoRect.anchorMin=logoRect.anchorMax=new Vector2(.5f,.79f);logoRect.pivot=Vector2.one*.5f;
            float height=logo.sprite==null?240:780*logo.sprite.rect.height/Mathf.Max(1,logo.sprite.rect.width);logoRect.sizeDelta=new Vector2(780,height);
        }
        var hint=new GameObject("Start prompt",typeof(RectTransform)){hideFlags=HideFlags.DontSave};hint.transform.SetParent(canvasRoot.transform,false);
        prompt=hint.AddComponent<TextMeshProUGUI>();prompt.font=CursorDashUiKit.RegionalFont(CursorDashTuning.MenuLanguage)??CursorDashTypography.Medium;prompt.fontSize=38;prompt.text=CursorDashUiKit.T("클릭해서 게임 시작","Click to start","クリックでスタート","点击开始游戏");prompt.alignment=TextAlignmentOptions.Center;prompt.raycastTarget=false;
        prompt.rectTransform.anchorMin=prompt.rectTransform.anchorMax=new Vector2(.5f,.20f);prompt.rectTransform.sizeDelta=new Vector2(1000,90);
        var caption=new GameObject("BEST caption",typeof(RectTransform)){hideFlags=HideFlags.DontSave};caption.transform.SetParent(canvasRoot.transform,false);
        bestCaption=caption.AddComponent<TextMeshProUGUI>();bestCaption.font=CursorDashTypography.Medium;bestCaption.fontSize=27;bestCaption.text="BEST";bestCaption.alignment=TextAlignmentOptions.Center;bestCaption.raycastTarget=false;
        bestCaption.rectTransform.sizeDelta=new Vector2(600,55);
    }
    public void Home()
    {
        stage.Ads?.LeaveResult();
        revealingMain=false;revealAge=0;timeline=null;age=0;releaseToAcknowledge=true;quick=ringStarted=false;releaseToStart=true;newRecord=false;CursorDashSession.EnterGameOnLoad=false;CursorDashSession.CurrentMode=CursorDashSession.Mode.Normal;CursorDashSession.ReplayTutorial=false;
        stage.PrepareSpace();stage.SetSpaceState(StageManager.RoundState.Main);stage.Fever.Circuits?.ResetSpace();
        RefreshBest();
        SetMenuVisible(true);SetLogoPose(0,1);
        SetHud(false);SetNexus(0,0);SetCursor(false,stage.NexusPosition);GameManager.instance.CurrentSceneType=GameManager.SceneType.NotInGame;
    }
    public void RefreshBest()
    {
        if (!IsMenu && !IsReturning) return;
        var map = GameManager.instance?.MapInformation;
        if (map == null) return;
        var best = CursorDashPointsRecord.ReadForPlayer(map.mapName);
        bestNumber = best.GetValueOrDefault();
        bestValue = best?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "—";
        if (newRecord && bestNumber > CursorDashPointsRecord.Parse(roundValue)) newRecord = false;
    }
    public bool Begin(bool fast,Vector2 launchDirection)
    {
        if(IsStarting)return false;
        stage.Ads?.BeginRound();
        CursorDashSession.EnterGameOnLoad=false;stage.PrepareSpace();stage.SetSpaceState(StageManager.RoundState.Starting);quick=fast;age=0;ringStarted=cursorStarted=false;
        CursorDashAudio.Play(SoundCue.Start);
        bool lobbyLaunch=HasLobby&&!fast;arcLaunch=lobbyLaunch||fast;
        // From the lobby the cursor leaves first and the Nexus forms where it stood.
        double nexusAt=lobbyLaunch?.30:profile==null?.42:profile.spaceNexusAt;
        // From the lobby the launch ends the moment the cursor arrives: no idle wait before control.
        double seconds=(profile==null?1.35:profile.spaceStartSeconds)*(lobbyLaunch?LobbyPace:1);
        timeline=new CursorDashStartTimeline(seconds,profile==null?.28:profile.spaceRetreatEnd,profile==null?.82:profile.spaceRebuildEnd,nexusAt,profile==null?.64:profile.spaceCursorAt,profile==null?.10:profile.spaceRingLead,profile==null?.045:profile.spaceBodyOvershoot,profile==null?.18:profile.spaceCursorAcceleration,profile==null?.55:profile.spaceScoreOpacityEnd);
        direction=lobbyLaunch||fast?LobbyHeading:launchDirection.sqrMagnitude>.001f?launchDirection.normalized:Vector2.up;
        launchScale=lobbyLaunch?LobbyCursorScale():1;
        launchOrigin=stage.NexusPosition+(lobbyLaunch?LobbyCursorDrift():Vector2.zero);
        distance=profile==null?.95f:Mathf.Clamp(profile.spaceCursorDistance,.2f,1.5f);
        var camera=Camera.main;float margin=CursorDashTuning.Number("player.margin",.08f);
        Vector2 lo=camera.ViewportToWorldPoint(new Vector3(margin,margin,0)),hi=camera.ViewportToWorldPoint(new Vector3(1-margin,1-margin,0));
        endpoint=PlayerCharacterController.ClampPosition(stage.NexusPosition+direction*distance,lo,hi);
        if(arcLaunch){
            // The cursor shoots off along its heading and glides to a stop, turning steadily toward its side.
            PlanLobbyArc(lo,hi);
            endpoint=arcPoints[ArcSamples];
        }
        SetMenuVisible(!fast);SetHud(false);SetNexus(0,0);
        // The playable cursor takes over the lobby cursor in place, at the same size and heading.
        if(lobbyLaunch)SetCursor(true,launchOrigin,launchScale);else SetCursor(false,stage.NexusPosition);
        GameManager.instance.CurrentSceneType=GameManager.SceneType.NotInGame;return true;
    }
    private const float LobbyPace=.74f,LobbyLaunchFrom=.04f,LobbyRevealPace=1.65f;
    // Lobby launch: one continuous sweep up to the moment of control. The cursor keeps a steady pace (it only eases off
    // to about a third in the last part) and turns from its very first step, the turn easing out as it arrives.
    private const float ArcLength=2.0f,ArcTurn=95f,ArcEndSpeed=.35f;
    private const int ArcSamples=64;
    private readonly Vector2[] arcPoints=new Vector2[ArcSamples+1];
    private readonly float[] arcHeadings=new float[ArcSamples+1],arcCovered=new float[ArcSamples+1];
    private void PlanLobbyArc(Vector2 lo,Vector2 hi)
    {
        float start=Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg,turn=direction.x<0?ArcTurn:-ArcTurn;
        // Integrate at a fine step, keep 65 samples (position, heading, share of the path covered).
        const int steps=ArcSamples*8;float total=0;
        for(int i=0;i<steps;i++)total+=ArcSpeed((i+.5f)/steps);
        Vector2 at=launchOrigin;float covered=0;arcPoints[0]=at;arcHeadings[0]=start;arcCovered[0]=0;
        for(int i=0;i<steps;i++)
        {
            float t=(i+.5f)/steps,speed=ArcSpeed(t)/total;
            float heading=(start+turn*ArcTurned(t))*Mathf.Deg2Rad;
            at+=new Vector2(Mathf.Cos(heading),Mathf.Sin(heading))*speed*ArcLength;covered+=speed;
            if((i+1)%8==0){int k=(i+1)/8;float end=(float)(i+1)/steps;arcPoints[k]=at;arcHeadings[k]=start+turn*ArcTurned(end);arcCovered[k]=covered;}
        }
        // A narrow screen shrinks the glide around its start instead of clipping it at the edge.
        float fit=1;
        for(int k=1;k<=ArcSamples;k++)
        {
            Vector2 d=arcPoints[k]-launchOrigin;
            if(d.x>0)fit=Mathf.Min(fit,(hi.x-launchOrigin.x)/d.x);else if(d.x<0)fit=Mathf.Min(fit,(lo.x-launchOrigin.x)/d.x);
            if(d.y>0)fit=Mathf.Min(fit,(hi.y-launchOrigin.y)/d.y);else if(d.y<0)fit=Mathf.Min(fit,(lo.y-launchOrigin.y)/d.y);
        }
        fit=Mathf.Clamp01(fit);
        for(int k=1;k<=ArcSamples;k++)arcPoints[k]=launchOrigin+(arcPoints[k]-launchOrigin)*fit;
    }
    // A brief pick-up (no instant jump to full speed), steady travel, and a gentle ease-off over the last 40%.
    private static float ArcSpeed(float t)=>Mathf.SmoothStep(0,1,t/.06f)*(1-(1-ArcEndSpeed)*Mathf.SmoothStep(0,1,(t-.6f)/.4f));
    // Share of the turn done at time t: turning fastest as it leaves, finishing softly.
    private static float ArcTurned(float t)=>1-Mathf.Pow(1-Mathf.Clamp01(t),1.7f);
    private void SampleLobbyArc(float t,out Vector2 point,out float heading,out float covered)
    {
        float f=Mathf.Clamp01(t)*ArcSamples;int k=Mathf.Min(ArcSamples-1,(int)f);float w=f-k;
        point=Vector2.LerpUnclamped(arcPoints[k],arcPoints[k+1],w);heading=Mathf.Lerp(arcHeadings[k],arcHeadings[k+1],w);covered=Mathf.Lerp(arcCovered[k],arcCovered[k+1],w);
    }
    private Vector2 LobbyHeading
    {
        get{float tilt=(economy==null?-25f:economy.ShowcaseTiltDegrees)*Mathf.Deg2Rad;return new Vector2(-Mathf.Sin(tilt),Mathf.Cos(tilt));}
    }
    /// <summary>The lobby's lift above the Nexus point in world units (BEST rises with the cursor).</summary>
    public float LobbyLiftWorld
    {
        get{var board=Camera.main;return board==null||!board.orthographic||economy==null||Screen.height<=0?0:economy.LobbyLiftPixels*(2*board.orthographicSize/Screen.height);}
    }
    private Vector2 LobbyCursorDrift()
    {
        var board=Camera.main;
        if(board==null||!board.orthographic||economy==null||Screen.height<=0)return Vector2.zero;
        return economy.ShowcaseDriftPixels*(2*board.orthographicSize/Screen.height);
    }
    private float LobbyCursorScale()
    {
        var player=PlayerCharacterController.instance;var board=Camera.main;
        if(player==null||board==null||!board.orthographic||economy==null||Screen.height<=0)return 1;
        float playPixels=player.PlayArtworkHeight*Screen.height/Mathf.Max(.001f,2*board.orthographicSize);
        return Mathf.Clamp(economy.ShowcasePixels/Mathf.Max(1,playPixels),1,12);
    }
    private void Update()
    {
        if((!IsMenu&&!AwaitingReturnClick)||CursorDashRuntimeUI.InputBlocked)return;
        if(AwaitingReturnClick&&releaseToAcknowledge){if(!Input.GetMouseButton(0)&&Input.touchCount==0)releaseToAcknowledge=false;return;}
        if(IsMenu&&releaseToStart){if(!Input.GetMouseButton(0)&&Input.touchCount==0)releaseToStart=false;return;}
        bool pressed=Input.GetMouseButtonDown(0);Vector2 screen=Input.mousePosition;
        if(Input.touchCount>0){var touch=Input.GetTouch(0);pressed=touch.phase==TouchPhase.Began;screen=touch.position;}
        if(!pressed||CursorDashRuntimeUI.IsScreenPointBlocked(screen))return;
        if(AwaitingReturnClick)RequestReturnContinue(screen);
        // The band around the lobby cursor browses (swipe); the rest of the screen starts the round.
        else if(economy==null||OverControl(screen)||!economy.ClaimsPress(screen))RequestStart(screen);
    }
    private bool OverControl(Vector2 screen)
    {
        var current=EventSystem.current;if(current==null)return false;
        if(pointerData==null||pointerSystem!=current){pointerSystem=current;pointerData=new PointerEventData(current);}
        pointerData.position=screen;uiHits.Clear();current.RaycastAll(pointerData,uiHits);
        // Match the existing stick's ownership rule: background Images are not interactive controls.
        foreach(var hit in uiHits)if(hit.gameObject.GetComponentInParent<Selectable>()!=null)return true;
        return false;
    }
    public bool RequestReturnContinue(Vector2 screen)
    {
        if(!AwaitingReturnClick||releaseToAcknowledge||CursorDashRuntimeUI.IsScreenPointBlocked(screen)||
            (menuView!=null && menuView.HitsResultReward(screen))||(economy!=null&&economy.HitsReward(screen))||OverControl(screen))return false;
        revealStartScore = CursorDashPointsRecord.Parse(roundValue);
        revealingMain = true;
        economy?.CollectAward();
        menuView?.PresentResultReward(false, 0);
        return true;
    }
    public bool RequestStart(Vector2 screen)
    {
        if (economy != null && !economy.AllowsStart) return false;
        if(!IsMenu||releaseToStart||CursorDashGuestSession.Instance?.SigningIn==true||CursorDashRuntimeUI.InputBlocked||CursorDashRuntimeUI.IsScreenPointBlocked(screen)||OverControl(screen))return false;
        CursorDashSession.CurrentMode=CursorDashSession.FirstGuideNeeded?CursorDashSession.Mode.Tutorial:CursorDashSession.Mode.Normal;CursorDashTuning.EnableDev(false);
        // From the lobby the cursor launches along its own heading; elsewhere toward the tap.
        Vector2 aim=HasLobby?LobbyHeading:(Vector2)Camera.main.ScreenToWorldPoint(screen)-stage.NexusPosition;
        if (CursorDashSession.IsPractice || stage.Ads == null) return Begin(false,aim);
        stage.StartAfterInterstitial(() => Begin(false,aim));
        return true;
    }
    public void Restart()
    {
        if(stage.AdInputBlocked)return;
        if(IsMenu){RequestStart(new Vector2(Screen.width*.5f,Screen.height*.5f));return;}
        if(IsStarting&&quick)return;
        if(stage.IsDeath && stage.Ads != null) stage.StartAfterInterstitial(LaunchSelectedMode);
        else LaunchSelectedMode();
    }
    // Explicit existing tool commands retain their selected mode, including from Main before first guide.
    public void LaunchSelectedMode()
    {
        // Replaying the tutorial from Settings (over the lobby) enters exactly like the first time: from the lobby cursor.
        bool fromLobby=TutorialEntry&&HasLobby&&IsMenu;
        timeline=null;stage.SetSpaceState(StageManager.RoundState.Ended);
        if(fromLobby)Begin(false,LobbyHeading);else Begin(true,Vector2.up);
    }
    public void Advance(float delta)
    {
        if(IsReturning){AdvanceReturn(delta);return;}
        if(!IsStarting)return;
        if(CursorDashRuntimeUI.InputBlocked){Home();return;}
        age+=Mathf.Max(0,delta);timeline.Advance(delta);float progress=StartProgress;
        float formed=quick?Mathf.Clamp01(age/.24f):0;
        float ring=quick?Mathf.SmoothStep(0,1,formed/.20f):(float)timeline.Ring;
        float nexus=quick?(float)CursorDashStartTimeline.Body((formed-.12f)/.58f,.045):(float)timeline.Nexus;
        bool lobbyLaunch=HasLobby&&!quick;
        // The glide itself carries the easing (fast start, soft stop), so time runs straight through it.
        float cursor=quick?Mathf.Clamp01((age-QuickLead)/QuickGlide):lobbyLaunch?Mathf.Clamp01((progress-LobbyLaunchFrom)/(1-LobbyLaunchFrom)):(float)timeline.Cursor;
        Vector2 glidePoint=Vector2.zero;float glideHeading=0,glideCovered=0;
        if(arcLaunch&&cursor>0)SampleLobbyArc(cursor,out glidePoint,out glideHeading,out glideCovered);
        SetNexus(nexus,ring);
        if(ring>0&&!ringStarted){ringStarted=true;stage.Fever.StartRingPulse(profile==null?780:profile.spaceRingBoost,profile==null?.30f:profile.spaceRingDecay);}
        // Lobby launch: the large cursor shoots forward and shrinks to its playable size on the way.
        float size=lobbyLaunch?Mathf.Lerp(launchScale,1,(float)CursorDashStartTimeline.Smooth((cursor>0?glideCovered:0)*1.15)):1;
        if(cursor>0){
            Vector2 origin=arcLaunch?launchOrigin:stage.NexusPosition;
            if(!cursorStarted){cursorStarted=true;SetCursor(true,origin,size);PlayerCharacterAfterImage.instance?.DrawEntryPoint();}
            if(arcLaunch){
                // The head follows the glide's own heading, which keeps turning smoothly until the cursor rests.
                float radians=glideHeading*Mathf.Deg2Rad;direction=new Vector2(Mathf.Cos(radians),Mathf.Sin(radians));
                SetCursor(true,glidePoint,size);
            }
            else SetCursor(true,Vector2.LerpUnclamped(origin,endpoint,cursor),size);
            PlayerCharacterAfterImage.instance?.DrawEntryPoint();
        }
        else if(lobbyLaunch)SetCursor(true,launchOrigin,launchScale);
        if(!quick){
            SetLogoPose((float)timeline.LogoTravel,(float)timeline.LogoAlpha);
            SetPromptAlpha((float)timeline.PromptAlpha);
        }
        bool released=!Input.GetMouseButton(0)&&Input.touchCount==0;
        // From the lobby a finger already down at the handoff steers at once instead of waiting for a lift and a second press.
        if(progress>=1&&(released||arcLaunch)){
            LastStartSeconds=age;timeline=null;SetMenuVisible(false);
            SetNexus(1,1);SetCursor(true,endpoint);PlayerCharacterAfterImage.instance?.FinishEntry();SetHud(true);stage.BeginSpaceGameplay();
            if(!released)stage.AdoptHeldPointer();
        }
    }
    public void ReturnFromRound(string finalPoints,bool record)
    {
        revealingMain=false;revealAge=0;timeline=null;age=0;releaseToAcknowledge=true;quick=false;newRecord=record;roundValue=finalPoints;
        finalBreathAge=0;returnMove=profile==null?.70f:Mathf.Clamp(profile.spaceReturnMove,.3f,1.2f);
        returnHold=profile==null?.80f:Mathf.Clamp(profile.spaceReturnHold,.25f,2);
        stage.SetSpaceState(StageManager.RoundState.Returning);SetHud(false);SetCursor(false,stage.NexusPosition);SetNexus(0,0);
        if(record)CursorDashAudio.Play(SoundCue.Achieve);
        stage.Fever.Circuits?.ResetSpace();
        RefreshBest();
        SetMenuVisible(true);SetLogoPose(1,0);SetPromptAlpha(0);
        GameManager.instance.CurrentSceneType=GameManager.SceneType.NotInGame;
    }
    private void AdvanceReturn(float delta)
    {
        if(CursorDashRuntimeUI.InputBlocked)return;
        age=Mathf.Min(returnMove+returnHold,age+Mathf.Max(0,delta));
        if(AwaitingReturnClick)finalBreathAge+=Mathf.Max(0,delta);
        if (!revealingMain) return;
        revealAge += Mathf.Max(0, delta);
        float progress = ReturnRevealProgress;
        SetLogoPose(1 - progress, progress);
        SetPromptAlpha(progress * .7f);
        if (revealAge >= RecordRevealSeconds)
        {
            bool record = newRecord;
            Home();
            newRecord = record;
        }
    }
    // The lobby's BEST sits farther from the result, so its glide takes a little longer.
    private float RecordRevealSeconds=>(profile==null?.45f:Mathf.Clamp(profile.spaceReturnReveal,.2f,1))*(economy!=null?LobbyRevealPace:1);
    public double CircuitFront(double length)
    {
        if(IsReturning)return length*CursorDashStartTimeline.Smooth((age-.15)/Math.Max(.3,returnMove+returnHold-.15));
        if(!IsStarting||quick||timeline==null)return length;
        return timeline.Progress<=timeline.RetreatEnd?length*(1-timeline.Retreat):length*timeline.Rebuild;
    }
    private void LateUpdate()
    {
        if (menuView != null)
        {
            economy?.Present(IsMenu||RevealingLobby, AwaitingReturnClick && !CursorDashRuntimeUI.InputBlocked, stage);
            // With the lobby the ad offer is the highlighted ×2 beside the award, not the authored text button.
            bool rewardReady = economy == null && AwaitingReturnClick && !CursorDashRuntimeUI.InputBlocked && stage.CanWatchResultAd;
            menuView.PresentResultReward(rewardReady, stage.Ads?.RewardMultiplier ?? 2);
        }
        if(logoView==null&&logo==null)return;
        if(IsMenu){
            float pulse=.48f+.42f*(.5f+.5f*Mathf.Sin(Time.unscaledTime*2.7f));
            SetLogoPose(0,1);SetPromptAlpha(economy==null?pulse:(!economy.ShowsStartPrompt?0:!economy.AllowsStart?.8f:pulse)*economy.ChromeAlpha);
        }
        if(IsMenu||IsReturning||IsStarting&&!quick){
            var canvas=canvasRoot.GetComponent<RectTransform>();
            if(logoView==null){
                float width=Mathf.Min(profile==null?840:profile.spaceLogoWidth,canvas.rect.width*.86f);
                logoRect.sizeDelta=new Vector2(width,logo.sprite==null?240:width*logo.sprite.rect.height/Mathf.Max(1,logo.sprite.rect.width));
                logoRect.anchorMin=logoRect.anchorMax=new Vector2(.5f,profile==null?.79f:profile.spaceLogoY);
            }
            var boardCamera = Camera.main;
            Vector2 point=boardCamera.ViewportToScreenPoint(new Vector3(.5f,.5f,0));
            if(BestScoreRenderer!=null)
            {
                var bounds=BestScoreRenderer.bounds;
                point.y=Mathf.Max(point.y,boardCamera.WorldToScreenPoint(bounds.max).y+(menuView==null?22:menuView.CaptionScoreGap));
                if (menuView != null && AwaitingReturnClick)
                {
                    var bottom = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
                    Vector2 rewardTop = boardCamera.WorldToScreenPoint(bottom);
                    if (economy != null) economy.PlaceAward(rewardTop, boardCamera.WorldToScreenPoint(bounds.center));
                    else menuView.PlaceResultReward(rewardTop, Screen.safeArea);
                }
            }
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas,point,null,out Vector2 local);
            float recordPulse=IsReturning&&revealingMain&&newRecord?Mathf.Sin(Mathf.Clamp01(revealAge/RecordRevealSeconds)*Mathf.PI):0;
            float alpha=IsMenu||IsReturning? .75f: .75f*(1-(float)CursorDashStartTimeline.Smooth(timeline.Progress/.30));
            if (economy != null)
            {
                if (IsMenu) alpha = CursorDashUiKit.ReadableAlpha;
                else if (IsReturning) alpha = Mathf.Lerp(.75f, CursorDashUiKit.ReadableAlpha, ReturnRevealProgress);
                else alpha *= CursorDashUiKit.ReadableAlpha / .75f;
            }
            alpha*=CursorDashGlitch.BestShown;
            if(menuView!=null)menuView.PresentCaption(local,ShowingFinal,stage.RecordEligible,newRecord,recordPulse,alpha);
            else{
                bestCaption.rectTransform.anchoredPosition=local;
                var regional=ShowingFinal?CursorDashUiKit.RegionalFont(CursorDashTuning.MenuLanguage):null;bestCaption.font=regional!=null?regional:CursorDashTypography.Medium;
                bestCaption.text=ShowingFinal?(stage.RecordEligible?CursorDashUiKit.T("이번 점수","This run","今回のスコア","本局得分"):CursorDashUiKit.T("이번 점수 / 기록 제외","This run / not recorded","今回のスコア / 記録対象外","本局得分 / 不计入纪录")):newRecord?"NEW BEST":"BEST";
                bestCaption.rectTransform.localScale=Vector3.one*(1+.10f*recordPulse);
                bestCaption.color=new Color(1,1,1,alpha);
            }
        }
    }
    private void SetMenuVisible(bool value)
    {
        if(menuView!=null)
        {
            menuView.PresentResultReward(false, 0);
            menuView.SetVisible(value);
            menuView.PresentGuest(value && IsMenu && economy == null);
        }
        else canvasRoot.SetActive(value);
        if(logoView!=null)logoView.SetVisible(value && economy == null);
    }
    private void SetPromptAlpha(float alpha){if(menuView!=null)menuView.PresentPrompt(alpha);else prompt.color=new Color(.85f,.92f,1,alpha);}
    private void SetLogoPose(float travel,float alpha){if(logoView!=null)logoView.Present(travel,alpha);else if(logo!=null){logoRect.anchoredPosition=new Vector2(travel*150,0);logo.color=new Color(1,1,1,alpha);}}
    private void SetHud(bool value){if(pauseButton!=null)pauseButton.SetActive(value&&pauseWasActive);}
    private void SetNexus(float body,float ring){var view=stage.NexusPresentation;if(view==null)return;view.FinaleScale=1;view.FinaleAlpha=1;view.EntryBodyScale=Mathf.Max(.0001f,body);view.EntryBodyAlpha=body>0?1:0;view.EntryRingScale=.85f+.15f*ring;view.EntryRingAlpha=ring;}
    private void SetCursor(bool visible,Vector2 point,float size=1)=>PlayerCharacterController.instance?.PresentEntry(visible,point,direction,size);
    private void OnDestroy(){if(pauseButton!=null)pauseButton.SetActive(pauseWasActive);if(menuView!=null)menuView.SetVisible(false);else if(canvasRoot!=null)Destroy(canvasRoot);}
}
