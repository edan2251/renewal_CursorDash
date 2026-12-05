using System.Collections.Generic;
using UnityEngine;

// Samples the visible head independently of the tail and laser guard. All three player sprites have imported outlines.
internal sealed class FlameCrossHead
{
    private const float Scale = .90f;
    private const float MaxTurnPerSweep = 4f;
    private struct Pose
    {
        public Vector2 head, center;
        public Quaternion rotation;
        public Vector3 x, y;

        public Pose(SpriteRenderer view, Vector2 anchor)
        {
            var t = view.transform;
            Vector2 flip = new Vector2(view.flipX ? -1 : 1, view.flipY ? -1 : 1);
            head = anchor;
            center = t.TransformPoint(Vector2.Scale(view.sprite.bounds.center, flip));
            rotation = t.rotation;
            Quaternion inverse = Quaternion.Inverse(rotation);
            x = inverse * t.TransformVector(Vector3.right * flip.x);
            y = inverse * t.TransformVector(Vector3.up * flip.y);
        }
    }

    private Sprite sprite;
    private SpriteRenderer renderer;
    private Vector2[] local, start, end;
    private int[] nextVertex;
    private bool valid, flipX, flipY;
    private Pose previous, current;

    internal void Reset() => valid = false;
    internal Vector2 HeadAt(float fraction) => Vector2.Lerp(previous.head, current.head, fraction);

    internal bool Sample(SpriteRenderer view, Vector2 anchor)
    {
        if (view == null || !view.enabled || !view.gameObject.activeInHierarchy || view.forceRenderingOff || view.sprite == null) {
            Reset();
            return false;
        }
        bool changed = sprite != view.sprite;
        if (changed) ReadShape(view.sprite);
        var pose = new Pose(view, anchor);
        previous = valid && !changed && renderer == view && flipX == view.flipX && flipY == view.flipY ? current : pose;
        current = pose;
        renderer = view;
        flipX = view.flipX;
        flipY = view.flipY;
        valid = local.Length > 0;
        return valid;
    }

    private void ReadShape(Sprite source)
    {
        sprite = source;
        var points = new List<Vector2>();
        var links = new List<int>();
        Vector2 center = source.bounds.center;
        void AddLoop(IList<Vector2> loop)
        {
            if (loop.Count < 3) return;
            int first = points.Count;
            for (int i = 0; i < loop.Count; i++) {
                points.Add((loop[i] - center) * Scale);
                links.Add(first + (i + 1) % loop.Count);
            }
        }
        var outline = new List<Vector2>();
        for (int i = 0; i < source.GetPhysicsShapeCount(); i++) {
            source.GetPhysicsShape(i, outline);
            AddLoop(outline);
        }
        if (points.Count == 0) {
            // Sprites without a physics outline can still supply their rendered triangles.
            var vertices = source.vertices;
            var indices = source.triangles;
            var triangle = new Vector2[3];
            for (int i = 0; i < indices.Length; i += 3) {
                for (int j = 0; j < 3; j++) triangle[j] = vertices[indices[i+j]];
                AddLoop(triangle);
            }
        }
        local = points.ToArray();
        nextVertex = links.ToArray();
        start = new Vector2[local.Length];
        end = new Vector2[local.Length];
    }

    private void Project(float t, Vector2 origin, Vector2 axis, float halfSide, Vector2[] output)
    {
        Vector2 side = new Vector2(axis.y, -axis.x);
        Vector2 OnFace(Vector2 v) => new Vector2(Vector2.Dot(v, axis), Vector2.Dot(v, side)) / halfSide;
        Vector2 center = OnFace(Vector2.Lerp(previous.center, current.center, t) - origin);
        Quaternion rotation = Quaternion.Slerp(previous.rotation, current.rotation, t);
        Vector2 x = OnFace(rotation * Vector3.Lerp(previous.x, current.x, t));
        Vector2 y = OnFace(rotation * Vector3.Lerp(previous.y, current.y, t));
        for (int i = 0; i < local.Length; i++) output[i] = center + x * local[i].x + y * local[i].y;
    }

    internal bool SweepFace(Vector2 origin, Vector2 axis, float halfSide, float reach, float age0, float age1, out float frameHit)
    {
        frameHit = 1;
        float fromAge = Mathf.Max(age0, 0), toAge = Mathf.Min(age1, FlameCrossPose.ReleaseSeconds);
        if (!valid || reach <= 1 || toAge < fromAge || fromAge >= FlameCrossPose.ReleaseSeconds) return false;
        float from = age0 == age1 ? 1 : Mathf.InverseLerp(age0, age1, fromAge);
        float to = age0 == age1 ? 1 : Mathf.InverseLerp(age0, age1, toAge);
        // A sharp turn sweeps the wings in an arc, even when the head's center stays still.
        float turn = Quaternion.Angle(previous.rotation, current.rotation) * (to - from);
        int steps = Mathf.Max(1, Mathf.CeilToInt(turn / MaxTurnPerSweep));
        float t = from, age = fromAge;
        Project(t, origin, axis, halfSide, start);
        for (int i = 1; i <= steps; i++) {
            float progress = i / (float)steps;
            float nextT = Mathf.Lerp(from, to, progress), nextAge = Mathf.Lerp(fromAge, toAge, progress);
            Project(nextT, origin, axis, halfSide, end);
            if (FlameCrossFront.Sweep(start, end, nextVertex, age, nextAge, reach, out float hit)) {
                frameHit = Mathf.Lerp(t, nextT, hit);
                return true;
            }
            var swap = start; start = end; end = swap;
            t = nextT; age = nextAge;
        }
        return false;
    }
}
