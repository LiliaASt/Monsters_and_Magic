using UnityEngine;

public class NovaAttack : IAttack
{
    private readonly float radius;
    private readonly GameObject castEffect;
    private readonly GameObject groundEffect;
    private IAttackSource source;
    private AttackInstance attack;

    public NovaAttack(float radius, GameObject castEffect, GameObject groundEffect = null)
    {
        this.radius = radius;
        this.castEffect = castEffect;
        this.groundEffect = groundEffect;
    }

    public void Initialize(IAttackSource source, AttackInstance attack)
    {
        this.source = source;
        this.attack = attack;
    }

    public bool Tick()
    {
        attack.TickCooldown(Time.deltaTime);
        AttackStats stats = attack.Stats;
        if (!attack.CanCast(source))
            return false;

        float baseRange = attack.Definition.GetStats(attack.Rank).range;
        float scale = baseRange > 0f ? stats.range / baseRange : 1f;
        float castRadius = radius * scale;
        if (!(castRadius > 0f) || !float.IsFinite(castRadius) || source.DistanceToTarget > castRadius)
            return false;

        AttackImpact impact = attack.Impact;
        bool hit = false;

        foreach (var target in CombatTargets.InCircle(source.Origin.position, castRadius, source.Team))
        {
            hit = true;
            ShowGroundEffect(target.Position);
            impact.Apply(target.Health, stats.damage);
        }

        if (!hit)
            return false;

        if (castEffect != null)
            VfxEffect.Spawn(castEffect, source.Origin.position).transform.localScale *= scale;
        ShowGroundEffect(source.Origin.position);

        attack.StartCooldown(stats.cooldown);
        return true;
    }

    private void ShowGroundEffect(Vector3 position)
    {
        if (groundEffect != null)
            VfxEffect.Spawn(groundEffect, new Vector3(position.x, position.y, 0f));
    }
}
