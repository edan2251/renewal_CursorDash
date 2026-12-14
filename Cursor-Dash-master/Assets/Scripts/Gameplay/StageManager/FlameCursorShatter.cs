using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Three pieces cut from the visible player sprite at impact. Positions are relative to its frozen world pivot.</summary>
internal sealed class FlameCursorShatter
{
    // Long enough, and driven along the hit, that the pieces visibly fly away from what struck the cursor.
    internal const float Lifetime = .60f;
    private const float ImpactSeconds = .04f, SlowSeconds = .14f, SlowSpeed = .30f;
    private const float Separation = .012f;
    private const float FirstSparks = .035f, LastSparks = .075f;

    private struct Vertex
    {
        public Vector2 position, uv;
        public Vertex(Vector2 position, Vector2 uv) { this.position = position; this.uv = uv; }
    }
    private struct Piece
    {
        public int start, end;
        public Vector2 pivot, velocity;
        public float spin;
    }

    private readonly GameObject root;
    private readonly Mesh mesh;
    private readonly Piece[] pieces = new Piece[3];
    private readonly Vector3[] initial, positions;
    private readonly Color32[] colors;
    private readonly Color tint;
    private readonly Vector2 incoming;
    private readonly float span, gain;
    private int sparkWave;

    internal FlameCursorShatter(SpriteRenderer source, Material material, int layer, Vector2 offset, Vector2 incoming, float gain)
    {
        this.incoming = incoming;
        this.gain = gain;
        tint = source.color;
        Sprite sprite = source.sprite;
        Vector2[] vertices = sprite.vertices, uv = sprite.uv;
        ushort[] triangles = sprite.triangles;
        Vector2 center = sprite.bounds.center, extents = sprite.bounds.extents;
        Vector3 WorldVector(Vector2 p) => source.transform.TransformVector(new Vector3(source.flipX ? -p.x : p.x, source.flipY ? -p.y : p.y));
        span = Mathf.Max(.001f, 2 * Mathf.Max(WorldVector(Vector2.right * extents.x).magnitude, WorldVector(Vector2.up * extents.y).magnitude));

        // The first cut separates the tip. The second divides the two wings below it.
        Vector3 Cut(float x, float y, float bias) {
            Vector2 normal = new Vector2(x / extents.x, y / extents.y);
            return new Vector3(normal.x, normal.y, bias - Vector2.Dot(normal, center));
        }
        Vector3 tip = Cut(.18f, 1, -.07f), seam = Cut(1, -.22f, .04f);
        var polygon = new Vertex[6];
        var clipped = new Vertex[6];
        var points = new List<Vector3>();
        var mapping = new List<Vector2>();
        var indices = new List<int>();
        Vector2 side = new Vector2(-incoming.y, incoming.x);
        for (int n = 0; n < pieces.Length; n++) {
            int start = points.Count;
            float area = 0;
            Vector2 weightedCenter = Vector2.zero;
            for (int i = 0; i < triangles.Length; i += 3) {
                for (int j = 0; j < 3; j++) {
                    int index = triangles[i + j];
                    polygon[j] = new Vertex(vertices[index], uv[index]);
                }
                int count = Clip(polygon, 3, clipped, n == 0 ? tip : -tip);
                Vertex[] face = clipped;
                if (n != 0) { count = Clip(clipped, count, polygon, n == 1 ? -seam : seam); face = polygon; }
                if (count < 3) continue;
                int first = points.Count;
                for (int j = 0; j < count; j++) { points.Add(WorldVector(face[j].position)); mapping.Add(face[j].uv); }
                for (int j = 1; j < count - 1; j++) {
                    indices.Add(first); indices.Add(first + j); indices.Add(first + j + 1);
                    Vector3 a = points[first], b = points[first + j], c = points[first + j + 1];
                    float weight = Mathf.Abs(Vector3.Cross(b - a, c - a).z);
                    weightedCenter += (Vector2)(a + b + c) * (weight / 3);
                    area += weight;
                }
            }
            Vector2 pivot = area > 0 ? weightedCenter / area : (Vector2)WorldVector(center);
            Vector2 radial = (pivot - (Vector2)WorldVector(center)).normalized;
            pieces[n] = new Piece {
                start = start, end = points.Count, pivot = pivot,
                velocity = (incoming * (n == 0 ? 16f : 13f) + radial * 2.4f + side * Vector2.Dot(radial, side) * 1.6f) * (span * gain),
                spin = (n == 0 ? 160 : n == 1 ? 410 : -350) * gain
            };
        }
        initial = points.ToArray(); positions = new Vector3[initial.Length]; colors = new Color32[initial.Length];
        mesh = new Mesh {name = "Broken cursor silhouette", hideFlags = HideFlags.DontSave};
        mesh.MarkDynamic(); mesh.SetVertices(points); mesh.SetUVs(0, mapping); mesh.SetTriangles(indices, 0);
        root = new GameObject("Flame cursor fragments") {hideFlags = HideFlags.DontSave, layer = layer};
        if (root.scene != source.gameObject.scene) SceneManager.MoveGameObjectToScene(root, source.gameObject.scene);
        root.transform.position = source.transform.position + (Vector3)offset;
        root.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = root.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.sortingLayerID = source.sortingLayerID;
        renderer.sortingOrder = 46; // In front of the death dim and the laser afterglow.
        var properties = new MaterialPropertyBlock();
        properties.SetTexture("_MainTex", sprite.texture);
        if (sprite.associatedAlphaSplitTexture != null) {
            properties.SetTexture("_AlphaTex", sprite.associatedAlphaSplitTexture); properties.SetFloat("_EnableExternalAlpha", 1);
        }
        renderer.SetPropertyBlock(properties);
        Advance(0, null);
    }

    // Clip the textured triangle in sprite space, interpolating the original atlas UV at every new edge.
    private static int Clip(Vertex[] input, int count, Vertex[] output, Vector3 plane)
    {
        if (count == 0) return 0;
        float Distance(Vector2 p) => p.x * plane.x + p.y * plane.y + plane.z;
        int written = 0;
        Vertex prior = input[count - 1];
        float before = Distance(prior.position);
        for (int i = 0; i < count; i++) {
            Vertex next = input[i];
            float after = Distance(next.position);
            if ((before < 0 && after > 0) || (before > 0 && after < 0)) {
                float t = before / (before - after);
                output[written++] = new Vertex(Vector2.LerpUnclamped(prior.position, next.position, t), Vector2.LerpUnclamped(prior.uv, next.uv, t));
            }
            if (after >= 0) output[written++] = next;
            prior = next; before = after;
        }
        return written;
    }

    // Only the cursor mesh and its sparks use this clock. Integrating the slow window also handles frames crossing either edge.
    internal static float MotionAge(float elapsed) =>
        Mathf.Max(0, elapsed) - (1 - SlowSpeed) * Mathf.Clamp(elapsed - ImpactSeconds, 0, SlowSeconds);

    private static float Travel(float age) => (1 - Mathf.Exp(-3.2f * Mathf.Max(0, age - Separation))) / 3.2f;

    internal void Advance(float age, FlameEmbers embers)
    {
        float travel = Travel(age);
        float squash = .16f * gain * Mathf.Clamp01(age / Separation) * (1 - Mathf.InverseLerp(Separation, .042f, age));
        Color ink = tint;
        ink.a *= 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.25f, Lifetime, age));
        foreach (Piece piece in pieces) {
            Quaternion turn = Quaternion.Euler(0, 0, piece.spin * travel);
            Vector3 shift = piece.pivot + piece.velocity * travel;
            for (int i = piece.start; i < piece.end; i++) {
                Vector3 p = turn * (initial[i] - (Vector3)piece.pivot) + shift;
                positions[i] = p - (Vector3)incoming * (Vector2.Dot(p, incoming) * squash);
                colors[i] = ink;
            }
        }
        mesh.vertices = positions; mesh.colors32 = colors; mesh.RecalculateBounds();
        while (sparkWave < 2 && age >= (sparkWave == 0 ? FirstSparks : LastSparks)) {
            float emissionAge = sparkWave++ == 0 ? FirstSparks : LastSparks;
            embers?.SimulateTo(emissionAge);
            float at = Travel(emissionAge);
            foreach (Piece piece in pieces)
                if (piece.end > piece.start)
                    embers?.ShedCursorSparks((Vector2)root.transform.position + piece.pivot + piece.velocity * at, piece.velocity.normalized, span, Mathf.RoundToInt(4 * gain));
        }
    }

    internal void Dispose()
    {
        if (root != null) {
            root.SetActive(false);
            if (Application.isPlaying) Object.Destroy(root); else Object.DestroyImmediate(root);
        }
        if (Application.isPlaying) Object.Destroy(mesh); else Object.DestroyImmediate(mesh);
    }
}
