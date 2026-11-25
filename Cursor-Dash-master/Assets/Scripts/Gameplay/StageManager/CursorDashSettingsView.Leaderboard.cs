using System;
using System.Globalization;
using TMPro;
using UnityEngine;

public sealed partial class CursorDashSettingsView
{
    [Serializable]
    private sealed class RankingRow
    {
        public TMP_Text place, player, score;
    }

    [SerializeField] private RankingRow[] rankingRows;
    [SerializeField] private TMP_Text rankingNotice;
    [SerializeField] private Color rankingTextColor = new Color(.92f, .96f, .98f);
    [SerializeField] private Color rankingNumberColor = new Color(.57f, .66f, .73f);
    [SerializeField] private Color myRankColor = new Color(.24f, .88f, .81f);

    private void PresentLeaderboard(CursorDashGuestSession session)
    {
        if (rankingRows == null || rankingNotice == null) return;
        var state = session?.RankingState ?? CursorDashGuestSession.LeaderboardState.Offline;
        bool show = state == CursorDashGuestSession.LeaderboardState.Ready || state == CursorDashGuestSession.LeaderboardState.Loading;
        int count = show ? Math.Min(rankingRows.Length, session.Leaders.Count) : 0;
        for (int i = 0; i < rankingRows.Length; i++)
        {
            var row = rankingRows[i];
            row.place.transform.parent.gameObject.SetActive(i < count);
            if (i >= count) continue;
            var entry = session.Leaders[i];
            row.place.text = entry.Rank.ToString(CultureInfo.InvariantCulture);
            row.player.parseCtrlCharacters = false;
            row.player.text = entry.DisplayName();
            row.score.text = entry.Score.ToString(CultureInfo.InvariantCulture);
            row.place.color = entry.IsCurrent ? myRankColor : rankingNumberColor;
            row.player.color = row.score.color = entry.IsCurrent ? myRankColor : rankingTextColor;
            UseRecordFont(row.player);
        }

        rankingNotice.gameObject.SetActive(count == 0);
        if (count != 0) return;
        var message = CursorDashGuestCopy.Line.RankingOffline;
        switch (state)
        {
            case CursorDashGuestSession.LeaderboardState.Ready: message = CursorDashGuestCopy.Line.RankingEmpty; break;
            case CursorDashGuestSession.LeaderboardState.Retry: message = CursorDashGuestCopy.Line.RankingRetry; break;
            case CursorDashGuestSession.LeaderboardState.Loading: message = CursorDashGuestCopy.Line.RankingLoading; break;
        }
        rankingNotice.text = CursorDashGuestCopy.Text(message);
        UseRecordFont(rankingNotice);
    }

    private void UseRecordFont(TMP_Text label)
    {
        if (label.font == cloudPlayer.font && label.fontSharedMaterial == cloudPlayer.fontSharedMaterial) return;
        label.font = cloudPlayer.font;
        label.fontSharedMaterial = cloudPlayer.fontSharedMaterial;
    }
}
