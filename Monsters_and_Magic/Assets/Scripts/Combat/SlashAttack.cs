using System.Collections.Generic;
using UnityEngine;

public sealed class SlashAttack : IAttack
{
    private const float EchoDelay = .18f;
    private const float ReturnEchoDelay = .35f;
    private const float CenterToleranceSquared = .000001f;
    private const float HalfWidthPerTalentDegree = .005f;
    private const float ThrustWaveDamage = .45f;

    private readonly struct DelayedSlash
    {
        internal readonly float At;
        internal readonly Vector2 Direction;
        internal readonly float Range;
        internal readonly float ArcDegrees;
        internal readonly float Damage;
        internal readonly AttackImpact Impact;

        internal DelayedSlash(float at, Vector2 direction, float range, float arcDegrees, float damage,
            AttackImpact impact)
        {
            At = at;
            Direction = direction;
            Range = range;
            ArcDegrees = arcDegrees;
            Damage = damage;
            Impact = impact;
        }
    }

    private readonly SlashAttackDefinition definition;
    private readonly RunTalent thrustTalent;
    private readonly List<(Health Health, Vector2 Offset)> targets = new();
    private readonly List<DelayedSlash> echoes = new();
    private readonly ContactFilter2D filter;
    private IAttackSource source;
    private AttackInstance attack;
    private SpriteRenderer sourceSprite;

    public SlashAttack(SlashAttackDefinition definition)
    {
        this.definition = definition;
        thrustTalent = definition.GetThrustTalent();
        filter = ContactFilter2D.noFilter;
        filter.SetLayerMask(definition.targetLayers);
    }

    public void Initialize(IAttackSource source, AttackInstance attack)
    {
        this.source = source;
        this.attack = attack;
        sourceSprite = ActorVisual.FindSprite(source.Origin);
    }

    public bool Tick()
    {
        float deltaTime = Time.deltaTime;
        if (deltaTime <= 0f)
            return false;

        attack.TickCooldown(deltaTime);
        TickEchoes();
        AttackStats stats = attack.Stats;
        if (!attack.CanStartCast(source) || !float.IsFinite(stats.range) || stats.range <= 0f)
            return false;

        Vector3 position = source.Origin.position;
        Vector2 direction = CollectTargets(position, stats.range);
        if (targets.Count == 0)
            return false;

        float counterWindow = attack.Talents.Get(TalentEffect.ShieldCounter, definition);
        bool counter = counterWindow > 0f && attack.Talents.TryConsumeShieldBlock(Time.time, counterWindow);
        float widthTalent = attack.Talents.Get(TalentEffect.SlashWidth, definition);
        float arcDegrees = Mathf.Clamp(definition.arcDegrees + widthTalent, 5f, 180f);
        attack.StartCooldown(stats.cooldown);

        AttackImpact impact = attack.Impact;
        if (!counter && attack.Talents.GetRank(thrustTalent) > 0)
        {
            CastThrust(position, direction, stats, impact, widthTalent);
        }
        else
        {
            float damage = stats.damage;
            if (counter)
                damage *= 1f + attack.Talents.Get(TalentEffect.ShieldCounterDamage, definition);
            HitTargets(direction, arcDegrees, impact, damage, counter);
            ShowEffect(position, direction, stats.range, arcDegrees, counter ? SwordSlashShape.Counter : SwordSlashShape.Sweep);
        }

        PrepareEcho(direction, arcDegrees, stats, impact);
        return true;
    }

    private Vector2 CollectTargets(Vector2 position, float range)
    {
        Vector2 direction = source.Origin.right;
        float rangeSquared = range * range;
        float nearestDistanceSquared = float.PositiveInfinity;
        foreach (var target in CombatTargets.InCircle(position, range, source.Team, filter))
        {
            Vector2 offset = (Vector2)target.Position - position;
            float distanceSquared = offset.sqrMagnitude;
            if (distanceSquared > rangeSquared)
                continue;

            targets.Add((target.Health, offset));
            if (distanceSquared > CenterToleranceSquared && distanceSquared < nearestDistanceSquared)
            {
                nearestDistanceSquared = distanceSquared;
                direction = offset.normalized;
            }
        }
        return direction;
    }

    private void HitTargets(Vector2 direction, float arcDegrees, AttackImpact impact, float damage,
        bool fullCircle = false)
    {
        float minDot = Mathf.Cos(arcDegrees * .5f * Mathf.Deg2Rad);
        foreach (var target in targets)
        {
            if (fullCircle || target.Offset.sqrMagnitude <= CenterToleranceSquared ||
                Vector2.Dot(direction, target.Offset.normalized) >= minDot)
                impact.Apply(target.Health, damage);
        }
        targets.Clear();
    }

    private void CastThrust(Vector3 position, Vector2 direction, AttackStats stats, AttackImpact impact, float widthTalent)
    {
        float halfWidth = Mathf.Clamp(definition.thrustHalfWidth + widthTalent * HalfWidthPerTalentDegree, .1f, .6f);
        int hits = HitThrust(direction, halfWidth, impact, stats.damage * definition.thrustDamageMultiplier);
        ShowEffect(position, direction, stats.range, halfWidth, SwordSlashShape.Thrust);

        float haste = attack.Talents.Get(TalentEffect.SlashThrustHasteOnPierce, definition);
        if (hits >= 2 && haste > 0f)
            attack.StartCooldown(stats.cooldown * (1f - Mathf.Clamp(haste, 0f, .36f)));

        float waveRange = Mathf.Min(.8f, attack.Talents.Get(TalentEffect.SlashThrustWave, definition));
        if (hits == 0 || waveRange <= 0f)
            return;

        Vector3 tip = position + (Vector3)direction * stats.range;
        CollectTargets(tip, waveRange);
        HitThrust(direction, halfWidth, impact, stats.damage * ThrustWaveDamage);
        ShowEffect(tip, direction, waveRange, halfWidth, SwordSlashShape.ThrustWave);
    }

    private int HitThrust(Vector2 direction, float halfWidth, AttackImpact impact, float damage)
    {
        Vector2 perpendicular = new(-direction.y, direction.x);
        int hits = 0;
        foreach (var target in targets)
            if (Vector2.Dot(direction, target.Offset) >= 0f &&
                Mathf.Abs(Vector2.Dot(perpendicular, target.Offset)) <= halfWidth && impact.Apply(target.Health, damage))
                hits++;
        targets.Clear();
        return hits;
    }

    private void PrepareEcho(Vector2 direction, float arcDegrees, AttackStats stats, AttackImpact impact)
    {
        float damageFraction = attack.Talents.Get(TalentEffect.SlashEcho, definition);
        if (damageFraction <= 0f)
            return;

        float damage = stats.damage * (damageFraction + attack.Talents.Get(TalentEffect.SlashEchoDamage, definition));
        float now = Time.time;
        echoes.Add(new DelayedSlash(now + EchoDelay, -direction, stats.range, arcDegrees, damage, impact));

        float returnFraction = attack.Talents.Get(TalentEffect.SlashEchoReturn, definition);
        if (returnFraction > 0f)
            echoes.Add(new DelayedSlash(now + ReturnEchoDelay, direction, stats.range, arcDegrees, stats.damage * returnFraction, impact));
    }

    private void TickEchoes()
    {
        if (echoes.Count == 0)
            return;

        if (source.Health.IsDead || source.Health.Statuses.IsStunned)
        {
            echoes.Clear();
            return;
        }

        Vector3 position = source.Origin.position;
        for (int index = 0; index < echoes.Count;)
        {
            DelayedSlash echo = echoes[index];
            if (Time.time < echo.At)
            {
                index++;
                continue;
            }

            echoes.RemoveAt(index);
            CollectTargets(position, echo.Range);
            HitTargets(echo.Direction, echo.ArcDegrees, echo.Impact, echo.Damage);
            ShowEffect(position, echo.Direction, echo.Range, echo.ArcDegrees, SwordSlashShape.Echo);
        }
    }

    private void ShowEffect(Vector3 position, Vector2 direction, float range, float extent, SwordSlashShape shape)
    {
        if (definition.castEffect == null)
            return;

        float heading = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        VfxEffect effect = VfxEffect.Spawn(definition.castEffect, position, Quaternion.Euler(0f, 0f, heading));
        if (effect.TryGetComponent(out SwordSlashVisual visual))
            effect.ExpireAfter(visual.Play(shape, range, extent, sourceSprite));
        else
        {
            float width = shape is SwordSlashShape.Thrust or SwordSlashShape.ThrustWave
                ? extent * 2f : range * extent / Mathf.Max(5f, definition.arcDegrees);
            effect.transform.localScale = new Vector3(range, width, range);
        }
    }
}
