using UnityEngine;

/// <summary>Cursor artwork by style; classic keeps the player's own sprite.</summary>
public static class CursorArtwork
{
    private static readonly Sprite[] styles = new Sprite[DashCursor.All.Length];
    public static Sprite For(DashCursor cursor, Sprite original)
    {
        int index = System.Array.IndexOf(DashCursor.All, cursor);
        if (index <= 0) return original;
        if (styles[index] == null) styles[index] = Resources.Load<Sprite>("CursorDash/Cursors/" + cursor.Id);
        return styles[index] != null ? styles[index] : original;
    }
}
