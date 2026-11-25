using UnityEngine;
using UnityEngine.UI;

/// <summary>Static four-corner gradient on the login Canvas, without the gameplay camera or its effects.</summary>
public sealed class CursorDashLoginBackdrop : MaskableGraphic
{
    [SerializeField] private Color upperLeft = new Color(.115f, .065f, .205f);
    [SerializeField] private Color upperRight = new Color(.027f, .055f, .105f);
    [SerializeField] private Color lowerLeft = new Color(.023f, .045f, .085f);
    [SerializeField] private Color lowerRight = new Color(.025f, .15f, .18f);

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        var r = rectTransform.rect;
        mesh.Clear();
        mesh.AddVert(new Vector3(r.xMin, r.yMin), lowerLeft, Vector2.zero);
        mesh.AddVert(new Vector3(r.xMin, r.yMax), upperLeft, Vector2.up);
        mesh.AddVert(new Vector3(r.xMax, r.yMax), upperRight, Vector2.one);
        mesh.AddVert(new Vector3(r.xMax, r.yMin), lowerRight, Vector2.right);
        mesh.AddTriangle(0, 1, 2);
        mesh.AddTriangle(2, 3, 0);
    }
}
