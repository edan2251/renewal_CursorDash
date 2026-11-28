using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Vector2 = UnityEngine.Vector2;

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
                Assert.IsNotNull(fields.FindProperty("creativeArtwork").objectReferenceValue);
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

        [TestCase(390, 844)] [TestCase(844, 390)]
        public void OnlyTheReadyRewardLineTakesTapsBelowTheScore(int width, int height)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/MainMenuView.prefab");
            var instance = Object.Instantiate(prefab);
            var events = new GameObject("Result pointer", typeof(EventSystem));
            var cameraObject = new GameObject("Result test camera", typeof(Camera));
            var camera = cameraObject.GetComponent<Camera>();
            var target = RenderTexture.GetTemporary(width, height, 16);
            try
            {
                camera.targetTexture = target;
                camera.enabled = false;
                var canvas = instance.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 1;
                var view = instance.GetComponent("CursorDashMainMenuView");
                var serialized = new SerializedObject(view);
                var reward = (Button)serialized.FindProperty("resultReward").objectReferenceValue;
                var label = (Graphic)serialized.FindProperty("rewardLabel").objectReferenceValue;
                CollectionAssert.AreEqual(new[] { reward }, instance.GetComponentsInChildren<Button>(true));
                Assert.IsNull(reward.GetComponent<Image>());
                Assert.IsTrue(label.raycastTarget);
                var raycaster = instance.GetComponent<GraphicRaycaster>();
                int watched = 0;
                view.GetType().GetMethod("PrepareRendering").Invoke(view, null);
                view.GetType().GetMethod("BindResultReward").Invoke(view, new object[] { (UnityEngine.Events.UnityAction)(() => watched++) });
                var present = view.GetType().GetMethod("PresentResultReward");
                Assert.IsFalse(reward.gameObject.activeSelf);
                present.Invoke(view, new object[] { true, 3 });
                Assert.IsTrue(reward.gameObject.activeSelf);
                Assert.AreEqual("▷  광고 보고 점수 ×3", label.GetType().GetProperty("text").GetValue(label));
                Canvas.ForceUpdateCanvases();
                var safe = new Rect(0, 0, width, height);
                var scoreBottom = new Vector2(safe.center.x, safe.height * .42f);
                view.GetType().GetMethod("PlaceResultReward").Invoke(view, new object[] { scoreBottom, safe });
                Canvas.ForceUpdateCanvases();
                camera.Render();
                var rect = (RectTransform)reward.transform;
                Vector2 center = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.center));
                var pointer = new PointerEventData(events.GetComponent<EventSystem>()) { position = center };
                var hits = new List<RaycastResult>();
                raycaster.Raycast(pointer, hits);
                var blocksReturn = view.GetType().GetMethod("HitsResultReward");
                Assert.IsTrue((bool)blocksReturn.Invoke(view, new object[] { center }));
                Assert.IsTrue(hits.Any(h => h.gameObject == label.gameObject),
                    $"Reward line hit at {center} in {canvas.pixelRect}, depth {label.depth}, culled {label.canvasRenderer.cull}.");
                Assert.Less(RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.max)).y, scoreBottom.y);
                ExecuteEvents.ExecuteHierarchy(hits.First(h => h.gameObject == label.gameObject).gameObject, pointer, ExecuteEvents.pointerClickHandler);
                Assert.AreEqual(1, watched);

                foreach (var outside in new[]{ scoreBottom, new Vector2(safe.width * .05f, center.y), new Vector2(safe.center.x, safe.height * .08f) })
                {
                    pointer.position = outside; hits.Clear(); raycaster.Raycast(pointer, hits);
                    Assert.IsFalse(hits.Any(h => h.gameObject.GetComponentInParent<Selectable>() != null));
                    Assert.IsFalse((bool)blocksReturn.Invoke(view, new object[] { outside }));
                }
                present.Invoke(view, new object[] { false, 3 });
                Assert.IsFalse(reward.gameObject.activeSelf);
                hits.Clear(); pointer.position = center; raycaster.Raycast(pointer, hits);
                Assert.IsFalse(hits.Any(h => h.gameObject == label.gameObject));
                Assert.IsFalse((bool)blocksReturn.Invoke(view, new object[] { center }));
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.ReleaseTemporary(target);
                Object.DestroyImmediate(cameraObject);
                Object.DestroyImmediate(events);
                Object.DestroyImmediate(instance);
            }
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
                advance.Invoke(flow, new object[] { 3f }); // A slow first frame after dismissal.
                Assert.AreEqual("12", displayed.GetValue(flow));
                int previous = 12, visibleSteps = 0;
                for (int frame = 0; frame < 100; frame++)
                {
                    advance.Invoke(flow, new object[] { 1f / 60 });
                    int current = int.Parse((string)displayed.GetValue(flow));
                    Assert.That(current, Is.InRange(previous, 24));
                    if (current > previous) visibleSteps++;
                    previous = current;
                }
                Assert.GreaterOrEqual(visibleSteps, 8);
                Assert.AreEqual("24", displayed.GetValue(flow));
            }
            finally { Object.DestroyImmediate(root); }
        }

        [TestCase("0")] [TestCase("1")] [TestCase("9")]
        [TestCase("1234567890123456789012345678901234567890")]
        public void RewardLandsExactlyWithTheCombatSpringAndResetsForTheNextResult(string digits)
        {
            var type = Type.GetType("CursorDashResultScore, Assembly-CSharp", true);
            var result = Activator.CreateInstance(type);
            var value = type.GetProperty("Value");
            var counting = type.GetProperty("Counting");
            var advance = type.GetMethod("Advance");
            var scale = type.GetMethod("Scale");
            var original = BigInteger.Parse(digits);
            type.GetMethod("Begin").Invoke(result, new object[] { original, original * 2, .24d, .32d });
            Assert.AreEqual(original, value.GetValue(result));
            Assert.AreEqual(original > 0, counting.GetValue(result));
            double peak = 1;
            for (int i = 0; i < 60; i++)
            {
                advance.Invoke(result, new object[] { 1d / 30 });
                double size = (double)scale.Invoke(result, new object[] { .22d, 1.22d });
                Assert.That(size, Is.InRange(.98d, 1.22d));
                peak = Math.Max(peak, size);
            }
            Assert.AreEqual(original * 2, value.GetValue(result));
            Assert.IsFalse((bool)counting.GetValue(result));
            Assert.AreEqual(original > 0, peak > 1.01);
            Assert.AreEqual(1d, scale.Invoke(result, new object[] { .22d, 1.22d }));
            type.GetMethod("Begin").Invoke(result, new object[] { new BigInteger(7), new BigInteger(14), .24d, .32d });
            type.GetMethod("Clear").Invoke(result, null);
            advance.Invoke(result, new object[] { 10d });
            Assert.IsFalse((bool)counting.GetValue(result));
            Assert.AreEqual(new BigInteger(7), value.GetValue(result));
        }

        [TestCase(12, 38, 366, 755, 1)] [TestCase(52, 4, 735, 352, 1)]
        [TestCase(48, 108, 1080, 2200, 3)]
        public void CountdownStaysInTheUpperRightSafeArea(int x, int y, int width, int height, int density)
        {
            var safe = new Rect(x, y, width, height);
            var view = Type.GetType("DummyAdView, Assembly-CSharp", true);
            var clock = (Rect)view.GetMethod("ClockBounds", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { safe, (float)density });
            Assert.GreaterOrEqual(clock.width, 48 * density);
            Assert.AreEqual(clock.width, clock.height);
            Assert.Greater(clock.yMin, safe.yMin);
            Assert.Less(clock.xMax, safe.xMax);
            Assert.AreEqual(safe.xMax - clock.xMax, clock.yMin - safe.yMin, .01f);
        }

        [Test] public void AdRingFillsClockwiseFromTwelveOnTheGpu()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                Assert.Ignore("The dial pixel test needs a graphics device.");
            var shader = Resources.Load<Shader>("CursorDash/AdCountdown");
            Assert.IsNotNull(shader);
            Assert.IsTrue(shader.isSupported);
            var material = new Material(shader);
            const int size = 128;
            var target = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            var previous = RenderTexture.active;
            var pixels = new Texture2D(size, size, TextureFormat.RGBA32, false, true);
            try
            {
                var sectors = new[] { new Vector2Int(102,102), new Vector2Int(102,25), new Vector2Int(25,25), new Vector2Int(25,102) };
                for (int quarter = 0; quarter <= 4; quarter++)
                {
                    material.SetFloat("_Progress", quarter / 4f);
                    RenderTexture.active = target;
                    GL.Clear(true, true, Color.clear);
                    GL.PushMatrix();
                    try
                    {
                        GL.LoadPixelMatrix(0, size, size, 0);
                        Graphics.DrawTexture(new Rect(0, 0, size, size), Texture2D.whiteTexture, material);
                    }
                    finally { GL.PopMatrix(); }
                    pixels.ReadPixels(new Rect(0, 0, size, size), 0, 0);
                    pixels.Apply();
                    for (int i = 0; i < sectors.Length; i++)
                    {
                        var color = pixels.GetPixel(sectors[i].x, sectors[i].y);
                        Assert.Greater(color.a, .9f, $"Visible track at sector {i}");
                        Assert.AreEqual(i < quarter, color.g > .65f, $"Fill {quarter}/4, sector {i}");
                    }
                    Assert.Less(pixels.GetPixel(0, 0).a, .01f);
                }
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                Object.DestroyImmediate(pixels);
                Object.DestroyImmediate(material);
            }
        }
    }
}
