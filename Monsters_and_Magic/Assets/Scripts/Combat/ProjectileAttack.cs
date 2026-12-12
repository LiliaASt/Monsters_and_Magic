using UnityEngine;

internal sealed class ProjectileAttack : AimedSpellAttack
{
    private readonly ProjectileAttackDefinition definition;

    public ProjectileAttack(ProjectileAttackDefinition definition)
    {
        this.definition = definition;
    }

    protected override void Cast(Transform target, AttackStats stats, AttackImpact impact, Vector3 emitter)
    {
        Projectile.Spawn(definition, Source, impact, stats.damage, stats.range, Source.Origin.position, emitter, target,
            attack: Attack);
    }
}
