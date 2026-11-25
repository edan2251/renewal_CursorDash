using UnityEngine;
public static class CursorDashSession
{
    public enum Mode { Normal, Tutorial, Training }
    public static Mode CurrentMode=Mode.Normal;
    public static bool EnterGameOnLoad;
    public static bool ReplayTutorial,ReplayFeverNotice;
    public const string FeverGuideKey="CursorDash.v3.feverGuide";
    public static bool IsPractice => CurrentMode!=Mode.Normal;
    public static string LastSaveError {get;private set;}="";
    private static CursorDashGuestSession Player => CursorDashGuestSession.Instance != null && CursorDashGuestSession.Instance.SignedIn ? CursorDashGuestSession.Instance : null;
    public static string TutorialStatus => Player == null ? CursorDashStorage.Get(CursorDashTuning.TutorialKey,"new") :
        Player.GuideProgress.TutorialComplete ? "completed" : Player.GuideProgress.CircleWins + Player.GuideProgress.HexWins > 0 ? "incomplete" : "new";
    public static bool FirstGuideNeeded => TutorialStatus != "completed";
    public static bool FirstFeverGuideNeeded => ReplayFeverNotice || (Player != null ? !Player.GuideProgress.FeverComplete : CursorDashStorage.Get(FeverGuideKey,"new")!="completed");
    public static CursorDashTutorialProgress SavedChecklist => Player?.GuideProgress ?? default;
    public static void SaveChecklist(int circles, int hexes)
    {
        if (Player != null && !ReplayTutorial) SaveProgress(CursorDashTutorialProgress.Achieved(circles, hexes));
    }
    private static bool SaveProgress(CursorDashTutorialProgress progress)
    {
        bool saved = Player.RememberProgress(progress);
        LastSaveError = saved ? "" : "튜토리얼 진행도를 기기에 저장하지 못했습니다.";
        return saved;
    }
    public static bool CompleteFeverGuide()
    {
        if(ReplayFeverNotice){ReplayFeverNotice=false;return true;}
        if (Player != null) return SaveProgress(CursorDashTutorialProgress.Achieved(0, 0, fever:true));
        bool ok=CursorDashStorage.Save(FeverGuideKey,"completed",out string error);LastSaveError=error;return ok;
    }
    public static bool SetTutorialStatus(string status)
    {
        if(status!="completed"&&status!="skipped"&&status!="incomplete")return false;
        if (Player != null)
            return status != "completed" || ReplayTutorial || SaveProgress(CursorDashTutorialProgress.Achieved(2, 2, tutorial:true));
        bool ok=CursorDashStorage.Save(CursorDashTuning.TutorialKey,status,out string error);LastSaveError=error;return ok;
    }
}
