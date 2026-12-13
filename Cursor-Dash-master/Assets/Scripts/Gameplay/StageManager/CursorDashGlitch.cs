using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Real-time text glitch: the glyph quads of a TMP text are cut into horizontal bands that jump sideways,
/// with cyan and pink copies behind the shifted bands. Bands can also drop out, so a text can glitch away
/// or glitch in. Shared by the login wordmark (UI) and the lobby BEST (world).
/// </summary>
public static class CursorDashGlitch
{
    /// <summary>While login covers the lobby BEST stays hidden; releasing it glitches BEST in once.</summary>
    public static bool BestHeld;
    /// <summary>0..1 while BEST glitches in, so the BEST caption fades in with it.</summary>
    public static float BestShown => bestShown;
    internal static float bestShown = 1f;

    private static readonly Color32 Cyan = new Color32(0x19, 0xE3, 0xF0, 0xFF), Pink = new Color32(0xFF, 0x3D, 0xD8, 0xFF);
    private const int Bands = 8;
    private static readonly float[] cuts = new float[Bands + 1];
    private static readonly float[] shift = new float[Bands];
    private static readonly bool[] shown = new bool[Bands];

    public static readonly List<Vector3> Positions = new List<Vector3>(512);
    public static readonly List<Vector4> Uv0 = new List<Vector4>(512);
    public static readonly List<Vector2> Uv1 = new List<Vector2>(512);
    public static readonly List<Color32> Colors = new List<Color32>(512);
    public static readonly List<int> Triangles = new List<int>(768);

    private static float Hash(int seed, int k)
    {
        unchecked
        {
            uint h = (uint)(seed * 73856093) ^ (uint)(k * 19349663) ^ 0x9E3779B9u;
            h ^= h >> 15; h *= 0x2C1B3C6Du; h ^= h >> 12; h *= 0x297A2D39u; h ^= h >> 15;
            return (h & 0xFFFFFF) / 16777215f;
        }
    }

    /// <summary>A new random cut every ~45 ms reads as a glitch; a steady seed would look like a still image.</summary>
    public static int Step(float time) => Mathf.FloorToInt(time / .045f);

    /// <summary>
    /// Fills the shared lists from <paramref name="text"/>'s current geometry. <paramref name="amount"/> 0..1 is how far bands jump
    /// and how strong the colour split is; <paramref name="visible"/> 0..1 is the share of bands drawn.
    /// </summary>
    public static bool Build(TMP_Text text, float amount, float visible, int seed)
    {
        Positions.Clear(); Uv0.Clear(); Uv1.Clear(); Colors.Clear(); Triangles.Clear();
        var info = text == null ? null : text.textInfo;
        if (info == null || info.characterCount == 0 || info.meshInfo == null || info.meshInfo.Length == 0) return false;
        var mesh = info.meshInfo[0];
        if (mesh.vertices == null) return false;

        float low = float.PositiveInfinity, high = float.NegativeInfinity, wide = 0;
        for (int i = 0; i < info.characterCount; i++)
        {
            var c = info.characterInfo[i];
            if (!c.isVisible || c.materialReferenceIndex != 0) continue;
            int v = c.vertexIndex;
            low = Mathf.Min(low, mesh.vertices[v].y); high = Mathf.Max(high, mesh.vertices[v + 1].y);
            wide = Mathf.Max(wide, mesh.vertices[v + 2].x - mesh.vertices[v].x);
        }
        if (high <= low) return false;
        float height = high - low, jump = height * .32f * amount;

        cuts[0] = low; cuts[Bands] = high;
        float total = 0;
        for (int k = 0; k < Bands; k++) { shift[k] = .35f + Hash(seed, k); total += shift[k]; }
        float y = low;
        for (int k = 1; k < Bands; k++) { y += height * shift[k - 1] / total; cuts[k] = y; }
        for (int k = 0; k < Bands; k++)
        {
            float pick = Hash(seed, 31 + k);
            shift[k] = pick < .5f ? 0 : (Hash(seed, 57 + k) * 2 - 1) * jump;
            // The order bands drop out (or come in) is fixed per text, not per step, so a reveal fills in steadily.
            shown[k] = Hash(1234, 89 + k) < visible || visible >= 1;
        }

        for (int pass = 0; pass < 3; pass++)
        {
            // Pass 0/1: coloured copies behind the shifted bands. Pass 2: the white text itself.
            if (pass < 2 && amount <= .02f) continue;
            for (int k = 0; k < Bands; k++)
            {
                if (!shown[k]) continue;
                float dx = shift[k];
                if (pass < 2 && Mathf.Abs(dx) < .001f && Hash(seed, 101 + k) > amount * .6f) continue;
                float split = height * .09f * amount * (pass == 0 ? -1 : 1);
                Color32 tint = pass == 0 ? Cyan : pass == 1 ? Pink : new Color32(255, 255, 255, 255);
                Slice(info, mesh, cuts[k], cuts[k + 1], dx + (pass < 2 ? split : 0), tint, pass < 2 ? .85f * amount : 1f);
            }
        }
        return Positions.Count > 0;
    }

    private static void Slice(TMP_TextInfo info, TMP_MeshInfo mesh, float y0, float y1, float dx, Color32 tint, float alpha)
    {
        for (int i = 0; i < info.characterCount; i++)
        {
            var c = info.characterInfo[i];
            if (!c.isVisible || c.materialReferenceIndex != 0) continue;
            int v = c.vertexIndex;
            Vector3 bl = mesh.vertices[v], tl = mesh.vertices[v + 1], tr = mesh.vertices[v + 2], br = mesh.vertices[v + 3];
            float bottom = bl.y, top = tl.y;
            float s0 = Mathf.Max(y0, bottom), s1 = Mathf.Min(y1, top);
            if (s1 <= s0 || top <= bottom) continue;
            float t0 = (s0 - bottom) / (top - bottom), t1 = (s1 - bottom) / (top - bottom);
            int start = Positions.Count;
            Vector3 offset = new Vector3(dx, 0, 0);
            Positions.Add(Vector3.Lerp(bl, tl, t0) + offset); Positions.Add(Vector3.Lerp(bl, tl, t1) + offset);
            Positions.Add(Vector3.Lerp(br, tr, t1) + offset); Positions.Add(Vector3.Lerp(br, tr, t0) + offset);
            Vector4 u0 = mesh.uvs0[v], u1 = mesh.uvs0[v + 1], u2 = mesh.uvs0[v + 2], u3 = mesh.uvs0[v + 3];
            Uv0.Add(Vector4.Lerp(u0, u1, t0)); Uv0.Add(Vector4.Lerp(u0, u1, t1)); Uv0.Add(Vector4.Lerp(u3, u2, t1)); Uv0.Add(Vector4.Lerp(u3, u2, t0));
            Vector2 w0 = mesh.uvs2[v], w1 = mesh.uvs2[v + 1], w2 = mesh.uvs2[v + 2], w3 = mesh.uvs2[v + 3];
            Uv1.Add(Vector2.Lerp(w0, w1, t0)); Uv1.Add(Vector2.Lerp(w0, w1, t1)); Uv1.Add(Vector2.Lerp(w3, w2, t1)); Uv1.Add(Vector2.Lerp(w3, w2, t0));
            for (int n = 0; n < 4; n++)
            {
                var source = mesh.colors32[v + n];
                Colors.Add(new Color32((byte)(source.r * tint.r / 255), (byte)(source.g * tint.g / 255), (byte)(source.b * tint.b / 255), (byte)(source.a * alpha)));
            }
            Triangles.Add(start); Triangles.Add(start + 1); Triangles.Add(start + 2);
            Triangles.Add(start + 2); Triangles.Add(start + 3); Triangles.Add(start);
        }
    }
}

/// <summary>UI drawing of a glitched TMP text. While it draws, the source text is culled; the source keeps its layout.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class CursorDashGlitchGraphic : MaskableGraphic
{
    private TMP_Text source;
    private float amount, visible = 1;
    private int seed;

    public static CursorDashGlitchGraphic Attach(TMP_Text text)
    {
        var go = new GameObject(text.name + " glitch", typeof(RectTransform));
        var rect = (RectTransform)go.transform;
        rect.SetParent(text.transform, false);
        var pivot = text.rectTransform.pivot;
        rect.anchorMin = rect.anchorMax = pivot; rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = Vector2.zero; rect.sizeDelta = Vector2.zero; // Local origin = the text's own origin.
        var graphic = go.AddComponent<CursorDashGlitchGraphic>();
        graphic.source = text; graphic.raycastTarget = false; graphic.enabled = false;
        return graphic;
    }

    public override Texture mainTexture => source != null && source.font != null ? source.font.atlasTexture : s_WhiteTexture;

    /// <summary>Draw this frame with the given strength; call Stop() to hand back to the plain text.</summary>
    public void Present(float strength, float share, int step)
    {
        if (source == null) return;
        if (!enabled) { enabled = true; material = source.fontSharedMaterial; }
        if (material != source.fontSharedMaterial) material = source.fontSharedMaterial;
        amount = strength; visible = share; seed = step;
        source.canvasRenderer.cull = true;
        SetVerticesDirty();
    }

    public void Stop()
    {
        if (source != null) source.canvasRenderer.cull = false;
        enabled = false;
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (source == null || !CursorDashGlitch.Build(source, amount, visible, seed)) return;
        var vertex = UIVertex.simpleVert;
        for (int i = 0; i < CursorDashGlitch.Positions.Count; i++)
        {
            vertex.position = CursorDashGlitch.Positions[i]; vertex.color = CursorDashGlitch.Colors[i];
            vertex.uv0 = CursorDashGlitch.Uv0[i]; Vector2 w = CursorDashGlitch.Uv1[i]; vertex.uv1 = new Vector4(w.x, w.y, 0, 0);
            vh.AddVert(vertex);
        }
        var t = CursorDashGlitch.Triangles;
        for (int i = 0; i + 2 < t.Count; i += 3) vh.AddTriangle(t[i], t[i + 1], t[i + 2]);
    }
}

/// <summary>World drawing of a glitched TextMeshPro (the lobby BEST). The text's own renderer is hidden while it draws.</summary>
public sealed class CursorDashGlitchMesh
{
    private readonly TextMeshPro source;
    private readonly MeshRenderer view, overlay;
    private readonly Mesh mesh;

    public CursorDashGlitchMesh(TextMeshPro text, MeshRenderer textView)
    {
        source = text; view = textView;
        var go = new GameObject("Glitch", typeof(MeshFilter), typeof(MeshRenderer)) { hideFlags = HideFlags.DontSave };
        go.transform.SetParent(text.transform, false);
        mesh = new Mesh { name = "Score glitch", hideFlags = HideFlags.DontSave };
        mesh.MarkDynamic();
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        overlay = go.GetComponent<MeshRenderer>();
        overlay.enabled = false;
    }

    public void Present(float strength, float share, int step)
    {
        if (source == null) return;
        overlay.sharedMaterial = source.fontSharedMaterial;
        overlay.sortingLayerID = view.sortingLayerID; overlay.sortingOrder = view.sortingOrder;
        mesh.Clear();
        if (CursorDashGlitch.Build(source, strength, share, step))
        {
            mesh.SetVertices(CursorDashGlitch.Positions); mesh.SetUVs(0, CursorDashGlitch.Uv0); mesh.SetUVs(1, CursorDashGlitch.Uv1);
            mesh.SetColors(CursorDashGlitch.Colors); mesh.SetTriangles(CursorDashGlitch.Triangles, 0); mesh.RecalculateBounds();
        }
        overlay.enabled = view.enabled;
        view.forceRenderingOff = true;
    }

    public void Stop()
    {
        if (overlay != null) overlay.enabled = false;
        if (view != null) view.forceRenderingOff = false;
    }

    public void Dispose()
    {
        Stop();
        if (overlay != null) Object.Destroy(overlay.gameObject);
        if (mesh != null) Object.Destroy(mesh);
    }
}
