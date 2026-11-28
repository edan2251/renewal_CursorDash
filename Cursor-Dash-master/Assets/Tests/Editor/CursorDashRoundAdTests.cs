using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;

namespace CursorDashTests
{
    public sealed class CursorDashRoundAdTests
    {
        private sealed class Provider : ICursorDashAdProvider
        {
            public bool Ready = true, Accept = true;
            public int Requests;
            public Action Display;
            public Action<bool> Close;
            public bool IsReady(CursorDashAdKind kind) => Ready;
            public bool TryShow(CursorDashAdKind kind, Action displayed, Action<bool> closed)
            {
                Requests++;
                Display = displayed;
                Close = closed;
                return Accept;
            }
        }

        private Provider provider;
        private CursorDashAdSettings settings;
        private CursorDashAdFrequency frequency;
        private CursorDashRoundAds ads;
        private long now;
        private int starts, grants, impressions, completions;
        private BigInteger awarded;
        private readonly List<bool> blocking = new List<bool>();

        [SetUp] public void Setup()
        {
            now = 1000000;
            provider = new Provider();
            settings = new CursorDashAdSettings();
            frequency = new CursorDashAdFrequency();
            starts = grants = impressions = completions = 0;
            awarded = 0;
            blocking.Clear();
            ads = Create();
        }

        private CursorDashRoundAds Create() => new CursorDashRoundAds(settings, frequency, provider,
            () => now, () => { }, blocking.Add, kind => {
                if (kind == CursorDashAdKind.Interstitial) impressions++;
                else completions++;
            });
        private void Finish(int score = 12) => ads.CompleteRound(score);
        private void Replay() => ads.BeforeReplay(() => starts++);
        private bool Grant(BigInteger points) { awarded = points; grants++; return true; }
        private void ReachThirdResult() { Finish(); Replay(); Finish(); Replay(); Finish(); }

        [Test] public void FirstInterstitialNeedsBothThreeFinishesAnd180Seconds()
        {
            ReachThirdResult();
            now += 179999;
            Replay();
            Assert.AreEqual(3, starts);
            Assert.AreEqual(3, frequency.completedRounds);
            Assert.AreEqual(0, provider.Requests);
            Finish(); now++; Replay();
            Assert.AreEqual(3, starts);
            Assert.AreEqual(1, provider.Requests);
            provider.Display(); provider.Display();
            Assert.AreEqual(1, impressions);
            Assert.AreEqual(0, frequency.completedRounds);
            Replay();
            provider.Close(false); provider.Close(true);
            Assert.AreEqual(4, starts);
            CollectionAssert.AreEqual(new[] {true,false}, blocking);
        }

        [Test] public void CompletedRoundIsCountedOnceAndMainPreservesItsReplayGate()
        {
            now += 180000;
            Finish(); Finish(); Replay();
            Finish(); Replay();
            Assert.AreEqual(0, provider.Requests);
            Finish(); ads.LeaveResult();
            Assert.IsFalse(ads.CanReward);
            Replay();
            Assert.IsTrue(ads.IsShowing);
            Assert.AreEqual(3, frequency.completedRounds);
        }

        [Test] public void FailureAndNoFillKeepCountUntilAnActualImpression()
        {
            now += 180000;
            ReachThirdResult(); provider.Ready = false;
            Assert.IsFalse(ads.CanReward);
            Replay();
            Assert.AreEqual(0, provider.Requests);
            Finish(); provider.Ready = true; provider.Accept = false; Replay();
            Assert.AreEqual(4, starts);
            Finish(); provider.Accept = true; Replay();
            provider.Close(true); // Failure before a display, even if the adapter supplied an earned flag.
            Assert.AreEqual(5, starts);
            Assert.AreEqual(5, frequency.completedRounds);
            Assert.AreEqual(0, impressions);
            Finish(); Replay(); provider.Display(); provider.Close(false);
            Assert.AreEqual(6, starts);
            Assert.AreEqual(1, impressions);
        }

        [Test] public void DeadlineForNextInterstitialRunsFromCloseAndSurvivesRestart()
        {
            now += 180000; ReachThirdResult(); Replay(); provider.Display();
            now += 7000; provider.Close(false);
            ads = Create();
            ReachThirdResult();
            now += 179999; Replay();
            Assert.AreEqual(1, impressions);
            Assert.AreEqual(3, frequency.completedRounds);
            Finish(); now++; Replay(); provider.Display(); provider.Close(false);
            Assert.AreEqual(2, impressions);
        }

        [Test] public void AbortedOrExcludedRoundsCannotTriggerAdsOnTheirOwn()
        {
            now += 180000;
            for (int i = 0; i < 5; i++) { ads.BeginRound(); ads.LeaveResult(); Replay(); }
            Assert.AreEqual(0, provider.Requests);
            Assert.AreEqual(0, frequency.completedRounds);
            Assert.IsFalse(ads.CanReward);
        }

        [Test] public void RewardIsExactOnceEvenWithRepeatedOrLateCallbacks()
        {
            BigInteger original = BigInteger.Pow(10, 40) + 7;
            ads.CompleteRound(original);
            ads.WatchReward(Grant);
            ads.WatchReward(Grant);
            var oldClose = provider.Close;
            Assert.IsFalse(ads.CanReward);
            provider.Display(); oldClose(false);
            Assert.AreEqual(0, grants);
            Assert.AreEqual(0, completions);
            Assert.IsTrue(ads.CanReward);
            ads.WatchReward(Grant); provider.Display();
            oldClose(true); Assert.AreEqual(0, grants);
            provider.Close(true); provider.Close(true); ads.WatchReward(Grant);
            Assert.AreEqual(original * 2, awarded);
            Assert.AreEqual(1, grants);
            Assert.AreEqual(1, completions);
            Assert.AreEqual(2, provider.Requests);
            Assert.IsFalse(ads.CanReward);
        }

        [TestCase(true)] [TestCase(false)]
        public void AnActuallyShownRewardSkipsTheAdjacentInterstitial(bool complete)
        {
            settings.minimumIntervalSeconds = 0;
            ReachThirdResult(); ads.WatchReward(Grant); provider.Display(); provider.Close(complete);
            ads.LeaveResult(); Replay();
            Assert.AreEqual(3, starts);
            Assert.AreEqual(3, frequency.completedRounds);
            Assert.AreEqual(1, provider.Requests);
            Finish(); Replay(); provider.Display(); provider.Close(false);
            Assert.AreEqual(1, impressions);
        }

        [Test] public void TunableRewardAndFutureInterstitialEntitlementAreIndependent()
        {
            ads.InterstitialsRemoved = true;
            settings.roundsPerInterstitial = 1; settings.minimumIntervalSeconds = 0;
            settings.rewardMultiplier = 3;
            Finish(); Replay(); Finish(14);
            Assert.AreEqual(0, provider.Requests);
            Assert.IsTrue(ads.CanReward);
            ads.WatchReward(Grant); provider.Display(); provider.Close(true);
            Assert.AreEqual(new BigInteger(42), awarded);
            Assert.AreEqual(1, completions);
        }

        [Test] public void DisposalAndAccountChangeCannotPayOrCountAStaleReward()
        {
            Finish(); ads.WatchReward(Grant);
            provider.Display(); ads.Dispose(); provider.Close(true);
            Assert.AreEqual(0, grants);
            CollectionAssert.AreEqual(new[] {true,false}, blocking);
            Finish(); ads.WatchReward(points => false); provider.Display(); provider.Close(true);
            Assert.AreEqual(0, completions);
        }
    }
}
