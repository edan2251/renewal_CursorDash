using System;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using NUnit.Framework;
using UnityEngine;

namespace CursorDashTests
{
    // These fixtures use the same C# data models as the game and keep their saves in memory.
    public sealed class CursorDashShopDataTests
    {
        private const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
        private static Type GameType(string name) => Type.GetType(name + ", Assembly-CSharp", true);
        private readonly Type shopType = GameType("CursorDashDeviceShop");
        private readonly Type entryType = GameType("WalletEntry");
        private object shop;
        private string saved;
        private bool writable;

        private bool Persist(object state)
        {
            if (!writable) return false;
            saved = JsonConvert.SerializeObject(state);
            return true;
        }

        private void Reopen()
        {
            var stateType = shopType.GetNestedType("Save", Any);
            var persist = Delegate.CreateDelegate(typeof(Func<,>).MakeGenericType(stateType, typeof(bool)), this, GetType().GetMethod("Persist", Any));
            shop = Activator.CreateInstance(shopType, Any, null, new[] { saved == null ? null : JsonConvert.DeserializeObject(saved, stateType), persist }, null);
        }
        [SetUp] public void Setup() { writable = true; saved = null; Reopen(); }

        private object Call(string method, params object[] args) => shopType.GetMethod(method, Any).Invoke(shop, args);
        private object Entry(string method, params object[] args) => entryType.GetMethod(method, Any).Invoke(null, args);
        private object Purchase(string id, long due = 0) =>
            Entry("Purchase", GameType("DummyIAP").GetMethod("GetProduct").Invoke(null, new object[] { id }), due);
        private object Unlock(string id) => Entry("Unlock", GameType("DashCursor").GetMethod("Find").Invoke(null, new object[] { id }));
        private long Coins => (long)shopType.GetProperty("Coins", Any).GetValue(shop);
        private bool Apply(object op, long now = 0) => (bool)Call("Apply", op, now);

        [Test] public void PackThenUnlockEquipAndReload()
        {
            Assert.IsFalse(Apply(Unlock("stream")));
            Assert.IsFalse((bool)Call("Equip", "stream"));
            Assert.IsTrue(Apply(Purchase("cursor_1200"))); Assert.AreEqual(1200, Coins);
            Assert.IsTrue(Apply(Unlock("stream"))); Assert.AreEqual(600, Coins);
            Assert.IsTrue((bool)Call("Equip", "stream"));
            Reopen();
            Assert.AreEqual("stream", shopType.GetProperty("Equipped", Any).GetValue(shop));
            Assert.IsTrue((bool)Call("HasCursor", "stream"));
            Assert.IsFalse(Apply(Unlock("stream"))); Assert.AreEqual(600, Coins);
            Assert.IsFalse(Apply(Unlock("pivot")));
            Assert.IsTrue(Apply(Purchase("cursor_1200"))); Assert.AreEqual(1800, Coins);
        }

        [Test] public void PendingPackSurvivesRestartAndGrantsOnce()
        {
            object purchase = Purchase("cursor_1200", 105);
            Assert.IsTrue(Apply(purchase, 100));
            Assert.IsFalse(Apply(Purchase("cursor_1200", 106), 100));
            Reopen(); Assert.IsTrue((bool)Call("HasPending", "cursor_1200"));
            Assert.IsNull(Call("SettleDue", 104L)); Assert.AreEqual(0, Coins);
            Assert.AreEqual("ok:" + entryType.GetField("id").GetValue(purchase), Call("SettleDue", 105L));
            Reopen(); Assert.IsNull(Call("SettleDue", 108L)); Assert.AreEqual(1200, Coins);
        }

        [Test] public void FailedSaveDoesNotDebitOrUnlock()
        {
            Assert.IsTrue(Apply(Purchase("cursor_1200")));
            writable = false;
            Assert.IsFalse(Apply(Unlock("stream"))); Assert.AreEqual(1200, Coins);
            Assert.IsFalse((bool)Call("HasCursor", "stream"));
            Reopen(); Assert.AreEqual(1200, Coins);
            writable = true;
            Assert.IsTrue(Apply(Unlock("stream"))); Assert.AreEqual(600, Coins);
        }

        [Test] public void NonConsumableAndAccountRewardsStaySeparate()
        {
            Assert.IsTrue(Apply(Purchase("no_ads"))); Reopen();
            Assert.IsTrue((bool)shopType.GetProperty("NoAds", Any).GetValue(shop));
            Assert.IsFalse(Apply(Purchase("no_ads"))); Assert.AreEqual(0, Coins);
            Assert.IsFalse(Apply(Entry("Round", "round1", 150L, false))); Assert.AreEqual(0, Coins);
            Assert.IsFalse(Apply(Entry("Spend", 1)));
        }

        [TestCase(85f, 40f)]
        [TestCase(140f, 32f)]
        public void EightCrossesAtCenterWithContinuousSpeed(float x, float y)
        {
            var type = GameType("CursorFigureEight");
            var path = Activator.CreateInstance(type, true);
            type.GetMethod("Resize", Any).Invoke(path, new object[] { new Vector2(x, y) });
            float length = (float)type.GetProperty("Length", Any).GetValue(path);
            var sample = type.GetMethod("Sample", Any);
            Vector2 At(float d, out Vector2 tangent)
            {
                var args = new object[] { d, Vector2.zero };
                var point = (Vector2)sample.Invoke(path, args); tangent = (Vector2)args[1];
                return point;
            }
            Assert.Less(At(0, out var first).magnitude, .02f);
            Assert.Less(At(length * .5f, out var second).magnitude, .02f);
            Assert.Greater(first.x, 0); Assert.Less(second.x, 0); Assert.Greater(first.y * second.y, 0);
            Assert.Less(Vector2.Distance(At(-.01f, out var before), At(.01f, out var after)), .03f);
            Assert.Greater(Vector2.Dot(before, after), .999f);
            float ideal = length / 256f;
            float[] steps = Enumerable.Range(0,256).Select(i => Vector2.Distance(At(ideal*i, out _), At(ideal*(i+1), out _))).ToArray();
            Assert.Greater(steps.Min()/ideal, .97f); Assert.Less(steps.Max()/ideal, 1.03f);
        }
    }
}
