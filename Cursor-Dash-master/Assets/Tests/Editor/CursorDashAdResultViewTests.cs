using System;
using System.Linq;
using System.Numerics;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CursorDashTests
{
    // Only the temporary prefab instance is changed. These tests never enter Play or write player data.
    public sealed class CursorDashAdResultViewTests
    {
        [Test] public void CyberpunkBindsTheConfiguredBiddingProvider()
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/Cyberpunk.unity");
            try
            {
                var stage = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<MonoBehaviour>(true))
                    .Single(component => component != null && component.GetType().Name == "StageManager");
                var data = new SerializedObject(stage);
                var settings = data.FindProperty("adSettings");
                Assert.AreEqual(3, settings.FindPropertyRelative("roundsPerInterstitial").intValue);
                Assert.AreEqual(180, settings.FindPropertyRelative("minimumIntervalSeconds").intValue);
                Assert.AreEqual(2, settings.FindPropertyRelative("rewardMultiplier").intValue);
                var dummy = data.FindProperty("adProvider").objectReferenceValue;
                Assert.AreEqual("DummyAds", dummy.GetType().Name);
                var fields = new SerializedObject(dummy);
                var networks = fields.FindProperty("networks");
                Assert.AreEqual(3, networks.arraySize);
                // Price ranges are disjoint; the third network must beat the first two on every draw.
                for (int i = 0; i < networks.arraySize; i++)
                {
                    var network = networks.GetArrayElementAtIndex(i);
                    network.FindPropertyRelative("fillRate").floatValue = 1;
                    network.FindPropertyRelative("eCPM").floatValue = i == 2 ? 100 : 1;
                }
                fields.ApplyModifiedPropertiesWithoutUndo();
                var bid = dummy.GetType().GetMethod("Bid", BindingFlags.Instance | BindingFlags.NonPublic);
                for (int i = 0; i < 25; i++)
                {
                    object[] price = { 0f };
                    var winner = bid.Invoke(dummy, price);
                    Assert.AreEqual("Network C", winner.GetType().GetField("name").GetValue(winner));
                    Assert.GreaterOrEqual((float)price[0], 50f);
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test] public void ResultButtonsFollowReadinessAndUseIndependentTapTargets()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/MainMenuView.prefab");
            var instance = Object.Instantiate(prefab);
            try
            {
                var view = instance.GetComponent("CursorDashMainMenuView");
                var serialized = new SerializedObject(view);
                var retry = (Component)serialized.FindProperty("resultRetry").objectReferenceValue;
                var reward = (Component)serialized.FindProperty("resultReward").objectReferenceValue;
                var label = (Component)serialized.FindProperty("rewardLabel").objectReferenceValue;
                Assert.IsNotNull(instance.GetComponent("GraphicRaycaster"));
                Assert.IsFalse(retry.gameObject.activeSelf);
                Assert.IsFalse(reward.gameObject.activeSelf);
                var present = view.GetType().GetMethod("PresentResultActions");
                present.Invoke(view, new object[] { true, false, 2 });
                Assert.IsTrue(retry.gameObject.activeSelf);
                Assert.IsFalse(reward.gameObject.activeSelf);
                present.Invoke(view, new object[] { true, true, 3 });
                Assert.IsTrue(reward.gameObject.activeSelf);
                Assert.AreEqual("광고 보고 점수 3배", label.GetType().GetProperty("text").GetValue(label));
                Assert.Greater(((RectTransform)reward.transform).anchorMin.y, ((RectTransform)retry.transform).anchorMax.y);
                present.Invoke(view, new object[] { false, false, 3 });
                Assert.IsFalse(retry.gameObject.activeSelf);
                Assert.IsFalse(reward.gameObject.activeSelf);
            }
            finally { Object.DestroyImmediate(instance); }
        }

        [Test] public void FinalRewardChangesOnlyTheFinishedScore()
        {
            var type = Type.GetType("FeverState, Assembly-CSharp", true);
            var model = Activator.CreateInstance(type, new object[] { null });
            var apply = type.GetMethod("ApplyResultReward", BindingFlags.Instance | BindingFlags.NonPublic);
            type.GetMethod("Kill").Invoke(model, new object[] { 5, 1ul });
            apply.Invoke(model, new object[] { new BigInteger(2) });
            Assert.AreEqual("1", type.GetProperty("PointsText").GetValue(model));
            type.GetMethod("Abort").Invoke(model, null);
            apply.Invoke(model, new object[] { new BigInteger(2) });
            apply.Invoke(model, new object[] { new BigInteger(2) });
            Assert.AreEqual("2", type.GetProperty("PointsText").GetValue(model));
            Assert.AreEqual("Stopped", type.GetProperty("Current").GetValue(model).ToString());
            Assert.AreEqual(1, type.GetProperty("Multiplier").GetValue(model));
            Assert.AreEqual(0d, type.GetProperty("Gauge").GetValue(model));
        }

        [Test] public void ResultScoreRisesOnTheExistingDisplayWhileItsFinalValueStaysFixed()
        {
            var root = new GameObject("Ad result presentation test");
            root.SetActive(false);
            var menu = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/MainMenuView.prefab"), root.transform);
            try
            {
                var stageType = Type.GetType("StageManager, Assembly-CSharp", true);
                var stage = root.AddComponent(stageType);
                var flowType = Type.GetType("CursorDashSpaceFlow, Assembly-CSharp", true);
                var flow = root.AddComponent(flowType);
                const BindingFlags fields = BindingFlags.NonPublic | BindingFlags.Instance;
                var state = stageType.GetField("state", fields);
                state.SetValue(stage, Enum.Parse(state.FieldType, "Returning"));
                flowType.GetField("stage", fields).SetValue(flow, stage);
                flowType.GetField("menuView", fields).SetValue(flow, menu.GetComponent("CursorDashMainMenuView"));
                flowType.GetField("roundValue", fields).SetValue(flow, "12");
                flowType.GetMethod("PresentReward").Invoke(flow, new object[] { new BigInteger(24), true });
                var displayed = flowType.GetProperty("DisplayedPoints");
                var advance = flowType.GetMethod("AdvanceReturn", fields);
                Assert.AreEqual("24", flowType.GetProperty("RoundText").GetValue(flow));
                Assert.AreEqual("12", displayed.GetValue(flow));
                advance.Invoke(flow, new object[] { .3f });
                Assert.AreEqual("18", displayed.GetValue(flow));
                advance.Invoke(flow, new object[] { .5f });
                Assert.AreEqual("24", displayed.GetValue(flow));
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
