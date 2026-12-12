using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using Newtonsoft.Json.Linq;
using UnityEngine.Networking;

public sealed partial class CursorDashGuestSession
{
    public const int LeaderboardLimit = 10;
    /// <summary>Most scores counted above the player's own when placing them outside the top ten.</summary>
    public const int RankCountLimit = 999;
    /// <summary>The player's place among all server records (ties share a place), or null when unknown.</summary>
    public int? MyRank { get; private set; }
    /// <summary>True when more than <see cref="RankCountLimit"/> records are ahead, so <see cref="MyRank"/> is a floor.</summary>
    public bool MyRankBeyond { get; private set; }
    public enum LeaderboardState { Offline, Loading, Ready, Retry }
    public LeaderboardState RankingState { get; private set; }
    public IReadOnlyList<RankingEntry> Leaders { get; private set; } = Array.Empty<RankingEntry>();
    private bool leaderboardRequested;

    public sealed class RankingEntry
    {
        internal readonly string Uid;
        public readonly string Name;
        public readonly long Score;
        public readonly bool IsCurrent;
        public int Rank { get; internal set; }

        internal RankingEntry(string uid, string name, long score, string currentUid)
        {
            Uid = uid;
            Name = name;
            Score = score;
            IsCurrent = string.Equals(uid, currentUid, StringComparison.Ordinal);
        }

        public string DisplayName()
        {
            string number = Uid.Substring(0, Math.Min(6, Uid.Length));
            return Name == "손님 " + number ? CursorDashGuestCopy.Text(CursorDashGuestCopy.Line.Guest) + " " + number : Name;
        }
    }

    public void RequestLeaderboard()
    {
        if (!SignedIn) return;
        leaderboardRequested = true;
        RankingState = LeaderboardState.Loading;
        // The personal record, including a pending higher finish, is synced before ranking it.
        RequestSync();
    }

    private void ResetLeaderboard()
    {
        leaderboardRequested = false;
        RankingState = LeaderboardState.Offline;
        Leaders = Array.Empty<RankingEntry>();
        MyRank = null; MyRankBeyond = false;
    }

    private IEnumerator LoadLeaderboard()
    {
        string url = database + "/scores.json?orderBy=%22score%22&limitToLast=" + LeaderboardLimit.ToString(Invariant);
        using (var request = UnityWebRequest.Get(url))
        {
            yield return Send(request);
            if (request.result == UnityWebRequest.Result.Success && TryReadLeaders(request.downloadHandler.text, uid, out var entries))
            {
                Leaders = entries;
                RankingState = LeaderboardState.Ready;
            }
            else { RankingState = LeaderboardState.Retry; yield break; }
        }
        yield return LoadMyRank();
    }

    /// <summary>In the top ten the place is already known; otherwise count the records strictly above the player's best.</summary>
    private IEnumerator LoadMyRank()
    {
        MyRank = null; MyRankBeyond = false;
        foreach (var entry in Leaders)
            if (entry.IsCurrent) { MyRank = entry.Rank; yield break; }
        if (!ServerBest.HasValue || ServerBest.Value <= 0) yield break;
        long above = ServerBest.Value + 1;
        string url = database + "/scores.json?orderBy=%22score%22&startAt=" + above.ToString(Invariant) +
            "&limitToFirst=" + (RankCountLimit + 1).ToString(Invariant);
        using (var request = UnityWebRequest.Get(url))
        {
            yield return Send(request);
            if (request.result != UnityWebRequest.Result.Success) yield break;
            if (TryCountAbove(request.downloadHandler.text, out int count))
            {
                MyRankBeyond = count > RankCountLimit;
                MyRank = Math.Min(count, RankCountLimit) + 1;
            }
        }
    }

    internal static bool TryCountAbove(string json, out int count)
    {
        count = 0;
        if (json?.Trim() == "null") return true;
        var records = Parse(json);
        if (records == null) return false;
        foreach (var item in records.Properties())
            if (item.Value is JObject record && record["score"]?.Type == JTokenType.Integer) count++;
        return true;
    }

    internal static bool TryReadLeaders(string json, string currentUid, out RankingEntry[] result)
    {
        result = Array.Empty<RankingEntry>();
        if (json?.Trim() == "null") return true;
        var records = Parse(json);
        if (records == null) return false;
        var rows = new List<RankingEntry>(LeaderboardLimit);
        foreach (var item in records.Properties())
        {
            if (!(item.Value is JObject record) || record["name"]?.Type != JTokenType.String || record["score"]?.Type != JTokenType.Integer) continue;
            string name = ((string)record["name"]).Replace('\r', ' ').Replace('\n', ' ').Replace('\t', ' ').Replace('\u2028', ' ').Replace('\u2029', ' ').Trim();
            if (name.Length == 0 || item.Name.Length == 0 || !long.TryParse(record["score"].ToString(), NumberStyles.None, Invariant, out long score) || score > MaxOnlineScore) continue;
            rows.Add(new RankingEntry(item.Name, name, score, currentUid));
        }
        // REST returns an unordered JSON object. Match Firebase's score/key ordering in reverse.
        rows.Sort((a, b) =>
        {
            int byScore = b.Score.CompareTo(a.Score);
            return byScore != 0 ? byScore : string.CompareOrdinal(b.Uid, a.Uid);
        });
        if (rows.Count > LeaderboardLimit) rows.RemoveRange(LeaderboardLimit, rows.Count - LeaderboardLimit);
        for (int i = 0; i < rows.Count; i++)
            rows[i].Rank = i > 0 && rows[i].Score == rows[i - 1].Score ? rows[i - 1].Rank : i + 1;
        result = rows.ToArray();
        return true;
    }
}
