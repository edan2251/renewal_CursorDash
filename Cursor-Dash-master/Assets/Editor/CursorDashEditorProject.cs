using System;
using System.IO;
using UnityEditor;
using UnityEngine;

internal static class CursorDashEditorProject
{
    private const string CyberpunkScene = "Assets/Scenes/Cyberpunk.unity";
    private const string CyberpunkGuid = "8bb9b3500bda947a983e7dc9c2ab5071";

    internal static bool IsSourceCheckout()
    {
        DirectoryInfo project = Directory.GetParent(Application.dataPath);
        if (project == null || project.Parent == null ||
            !string.Equals(project.Name, "Cursor-Dash-master", StringComparison.OrdinalIgnoreCase))
            return false;

        string git = Path.Combine(project.Parent.FullName, ".git");
        // A regular checkout has a .git directory. A linked worktree has a .git file.
        return (Directory.Exists(git) || File.Exists(git)) &&
               AssetDatabase.AssetPathToGUID(CyberpunkScene, AssetPathToGUIDOptions.OnlyExistingAssets) == CyberpunkGuid;
    }
}
