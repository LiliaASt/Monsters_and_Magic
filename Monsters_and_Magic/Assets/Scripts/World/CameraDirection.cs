using UnityEngine;

internal static class CameraDirection
{
    public static Vector3 InPlane(Camera camera, Vector3 center, Vector3 normal)
    {
        Vector3 towardCamera = camera == null ? Vector3.up : camera.orthographic
            ? -camera.transform.forward
            : camera.transform.position - center;
        Vector3 projected = Vector3.ProjectOnPlane(towardCamera, normal);
        if (projected.sqrMagnitude < .0001f)
            projected = Vector3.ProjectOnPlane(Vector3.up, normal);
        if (projected.sqrMagnitude < .0001f)
            projected = Vector3.ProjectOnPlane(Vector3.back, normal);

        return projected.normalized;
    }
}
