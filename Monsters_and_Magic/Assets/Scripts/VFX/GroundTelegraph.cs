using UnityEngine;

internal sealed class GroundTelegraph
{
    public const string ShaderName = "Monsters and Magic/VFX/Ground Telegraph";
    private const float Padding = .12f;
    private static readonly int Shape = Shader.PropertyToID("_WarningShape");
    private static readonly int DrawBounds = Shader.PropertyToID("_WarningBounds");
    private static readonly int Progress = Shader.PropertyToID("_WarningProgress");

    private readonly MeshRenderer renderer;
    private readonly MaterialPropertyBlock properties = new();

    public GroundTelegraph(GameObject root, Material material)
    {
        renderer = VfxMesh.Mount(root, VfxMesh.UnitQuad, material, -30500);
    }

    public void SetSector(float radius, float halfAngle)
    {
        float angle = halfAngle * Mathf.Deg2Rad;
        float sine = Mathf.Sin(angle);
        properties.SetVector(Shape, new Vector4(radius, sine, Mathf.Cos(angle), 0f));
        SetBounds(radius, radius * sine);
    }

    public void SetStrip(float distance, float halfWidth)
    {
        properties.SetVector(Shape, new Vector4(distance, halfWidth, 0f, 1f));
        SetBounds(distance, halfWidth);
    }

    public void SetProgress(float progress)
    {
        properties.SetFloat(Progress, Mathf.Clamp01(progress));
        renderer.SetPropertyBlock(properties);
    }

    private void SetBounds(float length, float halfWidth)
    {
        float center = length * .5f;
        float width = length + Padding * 2f;
        float height = (halfWidth + Padding) * 2f;
        properties.SetVector(DrawBounds, new Vector4(center, 0f, width, height));
        renderer.localBounds = new Bounds(new Vector3(center, 0f), new Vector3(width, height, .01f));
    }
}
