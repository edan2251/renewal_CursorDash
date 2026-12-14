using UnityEngine;
using UnityEngine.UI;

/// <summary>A thin circle line that keeps its stroke width at any size (the line icon ring thickens as it grows).</summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class CursorDashRingLine : MaskableGraphic
{
    [SerializeField] private float thickness = 2f;
    public float Thickness { get => thickness; set { thickness = Mathf.Max(.5f, value); SetVerticesDirty(); } }
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        var r = GetPixelAdjustedRect();
        float outer = Mathf.Min(r.width, r.height) * .5f, inner = Mathf.Max(0, outer - thickness);
        int segments = Mathf.Clamp(Mathf.CeilToInt(outer * .8f), 32, 128);
        var c = (Color32)color; Vector2 center = r.center;
        for (int i = 0; i <= segments; i++)
        {
            float a = i * Mathf.PI * 2 / segments; var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            mesh.AddVert(center + d * inner, c, Vector2.zero);
            mesh.AddVert(center + d * outer, c, Vector2.zero);
        }
        for (int i = 0; i < segments; i++) { int k = i * 2; mesh.AddTriangle(k, k + 1, k + 3); mesh.AddTriangle(k, k + 3, k + 2); }
    }
}
