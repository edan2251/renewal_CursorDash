/// <summary>Menu language also applies to the guest login and personal cloud record.</summary>
public static class CursorDashGuestCopy
{
    public enum Line { Login, OfflinePlay, Connecting, NewGuest, Network, LoginFailed, Revoked, Setup,
        Guest, Offline, Logout, ServerBest, Checking, Saved, Empty, Retry, Range,
        MyRecord, RankingLoading, RankingEmpty, RankingRetry, RankingOffline,
        GoogleLogin, GoogleLink, GoogleSetup, GoogleUnavailable, GoogleWebOnly, GoogleConflict, GoogleOtherProvider, UseGoogle,
        AccountBest, AccountLoadFailed, GoogleBrowserLabel }

    // Order follows the existing menu language selector.
    private static readonly string[][] lines = {
        new[] { "게스트 로그인", "Guest login", "ゲストログイン", "游客登录" },
        new[] { "오프라인 플레이", "Play offline", "オフラインでプレイ", "离线游玩" },
        new[] { "연결 중…", "Connecting…", "接続中…", "连接中…" },
        new[] { "새 손님으로 시작", "Create a new guest", "新しいゲストで開始", "创建新游客" },
        new[] { "네트워크 연결을 확인해 주세요.", "Check your network connection.", "通信環境を確認してください。", "请检查网络连接。" },
        new[] { "로그인에 실패했습니다. 다시 시도해 주세요.", "Login failed. Try again.", "ログインできません。再試行してください。", "登录失败，请重试。" },
        new[] { "이 손님 계정을 복원할 수 없습니다.", "This guest account cannot be restored.", "このゲストを復元できません。", "无法恢复此游客账号。" },
        new[] { "온라인 연결 설정을 확인해 주세요.", "Online play isn't configured yet.", "オンライン接続が未設定です。", "尚未配置在线连接。" },
        new[] { "손님", "Guest", "ゲスト", "游客" },
        new[] { "오프라인", "Offline", "オフライン", "离线" },
        new[] { "로그아웃", "Log out", "ログアウト", "退出登录" },
        new[] { "서버 최고 점수", "Cloud best", "サーバーベスト", "云端最高分" },
        new[] { "서버 기록 확인 중…", "Checking your record…", "記録を確認中…", "正在读取记录…" },
        new[] { "서버에 저장됨", "Saved to the cloud", "サーバーに保存済み", "已保存至云端" },
        new[] { "첫 기록을 기다리는 중", "Waiting for your first score", "最初の記録を待っています", "等待首次得分" },
        new[] { "연결 대기 · 패널을 다시 열어 재시도", "Reopen this panel to retry", "再度この画面を開いて再試行", "重新打开面板以重试" },
        new[] { "온라인 범위 초과 · 기기에 저장됨", "Score exceeds the online limit", "上限超過・端末に保存済み", "超出在线范围，已存至本机" },
        new[] { "내 기록", "My best", "自己ベスト", "我的纪录" },
        new[] { "랭킹을 불러오는 중…", "Loading rankings…", "ランキングを読み込み中…", "正在加载排行榜…" },
        new[] { "아직 등록된 기록이 없습니다.", "No scores yet", "まだ記録がありません", "暂无成绩" },
        new[] { "랭킹을 불러오지 못했습니다. 다시 열어 주세요.", "Reopen this panel to refresh rankings", "もう一度開くと再読み込みします", "重新打开此面板以加载排行榜" },
        new[] { "로그인하면 랭킹을 볼 수 있습니다.", "Log in to view rankings", "ログインするとランキングを確認できます", "登录后可查看排行榜" },
        new[] { "Google 로그인", "Google sign-in", "Google ログイン", "Google 登录" },
        new[] { "Google 계정 연결", "Link Google account", "Google アカウント連携", "关联 Google 账号" },
        new[] { "Google 로그인 설정을 확인해 주세요.", "Check the Google sign-in settings.", "Google ログインの設定を確認してください。", "请检查 Google 登录设置。" },
        new[] { "Google을 열 수 없습니다. 다시 시도해 주세요.", "Could not open Google. Try again.", "Google を開けません。再試行してください。", "无法打开 Google，请重试。" },
        new[] { "웹 게임에서 Google을 연결할 수 있습니다.", "Open the web game to use Google.", "ウェブ版で Google を利用できます。", "请在网页版游戏中使用 Google 登录。" },
        new[] { "이미 연결된 Google 계정입니다. 로그아웃 후 Google로 로그인해 주세요.", "Already linked to another player. Log out and sign in with Google.", "別のプレイヤーと連携済みです。ログアウト後 Google でログインしてください。", "此 Google 账号已关联其他玩家，请退出后使用 Google 登录。" },
        new[] { "다른 로그인 수단에 연결된 계정입니다.", "This account uses a different sign-in method.", "このアカウントは別の方法でログインします。", "此账号已使用其他登录方式。" },
        new[] { "Google에 연결한 기록은 Google 로그인으로 열어 주세요.", "Sign in with Google to open the linked record.", "連携済みの記録は Google でログインしてください。", "请使用 Google 登录查看已关联的纪录。" },
        new[] { "계정 최고 점수", "ACCOUNT BEST", "アカウントベスト", "账号最高分" },
        new[] { "계정 기록을 불러오지 못했습니다. 다시 로그인해 주세요.", "Could not load your account. Sign in again.", "記録を確認できません。再度ログインしてください。", "无法读取记录，请重新登录。" },
        new[] { "Google 로그인 · 웹 전용", "Google sign-in · web only", "Google ログイン · Web 版のみ", "Google 登录 · 仅限网页版" }
    };

    public static string Text(Line line, string language)
    {
        int col = language == "en" ? 1 : language == "ja" ? 2 : language == "zh-Hans" ? 3 : 0;
        return lines[(int)line][col];
    }

    public static string Text(Line line) => Text(line, CursorDashTuning.MenuLanguage);
    public static string Name(CursorDashGuestSession session)
    {
        if (session == null || !session.SignedIn) return Text(Line.Offline);
        return string.IsNullOrEmpty(session.GoogleDisplayName) ? Text(Line.Guest) + " " + session.GuestNumber : session.GoogleDisplayName;
    }
}
