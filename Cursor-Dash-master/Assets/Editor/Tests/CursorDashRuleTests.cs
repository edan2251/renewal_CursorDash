using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Color = UnityEngine.Color;

namespace CursorDash.EditorTests
{
    /// <summary>Game rules from docs/CursorDash/GAME_SPEC.md. Pure logic only: no scene, Play mode or saved data.</summary>
    public sealed class FeverRuleTests
    {
        private int source;

        private void Kill(FeverState state, int count = 1)
        {
            for (int i = 0; i < count; i++) Assert.IsTrue(state.Kill(++source, 1));
        }

        private static void EnterFever(FeverState state, Action<FeverState, int> kill)
        {
            kill(state, 8);
            Assert.AreEqual(FeverState.Phase.Closing, state.Current);
            var s = state.Settings;
            state.Tick(s.closeSeconds + s.enterSeconds + .01);
            Assert.AreEqual(FeverState.Phase.Fever, state.Current);
        }

        private void CompleteFever(FeverState state)
        {
            EnterFever(state, (st, n) => Kill(st, n));
            state.Tick(state.Settings.feverSeconds + state.Settings.exitSeconds + .01);
            Assert.AreEqual(FeverState.Phase.Normal, state.Current);
        }

        [Test]
        public void EightKillsFillTheGauge()
        {
            var state = new FeverState();
            Kill(state, 7);
            Assert.AreEqual(FeverState.Phase.Normal, state.Current);
            Assert.AreEqual(.875, state.Gauge, 1e-9);
            Kill(state);
            Assert.AreEqual(FeverState.Phase.Closing, state.Current);
            Assert.AreEqual(1, state.Gauge, 1e-9);
        }

        [Test]
        public void SameKillIsCountedOnce()
        {
            var state = new FeverState();
            Assert.IsTrue(state.Kill(1, 1));
            Assert.IsFalse(state.Kill(1, 1));
            Assert.IsTrue(state.Kill(1, 2));
            Assert.AreEqual(new BigInteger(2), state.Points);
        }

        [Test]
        public void GaugeDecaysAfterFourIdleSeconds()
        {
            var state = new FeverState();
            Kill(state);
            state.Tick(4);
            Assert.AreEqual(.125, state.Gauge, 1e-9);
            state.Tick(1);
            Assert.AreEqual(.125 - .03, state.Gauge, 1e-9);
        }

        [Test]
        public void EachCompletedFeverRaisesTheMultiplierUpToFour()
        {
            var state = new FeverState();
            int[] expected = { 2, 3, 4, 4 };
            for (int i = 0; i < expected.Length; i++)
            {
                CompleteFever(state);
                Assert.AreEqual(expected[i], state.Multiplier);
                Assert.AreEqual(i + 1, state.CompletedFevers);
            }
        }

        [Test]
        public void KillsScoreTheCurrentMultiplier()
        {
            var state = new FeverState();
            CompleteFever(state);
            var before = state.Points;
            Kill(state);
            Assert.AreEqual(before + 2, state.Points);
        }

        [Test]
        public void NexusHitResetsGaugeAndMultiplierButKeepsHeat()
        {
            var state = new FeverState();
            EnterFever(state, (st, n) => Kill(st, n));
            Assert.IsFalse(state.AddHeat());
            Assert.IsFalse(state.AddHeat());
            state.Tick(state.Settings.feverSeconds + state.Settings.exitSeconds + .01);
            Kill(state, 3);
            state.NexusHit();
            Assert.AreEqual(1, state.Multiplier);
            Assert.AreEqual(0, state.Gauge, 1e-9);
            Assert.AreEqual(FeverState.Phase.Normal, state.Current);
            Assert.AreEqual(2, state.Heat);
        }

        [Test]
        public void HeatCountsOnlyDuringFeverAndTheSeventySecondEntersFlame()
        {
            var state = new FeverState();
            Assert.IsFalse(state.AddHeat());
            Assert.AreEqual(0, state.Heat);
            EnterFever(state, (st, n) => Kill(st, n));
            Assert.AreEqual(FeverSettings.DefaultBonusesToFlame, state.OverdriveThreshold);
            for (int i = 1; i < 72; i++) Assert.IsFalse(state.AddHeat());
            Assert.IsTrue(state.AddHeat());
            Assert.IsTrue(state.Overdriven);
            Assert.AreEqual(72, state.Heat);
        }

        [Test]
        public void ResetRunClearsEverything()
        {
            var state = new FeverState();
            EnterFever(state, (st, n) => Kill(st, n));
            state.AddHeat();
            state.ResetRun();
            Assert.AreEqual(BigInteger.Zero, state.Points);
            Assert.AreEqual(1, state.Multiplier);
            Assert.AreEqual(0, state.Heat);
            Assert.IsFalse(state.Overdriven);
            Assert.AreEqual(FeverState.Phase.Normal, state.Current);
        }
    }

    public sealed class RoundAdRuleTests
    {
        private sealed class FakeProvider : ICursorDashAdProvider
        {
            public bool Ready = true;
            public bool Earn = true;
            public readonly List<CursorDashAdKind> Shown = new List<CursorDashAdKind>();
            public bool IsReady(CursorDashAdKind kind) => Ready;
            public bool TryShow(CursorDashAdKind kind, Action displayed, Action<bool> closed)
            {
                Shown.Add(kind);
                displayed();
                closed(Earn);
                return true;
            }
        }

        private long clock;
        private FakeProvider provider;
        private CursorDashAdFrequency frequency;
        private CursorDashRoundAds ads;
        private int starts;

        [SetUp]
        public void SetUp()
        {
            clock = 1_000_000;
            starts = 0;
            provider = new FakeProvider();
            frequency = new CursorDashAdFrequency();
            ads = new CursorDashRoundAds(new CursorDashAdSettings(), frequency, provider, () => clock, () => { }, blocked => { }, kind => { });
        }

        private void PlayRound(long seconds, int points = 10)
        {
            clock += seconds * 1000;
            ads.CompleteRound(points);
            ads.BeforeReplay(() => starts++);
        }

        private int Interstitials => provider.Shown.FindAll(k => k == CursorDashAdKind.Interstitial).Count;

        [Test]
        public void InterstitialWaitsForThreeRounds()
        {
            PlayRound(200);
            PlayRound(200);
            Assert.AreEqual(0, Interstitials);
            PlayRound(200);
            Assert.AreEqual(1, Interstitials);
            Assert.AreEqual(3, starts);
        }

        [Test]
        public void InterstitialWaitsForOneHundredTwentySeconds()
        {
            PlayRound(30);
            PlayRound(30);
            PlayRound(30);
            Assert.AreEqual(0, Interstitials);
            PlayRound(30);
            Assert.AreEqual(1, Interstitials);
        }

        [Test]
        public void ShownInterstitialRestartsTheCount()
        {
            for (int i = 0; i < 3; i++) PlayRound(200);
            Assert.AreEqual(1, Interstitials);
            Assert.AreEqual(0, frequency.completedRounds);
            PlayRound(200);
            PlayRound(200);
            Assert.AreEqual(1, Interstitials);
        }

        [Test]
        public void RemovedAdsSkipInterstitials()
        {
            ads.InterstitialsRemoved = true;
            for (int i = 0; i < 6; i++) PlayRound(200);
            Assert.AreEqual(0, Interstitials);
            Assert.AreEqual(6, starts);
        }

        [Test]
        public void RewardGrantsDoubleOnceAndSkipsTheNextInterstitial()
        {
            PlayRound(200);
            PlayRound(200);
            clock += 200_000;
            ads.CompleteRound(150);
            var grants = new List<BigInteger>();
            ads.WatchReward(total => { grants.Add(total); return true; });
            ads.WatchReward(total => { grants.Add(total); return true; });
            CollectionAssert.AreEqual(new[] { new BigInteger(300) }, grants);
            ads.BeforeReplay(() => starts++);
            Assert.AreEqual(0, Interstitials);
            Assert.AreEqual(3, starts);
        }

        [Test]
        public void UnfinishedRewardGrantsNothing()
        {
            provider.Earn = false;
            ads.CompleteRound(150);
            bool granted = false;
            ads.WatchReward(total => granted = true);
            Assert.IsFalse(granted);
        }
    }

    /// <summary>Tuning reads run every frame. Their cached lookups must return exactly what the plain reads did.</summary>
    public sealed class TuningReadTests
    {
        [Test]
        public void FindMatchesTheFirstParameterWithTheKey()
        {
            foreach (var p in CursorDashTuning.Parameters)
                Assert.AreSame(CursorDashTuning.Parameters.Find(x => x.key == p.key), CursorDashTuning.Find(p.key), p.key);
            Assert.IsNull(CursorDashTuning.Find("no.such.key"));
            Assert.IsNull(CursorDashTuning.Find(null));
        }

        [Test]
        public void ReadsFollowTheCallersFallback()
        {
            const string key = "cursordash.test.unlisted";
            Assert.AreEqual(1.5f, CursorDashTuning.Number(key, 1.5f));
            Assert.AreEqual(1.5f, (float)CursorDashTuning.Requested(key));
            Assert.AreEqual(1.5f, (float)CursorDashTuning.Effective(key));
            Assert.AreEqual(2.25f, CursorDashTuning.Number(key, 2.25f));
            Assert.AreEqual(2.25f, (float)CursorDashTuning.Requested(key));
            Assert.AreEqual(2.25f, (float)CursorDashTuning.Effective(key));
            Assert.AreEqual(1.5f, CursorDashTuning.Number(key, 1.5f));
            Assert.AreEqual(1.5f, (float)CursorDashTuning.Effective(key));

            Assert.IsTrue(CursorDashTuning.Toggle(key + ".flag", true));
            Assert.IsFalse(CursorDashTuning.Toggle(key + ".flag", false));
            Assert.AreEqual(0.125, CursorDashTuning.DoubleNumber(key + ".double", 0.125));
            Assert.AreEqual(Color.red, CursorDashTuning.ColorValue(key + ".color", Color.red));
            Assert.AreEqual(Color.blue, CursorDashTuning.ColorValue(key + ".color", Color.blue));
            Assert.AreEqual("#0000FFFF", (string)CursorDashTuning.Effective(key + ".color"));
        }

        [Test]
        public void StoredValuesAreCopiesNotTheReadTokens()
        {
            const string key = "cursordash.test.copy";
            CursorDashTuning.Number(key, 3f);
            var stored = CursorDashTuning.Effective(key);
            CursorDashTuning.Number(key, 3f);
            Assert.AreSame(stored, CursorDashTuning.Effective(key), "같은 값이면 다시 복사하지 않는다");
            CursorDashTuning.Number(key, 4f);
            Assert.AreNotSame(stored, CursorDashTuning.Effective(key));
            Assert.AreEqual(3f, (float)stored, "이전 기록은 바뀌지 않는다");
        }
    }

    public sealed class StartCountdownTests
    {
        [Test]
        public void CountSpeedsUpIntoZero()
        {
            Assert.AreEqual(0, CursorDashStartTimeline.CountIn(0), 1e-9);
            Assert.AreEqual(1, CursorDashStartTimeline.CountIn(1), 1e-9);
            double previousStep = 0;
            for (int i = 1; i <= 10; i++)
            {
                double step = CursorDashStartTimeline.CountIn(i / 10.0) - CursorDashStartTimeline.CountIn((i - 1) / 10.0);
                Assert.Greater(step, previousStep, "각 구간이 앞 구간보다 더 많이 줄어든다");
                previousStep = step;
            }
            Assert.Greater(previousStep, .15, "마지막 10% 시간에 15% 넘게 줄어 0에 늘어지지 않는다");
            Assert.Greater(CursorDashStartTimeline.CountIn(.1), .03, "시작하자마자 줄기 시작한다");
        }

        [Test]
        public void ScoreGlidesToBestAndSettlesSoftly()
        {
            Assert.AreEqual(0, CursorDashStartTimeline.Glide(0), 1e-9);
            Assert.AreEqual(1, CursorDashStartTimeline.Glide(1), 1e-9);
            double previous = 0;
            for (int i = 1; i <= 200; i++)
            {
                double value = CursorDashStartTimeline.Glide(i / 200.0);
                Assert.GreaterOrEqual(value, previous, "되돌아가지 않고 한 방향으로만 움직인다");
                previous = value;
            }
            Assert.Less(CursorDashStartTimeline.Glide(.1), .05, "처음에는 천천히 떠난다");
            Assert.Greater(CursorDashStartTimeline.Glide(.5), .7, "중간까지 대부분 이동한다");
            Assert.Less(1 - CursorDashStartTimeline.Glide(.9), .01, "끝 10%는 부드럽게 내려앉기만 한다");
        }

        [Test]
        public void CountReachesZeroExactlyAtTheEnd()
        {
            var timeline = new CursorDashStartTimeline(.9);
            timeline.Advance(.9 * .999);
            Assert.AreEqual(new BigInteger(1), CursorDashScoreCountdown.At(new BigInteger(131), timeline.ScoreCountProgress));
            timeline.Advance(1);
            Assert.IsTrue(timeline.Complete);
            Assert.AreEqual(BigInteger.Zero, CursorDashScoreCountdown.At(new BigInteger(131), timeline.ScoreCountProgress));
        }
    }

    public sealed class WalletRuleTests
    {
        [Test]
        public void CursorTableMatchesTheSpec()
        {
            var expected = new[] { ("classic", 0, 100, 100), ("stream", 600, 112, 88), ("pivot", 1200, 86, 114), ("crest", 1800, 122, 78) };
            Assert.AreEqual(expected.Length, DashCursor.All.Length);
            for (int i = 0; i < expected.Length; i++)
            {
                var c = DashCursor.All[i];
                Assert.AreEqual(expected[i], (c.Id, c.Price, c.Tail, c.Turn));
            }
        }

        [Test]
        public void ProductsMatchTheSpec()
        {
            var pack = DummyIAP.GetProduct(DummyIAP.PackId);
            Assert.AreEqual(1200, pack.coins);
            Assert.AreEqual(ProductType.Consumable, pack.type);
            var noAds = DummyIAP.GetProduct(DummyIAP.NoAdsId);
            Assert.AreEqual(0, noAds.coins);
            Assert.AreEqual(ProductType.NonConsumable, noAds.type);
            Assert.IsNull(DummyIAP.GetProduct("unknown"));
        }

        [Test]
        public void CursorBundlesMatchTheSpec()
        {
            var expected = new[] { ("cursor_1200", 1200, "1,500원", 0), ("cursor_2600", 2600, "3,000원", 8),
                ("cursor_6800", 6800, "7,500원", 13), ("cursor_14400", 14400, "15,000원", 20) };
            Assert.AreEqual(expected.Length, DummyIAP.Bundles.Count);
            for (int i = 0; i < expected.Length; i++)
            {
                var bundle = DummyIAP.Bundles[i];
                Assert.AreEqual(expected[i], (bundle.id, bundle.coins, bundle.price, DummyIAP.BonusPercent(bundle)));
                Assert.AreSame(bundle, DummyIAP.GetProduct(bundle.id));
                Assert.AreEqual(ProductType.Consumable, bundle.type);
            }
            Assert.AreEqual(DummyIAP.PackId, DummyIAP.Bundles[0].id);
            Assert.AreEqual(0, DummyIAP.BonusPercent(DummyIAP.GetProduct(DummyIAP.NoAdsId)));
        }

        [Test]
        public void ServerRulesAcceptEveryBundle()
        {
            string rules = System.IO.File.ReadAllText(System.IO.Path.Combine(UnityEngine.Application.dataPath, "../../firebase/database.rules.json"));
            foreach (var bundle in DummyIAP.Bundles)
            {
                StringAssert.Contains($"newData.child('item').val() === '{bundle.id}' && newData.child('delta').val() === {bundle.coins})", rules);
                StringAssert.Contains($"newData.val() === '{bundle.id}'", rules);
            }
        }

        [Test]
        public void LobbyStatBarsUseEightSegments()
        {
            var expected = new[] { (5, 5), (6, 4), (3, 7), (8, 2) };
            for (int i = 0; i < DashCursor.All.Length; i++)
                Assert.AreEqual(expected[i], (CursorDashMenuEconomy.StatSegments(DashCursor.All[i].Tail), CursorDashMenuEconomy.StatSegments(DashCursor.All[i].Turn)), DashCursor.All[i].Id);
            Assert.AreEqual(1, CursorDashMenuEconomy.StatSegments(0));
            Assert.AreEqual(8, CursorDashMenuEconomy.StatSegments(200));
        }

        [Test]
        public void OnePointEarnsOneCursor()
        {
            Assert.IsTrue(WalletEntry.TryPoints(150, out long value));
            Assert.AreEqual(150, value);
            Assert.IsFalse(WalletEntry.TryPoints(0, out _));
            Assert.IsFalse(WalletEntry.TryPoints(-5, out _));
            Assert.IsFalse(WalletEntry.TryPoints(new BigInteger(CursorDashGuestSession.MaxOnlineScore) + 1, out _));

            var round = WalletEntry.Round("run1", 150, false);
            var bonus = WalletEntry.Round("run1", 150, true);
            Assert.AreEqual(("rrun1", "round", 150L), (round.id, round.kind, round.delta));
            Assert.AreEqual(("arun1", "bonus", 150L), (bonus.id, bonus.kind, bonus.delta));
            Assert.IsTrue(round.IsReward && bonus.IsReward);
        }

        [Test]
        public void ReceiptsWriteTheExpectedDatabasePaths()
        {
            var unlock = WalletEntry.Unlock(DashCursor.Find("stream")).Changes("uid");
            Assert.AreEqual(-600L, (long)unlock["wallets/uid/coins"][".sv"]["increment"]);
            Assert.AreEqual(true, (bool)unlock["wallets/uid/cursors/stream"]);

            var entry = WalletEntry.Purchase(DummyIAP.GetProduct(DummyIAP.NoAdsId), 0);
            var purchase = entry.Changes("uid");
            Assert.AreEqual(true, (bool)purchase["wallets/uid/noAds"]);
            Assert.AreEqual(DummyIAP.NoAdsId, (string)purchase["purchases/uid/" + entry.id]["product"]);
        }

        private static CursorDashDeviceShop NewShop(Func<CursorDashDeviceShop.Save, bool> write = null) =>
            new CursorDashDeviceShop(new CursorDashDeviceShop.Save(), write ?? (s => true));

        [Test]
        public void DeviceShopBuysUnlocksAndEquips()
        {
            var shop = NewShop();
            var stream = DashCursor.Find("stream");
            Assert.IsFalse(shop.Apply(WalletEntry.Unlock(stream), 10), "잔액 부족");
            Assert.IsTrue(shop.Apply(WalletEntry.Purchase(DummyIAP.GetProduct(DummyIAP.PackId), 0), 10));
            Assert.AreEqual(1200, shop.Coins);
            Assert.IsTrue(shop.Apply(WalletEntry.Unlock(stream), 10));
            Assert.AreEqual(600, shop.Coins);
            Assert.IsTrue(shop.HasCursor("stream"));
            Assert.IsFalse(shop.Apply(WalletEntry.Unlock(stream), 10), "이미 보유");
            Assert.IsTrue(shop.Equip("stream"));
            Assert.AreEqual("stream", shop.Equipped);
            Assert.IsFalse(shop.Equip("pivot"));
        }

        [Test]
        public void NoAdsCanBeBoughtOnce()
        {
            var shop = NewShop();
            var noAds = DummyIAP.GetProduct(DummyIAP.NoAdsId);
            Assert.IsTrue(shop.Apply(WalletEntry.Purchase(noAds, 0), 10));
            Assert.IsTrue(shop.NoAds);
            Assert.IsFalse(shop.Apply(WalletEntry.Purchase(noAds, 0), 10));
        }

        [Test]
        public void PendingPurchaseIsGrantedWhenDue()
        {
            var shop = NewShop();
            var entry = WalletEntry.Purchase(DummyIAP.GetProduct(DummyIAP.PackId), 100);
            Assert.IsTrue(shop.Apply(entry, 10));
            Assert.AreEqual(0, shop.Coins);
            Assert.IsTrue(shop.HasPending(DummyIAP.PackId));
            Assert.IsNull(shop.SettleDue(50));
            Assert.AreEqual("ok:" + entry.id, shop.SettleDue(100));
            Assert.AreEqual(1200, shop.Coins);
            Assert.IsFalse(shop.HasPending(DummyIAP.PackId));
        }

        [Test]
        public void FailedSaveChangesNothing()
        {
            var shop = NewShop(s => false);
            Assert.IsFalse(shop.Apply(WalletEntry.Purchase(DummyIAP.GetProduct(DummyIAP.PackId), 0), 10));
            Assert.AreEqual(0, shop.Coins);
        }
    }

    public sealed class RankingRuleTests
    {
        [Test]
        public void MyPlaceCountsOnlyScoresAbove()
        {
            Assert.IsTrue(CursorDashGuestSession.TryCountAbove("null", out int none));
            Assert.AreEqual(0, none, "위에 아무도 없으면 1위");
            Assert.IsTrue(CursorDashGuestSession.TryCountAbove("{\"a\":{\"score\":50},\"b\":{\"score\":70},\"c\":{\"name\":\"x\"}}", out int two));
            Assert.AreEqual(2, two, "점수가 있는 기록만 센다");
            Assert.IsFalse(CursorDashGuestSession.TryCountAbove("<html>", out _), "읽을 수 없는 응답은 순위를 모른다");
        }
    }
}
