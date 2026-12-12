using UnityEngine;

[CreateAssetMenu(fileName = "WebAttack", menuName = "Monsters and Magic/Attacks/Web")]
public sealed class WebAttackDefinition : ProjectileAttackDefinition
{
    [Min(.05f)] public float aimSeconds = .54f;
    [Min(0f)] public float minimumRange = .62f;
    [Min(0f)] public float enemyInitialCooldown = 5.5f;

    [Min(.05f)] public float playerAimSeconds = .32f;
    [Min(0f)] public float playerMinimumRange = .18f;
    [Min(1f)] public float playerStatusDurationMultiplier = 1.5f;

    internal override float GetStatusDurationMultiplier(CombatTeam team) =>
        team == CombatTeam.Player ? Mathf.Max(1f, playerStatusDurationMultiplier) : 1f;

    public override IAttack Create()
    {
        return new PredictiveProjectileAttack(this, Aim(aimSeconds, minimumRange), staggerEnemyOnly: true,
            playerSettings: Aim(playerAimSeconds, playerMinimumRange));
    }

    private PredictiveAimSettings Aim(float windup, float range) => new()
    {
        windup = windup,
        minimumRange = range,
        initialCooldownJitter = enemyInitialCooldown,
        spawnAdvance = .16f,
        visualOffset = Vector3.forward * .18f,
        useFullTravelDistance = true
    };
}
