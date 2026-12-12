#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using UnityEngine;

namespace MonstersAndMagic.Verification
{
    public sealed partial class MechanicsDemoSession
    {
        private IEnumerator ShowcaseHeroSkills(string heroPath)
        {
            var config = Load<HeroConfig>(heroPath);
            var abilities = new[] { config.baseAttack }
                .Concat(config.startingAttacks ?? Array.Empty<AttackDefinition>())
                .Concat(config.availableAttacks ?? Array.Empty<AttackDefinition>())
                .Where(ability => ability != null)
                .Distinct();

            foreach (AttackDefinition authored in abilities)
            {
                StatusEffectConfig status = authored.StatusOnHit;
                bool intermittentStun = status?.kind == StatusEffectKind.IntermittentStun;
                var ability = status != null && (status.applicationChance < 1f || intermittentStun)
                    ? DeterministicStatus(authored, stun: intermittentStun) : authored;

                yield return EnterBattle(heroPath, ability);
                status ??= (ability as RegenerationAuraAttackDefinition)?.regeneration;
                string title = $"{config.displayName} · {authored.displayName}";
                if (status != null)
                    title += $" · {status.displayName}";
                ShowDemoTitle(title);
                Require(run.StartingAttacks.Count == 1 && run.StartingAttacks[0].Definition == ability,
                    $"{title}: the hero equips the demonstrated ability in isolation");

                Vector2[] positions = HeroShowcaseTriangle(ability);
                var targets = new EnemyActor[positions.Length];
                for (int i = 0; i < targets.Length; i++)
                {
                    targets[i] = i == 0 && ability is ShieldAttackDefinition
                        ? SpawnShieldStriker(positions[i]) : Dummy(positions[i]);
                    targets[i].GetComponent<Rigidbody2D>().constraints |= RigidbodyConstraints2D.FreezePosition;
                }

                switch (ability)
                {
                    case ShieldAttackDefinition:
                        yield return ShowcaseShieldBlock(targets[0]);
                        break;
                    case RegenerationAuraAttackDefinition aura:
                        yield return ShowcaseRegeneration(aura, targets);
                        break;
                    case BroodAttackDefinition brood:
                        yield return ShowcaseHeroBrood(brood);
                        break;
                    default:
                        yield return ShowcaseHeroHit(ability, targets);
                        break;
                }

                if (!batch)
                    yield return new WaitForSecondsRealtime(2.5f);
            }
        }

        private static Vector2[] HeroShowcaseTriangle(AttackDefinition ability)
        {
            float range = ability.GetStats(1).range;
            return ability switch
            {
                SlashAttackDefinition => new Vector2[] { new(range * .68f, .5f), new(range * .77f, -.49f), new(range + .6f, .3f) },
                OrbitalAttackDefinition => new Vector2[] { new(range, 0f), new(-range * .58f, range * .75f), new(-.4f, -range - .9f) },
                ShieldAttackDefinition => new Vector2[] { new(.65f, .1f), new(1.55f, -.7f), new(2.65f, .4f) },
                ChainLightningAttackDefinition => new Vector2[] { new(.4f, 2f), new(.4f, 5.4f), new(-2.2f, 5.4f) },
                NovaAttackDefinition nova => new Vector2[] { new(nova.radius * .42f, .7f), new(nova.radius * .64f, -.8f), new(nova.radius + .9f, .3f) },
                WebAttackDefinition => new Vector2[] { new(.75f, -.85f), new(1.65f, .45f), new(range + .65f, 1f) },
                MeleeAttackDefinition => new Vector2[] { new(range * .7f, .42f), new(range * .92f, -.42f), new(range + 1.1f, .25f) },
                ProjectileAttackDefinition { impact: ProjectileImpact.Explosion or ProjectileImpact.TimedExplosion } =>
                    new Vector2[] { new(1.85f, .19f), new(2.1f, -.77f), new(4.5f, .4f) },
                _ => new Vector2[] { new(1.7f, .65f), new(2.85f, -.8f), new(-3.9f, .85f) }
            };
        }

        private EnemyActor SpawnShieldStriker(Vector2 position)
        {
            var config = Copy(Load<EnemyConfig>(Configs + "Enemies/Enemy_Grunt.asset"));
            config.movement = EnemyMovement.Stationary;
            return Place(config, position);
        }

        private IEnumerator ShowcaseShieldBlock(EnemyActor striker)
        {
            bool ShieldArmed() => hero.Health.Statuses.HasActive(StatusEffectKind.DamageShield);

            striker.enabled = false;
            Require(ShieldArmed(), "The equipped shield appears on the hero before the incoming attack");
            if (!batch)
                yield return new WaitForSecondsRealtime(.8f);

            float health = hero.Health.Current;
            striker.enabled = true;
            yield return Until(() => !ShieldArmed(), "The goblin's first hit consumes the shield");
            Require(Mathf.Approximately(hero.Health.Current, health), "The shield absorbs all damage from that hit");
            yield return Until(() => hero.Health.Current < health, "A later hit deals damage while the shield recharges");
        }

        private IEnumerator ShowcaseRegeneration(RegenerationAuraAttackDefinition aura, EnemyActor[] targets)
        {
            hero.Health.TakeDamage(hero.Health.Max * .25f);
            float wounded = hero.Health.Current;
            yield return Until(() => HasShowcaseStatus(hero.Health, aura.regeneration) && hero.Health.Current > wounded,
                "The actual aura grants positive Regeneration and restores health on a later tick");
            Require(targets.All(target => !HasShowcaseStatus(target.Health, aura.regeneration)),
                "Regeneration does not affect the nearby hostile targets");
        }

        private IEnumerator ShowcaseHeroBrood(BroodAttackDefinition brood)
        {
            bool FoundAlly(EnemyConfig config) => FindObjectsByType<EnemyActor>(FindObjectsSortMode.None)
                .Any(actor => actor.Team == CombatTeam.Player && actor.Config == config);

            float firstDelay = brood.firstLayDelay >= 0f ? brood.firstLayDelay : brood.GetStats(1).cooldown;
            yield return Until(() => FoundAlly(brood.egg), "The hero lays a targetable allied egg on its own timer", firstDelay + 2f);
            yield return Until(() => FoundAlly(brood.hatchling), "The same egg hatches into allied spiders", brood.hatchSeconds + 2f);
        }

        private IEnumerator ShowcaseHeroHit(AttackDefinition ability, EnemyActor[] targets)
        {
            bool Hit(EnemyActor target) => target.Health.Current < target.Health.Max;
            bool Status(EnemyActor target) => HasShowcaseStatus(target.Health, ability.StatusOnHit);

            switch (ability)
            {
                case ChainLightningAttackDefinition:
                    yield return Until(() => targets.All(target => Hit(target) && Status(target)),
                        "Lightning hits all three targets through successive jumps and applies Shock");
                    yield return Until(() => targets.All(target => target.Health.Statuses.IsStunned),
                        "Shock interrupts all three targets on a later tick");
                    break;
                case NovaAttackDefinition:
                    yield return Until(() => targets.Take(2).All(target => Hit(target) && Status(target) &&
                            target.Health.Statuses.MovementSpeedMultiplier < 1f),
                        "Nova damages and chills both targets inside the ring");
                    Require(!Hit(targets[2]), "Nova leaves the third target outside the ring unharmed");
                    break;
                case WebAttackDefinition:
                    yield return Until(() => targets.Take(2).Any(target => Status(target) &&
                            target.Health.Statuses.MovementSpeedMultiplier == 0f),
                        "The real web projectile lands and immobilizes a target in reach");
                    Require(!Status(targets[2]), "The distant target stays outside web range");
                    break;
                case MeleeAttackDefinition:
                    yield return Until(() => targets.Take(2).All(target => Hit(target) && Status(target)),
                        "A single bite poisons the primary target and its nearby neighbor");
                    yield return ShowcaseDamageTick(targets[0], ability.StatusOnHit, "Poison deals damage over time after the bite");
                    Require(!Hit(targets[2]), "The third target stays outside the bite and cleave");
                    break;
                case ProjectileAttackDefinition { impact: ProjectileImpact.Explosion or ProjectileImpact.TimedExplosion }:
                    yield return Until(() => targets.Take(2).All(target => Hit(target) && Status(target)),
                        "The fireball explosion burns both clustered targets on impact");
                    yield return ShowcaseDamageTick(targets[0], ability.StatusOnHit, "Burning deals damage over time after the explosion");
                    Require(!Hit(targets[2]), "The third target stays outside the explosion");
                    break;
                case SlashAttackDefinition:
                case OrbitalAttackDefinition:
                    yield return Until(() => targets.Take(2).All(Hit), "Both targets in reach take damage from the ability");
                    Require(!Hit(targets[2]), "The third target outside the ability's reach remains unharmed");
                    break;
                default:
                    yield return Until(() => targets.Any(Hit), "The equipped ability makes contact with a live target");
                    break;
            }
        }

        private IEnumerator ShowcaseDamageTick(EnemyActor target, StatusEffectConfig status, string message)
        {
            var effect = target.Health.Statuses.Active.Single(effect => effect.Config == status);
            float health = target.Health.Current;
            yield return Until(() => Mathf.Abs(health - target.Health.Current - effect.Amount) < .002f,
                message, status.tickInterval + 1f);
        }

        private static bool HasShowcaseStatus(Health health, StatusEffectConfig status) =>
            health.Statuses.Active.Any(effect => effect.Config == status);
    }
}
#endif
