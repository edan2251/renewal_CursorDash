using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace CursorDash.EditorTools
{
    /// <summary>
    /// Which assets and scripts the shipped game actually uses.
    /// Roots: enabled build scenes, every Resources file, always-included shaders, preloaded assets and icons.
    /// Scripts not serialized anywhere count as used when used code names one of their types or extension methods.
    /// </summary>
    internal static class CursorDashAssetGraph
    {
        /// <summary>Copied into every build regardless of references.</summary>
        public static readonly string[] AutoIncludedFolders =
        {
            "Assets/WebGLTemplates/", "Assets/Plugins/", "Assets/StreamingAssets/"
        };

        /// <summary>Third-party packages kept whole; they are not checked file by file.</summary>
        public static readonly string[] PackageFolders =
        {
            "Assets/TextMesh Pro/", "Assets/Demigiant/", "Assets/NaughtyAttributes/", "Assets/ThirdParty/"
        };

        public sealed class Finding
        {
            public string Path;
            public long Bytes;
            public bool IsScript;
        }

        public static bool IsEditorOnly(string path) => path.Contains("/Editor/");
        public static bool IsResources(string path) => path.Contains("/Resources/") && !IsEditorOnly(path);
        public static bool IsAutoIncluded(string path) => AutoIncludedFolders.Any(path.StartsWith);
        public static bool IsPackage(string path) => PackageFolders.Any(path.StartsWith);

        public static IEnumerable<string> AllProjectFiles() =>
            AssetDatabase.GetAllAssetPaths().Where(p => p.StartsWith("Assets/") && !AssetDatabase.IsValidFolder(p));

        public static List<string> CollectBuildRoots()
        {
            var roots = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToList();
            roots.AddRange(AllProjectFiles().Where(IsResources));
            var graphics = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset").FirstOrDefault();
            if (graphics != null)
            {
                var shaders = new SerializedObject(graphics).FindProperty("m_AlwaysIncludedShaders");
                for (int i = 0; shaders != null && i < shaders.arraySize; i++)
                    AddAsset(roots, shaders.GetArrayElementAtIndex(i).objectReferenceValue);
            }
            foreach (var asset in PlayerSettings.GetPreloadedAssets()) AddAsset(roots, asset);
            foreach (var icon in PlayerSettings.GetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, IconKind.Any)) AddAsset(roots, icon);
            return roots.Distinct().ToList();
        }

        public static HashSet<string> CollectBuildDependencies() =>
            new HashSet<string>(AssetDatabase.GetDependencies(CollectBuildRoots().ToArray(), true));

        public static List<Finding> FindUnused()
        {
            var used = CollectBuildDependencies();
            var liveScripts = LiveScripts(used);
            var findings = new List<Finding>();
            foreach (var path in AllProjectFiles())
            {
                if (IsEditorOnly(path) || IsAutoIncluded(path) || IsPackage(path) || path.EndsWith(".asmdef") || path.EndsWith(".asmref")) continue;
                bool script = path.EndsWith(".cs");
                if (script ? liveScripts.Contains(path) : used.Contains(path)) continue;
                findings.Add(new Finding { Path = path, Bytes = CursorDashToolPaths.FileSize(path), IsScript = script });
            }
            return findings.OrderBy(f => f.IsScript).ThenBy(f => f.Path, StringComparer.Ordinal).ToList();
        }

        private static readonly Regex Declaration = new Regex(@"\b(?:class|struct|enum|interface|record)\s+([A-Za-z_]\w*)");
        private static readonly Regex ExtensionMethod = new Regex(@"\bstatic\s+[\w<>\[\],\.\s]+?\s([A-Za-z_]\w*)\s*(?:<[^>]*>)?\s*\(\s*this\s");
        private static readonly Regex Identifier = new Regex(@"[A-Za-z_]\w*");
        private static readonly Regex Comments = new Regex(@"//[^\n]*|/\*.*?\*/", RegexOptions.Singleline);

        /// <summary>Runtime scripts reachable from serialized usage or runtime bootstraps.</summary>
        public static HashSet<string> LiveScripts(HashSet<string> usedAssets)
        {
            var sources = AllProjectFiles().Where(p => p.EndsWith(".cs") && !IsEditorOnly(p) && !IsPackage(p) && !p.StartsWith("Assets/Plugins/"))
                .ToDictionary(p => p, p => Comments.Replace(File.ReadAllText(p), " "));
            var declared = sources.ToDictionary(s => s.Key, s =>
                new HashSet<string>(Declaration.Matches(s.Value).Cast<Match>().Select(m => m.Groups[1].Value)
                    .Concat(ExtensionMethod.Matches(s.Value).Cast<Match>().Select(m => m.Groups[1].Value))));
            var tokens = sources.ToDictionary(s => s.Key, s => new HashSet<string>(Identifier.Matches(s.Value).Cast<Match>().Select(m => m.Value)));

            // Bootstraps and assembly-level attributes run without anyone naming them.
            var live = new HashSet<string>(sources.Keys.Where(p => usedAssets.Contains(p) ||
                sources[p].Contains("RuntimeInitializeOnLoadMethod") || sources[p].Contains("[assembly:")));
            var reached = new HashSet<string>();
            foreach (var path in live) reached.UnionWith(tokens[path]);
            bool changed = true;
            while (changed)
            {
                changed = false;
                foreach (var path in sources.Keys)
                {
                    if (live.Contains(path) || !declared[path].Overlaps(reached)) continue;
                    live.Add(path);
                    reached.UnionWith(tokens[path]);
                    changed = true;
                }
            }
            return live;
        }

        private static void AddAsset(List<string> roots, UnityEngine.Object asset)
        {
            if (asset == null) return;
            string path = AssetDatabase.GetAssetPath(asset);
            if (path.StartsWith("Assets/")) roots.Add(path);
        }
    }

    internal sealed class CursorDashUnusedAssetsWindow : EditorWindow
    {
        private List<CursorDashAssetGraph.Finding> findings;
        private readonly HashSet<string> selected = new HashSet<string>();
        private Vector2 scroll;
        private string message = "";

        [MenuItem(CursorDashToolPaths.Menu + "미사용 에셋 검사", priority = 30)]
        private static void Open()
        {
            var window = GetWindow<CursorDashUnusedAssetsWindow>("CursorDash 미사용");
            window.minSize = new Vector2(560, 400);
            window.Scan();
        }

        private void Scan()
        {
            findings = CursorDashAssetGraph.FindUnused();
            selected.Clear();
            message = "검사 " + DateTime.Now.ToString("HH:mm:ss") + " · 에셋 " + findings.Count(f => !f.IsScript) + "개, 스크립트 " + findings.Count(f => f.IsScript) + "개";
        }

        private void OnGUI()
        {
            EditorGUILayout.HelpBox("빌드 씬·Resources·기본 셰이더·아이콘에서 닿지 않는 파일입니다. Editor 폴더, WebGLTemplates·Plugins·StreamingAssets, 외부 패키지 폴더는 검사하지 않습니다.\n" +
                "문자열 경로(AssetDatabase 경로·Type.GetType 이름)로만 쓰는 파일은 찾지 못하므로, 지우기 전에 확인하세요.", MessageType.None);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("다시 검사")) Scan();
                if (GUILayout.Button("CSV 저장")) SaveCsv();
                using (new EditorGUI.DisabledScope(selected.Count == 0))
                    if (GUILayout.Button("선택 " + selected.Count + "개 휴지통으로")) Trash();
            }
            EditorGUILayout.LabelField(message, EditorStyles.miniLabel);
            if (findings == null) return;
            if (findings.Count == 0)
            {
                EditorGUILayout.HelpBox("미사용 파일이 없습니다.", MessageType.Info);
                return;
            }
            EditorGUILayout.LabelField("합계 " + CursorDashToolPaths.FormatBytes(findings.Sum(f => f.Bytes)));
            scroll = EditorGUILayout.BeginScrollView(scroll);
            foreach (var f in findings)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    bool on = EditorGUILayout.Toggle(selected.Contains(f.Path), GUILayout.Width(18));
                    if (on) selected.Add(f.Path); else selected.Remove(f.Path);
                    GUILayout.Label(f.IsScript ? "스크립트" : "에셋", GUILayout.Width(52));
                    GUILayout.Label(CursorDashToolPaths.FormatBytes(f.Bytes), GUILayout.Width(72));
                    if (GUILayout.Button(f.Path, EditorStyles.label))
                    {
                        var asset = AssetDatabase.LoadMainAssetAtPath(f.Path);
                        if (asset != null) EditorGUIUtility.PingObject(asset);
                    }
                }
            }
            EditorGUILayout.EndScrollView();
        }

        private void SaveCsv()
        {
            string path = Path.Combine(CursorDashToolPaths.ReportsRoot, "unused-assets.csv");
            Directory.CreateDirectory(CursorDashToolPaths.ReportsRoot);
            File.WriteAllLines(path, new[] { "kind,bytes,path" }.Concat(findings.Select(f => (f.IsScript ? "script" : "asset") + "," + f.Bytes + ",\"" + f.Path + "\"")));
            message = "저장: " + path;
            EditorUtility.RevealInFinder(path);
        }

        private void Trash()
        {
            var paths = selected.ToArray();
            if (!EditorUtility.DisplayDialog("휴지통으로 이동", paths.Length + "개 파일을 운영체제 휴지통으로 옮깁니다. Git에 있는 파일은 Git에서도 복구할 수 있습니다.", "이동", "취소")) return;
            var failed = new List<string>();
            AssetDatabase.MoveAssetsToTrash(paths, failed);
            Scan();
            message = (paths.Length - failed.Count) + "개 이동" + (failed.Count > 0 ? ", 실패 " + failed.Count + "개: " + string.Join(", ", failed) : "") + " · " + message;
        }
    }
}
