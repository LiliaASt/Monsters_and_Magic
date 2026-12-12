using UnityEngine;

public interface IAttackSource : IDamageable
{
    Transform Origin { get; }
    Transform TargetOrigin { get; }
    Health TargetHealth { get; }
    float DistanceToTarget { get; }
}

public interface ICastPresentation
{
    float GetReleaseDelay(float cooldown = float.PositiveInfinity);
    Vector3 Release(Vector3 fallback);
}
