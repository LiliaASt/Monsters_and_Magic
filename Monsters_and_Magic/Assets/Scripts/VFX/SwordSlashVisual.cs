using UnityEngine;
using UnityEngine.Rendering;

internal enum SwordSlashShape
{
    Sweep,
    Thrust,
    Echo,
    Counter,
    ThrustWave
}

[DisallowMultipleComponent]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public sealed class SwordSlashVisual : MonoBehaviour
{
    internal const string ShaderName = "Monsters and Magic/VFX/Sword Slash";
    private const int TrailSegments = 18;
    private const float StrokeEnd = .62f;
    private const float TrailSpan = .57f;
    private static readonly (Vector2[] Uv, int[] Triangles) TrailTopology = CreateTrailTopology();

    [SerializeField] private MeshRenderer bladeSource;

    private readonly Vector3[] vertices = new Vector3[(TrailSegments + 1) * 3];
    private readonly Color[] colors = new Color[(TrailSegments + 1) * 3];
    private MeshRenderer trailRenderer;
    private MeshRenderer blade;
    private Mesh trail;
    private SwordSlashShape shape;
    private float elapsed;
    private float duration;
    private float extent;
    private float bladeScale;
    private float bladeTipHeight;
    private Color trailColor;

    internal float Reach { get; private set; }
    internal float Extent => extent;
    private bool IsStrip => shape is SwordSlashShape.Thrust or SwordSlashShape.ThrustWave;

    private void Awake()
    {
        trailRenderer = GetComponent<MeshRenderer>();
        trail = new Mesh { name = "Blade trail", hideFlags = HideFlags.DontSave };
        trail.MarkDynamic();
        trail.vertices = vertices;
        trail.uv = TrailTopology.Uv;
        trail.triangles = TrailTopology.Triangles;
        GetComponent<MeshFilter>().sharedMesh = trail;
    }

    private static (Vector2[] Uv, int[] Triangles) CreateTrailTopology()
    {
        var uv = new Vector2[(TrailSegments + 1) * 3];
        var triangles = new int[TrailSegments * 12];
        for (int section = 0; section <= TrailSegments; section++)
        {
            int vertex = section * 3;
            float along = (float)section / TrailSegments;
            for (int point = 0; point < 3; point++)
            {
                uv[vertex + point] = new Vector2(along, point * .5f);
                if (section == TrailSegments || point == 2)
                    continue;

                int lower = vertex + point;
                int index = section * 12 + point * 6;
                triangles[index] = lower;
                triangles[index + 1] = lower + 3;
                triangles[index + 2] = lower + 1;
                triangles[index + 3] = lower + 1;
                triangles[index + 4] = lower + 3;
                triangles[index + 5] = lower + 4;
            }
        }
        return (uv, triangles);
    }

    internal float Play(SwordSlashShape attackShape, float range, float attackExtent, SpriteRenderer sourceSprite)
    {
        shape = attackShape;
        Reach = range;
        extent = attackExtent;
        duration = shape switch
        {
            SwordSlashShape.Thrust => .19f,
            SwordSlashShape.Counter => .28f,
            _ => .235f
        };
        trailColor = shape switch
        {
            SwordSlashShape.Counter => new Color(.86f, .65f, .36f),
            SwordSlashShape.ThrustWave => new Color(.38f, .72f, .78f),
            SwordSlashShape.Echo => new Color(.56f, .66f, .88f),
            _ => new Color(.63f, .77f, .91f)
        };
        trail.bounds = new Bounds(Vector3.zero, new Vector3(range * 2f, (IsStrip ? extent : range) * 2f, 1f));
        if (sourceSprite != null)
        {
            trailRenderer.sortingLayerID = sourceSprite.sortingLayerID;
            trailRenderer.sortingOrder = sourceSprite.sortingOrder - 2;
        }

        if (shape != SwordSlashShape.ThrustWave && bladeSource != null)
            MountBlade();

        UpdateStroke(0f);
        return duration;
    }

    private void MountBlade()
    {
        Mesh mesh = bladeSource.GetComponent<MeshFilter>().sharedMesh;
        var model = new GameObject("Strike blade");
        model.transform.SetParent(transform, false);
        blade = VfxMesh.Mount(model, mesh, bladeSource.sharedMaterial,
            trailRenderer.sortingOrder + 1, trailRenderer.sortingLayerName);
        blade.sharedMaterials = bladeSource.sharedMaterials;
        bladeScale = Mathf.Clamp(Reach * .34f, .25f, .58f);
        bladeTipHeight = mesh.bounds.max.y * bladeScale;
        model.transform.localScale = Vector3.one * bladeScale;
    }

    private void Update()
    {
        if (duration <= 0f)
            return;

        elapsed += Time.deltaTime;
        UpdateStroke(Mathf.Clamp01(elapsed / duration));
    }

    private void UpdateStroke(float phase)
    {
        float head = Mathf.Min(phase, StrokeEnd);
        float tail = Mathf.Max(0f, phase - TrailSpan);
        trailRenderer.enabled = tail < head;
        if (trailRenderer.enabled)
            DrawTrail(phase, tail, head);

        if (blade != null)
        {
            blade.enabled = phase <= StrokeEnd;
            if (blade.enabled)
            {
                var (tip, direction) = StrokePose(head);
                blade.transform.localPosition = tip - (Vector3)direction * bladeTipHeight;
                blade.transform.localRotation = Quaternion.LookRotation(Vector3.forward, direction);
            }
        }
    }

    private void DrawTrail(float phase, float tail, float head)
    {
        float fadeOut = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.69f, 1f, phase));
        for (int section = 0; section <= TrailSegments; section++)
        {
            float along = (float)section / TrailSegments;
            float sample = Mathf.Lerp(tail, head, along);
            var (tip, direction) = StrokePose(sample);
            Vector2 across = IsStrip ? Vector2.up : direction;
            float fade = 1f - Mathf.SmoothStep(0f, 1f, (phase - sample) / TrailSpan);
            float taper = Mathf.Lerp(.24f, 1f, Mathf.Sin(Mathf.PI * along));
            float width = (IsStrip ? extent * .7f : Reach * .13f) * taper;
            int index = section * 3;
            vertices[index] = tip - (Vector3)across * width + Vector3.forward * .065f;
            vertices[index + 1] = tip - (Vector3)across * width * .27f;
            vertices[index + 2] = tip + (IsStrip ? (Vector3)across * width : Vector3.zero);
            Color tint = trailColor;
            tint.a = fade * Mathf.SmoothStep(0f, 1f, along * 4f) * fadeOut;
            colors[index] = colors[index + 1] = colors[index + 2] = tint;
        }

        trail.SetVertices(vertices, 0, vertices.Length, MeshUpdateFlags.DontRecalculateBounds);
        trail.colors = colors;
    }

    private (Vector3 Tip, Vector2 Direction) StrokePose(float phase)
    {
        float travel = Mathf.SmoothStep(0f, 1f, phase / StrokeEnd);
        if (IsStrip)
        {
            float height = shape == SwordSlashShape.ThrustWave ? -.05f : -.25f;
            return (new Vector3(Mathf.Lerp(.29f, .98f, travel) * Reach, 0f, height), Vector2.right);
        }

        float arc = shape == SwordSlashShape.Counter ? 360f : extent;
        float angle = (travel - .5f) * arc * Mathf.Deg2Rad;
        if (shape == SwordSlashShape.Echo)
            angle = -angle;
        Vector2 direction = new(Mathf.Cos(angle), Mathf.Sin(angle));
        float extension = Mathf.Sin(travel * Mathf.PI);
        Vector3 tip = (Vector3)direction * (Reach * (.88f + .1f * extension));
        tip.z = -.16f - .17f * extension;
        return (tip, direction);
    }

    private void OnDestroy()
    {
        if (trail != null)
            Destroy(trail);
    }
}
