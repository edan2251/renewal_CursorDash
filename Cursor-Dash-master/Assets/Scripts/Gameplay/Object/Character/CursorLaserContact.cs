using System.Collections.Generic;
using UnityEngine;

// First contact along a finite beam. The surface and tangent also place the block sparks.
internal struct CursorLaserContact
{
    public bool hit;
    public float along;
    public Vector2 surface, tangent;

    public void Consider(Vector2 start, Vector2 end, Vector2 a, Vector2 b, float beamRadius, float halfWidth)
    {
        Vector2 axis = b - a;
        float length = axis.magnitude;
        if (length < .00001f) return;
        axis /= length;
        Vector2 normal = new Vector2(-axis.y, axis.x);
        Vector2 center = (a + b) * .5f;
        Vector2 from = start - center, to = end - center;
        if (!FeverContactMath.Sweep(Vector2.Dot(from, axis), Vector2.Dot(from, normal),
                Vector2.Dot(to, axis), Vector2.Dot(to, normal), length * .5f, 0,
                beamRadius + halfWidth, out double entry) || (hit && entry >= along)) return;

        along = (float)entry;
        hit = true;
        Vector2 beamCenter = Vector2.Lerp(start, end, along);
        Vector2 nearest = a + axis * Mathf.Clamp(Vector2.Dot(beamCenter - a, axis), 0, length);
        Vector2 outward = beamCenter - nearest;
        if (outward.sqrMagnitude < .000001f) outward = Vector2.Dot(normal, end - start) > 0 ? -normal : normal;
        outward.Normalize();
        surface = nearest + outward * halfWidth;
        tangent = new Vector2(-outward.y, outward.x);
        if (Vector2.Dot(tangent, axis) < 0) tangent = -tangent;
    }
}

// The sprite's lower outline goes from one rear wing through the notch to the other wing.
// Cache the imported contour in sprite space. Rotation, scale and renderer flips remain live.
internal sealed class CursorRearGuard
{
    private Sprite sprite;
    private readonly List<Vector2> outline = new List<Vector2>();
    private Vector2[] world;
    private int rearStart, rearEdges;
    private float winding;

    private void ReadOutline(Sprite source)
    {
        sprite = source;
        outline.Clear();
        if (source.GetPhysicsShapeCount() > 0) source.GetPhysicsShape(0, outline);
        if (outline.Count < 3)
        {
            Bounds bounds = source.bounds;
            outline.Clear();
            outline.Add(new Vector2(bounds.min.x, bounds.min.y));
            outline.Add(new Vector2(bounds.max.x, bounds.min.y));
            outline.Add(new Vector2(bounds.max.x, bounds.max.y));
            outline.Add(new Vector2(bounds.min.x, bounds.max.y));
        }
        int left = 0, right = 0, nose = 0;
        float area = 0;
        for (int i = 0; i < outline.Count; i++)
        {
            Vector2 p = outline[i], next = outline[(i + 1) % outline.Count];
            area += p.x * next.y - p.y * next.x;
            if (p.x < outline[left].x || (p.x == outline[left].x && p.y < outline[left].y)) left = i;
            if (p.x > outline[right].x || (p.x == outline[right].x && p.y < outline[right].y)) right = i;
            if (p.y > outline[nose].y) nose = i;
        }
        int count = outline.Count;
        int leftToRight = (right - left + count) % count;
        bool noseBetween = (nose - left + count) % count < leftToRight;
        rearStart = noseBetween ? right : left;
        rearEdges = noseBetween ? count - leftToRight : leftToRight;
        winding = Mathf.Sign(area);
        world = new Vector2[count];
    }

    public bool TryHit(SpriteRenderer view, Vector2 start, Vector2 end, float beamRadius, out CursorLaserContact rear, Sprite guardShape = null)
    {
        rear = default;
        if (view == null || !view.enabled || view.forceRenderingOff || !view.gameObject.activeInHierarchy || view.sprite == null) return false;
        Sprite shape = guardShape != null ? guardShape : view.sprite;
        if (sprite != shape) ReadOutline(shape);
        Vector2 flip = new Vector2(view.flipX ? -1 : 1, view.flipY ? -1 : 1);
        var pose = view.transform;
        Vector2 localStart = Vector2.Scale(pose.InverseTransformPoint(start), flip);
        for (int i = 0; i < outline.Count; i++)
            world[i] = pose.TransformPoint(Vector2.Scale(outline[i], flip));

        CursorLaserContact front = default;
        for (int offset = 0; offset < outline.Count; offset++)
        {
            int i = (rearStart + offset) % outline.Count, j = (i + 1) % outline.Count;
            if (offset < rearEdges)
            {
                // A beam travelling out through the back of the cursor cannot be parried from inside.
                Vector2 edge = outline[j] - outline[i], from = localStart - outline[i];
                if (winding * (edge.x * from.y - edge.y * from.x) <= .000001f)
                    rear.Consider(start, end, world[i], world[j], beamRadius, 0);
            }
            else
            {
                if (!rear.hit) return false;
                front.Consider(start, end, world[i], world[j], beamRadius, 0);
            }
        }
        return rear.hit && (!front.hit || rear.along <= front.along + .000001f);
    }
}
