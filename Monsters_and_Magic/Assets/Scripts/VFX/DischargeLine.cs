using System;
using UnityEngine;

internal static class DischargeLine
{
    public static void Fill(Vector3[] points, Vector3 start, Vector3 end, float jitter,
        Func<float> random, float? depth = null)
    {
        Vector3 direction = (end - start).normalized;
        Vector3 side = new(-direction.y, direction.x, 0f);
        for (int i = 0; i < points.Length; i++)
        {
            float t = i / (float)(points.Length - 1);
            float offset = (random() * 2f - 1f) * jitter * Mathf.Sin(t * Mathf.PI);
            Vector3 point = Vector3.Lerp(start, end, t) + side * offset;
            if (depth.HasValue)
                point.z = depth.Value;
            points[i] = point;
        }
    }

    public static void Apply(LineRenderer renderer, Vector3[] points, Color start, Color end)
    {
        renderer.positionCount = points.Length;
        renderer.SetPositions(points);
        renderer.startColor = start;
        renderer.endColor = end;
    }
}
