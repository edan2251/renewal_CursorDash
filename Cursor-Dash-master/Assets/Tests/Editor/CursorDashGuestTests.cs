#if UNITY_EDITOR && UNITY_INCLUDE_TESTS
using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CursorDashTests
{
    public sealed class CursorDashGuestTests
    {
        private static Type Runtime(string name) => Type.GetType(name + ", Assembly-CSharp", true);

        [TestCase("https://game-default-rtdb.asia-southeast1.firebasedatabase.app/", true)]
        [TestCase("https://game.firebaseio.com", true)]
        [TestCase("http://game.firebaseio.com", false)]
        [TestCase("https://game.firebaseio.com/scores.json", false)]
        [TestCase("https://game.firebaseio.com.example.test", false)]
        [TestCase("https://game.firebaseio.com/?auth=test", false)]
        public void DatabaseUrlAcceptsOnlyFirebaseHttpsOrigins(string url, bool valid)
        {
            var args = new object[] { url, null };
            var parse = Runtime("CursorDashGuestSession").GetMethod("TryDatabase", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.AreEqual(valid, parse.Invoke(null, args));
            if (valid) Assert.AreEqual(url.TrimEnd('/'), args[1]);
        }

        [Test]
        public void LoginSceneComesFirstAndHasBothWorkingButtonReferences()
        {
            var paths = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
            Assert.AreEqual("Assets/Scenes/Login.unity", paths[0]);
            Assert.AreEqual("Assets/Scenes/Cyberpunk.unity", paths[1]);
            var preview = EditorSceneManager.OpenPreviewScene(paths[0]);
            try
            {
                var roots = preview.GetRootGameObjects();
                var view = roots.SelectMany(r => r.GetComponentsInChildren(Runtime("CursorDashLoginView"), true)).Single();
                var data = new SerializedObject(view);
                foreach (string field in new[] { "loginButton", "offlineButton", "googleButton", "loginLabel", "offlineLabel", "googleLabel", "status" })
                    Assert.IsNotNull(data.FindProperty(field).objectReferenceValue, field);
                Assert.AreNotSame(data.FindProperty("loginButton").objectReferenceValue, data.FindProperty("offlineButton").objectReferenceValue);
                var buttons = new[] { "loginButton", "googleButton", "offlineButton" }
                    .Select(f => (RectTransform)((Button)data.FindProperty(f).objectReferenceValue).transform).ToArray();
                for (int i = 1; i < buttons.Length; i++)
                    Assert.Greater(buttons[i-1].anchoredPosition.y - buttons[i-1].rect.height / 2,
                        buttons[i].anchoredPosition.y + buttons[i].rect.height / 2);
                Assert.AreEqual(1, roots.SelectMany(r => r.GetComponentsInChildren<EventSystem>()).Count());
                Assert.AreEqual(1, roots.SelectMany(r => r.GetComponentsInChildren<GraphicRaycaster>()).Count());
            }
            finally { EditorSceneManager.ClosePreviewScene(preview); }
        }

        [Test]
        public void OriginalMenuAndRankingPrefabsOwnTheGuestDisplays()
        {
            var main = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/MainMenuView.prefab");
            var menu = new SerializedObject(main.GetComponent(Runtime("CursorDashMainMenuView")));
            Assert.IsNotNull(menu.FindProperty("guestLabel").objectReferenceValue);
            var panel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/SettingsView.prefab");
            var data = new SerializedObject(panel.GetComponent(Runtime("CursorDashSettingsView")));
            var body = (Transform)data.FindProperty("rankingAnimation").objectReferenceValue;
            foreach (string field in new[] { "rankingBestCaption", "cloudPlayer", "cloudScore", "cloudStatus", "guestAction", "guestActionLabel", "googleLink", "googleLinkLabel" })
            {
                var element = data.FindProperty(field).objectReferenceValue as Component;
                Assert.IsNotNull(element, field);
                Assert.IsTrue(element.transform.IsChildOf(body), field);
            }
            Assert.AreNotSame(data.FindProperty("rankingBest").objectReferenceValue, data.FindProperty("cloudScore").objectReferenceValue);
        }

        [Test]
        public void GoogleBestAndGuideResumeByUidWithoutUsingAnotherPlayersDeviceBest()
        {
            var type = Runtime("CursorDashGuestSession");
            var record = Runtime("CursorDashPointsRecord");
            var guide = Runtime("CursorDashSession");
            var progress = Runtime("CursorDashTutorialProgress");
            var current = type.GetProperty("Instance");
            var previous = current.GetValue(null);
            var root = new GameObject("isolated account record test");
            var session = root.AddComponent(type);
            string host = "unit-" + Guid.NewGuid().ToString("N") + ".firebaseio.com";
            string prefix = "CursorDash.Firebase.v1." + host + ".";
            var privateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
            bool replay = (bool)guide.GetField("ReplayTutorial").GetValue(null);
            bool feverReplay = (bool)guide.GetField("ReplayFeverNotice").GetValue(null);
            void SignIn(string user, bool google)
            {
                type.GetField("database", privateInstance).SetValue(session, "https://" + host);
                type.GetField("uid", privateInstance).SetValue(session, user);
                type.GetField("idToken", privateInstance).SetValue(session, "isolated");
                type.GetProperty("IsGoogle").SetValue(session, google);
                type.GetProperty("SigningIn").SetValue(session, true); // Queue writes without contacting a server.
                type.GetMethod("LoadLocalProgress", privateInstance).Invoke(session, new object[] {false});
            }
            object Best() => record.GetMethod("ReadForPlayer").Invoke(null, new object[] {"Cyberpunk"});
            bool Needed() => (bool)guide.GetProperty("FirstGuideNeeded").GetValue(null);
            void Logout() => type.GetMethod("SignOut").Invoke(session, null);
            try
            {
                current.SetValue(null, session);
                guide.GetField("ReplayTutorial").SetValue(null, false);
                guide.GetField("ReplayFeverNotice").SetValue(null, false);
                SignIn("A", false);
                Assert.AreEqual(record.GetMethod("Read").Invoke(null, new object[]{"Cyberpunk"}), Best());
                type.GetMethod("Settle").Invoke(session, new object[]{"Cyberpunk", new System.Numerics.BigInteger(37)});
                guide.GetMethod("SaveChecklist").Invoke(null, new object[]{1,1});
                Logout(); SignIn("A", true);
                Assert.AreEqual("37", Best().ToString());
                Assert.IsTrue(Needed());
                Assert.AreEqual(1, progress.GetProperty("CircleWins").GetValue(type.GetProperty("GuideProgress").GetValue(session)));
                Assert.AreEqual(1, progress.GetProperty("HexWins").GetValue(type.GetProperty("GuideProgress").GetValue(session)));
                guide.GetField("ReplayTutorial").SetValue(null, true);
                guide.GetMethod("SaveChecklist").Invoke(null, new object[]{2,2});
                guide.GetMethod("SetTutorialStatus").Invoke(null, new object[]{"completed"});
                Assert.IsTrue(Needed());
                guide.GetField("ReplayTutorial").SetValue(null, false);
                guide.GetMethod("SaveChecklist").Invoke(null, new object[]{2,2});
                Assert.IsTrue(Needed(), "The final presentation still needs to finish.");
                guide.GetMethod("SetTutorialStatus").Invoke(null, new object[]{"completed"});
                guide.GetMethod("CompleteFeverGuide").Invoke(null,null);
                Logout(); SignIn("B",true);
                Assert.IsNull(Best(), "Unfetched accounts cannot inherit the device score.");
                Assert.IsTrue(Needed());
                Assert.IsTrue((bool)guide.GetProperty("FirstFeverGuideNeeded").GetValue(null));
                Logout(); SignIn("A",true);
                type.GetMethod("Settle").Invoke(session,new object[]{"Cyberpunk", new System.Numerics.BigInteger(3)});
                Assert.AreEqual("37", Best().ToString());
                Assert.IsFalse(Needed());
                Assert.IsFalse((bool)guide.GetProperty("FirstFeverGuideNeeded").GetValue(null));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                current.SetValue(null,previous);
                guide.GetField("ReplayTutorial").SetValue(null,replay);
                guide.GetField("ReplayFeverNotice").SetValue(null,feverReplay);
                foreach (var user in new[]{"A","B"})
                    foreach (var key in new[]{"guide.","best.","profileReady."}) PlayerPrefs.DeleteKey(prefix+key+user);
                PlayerPrefs.Save();
            }
        }

        [TestCase(1, 0, "Practicing")]
        [TestCase(1, 2, "Practicing")]
        [TestCase(2, 2, "Settling")]
        public void RestoredChecklistResumesAtTheRightPhase(int circles,int hexes,string phase)
        {
            var type=Runtime("CursorDashGuideFlow");
            var flow=Activator.CreateInstance(type, circles, hexes);
            Assert.AreEqual(circles,type.GetProperty("CircleWins").GetValue(flow));
            Assert.AreEqual(hexes,type.GetProperty("HexWins").GetValue(flow));
            Assert.AreEqual(phase,type.GetProperty("Current").GetValue(flow).ToString());
        }

        [TestCase("  민지  Kim  ", "민지 Kim")]
        [TestCase("Gamer\n一", "Gamer 一")]
        [TestCase("Ryan\u202eTest", "RyanTest")]
        [TestCase("player@example.test", "")]
        [TestCase(null, "")]
        public void PublicNamesUseDisplayTextAndExcludeEmailAndControls(string input, string expected)
        {
            var method=Runtime("CursorDashGuestSession").GetMethod("PublicGoogleName",BindingFlags.Static|BindingFlags.NonPublic);
            Assert.AreEqual(expected,method.Invoke(null,new object[]{input}));
        }

        [Test]
        public void NameLimitPreservesCompleteTextElements()
        {
            var method=Runtime("CursorDashGuestSession").GetMethod("PublicGoogleName",BindingFlags.Static|BindingFlags.NonPublic);
            string prefix=new string('A',31);
            Assert.AreEqual(prefix,method.Invoke(null,new object[]{prefix + "🌊"}));
            Assert.AreEqual(prefix,method.Invoke(null,new object[]{prefix + "e\u0301"}));
        }

        private static Array ReadRankings(string json, string myUid, bool expectedSuccess = true)
        {
            var method = Runtime("CursorDashGuestSession").GetMethod("TryReadLeaders", BindingFlags.NonPublic | BindingFlags.Static);
            var args = new object[] { json, myUid, null };
            Assert.AreEqual(expectedSuccess, method.Invoke(null, args));
            return (Array)args[2];
        }

        [Test]
        public void BoardSortsNumericScoresSharesTiesAndHighlightsOnlyTheFullUid()
        {
            const string rows = "{\"abcdef-1\":{\"name\":\"Alice\",\"score\":99},\"q\":{\"name\":\"Q\",\"score\":9007199254740991},\"bad\":{\"name\":\"invalid\",\"score\":\"1000\"},\"abcdef-2\":{\"name\":\"Cat\",\"score\":99},\"z\":{\"name\":\"Z\",\"score\":0}}";
            var entries = ReadRankings(rows, "abcdef-1").Cast<object>().ToArray();
            Assert.AreEqual(4, entries.Length);
            var t = entries[0].GetType();
            CollectionAssert.AreEqual(new[] { "Q", "Cat", "Alice", "Z" }, entries.Select(e => t.GetField("Name").GetValue(e)).ToArray());
            CollectionAssert.AreEqual(new[] { 1, 2, 2, 4 }, entries.Select(e => t.GetProperty("Rank").GetValue(e)).ToArray());
            CollectionAssert.AreEqual(new[] { false, false, true, false }, entries.Select(e => t.GetField("IsCurrent").GetValue(e)).ToArray());
        }

        [Test]
        public void BoardIsBoundedAndDistinguishesEmptyDataFromFailedReads()
        {
            var records = Enumerable.Range(0, 12).Select(i => "\"guest" + i + "\":{\"name\":\"guest\",\"score\":" + i + "}");
            var entries = ReadRankings("{" + string.Join(",", records) + "}", "guest0");
            Assert.AreEqual(10, entries.Length);
            var type = entries.GetValue(0).GetType();
            Assert.AreEqual(11L, type.GetField("Score").GetValue(entries.GetValue(0)));
            Assert.AreEqual(2L, type.GetField("Score").GetValue(entries.GetValue(9)));
            Assert.IsFalse(entries.Cast<object>().Any(e => (bool)type.GetField("IsCurrent").GetValue(e)));
            Assert.AreEqual(0, ReadRankings("null", "guest0").Length);
            Assert.AreEqual(0, ReadRankings("{}", "guest0").Length);
            Assert.AreEqual(0, ReadRankings("broken", "guest0", false).Length);
        }

        [Test]
        public void TenAuthoredRankRowsFitBetweenTheHeaderAndThePersonalRecord()
        {
            var panel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/SettingsView.prefab");
            var data = new SerializedObject(panel.GetComponent(Runtime("CursorDashSettingsView")));
            Assert.NotNull(data.FindProperty("rankingNotice").objectReferenceValue);
            var rows = data.FindProperty("rankingRows");
            Assert.AreEqual(10, rows.arraySize);
            float previousBottom = -195f;
            for (int i = 0; i < rows.arraySize; i++)
            {
                var binding = rows.GetArrayElementAtIndex(i);
                var name = (Component)binding.FindPropertyRelative("player").objectReferenceValue;
                var line = (RectTransform)name.transform.parent;
                Assert.LessOrEqual(line.anchoredPosition.y + line.sizeDelta.y / 2, previousBottom);
                previousBottom = line.anchoredPosition.y - line.sizeDelta.y / 2;
                foreach (string field in new[] { "place", "score" })
                    Assert.AreEqual(line, ((Component)binding.FindPropertyRelative(field).objectReferenceValue).transform.parent);
                Assert.IsFalse(new SerializedObject(name).FindProperty("m_isRichText").boolValue);
            }
            var mine = (Component)data.FindProperty("cloudPlayer").objectReferenceValue;
            Assert.Greater(previousBottom, ((RectTransform)mine.transform).anchoredPosition.y + 20);
        }
    }
}
#endif
