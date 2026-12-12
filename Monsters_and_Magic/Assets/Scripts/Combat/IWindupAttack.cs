using UnityEngine;

public interface IWindupAttack : IAttack
{
    bool IsWindingUp { get; }
    Vector2 AimDirection { get; }
    void CancelWindup();
}

internal interface IAttackTelegraph
{
    bool TryGetWindupTelegraph(out AttackTelegraph telegraph);
}

internal enum AttackTelegraphShape
{
    Sector,
    Strip,
    RamStrip
}

internal readonly struct AttackTelegraph
{
    public AttackTelegraphShape Shape { get; }
    public Vector2 Origin { get; }
    public Vector2 Direction { get; }
    public float Extent { get; }
    public float Aperture { get; }
    public float Progress { get; }

    public AttackTelegraph(AttackTelegraphShape shape, Vector2 origin, Vector2 direction,
        float extent, float aperture, float progress)
    {
        Shape = shape;
        Origin = origin;
        Direction = direction;
        Extent = extent;
        Aperture = aperture;
        Progress = progress;
    }
}
