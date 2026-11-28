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
    private Vector2 direction=Vector2.up,endpoint;private float age,distance;
    private System.Numerics.BigInteger bestNumber;
    private bool quick,ringStarted,cursorStarted,pauseWasActive,releaseToStart,newRecord;private string bestValue="0",roundValue="0";
    private float returnMove,returnHold,finalBreathAge;private bool releaseToAcknowledge;
    private readonly CursorDashResultScore rewardScore = new CursorDashResultScore();
    private bool revealingMain;
    private float revealAge;
    private System.Numerics.BigInteger revealStartScore;
    public float ReturnRevealProgress => revealingMain ? (float)CursorDashStartTimeline.Smooth(revealAge / RecordRevealSeconds) : 0;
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
            if (revealingMain) return (float)breath;
            double cap = profile == null ? 1.22 : profile.backgroundScoreScaleCap;
            double scale = rewardScore.Scale(profile == null ? .22 : profile.backgroundScoreReaction, cap);
            return (float)(scale == 1 ? breath : Math.Min(cap, breath * scale));
        }
    }
    public string DisplayedPoints
    {
        get
        {
            if (IsMenu) return bestValue;
            if (ShowingFinal) return rewardScore.Counting ? rewardScore.Value.ToString(System.Globalization.CultureInfo.InvariantCulture) : roundValue;
            if (IsReturning) return CursorDashScoreCountdown.Blend(revealStartScore, bestNumber, ReturnRevealProgress).ToString(System.Globalization.CultureInfo.InvariantCulture);
            if (IsStarting && !quick)
                return CursorDashScoreCountdown.At(bestNumber, timeline.ScoreCountProgress).ToString(System.Globalization.CultureInfo.InvariantCulture);
            return stage.Fever.Model.PointsText;
        }
    }
    public float ScoreFontRelease=>IsStarting?(float)CursorDashStartTimeline.Smooth((StartProgress-.35)/.35):IsMenu?0:1;
    public float StartProgress=>quick?Mathf.Clamp01(age/.24f):(float)(timeline?.Progress??0);
    public void Initialize(StageManager owner)
    {
        stage=owner;profile=stage.Fever.Visuals;logoView=stage.MainLogoView;menuView=stage.MainMenuView;CreateMenu();
        if(menuView!=null){pauseButton=menuView.PauseButton;menuView.BindResultReward(stage.WatchResultAd);}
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
        prompt=hint.AddComponent<TextMeshProUGUI>();prompt.font=CursorDashTypography.Medium;prompt.fontSize=38;prompt.text="클릭해서 게임 시작";prompt.alignment=TextAlignmentOptions.Center;prompt.raycastTarget=false;
        prompt.rectTransform.anchorMin=prompt.rectTransform.anchorMax=new Vector2(.5f,.20f);prompt.rectTransform.sizeDelta=new Vector2(1000,90);
        var caption=new GameObject("BEST caption",typeof(RectTransform)){hideFlags=HideFlags.DontSave};caption.transform.SetParent(canvasRoot.transform,false);
        bestCaption=caption.AddComponent<TextMeshProUGUI>();bestCaption.font=CursorDashTypography.Medium;bestCaption.fontSize=27;bestCaption.text="BEST";bestCaption.alignment=TextAlignmentOptions.Center;bestCaption.raycastTarget=false;
        bestCaption.rectTransform.sizeDelta=new Vector2(600,55);
    }
    public void Home()
    {
        stage.Ads?.LeaveResult();
        rewardScore.Clear();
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
        rewardScore.Clear();
        CursorDashSession.EnterGameOnLoad=false;stage.PrepareSpace();stage.SetSpaceState(StageManager.RoundState.Starting);quick=fast;age=0;ringStarted=cursorStarted=false;
        timeline=new CursorDashStartTimeline(profile==null?1.35:profile.spaceStartSeconds,profile==null?.28:profile.spaceRetreatEnd,profile==null?.82:profile.spaceRebuildEnd,profile==null?.42:profile.spaceNexusAt,profile==null?.64:profile.spaceCursorAt,profile==null?.10:profile.spaceRingLead,profile==null?.045:profile.spaceBodyOvershoot,profile==null?.18:profile.spaceCursorAcceleration,profile==null?.55:profile.spaceScoreOpacityEnd);
        direction=launchDirection.sqrMagnitude>.001f?launchDirection.normalized:Vector2.up;
        distance=profile==null?.95f:Mathf.Clamp(profile.spaceCursorDistance,.2f,1.5f);
        var camera=Camera.main;float margin=CursorDashTuning.Number("player.margin",.08f);
        Vector2 lo=camera.ViewportToWorldPoint(new Vector3(margin,margin,0)),hi=camera.ViewportToWorldPoint(new Vector3(1-margin,1-margin,0));
        endpoint=PlayerCharacterController.ClampPosition(stage.NexusPosition+direction*distance,lo,hi);
        SetMenuVisible(!fast);SetHud(false);SetNexus(0,0);SetCursor(false,stage.NexusPosition);
        GameManager.instance.CurrentSceneType=GameManager.SceneType.NotInGame;return true;
    }
    private void Update()
    {
        if((!IsMenu&&!AwaitingReturnClick)||CursorDashRuntimeUI.InputBlocked)return;
        if(AwaitingReturnClick&&releaseToAcknowledge){if(!Input.GetMouseButton(0)&&Input.touchCount==0)releaseToAcknowledge=false;return;}
        if(IsMenu&&releaseToStart){if(!Input.GetMouseButton(0)&&Input.touchCount==0)releaseToStart=false;return;}
        bool pressed=Input.GetMouseButtonDown(0);Vector2 screen=Input.mousePosition;
        if(Input.touchCount>0){var touch=Input.GetTouch(0);pressed=touch.phase==TouchPhase.Began;screen=touch.position;}
        if(!pressed||CursorDashRuntimeUI.IsScreenPointBlocked(screen))return;
        if(AwaitingReturnClick)RequestReturnContinue(screen);else RequestStart(screen);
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
            (menuView!=null && menuView.HitsResultReward(screen))||OverControl(screen))return false;
        revealStartScore = rewardScore.Counting ? rewardScore.Value : CursorDashPointsRecord.Parse(roundValue);
        revealingMain = true;
        menuView?.PresentResultReward(false, 0);
        return true;
    }
    public bool RequestStart(Vector2 screen)
    {
        if(!IsMenu||releaseToStart||CursorDashGuestSession.Instance?.SigningIn==true||CursorDashRuntimeUI.InputBlocked||CursorDashRuntimeUI.IsScreenPointBlocked(screen)||OverControl(screen))return false;
        CursorDashSession.CurrentMode=CursorDashSession.FirstGuideNeeded?CursorDashSession.Mode.Tutorial:CursorDashSession.Mode.Normal;CursorDashTuning.EnableDev(false);
        Vector2 aim=(Vector2)Camera.main.ScreenToWorldPoint(screen)-stage.NexusPosition;
        if (CursorDashSession.IsPractice || stage.Ads == null) return Begin(false,aim);
        stage.StartAfterInterstitial(() => Begin(false,aim));
        return true;
    }
    public void Restart()
    {
        if(stage.AdInputBlocked||rewardScore.Counting)return;
        if(IsMenu){RequestStart(new Vector2(Screen.width*.5f,Screen.height*.5f));return;}
        if(IsStarting&&quick)return;
        if(stage.IsDeath && stage.Ads != null) stage.StartAfterInterstitial(LaunchSelectedMode);
        else LaunchSelectedMode();
    }
    // Explicit existing tool commands retain their selected mode, including from Main before first guide.
    public void LaunchSelectedMode(){timeline=null;stage.SetSpaceState(StageManager.RoundState.Ended);Begin(true,Vector2.up);}
    public void Advance(float delta)
    {
        if(IsReturning){AdvanceReturn(delta);return;}
        if(!IsStarting)return;
        if(CursorDashRuntimeUI.InputBlocked){Home();return;}
        age+=Mathf.Max(0,delta);timeline.Advance(delta);float progress=StartProgress;
        float ring=quick?Mathf.SmoothStep(0,1,progress/.20f):(float)timeline.Ring;
        float nexus=quick?(float)CursorDashStartTimeline.Body((progress-.12f)/.58f,.045):(float)timeline.Nexus;
        float cursor=quick?(float)CursorDashStartTimeline.Launch((progress-.24f)/.76f):(float)timeline.Cursor;
        SetNexus(nexus,ring);
        if(ring>0&&!ringStarted){ringStarted=true;stage.Fever.StartRingPulse(profile==null?780:profile.spaceRingBoost,profile==null?.30f:profile.spaceRingDecay);}
        if(cursor>0){
            if(!cursorStarted){cursorStarted=true;SetCursor(true,stage.NexusPosition);PlayerCharacterAfterImage.instance?.DrawEntryPoint();}
            SetCursor(true,Vector2.LerpUnclamped(stage.NexusPosition,endpoint,cursor));PlayerCharacterAfterImage.instance?.DrawEntryPoint();
        }
        if(!quick){
            SetLogoPose((float)timeline.LogoTravel,(float)timeline.LogoAlpha);
            SetPromptAlpha((float)timeline.PromptAlpha);
        }
        bool released=!Input.GetMouseButton(0)&&Input.touchCount==0;
        if(progress>=1&&released){
            LastStartSeconds=age;timeline=null;SetMenuVisible(false);
            SetNexus(1,1);SetCursor(true,endpoint);PlayerCharacterAfterImage.instance?.FinishEntry();SetHud(true);stage.BeginSpaceGameplay();
        }
    }
    public void ReturnFromRound(string finalPoints,bool record)
    {
        rewardScore.Clear();
        revealingMain=false;revealAge=0;timeline=null;age=0;releaseToAcknowledge=true;quick=false;newRecord=record;roundValue=finalPoints;
        finalBreathAge=0;returnMove=profile==null?.70f:Mathf.Clamp(profile.spaceReturnMove,.3f,1.2f);
        returnHold=profile==null?.80f:Mathf.Clamp(profile.spaceReturnHold,.25f,2);
        stage.SetSpaceState(StageManager.RoundState.Returning);SetHud(false);SetCursor(false,stage.NexusPosition);SetNexus(0,0);
        stage.Fever.Circuits?.ResetSpace();
        RefreshBest();
        SetMenuVisible(true);SetLogoPose(1,0);SetPromptAlpha(0);
        GameManager.instance.CurrentSceneType=GameManager.SceneType.NotInGame;
    }
    public void PresentReward(System.Numerics.BigInteger points, bool record)
    {
        if (!AwaitingReturnClick) return;
        rewardScore.Begin(CursorDashPointsRecord.Parse(roundValue), points,
            profile == null ? .24 : profile.backgroundScoreRollSeconds, profile == null ? .32 : profile.backgroundScoreResponse);
        roundValue = points.ToString(System.Globalization.CultureInfo.InvariantCulture);
        releaseToAcknowledge = true;
        newRecord = record;
        RefreshBest();
    }
    private void AdvanceReturn(float delta)
    {
        if(CursorDashRuntimeUI.InputBlocked)return;
        rewardScore.Advance(delta);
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
    private float RecordRevealSeconds=>profile==null?.45f:Mathf.Clamp(profile.spaceReturnReveal,.2f,1);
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
            bool rewardReady = AwaitingReturnClick && !rewardScore.Counting && !CursorDashRuntimeUI.InputBlocked && stage.CanWatchResultAd;
            menuView.PresentResultReward(rewardReady, stage.Ads?.RewardMultiplier ?? 2);
        }
        if(logoView==null&&logo==null)return;
        if(IsMenu){SetLogoPose(0,1);SetPromptAlpha(.35f+.50f*(.5f+.5f*Mathf.Sin(Time.unscaledTime*2.7f)));}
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
                    menuView.PlaceResultReward(boardCamera.WorldToScreenPoint(bottom), Screen.safeArea);
                }
            }
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas,point,null,out Vector2 local);
            float recordPulse=IsReturning&&revealingMain&&newRecord?Mathf.Sin(Mathf.Clamp01(revealAge/RecordRevealSeconds)*Mathf.PI):0;
            float alpha=IsMenu||IsReturning? .75f: .75f*(1-(float)CursorDashStartTimeline.Smooth(timeline.Progress/.30));
            if(menuView!=null)menuView.PresentCaption(local,ShowingFinal,stage.RecordEligible,newRecord,recordPulse,alpha);
            else{
                bestCaption.rectTransform.anchoredPosition=local;
                bestCaption.text=ShowingFinal?(stage.RecordEligible?"이번 점수":"이번 점수 · 기록 제외"):newRecord?"NEW BEST":"BEST";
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
            menuView.PresentGuest(value && IsMenu);
        }
        else canvasRoot.SetActive(value);
        if(logoView!=null)logoView.SetVisible(value);
    }
    private void SetPromptAlpha(float alpha){if(menuView!=null)menuView.PresentPrompt(alpha);else prompt.color=new Color(.85f,.92f,1,alpha);}
    private void SetLogoPose(float travel,float alpha){if(logoView!=null)logoView.Present(travel,alpha);else if(logo!=null){logoRect.anchoredPosition=new Vector2(travel*150,0);logo.color=new Color(1,1,1,alpha);}}
    private void SetHud(bool value){if(pauseButton!=null)pauseButton.SetActive(value&&pauseWasActive);}
    private void SetNexus(float body,float ring){var view=stage.NexusPresentation;if(view==null)return;view.FinaleScale=1;view.FinaleAlpha=1;view.EntryBodyScale=Mathf.Max(.0001f,body);view.EntryBodyAlpha=body>0?1:0;view.EntryRingScale=.85f+.15f*ring;view.EntryRingAlpha=ring;}
    private void SetCursor(bool visible,Vector2 point)=>PlayerCharacterController.instance?.PresentEntry(visible,point,direction);
    private void OnDestroy(){if(pauseButton!=null)pauseButton.SetActive(pauseWasActive);if(menuView!=null)menuView.SetVisible(false);else if(canvasRoot!=null)Destroy(canvasRoot);}
}
