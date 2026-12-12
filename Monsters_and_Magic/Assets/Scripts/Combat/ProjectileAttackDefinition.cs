using System;
using UnityEngine;

public enum ProjectileAim
{
    Target,
    Predictive
}

[Serializable]
public sealed class PredictiveAimSettings
{
    [Min(.05f)] public float windup = .54f;
    [Min(0f)] public float minimumRange;
    [Min(0f)] public float initialCooldownJitter;
    [Min(0f)] public float spawnAdvance;
    public Vector3 visualOffset;
    [Tooltip("Allow the projectile to travel its full Max Distance after a target enters casting range.")]
    public bool useFullTravelDistance;
}

public enum ProjectileMotion
{
    Curve,
    Homing,
    Boomerang
}

public enum ProjectileImpact
{
    Single,
    Piercing,
    Explosion,
    TimedExplosion
}

[CreateAssetMenu(fileName = "ProjectileAttack", menuName = "Monsters and Magic/Attacks/Projectile")]
public class ProjectileAttackDefinition : AttackDefinition
{
    public Projectile prefab;
    public ProjectileMotion motion;
    public ProjectileImpact impact;
    [Tooltip("Predictive aim leads target movement and locks the firing heading during preparation.")]
    public ProjectileAim aim;
    public PredictiveAimSettings prediction = new();

    [Min(0.01f)] public float duration = 3f;
    [Min(0f)] public float speed = 8f;
    [Min(0.1f)] public float maxDistance = 6f;
    [Min(0f)] public float maxLateralOffset = 0.6f;

    public AnimationCurve speedOverLifetime =
        AnimationCurve.Constant(0f, 1f, 1f);

    public AnimationCurve lateralOffset =
        AnimationCurve.Constant(0f, 1f, 0f);

    [Tooltip("Curve projectiles can blend into direct tracking near the target.")]
    public bool curveHoming;

    public AnimationCurve homingTurnSpeed =
        AnimationCurve.Constant(0f, 1f, 360f);

    [Range(0.1f, 0.95f)] public float returnAt = 0.5f;
    [Min(0f)] public float returnSpeed = 12f;
    [Min(1)] public int maxHits = 1;
    [Min(0f)] public float explosionRadius = 2f;

    [Tooltip("TimedExplosion: damage dealt when flying through an enemy.")]
    [Min(0f)] public float pierceDamage = 8f;

    public GameObject flightEffect;
    public GameObject hitEffect;

    [Tooltip("Target status that activates a Projectile Status Duration On Marked talent.")]
    public StatusEffectConfig statusDurationTrigger;

    internal float GetSpeedMultiplier(AttackInstance attack) =>
        1f + (attack?.Talents.Get(TalentEffect.ProjectileSpeed, this) ?? 0f);

    internal virtual float GetStatusDurationMultiplier(CombatTeam team) => 1f;

    public override IAttack Create()
    {
        return aim == ProjectileAim.Predictive
            ? new PredictiveProjectileAttack(this, prediction)
            : new ProjectileAttack(this);
    }
}
