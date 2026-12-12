using UnityEngine;
using UnityEngine.Rendering;

internal static class VfxMesh
{
    private static Mesh quad;

    public static Mesh UnitQuad
    {
        get
        {
            if (quad == null)
            {
                quad = new Mesh
                {
                    name = "Effect quad",
                    hideFlags = HideFlags.DontSave,
                    vertices = new Vector3[] { new(-.5f, -.5f), new(-.5f, .5f), new(.5f, .5f), new(.5f, -.5f) },
                    uv = new Vector2[] { new(0f, 0f), new(0f, 1f), new(1f, 1f), new(1f, 0f) },
                    triangles = new[] { 0, 1, 2, 0, 2, 3 },
                };
            }

            return quad;
        }
    }

    public static MeshRenderer Mount(GameObject owner, Mesh mesh, Material material, int order,
        string sortingLayer = "Default")
    {
        if (!owner.TryGetComponent(out MeshFilter filter))
            filter = owner.AddComponent<MeshFilter>();
        filter.sharedMesh = mesh;

        if (!owner.TryGetComponent(out MeshRenderer renderer))
            renderer = owner.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.sortingLayerName = sortingLayer;
        renderer.sortingOrder = order;
        return renderer;
    }
}
