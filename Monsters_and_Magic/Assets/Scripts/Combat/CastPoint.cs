using UnityEngine;

[DisallowMultipleComponent]
[AddComponentMenu("Monsters and Magic/Combat/Cast Point")]
public sealed class CastPoint : MonoBehaviour, ICastPresentation
{
    [SerializeField] private Transform point;
    [SerializeField, Min(0f)] private float releaseDelay;

    float ICastPresentation.GetReleaseDelay(float cooldown) => releaseDelay;

    Vector3 ICastPresentation.Release(Vector3 fallback) => point != null ? point.position : fallback;
}
