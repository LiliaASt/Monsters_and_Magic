using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "ShieldAttack", menuName = "Monsters and Magic/Attacks/Shield")]
public sealed class ShieldAttackDefinition : AttackDefinition
{
    [SerializeField] private StatusEffectConfig shield;

    public override IEnumerable<(AttackMetric Metric, float Value)> DescribeStats(AttackStats stats)
    {
        yield return (AttackMetric.BlockedHits, 1f);
        yield return (AttackMetric.Cooldown, stats.cooldown);
    }

    public override IAttack Create()
    {
        return new ShieldAttack(shield);
    }

    private sealed class ShieldAttack : IAttack
    {
        private readonly StatusEffectConfig shield;
        private readonly Action onShieldConsumed;
        private AttackInstance attack;
        private Health health;

        public ShieldAttack(StatusEffectConfig shield)
        {
            this.shield = shield;
            onShieldConsumed = HandleShieldConsumed;
        }

        public void Initialize(IAttackSource source, AttackInstance attack)
        {
            this.attack = attack;
            health = source.Health;
            Arm();
        }

        public bool Tick()
        {
            attack.TickCooldown(Time.deltaTime);
            Arm();
            return false;
        }

        private void Arm()
        {
            if (!attack.IsCoolingDown)
                health.Statuses.TryApplyDamageShield(shield, onShieldConsumed);
        }

        private void HandleShieldConsumed()
        {
            attack.Talents.RecordShieldBlock(Time.time);
            attack.StartCooldown(attack.Stats.cooldown);

            float restore = Mathf.Clamp(attack.Talents.Get(TalentEffect.ShieldRestore, attack.Definition), 0f, .1f);
            if (restore > 0f)
                health.Restore(health.Max * restore);
        }
    }
}
