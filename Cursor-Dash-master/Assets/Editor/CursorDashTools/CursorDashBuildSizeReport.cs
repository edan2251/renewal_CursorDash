using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Profiling;

namespace CursorDash.EditorTools
{
    /// <summary>What takes space in a build: packed sizes from a real build, or a source-size estimate without one.</summary>
    internal static class CursorDashBuildSizeReport
    {
        public sealed class Entry
        {
            public string Path;
            public string Type;
            public long Bytes;
            public string Note = "";
        }

        public sealed class Result
        {
            public string Title;
            public string Source;
            public List<Entry> Assets = new List<Entry>();
            public List<Entry> OutputFiles = new List<Entry>();
            public long AssetTotal => Assets.Sum(a => a.Bytes);
        }

        [MenuItem(CursorDashToolPaths.Menu + "용량 리포트/최근 빌드 기준", priority = 20)]
        private static void FromLatestBuild()
        {
            var report = BuildReport.GetLatestReport();
            if (report == null)
            {
                EditorUtility.DisplayDialog("용량 리포트", "최근 빌드 기록이 없습니다. 먼저 Tools → CursorDash → WebGL 빌드를 실행하세요.", "확인");
                return;
            }
            var result = FromReport(report);
            string path = Path.Combine(CursorDashToolPaths.ReportsRoot, "size-latest-build.md");
            Save(result, path);
            CursorDashSizeReportWindow.Show(result, path);
        }

        [MenuItem(CursorDashToolPaths.Menu + "용량 리포트/빌드 없이 예상", priority = 21)]
        private static void Estimate()
        {
            var result = EstimateFromDependencies();
            string path = Path.Combine(CursorDashToolPaths.ReportsRoot, "size-estimate.md");
            Save(result, path);
            CursorDashSizeReportWindow.Show(result, path);
        }

        public static void Write(BuildReport report, string path)
        {
            var result = FromReport(report);
            Save(result, path);
            Save(result, Path.Combine(CursorDashToolPaths.ReportsRoot, "size-latest-build.md"));
        }

        public static Result FromReport(BuildReport report)
        {
            var result = new Result
            {
                Title = "빌드 용량 (실제 빌드)",
                Source = report.summary.outputPath + " · " + report.summary.buildEndedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm") +
                    "\n\n에셋 크기는 .data 파일로 묶이기 전(압축 전) 크기다. 실제 .data 파일은 더 작을 수 있다."
            };
            var bySource = new Dictionary<string, Entry>();
            foreach (var file in report.packedAssets)
            foreach (var info in file.contents)
            {
                string key = string.IsNullOrEmpty(info.sourceAssetPath) ? "(내장/생성 리소스)" : info.sourceAssetPath;
                if (!bySource.TryGetValue(key, out var entry))
                {
                    // One source file packs several objects (a font asset holds its atlas and material); label it by its main asset.
                    var main = key.StartsWith("Assets/") ? AssetDatabase.GetMainAssetTypeAtPath(key) : null;
                    bySource[key] = entry = new Entry { Path = key, Type = main != null ? main.Name : info.type != null ? info.type.Name : "" };
                }
                entry.Bytes += (long)info.packedSize;
            }
            result.Assets = bySource.Values.OrderByDescending(e => e.Bytes).ToList();
            string buildDir = Path.Combine(report.summary.outputPath, "Build");
            if (Directory.Exists(buildDir))
                result.OutputFiles = Directory.GetFiles(buildDir)
                    .Select(f => new Entry { Path = System.IO.Path.GetFileName(f), Bytes = CursorDashToolPaths.FileSize(f) })
                    .OrderByDescending(e => e.Bytes).ToList();
            return result;
        }

        /// <summary>Source file sizes of everything the build pulls in. Textures show their imported runtime size instead.</summary>
        public static Result EstimateFromDependencies()
        {
            var result = new Result { Title = "빌드 용량 예상 (빌드 없이)", Source = "빌드 씬 + Resources 의존성 · 원본 파일 크기" };
            foreach (var path in CursorDashAssetGraph.CollectBuildDependencies().Where(p => p.StartsWith("Assets/") && !p.EndsWith(".cs")))
            {
                var type = AssetDatabase.GetMainAssetTypeAtPath(path);
                var entry = new Entry { Path = path, Type = type != null ? type.Name : "", Bytes = CursorDashToolPaths.FileSize(path) };
                if (type == typeof(Texture2D))
                {
                    var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                    if (texture != null)
                    {
                        entry.Note = texture.width + "×" + texture.height + " " + texture.format + " · 원본 " + CursorDashToolPaths.FormatBytes(entry.Bytes);
                        entry.Bytes = Profiler.GetRuntimeMemorySizeLong(texture);
                    }
                }
                else if (type == typeof(AudioClip) && AssetImporter.GetAtPath(path) is AudioImporter audio)
                {
                    var settings = audio.GetOverrideSampleSettings(BuildTargetGroup.WebGL.ToString());
                    entry.Note = settings.loadType + " · " + settings.compressionFormat + " · 품질 " + settings.quality.ToString("0.00");
                }
                result.Assets.Add(entry);
            }
            result.Assets = result.Assets.OrderByDescending(e => e.Bytes).ToList();
            return result;
        }

        public static void Save(Result result, string path)
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
            var text = new StringBuilder();
            text.AppendLine("# " + result.Title);
            text.AppendLine();
            text.AppendLine(result.Source);
            text.AppendLine();
            if (result.OutputFiles.Count > 0)
            {
                text.AppendLine("## Build 폴더 파일");
                foreach (var f in result.OutputFiles) text.AppendLine("- `" + f.Path + "` " + CursorDashToolPaths.FormatBytes(f.Bytes));
                text.AppendLine();
            }
            text.AppendLine("## 종류별 합계");
            text.AppendLine("| 종류 | 개수 | 크기 |");
            text.AppendLine("|---|---:|---:|");
            foreach (var group in result.Assets.GroupBy(a => a.Type).OrderByDescending(g => g.Sum(a => a.Bytes)))
                text.AppendLine("| " + (string.IsNullOrEmpty(group.Key) ? "-" : group.Key) + " | " + group.Count() + " | " + CursorDashToolPaths.FormatBytes(group.Sum(a => a.Bytes)) + " |");
            text.AppendLine("| **합계** | " + result.Assets.Count + " | " + CursorDashToolPaths.FormatBytes(result.AssetTotal) + " |");
            text.AppendLine();
            text.AppendLine("## 큰 에셋 상위 50");
            text.AppendLine("| 크기 | 종류 | 경로 | 비고 |");
            text.AppendLine("|---:|---|---|---|");
            foreach (var a in result.Assets.Take(50))
                text.AppendLine("| " + CursorDashToolPaths.FormatBytes(a.Bytes) + " | " + a.Type + " | `" + a.Path + "` | " + a.Note + " |");
            File.WriteAllText(path, text.ToString());
        }
    }

    internal sealed class CursorDashSizeReportWindow : EditorWindow
    {
        private CursorDashBuildSizeReport.Result result;
        private string savedPath;
        private Vector2 scroll;

        public static void Show(CursorDashBuildSizeReport.Result result, string savedPath)
        {
            var window = GetWindow<CursorDashSizeReportWindow>("CursorDash 용량");
            window.result = result;
            window.savedPath = savedPath;
            window.minSize = new Vector2(560, 400);
        }

        private void OnGUI()
        {
            if (result == null)
            {
                EditorGUILayout.HelpBox("Tools → CursorDash → 용량 리포트에서 실행하세요.", MessageType.Info);
                return;
            }
            EditorGUILayout.LabelField(result.Title, EditorStyles.boldLabel);
            EditorGUILayout.LabelField(result.Source, EditorStyles.wordWrappedMiniLabel);
            EditorGUILayout.LabelField("에셋 합계", CursorDashToolPaths.FormatBytes(result.AssetTotal) + " (" + result.Assets.Count + "개)");
            foreach (var f in result.OutputFiles) EditorGUILayout.LabelField("  " + f.Path, CursorDashToolPaths.FormatBytes(f.Bytes));
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField("저장: " + savedPath, EditorStyles.miniLabel);
                if (GUILayout.Button("폴더 열기", GUILayout.Width(80))) EditorUtility.RevealInFinder(savedPath);
            }
            EditorGUILayout.Space();
            scroll = EditorGUILayout.BeginScrollView(scroll);
            foreach (var a in result.Assets.Take(200))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label(CursorDashToolPaths.FormatBytes(a.Bytes), GUILayout.Width(80));
                    GUILayout.Label(a.Type, GUILayout.Width(110));
                    if (GUILayout.Button(new GUIContent(a.Path, a.Note), EditorStyles.label))
                    {
                        var asset = AssetDatabase.LoadMainAssetAtPath(a.Path);
                        if (asset != null) EditorGUIUtility.PingObject(asset);
                    }
                }
            }
            EditorGUILayout.EndScrollView();
        }
    }
}
