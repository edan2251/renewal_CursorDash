using System.IO;
using UnityEngine;

namespace CursorDash.EditorTools
{
    /// <summary>Folders shared by the CursorDash editor tools.</summary>
    internal static class CursorDashToolPaths
    {
        public const string Menu = "Tools/CursorDash/";
        public const string BuildIdentityAsset = "Assets/Resources/CursorDash/BuildIdentity.txt";

        /// <summary>Unity project folder (the parent of Assets).</summary>
        public static string ProjectRoot => Path.GetFullPath(Path.Combine(Application.dataPath, ".."));

        /// <summary>Git repository root, one level above the Unity project.</summary>
        public static string RepositoryRoot => Path.GetFullPath(Path.Combine(ProjectRoot, ".."));

        /// <summary>Build outputs stay outside Git (the repository ignores /Builds/).</summary>
        public static string BuildsRoot => Path.Combine(RepositoryRoot, "Builds");

        public static string ReportsRoot => Path.Combine(BuildsRoot, "Reports");

        public static string FormatBytes(long bytes)
        {
            if (bytes >= 1L << 30) return (bytes / (double)(1L << 30)).ToString("0.00") + " GB";
            if (bytes >= 1L << 20) return (bytes / (double)(1L << 20)).ToString("0.0") + " MB";
            if (bytes >= 1L << 10) return (bytes / (double)(1L << 10)).ToString("0.0") + " KB";
            return bytes + " B";
        }

        public static long FileSize(string path)
        {
            try { return new FileInfo(path).Length; }
            catch { return 0; }
        }

        public static long DirectorySize(string path)
        {
            if (!Directory.Exists(path)) return 0;
            long total = 0;
            foreach (var file in Directory.GetFiles(path, "*", SearchOption.AllDirectories)) total += FileSize(file);
            return total;
        }
    }
}
