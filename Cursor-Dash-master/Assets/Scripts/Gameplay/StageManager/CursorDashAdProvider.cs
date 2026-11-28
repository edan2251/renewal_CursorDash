using System;
using UnityEngine;

// Assign a concrete SDK adapter on StageManager to replace the included dummy.
public abstract class CursorDashAdProvider : MonoBehaviour, ICursorDashAdProvider
{
    public abstract bool IsReady(CursorDashAdKind kind);
    public abstract bool TryShow(CursorDashAdKind kind, Action displayed, Action<bool> closed);
}
