using UnityEngine;

internal static class SummonedAllyMarker
{
    private const string ShaderPath = "VFX/SummonedAllyMarker";
    private static Material material;

    public static GameObject Attach(Transform parent, Collider2D footprint)
    {
        if (material == null)
        {
            Shader shader = Resources.Load<Shader>(ShaderPath);
            if (shader == null)
                return null;

            material = new Material(shader) { name = "Summoned ally marker", hideFlags = HideFlags.HideAndDontSave };
        }

        var marker = new GameObject("Summoned ally marker") { layer = parent.gameObject.layer };
        marker.transform.SetParent(parent, false);
        Vector2 offset = footprint != null ? footprint.offset : Vector2.zero;
        marker.transform.localPosition = (Vector3)offset + Vector3.back * .03f;
        float radius = footprint is CircleCollider2D circle ? circle.radius : .21f;
        float size = Mathf.Clamp(radius * 4f, .72f, 2.4f);
        marker.transform.localScale = new Vector3(size, size, 1f);
        VfxMesh.Mount(marker, VfxMesh.UnitQuad, material, -30510);
        return marker;
    }
}
