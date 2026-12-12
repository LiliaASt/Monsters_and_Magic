#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MonstersAndMagic.Verification
{
    public sealed partial class MechanicsDemoSession
    {
        private IEnumerator VerifyExpandedBuildCombat()
        {
            yield return VerifyOrbitBuild(TalentEffect.OrbitalRadius);
            yield return VerifyOrbitBuild(TalentEffect.OrbitalCount);
            yield return VerifyExpandedFireball();
            yield return VerifyIgnitionFireball();
            yield return VerifyBroodBuild(TalentEffect.BroodHatchlingCount);
            yield return VerifyBroodBuild(TalentEffect.BroodHatchWeb);
            yield return VerifyWebBite();
        }

        private IEnumerator VerifyOrbitBuild(TalentEffect form)
        {
            yield return EnterBattle(ElfAsset);
            var orbitals = (OrbitalAttackDefinition)Attack("Elf_OrbitalSwords");
            SelectSecondaryBuildForm(orbitals, form);
            var ring = hero.GetComponentInChildren<OrbitalRing>().transform;
            float radius = run.FindAttack(orbitals).Stats.range;
            Vector2 FirstBlade() => ring.GetChild(0).localPosition;

            if (form == TalentEffect.OrbitalRadius)
            {
                yield return Until(() => Mathf.Abs(FirstBlade().magnitude - radius * 1.28f) < .02f,
                    "The wider epic form visibly moves the live swords farther out");
                Require(ring.childCount == orbitals.Count, "The wider ring keeps the same number of swords");
                yield return Observe();
                yield break;
            }

            yield return Until(() => ring.childCount == orbitals.Count + 2,
                "Selecting the dense epic form adds two swords to the existing ring");
            Require(Mathf.Abs(FirstBlade().magnitude - radius) < .02f, "The denser ring keeps its original radius");
            Require(run.AddAttack(Attack("Elf_Shield")), "The warrior equips the authored shield alongside the denser ring");
            SelectExpandedClassTalent(TalentEffect.OrbitalGuardSpin);

            float Angle() => Mathf.Atan2(FirstBlade().y, FirstBlade().x) * Mathf.Rad2Deg;
            float startAngle = Angle();
            float startAt = Time.time;
            yield return Until(() => Time.time >= startAt + .2f, "The swords orbit at their ordinary speed before blocking");
            float ordinarySpeed = Mathf.Abs(Mathf.DeltaAngle(startAngle, Angle())) / (Time.time - startAt);
            Require(ordinarySpeed > 0f, "The ring was rotating before the shield block");

            float vitality = hero.Health.Current;
            new AttackImpact(null).Apply(hero.Health, 5f);
            Require(Mathf.Approximately(hero.Health.Current, vitality), "The shield absorbs the blow that accelerates the ring");
            startAngle = Angle();
            startAt = Time.time;
            yield return Until(() => Time.time >= startAt + .2f, "The swords visibly speed up after a successful shield block");
            float boostedSpeed = Mathf.Abs(Mathf.DeltaAngle(startAngle, Angle())) / (Time.time - startAt);
            Require(boostedSpeed > ordinarySpeed * 1.35f, "The live ring rotates faster while the shield synergy is active");
            yield return Observe();
        }

        private IEnumerator VerifyExpandedFireball()
        {
            yield return EnterBattle(MageAsset);
            var fireball = (ProjectileAttackDefinition)Attack("Hero1_Fireball");
            SelectSecondaryBuildForm(fireball, TalentEffect.ExplosionRadius);
            var nova = Attack("Hero1_Nova");
            Require(run.AddAttack(nova), "The mage equips real fireball and frost nova in the same build");
            SelectExpandedClassTalent(TalentEffect.ExplosionAgainstSlowed);

            hero.enabled = false;
            var cold = Dummy(new Vector2(1.5f, -1.6f));
            var edge = Dummy(new Vector2(1.5f, fireball.explosionRadius * 1.05f + .5f));
            var outside = Dummy(new Vector2(1.5f, fireball.explosionRadius * 1.75f + .5f));
            Require(cold.Health.Statuses.TryApply(nova.StatusOnHit, 0f), "The cold target carries the nova's authored Frostbite");
            float coolHit = 0f;
            float edgeHit = 0f;
            cold.Health.Damaged += value => coolHit = value;
            edge.Health.Damaged += value => edgeHit = value;

            float normalDamage = BlastNearHero(fireball);
            yield return Until(() => edgeHit > 0f && coolHit > 0f,
                "The wider live explosion strikes a target beyond the original radius");
            Require(Mathf.Abs(edgeHit - normalDamage) < .001f && Mathf.Abs(coolHit - normalDamage * 1.35f) < .001f &&
                outside.Health.Current == outside.Health.Max,
                "The real frost synergy strengthens the blast only against the slowed enemy");
            yield return Observe();
        }

        private IEnumerator VerifyIgnitionFireball()
        {
            yield return EnterBattle(MageAsset);
            var fireball = (ProjectileAttackDefinition)Attack("Hero1_Fireball");
            SelectSecondaryBuildForm(fireball, TalentEffect.ExplosionIgnite);
            hero.enabled = false;

            var burning = Dummy(new Vector2(1.5f, fireball.explosionRadius * .85f));
            var spill = Dummy(new Vector2(1.5f, fireball.explosionRadius * 1.6f));
            var beyondSpill = Dummy(new Vector2(1.5f, fireball.explosionRadius * 2.26f));
            Require(burning.Health.Statuses.TryApply(fireball.StatusOnHit, 0f), "A real Burning status marks the secondary blast target");
            var ignitionHits = new List<float>();
            spill.Health.Damaged += ignitionHits.Add;

            float normalDamage = BlastNearHero(fireball);
            yield return Until(() => ignitionHits.Count > 0, "A burning victim flashes onto an enemy outside the original Fireball blast");
            Require(ignitionHits.Count == 1 && Mathf.Abs(ignitionHits[0] - normalDamage * .5f) < .001f &&
                beyondSpill.Health.Current == beyondSpill.Health.Max,
                "The flash deals half damage once and does not produce a further explosion on the next victim");
            yield return Observe();
        }

        private float BlastNearHero(ProjectileAttackDefinition fireball)
        {
            AttackInstance instance = run.FindAttack(fireball);
            Dummy(Vector2.right * 1.5f);
            Vector3 start = hero.Origin.position + Vector3.right * 1.25f;
            Projectile.Spawn(fireball, hero, instance.Impact, instance.Stats.damage,
                .75f, start, start, heading: Vector2.right, attack: instance);
            return instance.Stats.damage;
        }

        private IEnumerator VerifyBroodBuild(TalentEffect form)
        {
            yield return EnterBattle(SpiderMotherAsset);
            var brood = hero.Hero.Config.startingAttacks.OfType<BroodAttackDefinition>().Single();
            SelectSecondaryBuildForm(brood, form);
            EnemyActor egg = null;
            var hatchlings = new List<EnemyActor>();
            spawner.Spawned += TrackBrood;
            try
            {
                yield return Until(() => egg != null, "The evolved Brood lays its regular allied egg");
                hero.enabled = false;
                var eggOffset = (Vector2)(egg.Origin.position - hero.Origin.position);
                EnemyActor near = null;
                EnemyActor far = null;
                if (form == TalentEffect.BroodHatchWeb)
                {
                    near = Dummy(eggOffset + Vector2.up * 1.4f);
                    far = Dummy(eggOffset + Vector2.up * 3.8f);
                }

                yield return Until(() => hatchlings.Count > 0, "The evolved egg hatches real friendly spiders", brood.hatchSeconds + 1f);
                int expectedCount = brood.hatchCount + (form == TalentEffect.BroodHatchlingCount ? 2 : 0);
                Require(hatchlings.Count == expectedCount, "The selected Brood form hatches its expected number of spiders");

                if (near != null)
                {
                    Require(brood.hatchStatus != null && near.Health.Statuses.Active.Any(effect => effect.Config == brood.hatchStatus) &&
                        near.Health.Statuses.MovementSpeedMultiplier == 0f && far.Health.Statuses.MovementSpeedMultiplier == 1f,
                        "The hatch web immobilizes nearby opponents and leaves the distant enemy mobile");
                }
                yield return Observe();
            }
            finally
            {
                spawner.Spawned -= TrackBrood;
            }

            void TrackBrood(EnemyActor unit)
            {
                if (unit.Team != CombatTeam.Player)
                    return;
                if (egg == null && unit.Config == brood.egg)
                    egg = unit;
                if (unit.Config == brood.hatchling)
                    hatchlings.Add(unit);
            }
        }

        private IEnumerator VerifyWebBite()
        {
            yield return EnterBattle(SpiderMotherAsset);
            var bite = Attack("SpiderVenomBite");
            var web = Attack("SpiderWeb");
            Require(run.AddAttack(web), "This synergy needs the learned web");
            Require(run.UpgradeAttack(bite), "The Spider Mother ranks up her bite to unlock the web synergy");
            SelectExpandedClassTalent(TalentEffect.BiteAgainstImmobilized);
            EnemyActor target = Dummy(Vector2.right * .75f);
            Require(target.Health.Statuses.TryApply(web.StatusOnHit, 0f), "The target is immobilized by the authored Webbed status");

            float biteDamage = run.FindAttack(bite).Stats.damage;
            float firstBoostedHit = 0f;
            target.Health.Damaged += value =>
            {
                if (firstBoostedHit == 0f && value > biteDamage)
                    firstBoostedHit = value;
            };
            yield return Until(() => firstBoostedHit > 0f, "A real close bite takes advantage of the immobilized target");
            Require(Mathf.Abs(firstBoostedHit - biteDamage * 1.45f) < .001f &&
                target.Health.Statuses.Active.Any(effect => effect.Config == bite.StatusOnHit),
                "Webbing increases direct bite damage while the normal poison is still applied");
            yield return Observe();
        }

        private void SelectSecondaryBuildForm(AttackDefinition attack, TalentEffect effect)
        {
            Require((run.FindAttack(attack) != null || run.AddAttack(attack)) && run.UpgradeAttack(attack),
                "The hero equips " + attack.displayName + " and reaches rank two");
            Run.UpgradeOffer startingForm = run.RollUpgrades(_ => 0, 5).Single(offer => offer.Talent?.rarity == TalentRarity.Epic);
            Require(startingForm.Talent.attack == hero.Hero.Config.baseAttack && run.TryChooseUpgrade(startingForm),
                "The level-five milestone picks the base attack's epic form before the secondary ability");
            var options = run.RollUpgrades(_ => 0, 10);
            Run.UpgradeOffer pair = options.Single(offer => offer.Talent?.rarity == TalentRarity.Epic);
            Run.UpgradeOffer choice = pair.Talent.effect == effect ? pair : pair.Alternate;
            Require(pair.Talent.attack == attack && choice?.Talent?.effect == effect && run.TryChooseUpgrade(choice),
                "The next epic milestone activates the selected branch for " + attack.displayName);
        }

        private void SelectExpandedClassTalent(TalentEffect effect)
        {
            for (int candidate = 0; candidate < hero.Hero.Config.classTalents.Length; candidate++)
            {
                int choice = candidate;
                Run.UpgradeOffer talent = run.RollUpgrades(count => choice % count, 10)
                    .SingleOrDefault(offer => offer.IsClassTalent && offer.Talent.effect == effect);
                if (talent != null && run.TryChooseUpgrade(talent))
                    return;
            }

            Require(false, "The equipped prerequisites offer their class synergy for " + effect);
        }
    }
}
#endif
