using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CursorDash.EditorTools
{
    /// <summary>WebGL release build: records the buildId the game shows, builds the enabled scenes and writes a summary.</summary>
    internal static class CursorDashBuildTool
    {
        public enum Compression { KeepProjectSetting, Brotli, Gzip, Disabled }

        public sealed class Request
        {
            public string BuildId;
            public Compression Compression = Compression.KeepProjectSetting;
            public bool DecompressionFallback;
            public bool Development;
        }

        public static string[] EnabledScenes => EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();

        public static string CurrentBuildId
        {
            get
            {
                var full = Path.Combine(CursorDashToolPaths.ProjectRoot, CursorDashToolPaths.BuildIdentityAsset);
                return File.Exists(full) ? File.ReadAllText(full).Trim() : "";
            }
        }

        public static string SuggestBuildId()
        {
            string sha = Git("rev-parse --short=7 HEAD");
            if (string.IsNullOrEmpty(sha)) sha = "local";
            else if (!string.IsNullOrEmpty(Git("status --porcelain"))) sha += "-dirty";
            return "cursordash-" + DateTime.Now.ToString("yyyyMMdd-HHmm") + "-" + sha;
        }

        public static string OutputFolder(string buildId) => Path.Combine(CursorDashToolPaths.BuildsRoot, "WebGL", buildId);

        /// <summary>Builds and returns the report (null when the request was invalid).</summary>
        public static BuildReport Build(Request request, out string summaryPath)
        {
            summaryPath = null;
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Play 모드를 끈 뒤 빌드하세요.");
            if (string.IsNullOrWhiteSpace(request.BuildId) || request.BuildId.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                throw new ArgumentException("buildId에 파일 이름으로 쓸 수 없는 문자가 있습니다.");
            var scenes = EnabledScenes;
            if (scenes.Length == 0) throw new InvalidOperationException("Build Settings에 켜진 씬이 없습니다.");

            string output = OutputFolder(request.BuildId);
            if (Directory.Exists(output) && Directory.EnumerateFileSystemEntries(output).Any())
                throw new InvalidOperationException("이미 같은 buildId 폴더가 있습니다: " + output);

            string identityPath = Path.Combine(CursorDashToolPaths.ProjectRoot, CursorDashToolPaths.BuildIdentityAsset);
            string previousIdentity = File.Exists(identityPath) ? File.ReadAllText(identityPath) : null;
            var previousCompression = PlayerSettings.WebGL.compressionFormat;
            bool previousFallback = PlayerSettings.WebGL.decompressionFallback;

            BuildReport report = null;
            var started = DateTime.Now;
            var dynamicFonts = SnapshotDynamicFonts();
            try
            {
                File.WriteAllText(identityPath, request.BuildId);
                AssetDatabase.ImportAsset(CursorDashToolPaths.BuildIdentityAsset, ImportAssetOptions.ForceUpdate);
                if (request.Compression != Compression.KeepProjectSetting)
                {
                    PlayerSettings.WebGL.compressionFormat = request.Compression == Compression.Brotli ? WebGLCompressionFormat.Brotli :
                        request.Compression == Compression.Gzip ? WebGLCompressionFormat.Gzip : WebGLCompressionFormat.Disabled;
                    PlayerSettings.WebGL.decompressionFallback = request.DecompressionFallback;
                }
                Directory.CreateDirectory(output);
                report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = output,
                    target = BuildTarget.WebGL,
                    options = request.Development ? BuildOptions.Development : BuildOptions.None
                });
            }
            finally
            {
                RestoreUnchangedFonts(dynamicFonts);
                PlayerSettings.WebGL.compressionFormat = previousCompression;
                PlayerSettings.WebGL.decompressionFallback = previousFallback;
                bool succeeded = report != null && report.summary.result == BuildResult.Succeeded;
                if (!succeeded && previousIdentity != null)
                {
                    // A failed build must not leave a buildId that no shipped build carries.
                    File.WriteAllText(identityPath, previousIdentity);
                    AssetDatabase.ImportAsset(CursorDashToolPaths.BuildIdentityAsset, ImportAssetOptions.ForceUpdate);
                }
            }

            summaryPath = Path.Combine(output, "build-summary.md");
            File.WriteAllText(summaryPath, Summary(request, report, scenes, output, DateTime.Now - started));
            if (report.summary.result == BuildResult.Succeeded)
                CursorDashBuildSizeReport.Write(report, Path.Combine(output, "size-report.md"));
            return report;
        }

        /// <summary>
        /// TMP clears dynamic font data on build and rewrites the file, which only changes line endings.
        /// Remember the original bytes so an unchanged font does not show up as modified in Git.
        /// </summary>
        private static System.Collections.Generic.Dictionary<string, byte[]> SnapshotDynamicFonts()
        {
            var fonts = new System.Collections.Generic.Dictionary<string, byte[]>();
            foreach (var guid in AssetDatabase.FindAssets("t:TMP_FontAsset", new[] { "Assets/Resources" }))
            {
                string full = Path.Combine(CursorDashToolPaths.ProjectRoot, AssetDatabase.GUIDToAssetPath(guid));
                if (File.Exists(full)) fonts[full] = File.ReadAllBytes(full);
            }
            return fonts;
        }

        private static void RestoreUnchangedFonts(System.Collections.Generic.Dictionary<string, byte[]> fonts)
        {
            foreach (var font in fonts)
            {
                if (!File.Exists(font.Key)) continue;
                byte[] now = File.ReadAllBytes(font.Key);
                if (now.SequenceEqual(font.Value)) continue;
                if (Normalize(now) != Normalize(font.Value)) continue; // Real content change: keep it.
                File.WriteAllBytes(font.Key, font.Value);
            }
        }

        private static string Normalize(byte[] bytes) => Encoding.UTF8.GetString(bytes).Replace("\r\n", "\n");

        private static string Summary(Request request, BuildReport report, string[] scenes, string output, TimeSpan elapsed)
        {
            var s = report.summary;
            var text = new StringBuilder();
            text.AppendLine("# CursorDash WebGL 빌드 요약");
            text.AppendLine();
            text.AppendLine("| 항목 | 값 |");
            text.AppendLine("|---|---|");
            text.AppendLine("| buildId | `" + request.BuildId + "` |");
            text.AppendLine("| 결과 | " + s.result + " |");
            text.AppendLine("| 시각 | " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " |");
            text.AppendLine("| 소요 | " + elapsed.TotalSeconds.ToString("0.0") + "초 |");
            text.AppendLine("| Unity | " + Application.unityVersion + " |");
            text.AppendLine("| Git | `" + Git("rev-parse HEAD") + "`" + (string.IsNullOrEmpty(Git("status --porcelain")) ? "" : " (커밋되지 않은 변경 있음)") + " |");
            text.AppendLine("| 압축 | " + (request.Compression == Compression.KeepProjectSetting ? PlayerSettings.WebGL.compressionFormat + " (프로젝트 설정)" : request.Compression + (request.DecompressionFallback ? " + Decompression Fallback" : "")) + " |");
            text.AppendLine("| Development | " + request.Development + " |");
            text.AppendLine("| 오류 / 경고 | " + s.totalErrors + " / " + s.totalWarnings + " |");
            text.AppendLine("| 출력 폴더 | `" + output + "` |");
            text.AppendLine("| 출력 전체 크기 | " + CursorDashToolPaths.FormatBytes(CursorDashToolPaths.DirectorySize(output)) + " |");
            text.AppendLine();
            text.AppendLine("## 씬");
            foreach (var scene in scenes) text.AppendLine("- `" + scene + "`");
            text.AppendLine();
            text.AppendLine("## Build 폴더 파일");
            string buildDir = Path.Combine(output, "Build");
            if (Directory.Exists(buildDir))
                foreach (var file in Directory.GetFiles(buildDir).OrderByDescending(CursorDashToolPaths.FileSize))
                    text.AppendLine("- `" + Path.GetFileName(file) + "` " + CursorDashToolPaths.FormatBytes(CursorDashToolPaths.FileSize(file)));
            var messages = report.steps.SelectMany(step => step.messages)
                .Where(m => m.type == LogType.Error || m.type == LogType.Exception || m.type == LogType.Warning).Take(40).ToArray();
            if (messages.Length > 0)
            {
                text.AppendLine();
                text.AppendLine("## 오류·경고 (최대 40개)");
                foreach (var m in messages) text.AppendLine("- [" + m.type + "] " + m.content.Split('\n')[0]);
            }
            return text.ToString();
        }

        internal static string Git(string arguments)
        {
            try
            {
                using (var process = Process.Start(new ProcessStartInfo("git", "-C \"" + CursorDashToolPaths.RepositoryRoot + "\" " + arguments)
                {
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                }))
                {
                    string output = process.StandardOutput.ReadToEnd().Trim();
                    process.WaitForExit(5000);
                    return process.ExitCode == 0 ? output : "";
                }
            }
            catch
            {
                return "";
            }
        }
    }

    internal sealed class CursorDashBuildWindow : EditorWindow
    {
        private string buildId;
        private CursorDashBuildTool.Compression compression = CursorDashBuildTool.Compression.KeepProjectSetting;
        private bool fallback;
        private bool development;
        private string lastResult = "";

        [MenuItem(CursorDashToolPaths.Menu + "WebGL 빌드", priority = 10)]
        private static void Open()
        {
            var window = GetWindow<CursorDashBuildWindow>("CursorDash 빌드");
            window.minSize = new Vector2(420, 360);
            window.buildId = CursorDashBuildTool.SuggestBuildId();
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("빌드 씬", EditorStyles.boldLabel);
            foreach (var scene in CursorDashBuildTool.EnabledScenes) EditorGUILayout.LabelField("  " + scene);
            EditorGUILayout.Space();

            EditorGUILayout.LabelField("현재 buildId", CursorDashBuildTool.CurrentBuildId);
            using (new EditorGUILayout.HorizontalScope())
            {
                buildId = EditorGUILayout.TextField("새 buildId", buildId);
                if (GUILayout.Button("다시 만들기", GUILayout.Width(80))) buildId = CursorDashBuildTool.SuggestBuildId();
            }
            EditorGUILayout.LabelField("출력 폴더", CursorDashBuildTool.OutputFolder(buildId ?? ""), EditorStyles.wordWrappedMiniLabel);
            EditorGUILayout.Space();

            compression = (CursorDashBuildTool.Compression)EditorGUILayout.EnumPopup("압축", compression);
            using (new EditorGUI.DisabledScope(compression == CursorDashBuildTool.Compression.KeepProjectSetting))
                fallback = EditorGUILayout.Toggle("Decompression Fallback", fallback);
            EditorGUILayout.HelpBox("현재 프로젝트 설정: " + PlayerSettings.WebGL.compressionFormat +
                (PlayerSettings.WebGL.decompressionFallback ? " + Fallback" : "") +
                "\n다른 압축을 고르면 이번 빌드에만 적용하고 끝나면 원래대로 되돌립니다.\nGitHub Pages는 Fallback이 필요하고, Cloudflare는 Brotli 헤더를 붙여 제공합니다.", MessageType.None);
            development = EditorGUILayout.Toggle("Development Build", development);
            EditorGUILayout.Space();

            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode || string.IsNullOrWhiteSpace(buildId)))
            {
                if (GUILayout.Button("빌드", GUILayout.Height(32))) RunBuild();
            }
            if (!string.IsNullOrEmpty(lastResult)) EditorGUILayout.HelpBox(lastResult, MessageType.Info);
        }

        private void RunBuild()
        {
            if (!EditorUtility.DisplayDialog("WebGL 빌드",
                "buildId `" + buildId + "`를 기록하고 빌드합니다.\n" + CursorDashBuildTool.OutputFolder(buildId), "빌드", "취소")) return;
            try
            {
                var report = CursorDashBuildTool.Build(new CursorDashBuildTool.Request
                {
                    BuildId = buildId,
                    Compression = compression,
                    DecompressionFallback = fallback,
                    Development = development
                }, out var summaryPath);
                lastResult = report.summary.result + " — 오류 " + report.summary.totalErrors + " / 경고 " + report.summary.totalWarnings + "\n" + summaryPath;
                if (report.summary.result == BuildResult.Succeeded) EditorUtility.RevealInFinder(summaryPath);
            }
            catch (Exception e)
            {
                lastResult = "빌드하지 못했습니다: " + e.Message;
                UnityEngine.Debug.LogException(e);
            }
            buildId = CursorDashBuildTool.SuggestBuildId();
        }
    }
}
