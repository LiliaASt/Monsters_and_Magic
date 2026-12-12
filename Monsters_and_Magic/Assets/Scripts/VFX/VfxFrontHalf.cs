using UnityEngine;

[DisallowMultipleComponent]
[DefaultExecutionOrder(110)]
public sealed class VfxFrontHalf : MonoBehaviour
{
    private static readonly int FrontHalfPlane = Shader.PropertyToID("_VfxFrontHalfPlane");

    [SerializeField] private Renderer[] targets = System.Array.Empty<Renderer>();
    [SerializeField] private Vector3 orbitAxis = Vector3.up;
    [SerializeField, Min(.001f)] private float feather = .09f;

    private Camera gameplayCamera;
    private MaterialPropertyBlock properties;
    private Vector4 lastPlane;

    private void OnEnable()
    {
        properties ??= new MaterialPropertyBlock();
        lastPlane = Vector4.zero;
        LateUpdate();
    }

    private void LateUpdate()
    {
        if (gameplayCamera == null || !gameplayCamera.isActiveAndEnabled)
            gameplayCamera = Camera.main;

        Vector3 center = transform.position;
        Vector3 axis = transform.TransformDirection(orbitAxis);
        Vector3 towardCamera = CameraDirection.InPlane(gameplayCamera, center, axis);
        Vector3 normal = towardCamera / Mathf.Max(.001f, feather);
        ApplyPlane(new Vector4(normal.x, normal.y, normal.z, -Vector3.Dot(center, normal)));
    }

    private void OnDisable() => ApplyPlane(new Vector4(0f, 0f, 0f, 1f));

    private void ApplyPlane(Vector4 plane)
    {
        if (properties == null)
            return;

        if (plane == lastPlane)
            return;

        lastPlane = plane;
        foreach (Renderer target in targets)
        {
            if (target == null)
                continue;

            target.GetPropertyBlock(properties);
            properties.SetVector(FrontHalfPlane, plane);
            target.SetPropertyBlock(properties);
        }
    }
}
