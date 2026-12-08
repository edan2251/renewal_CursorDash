using UnityEngine;
using UnityEngine.UI;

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

// Arc length keeps the head at the same speed through both lobes and the crossing.
internal sealed class CursorFigureEight
{
    private const int Steps = 192;
    private const float Turn = 2f * Mathf.PI;
    private readonly float[] distances = new float[Steps + 1];
    private Vector2 radius;
    internal float Length => distances[Steps];

    internal void Resize(Vector2 next)
    {
        if (next == radius) return;
        radius = next;
        Vector2 last = Point(0);
        for (int i = 1; i <= Steps; i++)
        {
            Vector2 point = Point(Turn * i / Steps);
            distances[i] = distances[i - 1] + Vector2.Distance(last, point);
            last = point;
        }
    }

    private Vector2 Point(float t) => new Vector2(radius.x * Mathf.Sin(t), radius.y * Mathf.Sin(2f * t));
    internal Vector2 Sample(float distance, out Vector2 tangent)
    {
        float d = Mathf.Repeat(distance, Mathf.Max(.001f, Length));
        int lo = 0, hi = Steps;
        while (hi - lo > 1)
        {
            int mid = (lo + hi) / 2;
            if (distances[mid] <= d) lo = mid; else hi = mid;
        }
        float f = Mathf.InverseLerp(distances[lo], distances[hi], d);
        float t = Turn * (lo + f) / Steps;
        tangent = new Vector2(radius.x * Mathf.Cos(t), 2f * radius.y * Mathf.Cos(2f * t)).normalized;
        return Point(t);
    }
}

public sealed class CursorPathPreview : MaskableGraphic
{
    private const int RibbonSteps = 56;
    private readonly CursorFigureEight path = new CursorFigureEight();
    private DashCursor style = DashCursor.All[0];
    private PlayerCharacterController player;
    private PlayerCharacterAfterImage afterImage;
    private Image head;
    private Camera boardCamera;
    private float distance, trailLength, halfWidth;
    private Gradient fade;

    public void Initialize(Image artwork) { head = artwork; raycastTarget = false; }
    public void Select(DashCursor cursor, Sprite sprite)
    {
        style = cursor;
        head.sprite = sprite;
        head.enabled = sprite != null;
        if (sprite != null) head.rectTransform.pivot = sprite.pivot / sprite.rect.size;
        SetVerticesDirty();
    }

    private void LateUpdate()
    {
        if (head == null) return;
        if (player == null)
        {
            player = PlayerCharacterController.instance;
            if (player == null) return;
            afterImage = player.GetComponent<PlayerCharacterAfterImage>();
        }
        if (head.sprite == null && player.BaseArtwork != null) Select(style, CursorArtwork.For(style, player.BaseArtwork));
        if (boardCamera == null) boardCamera = StageManager.instance?.Feedback?.Distortion?.UiCamera ?? Camera.main;
        var visual = player.CursorVisual;
        if (boardCamera == null || visual == null || head.sprite == null || afterImage == null) return;

        var eventCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        Vector3 world = player.transform.position;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, boardCamera.WorldToScreenPoint(world), eventCamera, out var origin);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, boardCamera.WorldToScreenPoint(world + boardCamera.transform.up), eventCamera, out var unit);
        float perUnit = Vector2.Distance(origin, unit);
        var sprite = head.sprite;
        Vector3 scale = visual.transform.lossyScale;
        head.rectTransform.sizeDelta = Vector2.Scale(sprite.rect.size / sprite.pixelsPerUnit,
            new Vector2(Mathf.Abs(scale.x), Mathf.Abs(scale.y))) * perUnit;
        head.color = visual.color;
        float speed = player.MoveSpeed * perUnit;
        trailLength = speed * afterImage.LifetimeFor(style);
        var ribbon = afterImage.DisplayRenderer;
        halfWidth = ribbon != null ? .5f * ribbon.startWidth * perUnit : 0f;
        fade = afterImage.DisplayGradient;

        Vector2 size = rectTransform.rect.size;
        float oldLength = path.Length;
        path.Resize(new Vector2(Mathf.Min(size.x * .46f, size.y * 1.18f), size.y * .41f));
        if (path.Length < 1f) return;
        if (oldLength > 0 && oldLength != path.Length) distance *= path.Length / oldLength;
        distance = Mathf.Repeat(distance + speed * Time.unscaledDeltaTime, path.Length);
        Vector2 position = path.Sample(distance, out var direction);
        var rotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f);
        var childOffset = player.transform.InverseTransformPoint(visual.transform.position);
        head.rectTransform.anchoredPosition = position + (Vector2)(rotation * (childOffset * perUnit));
        head.rectTransform.localRotation = rotation * visual.transform.localRotation;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (path.Length < 1f || fade == null || halfWidth <= 0) return;
        for (int i = 0; i <= RibbonSteps; i++)
        {
            float age = (float)i / RibbonSteps;
            Vector2 point = path.Sample(distance - age * trailLength, out var direction);
            Vector2 edge = new Vector2(-direction.y, direction.x) * halfWidth;
            Color tint = fade.Evaluate(age);
            mesh.AddVert(point - edge, tint, Vector2.zero);
            mesh.AddVert(point + edge, tint, Vector2.up);
            if (i == 0) continue;
            int v = 2 * i;
            mesh.AddTriangle(v - 2, v - 1, v); mesh.AddTriangle(v, v - 1, v + 1);
        }
    }
}
