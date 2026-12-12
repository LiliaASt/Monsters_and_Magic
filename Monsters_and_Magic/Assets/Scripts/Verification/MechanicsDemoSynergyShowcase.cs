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
        private IEnumerator ShowcaseSynergy(TalentEffect effect) => effect switch
        {
            TalentEffect.ShieldCounter => DemonstrateShieldCounter(),
            TalentEffect.OrbitalGuardSpin => DemonstrateGuardSpin(),
            TalentEffect.ChainOnSlowed => DemonstrateFrostConductor(),
            TalentEffect.ExplosionAgainstSlowed => DemonstrateThermalShock(),
            TalentEffect.BroodPreferImmobilized => DemonstrateWebHunt(),
            TalentEffect.BiteAgainstImmobilized => DemonstrateWebBite(),
            _ => throw new ArgumentOutOfRangeException(nameof(effect))
        };

        private IEnumerator DemonstrateShieldCounter()
        {
            AttackDefinition sword = Attack("Elf_SwordSlash");
            yield return EnterBattle(ElfAsset, sword);
            ShowDemoTitle("Щит + взмах · Отпор");
            EquipSynergyAttack(Attack("Elf_Shield"));
            SelectExpandedClassTalent(TalentEffect.ShieldCounter);

            float reach = run.FindAttack(sword).Stats.range;
            EnemyActor front = Dummy(new Vector2(.66f, .05f) * reach);
            EnemyActor left = Dummy(new Vector2(-.73f, .33f) * reach);
            EnemyActor right = Dummy(new Vector2(-.53f, -.67f) * reach);
            yield return Until(() => front.Health.Current < front.Health.Max,
                "The ordinary sword swing reaches the front target");
            Require(left.Health.Current == left.Health.Max && right.Health.Current == right.Health.Max,
                "The two rear targets start outside the ordinary swing arc");

            yield return Observe();
            TriggerShowcaseShieldBlock();
            yield return Until(() => left.Health.Current < left.Health.Max && right.Health.Current < right.Health.Max,
                "After a block the counterattack reaches both rear targets");
            yield return Observe();
        }

        private IEnumerator DemonstrateGuardSpin()
        {
            var orbitals = (OrbitalAttackDefinition)Attack("Elf_OrbitalSwords");
            yield return EnterBattle(ElfAsset, orbitals);
            ShowDemoTitle("Щит + орбитальные клинки · Разгон");
            EquipSynergyAttack(orbitals, rankUp: true);
            EquipSynergyAttack(Attack("Elf_Shield"));
            SelectExpandedClassTalent(TalentEffect.OrbitalGuardSpin);

            float radius = run.FindAttack(orbitals).Stats.range;
            Dummy(Vector2.right * radius);
            Dummy(new Vector2(-.65f, .75f) * radius);
            Dummy(new Vector2(-.9f, -.8f) * radius);
            Transform sword = hero.GetComponentInChildren<OrbitalRing>().transform.GetChild(0);
            yield return Observe();

            float startAt = Time.time;
            float startingAngle = OrbitAngle(sword);
            yield return Until(() => Time.time >= startAt + .2f, "The orbit has an ordinary rotation before the block");
            float ordinarySpeed = Mathf.Abs(Mathf.DeltaAngle(startingAngle, OrbitAngle(sword))) / (Time.time - startAt);

            TriggerShowcaseShieldBlock();
            startAt = Time.time;
            startingAngle = OrbitAngle(sword);
            yield return Until(() => Time.time >= startAt + .2f, "The shield block starts the temporary orbital acceleration");
            float boostedSpeed = Mathf.Abs(Mathf.DeltaAngle(startingAngle, OrbitAngle(sword))) / (Time.time - startAt);
            Require(ordinarySpeed > 0f && boostedSpeed > ordinarySpeed * 1.35f,
                "The same orbiting sword covers more of its path per second after the block");
            yield return Observe();
        }

        private IEnumerator DemonstrateFrostConductor()
        {
            AttackDefinition nova = Attack("Hero1_Nova");
            AttackDefinition lightning = Attack("Hero1_ChainLightning");
            yield return EnterBattle(MageAsset, nova);
            ShowDemoTitle("Нова + цепная молния · Дополнительный скачок");

            // A fourth target is needed to show the extra jump beyond the base three.
            EnemyActor first = Dummy(new Vector2(0f, 2f));
            Dummy(new Vector2(.4f, 5.25f));
            Dummy(new Vector2(2.55f, 4.35f));
            EnemyActor last = Dummy(new Vector2(4.5f, 2.4f));
            yield return Until(() => first.Health.Statuses.HasActive(StatusEffectKind.MovementSlow),
                "The actual Nova chills the first target");
            Require(last.Health.Current == last.Health.Max, "The fourth target begins outside the Nova and direct lightning range");

            EquipSynergyAttack(lightning);
            SelectExpandedClassTalent(TalentEffect.ChainOnSlowed);
            yield return Until(() => last.Health.Current < last.Health.Max,
                "Lightning passes from the chilled target and reaches the extra fourth target");
            yield return Observe();
        }

        private IEnumerator DemonstrateThermalShock()
        {
            AttackDefinition nova = Attack("Hero1_Nova");
            AttackDefinition fireball = Attack("Hero1_Fireball");
            yield return EnterBattle(MageAsset, nova);
            ShowDemoTitle("Нова + огненный шар · Термошок");

            EnemyActor cold = Dummy(new Vector2(3.05f, -.56f));
            Dummy(new Vector2(3.12f, .59f));
            EnemyActor warm = Dummy(new Vector2(4.14f, .1f));
            yield return Until(() => cold.Health.Statuses.HasActive(StatusEffectKind.MovementSlow),
                "The actual Nova applies Frostbite before Fireball is equipped");
            Require(!warm.Health.Statuses.HasActive(StatusEffectKind.MovementSlow),
                "The comparison target stands just outside Nova");

            float coolHit = 0f;
            float warmHit = 0f;
            cold.Health.Damaged += value => { if (coolHit == 0f) coolHit = value; };
            warm.Health.Damaged += value => { if (warmHit == 0f) warmHit = value; };

            EquipSynergyAttack(fireball, rankUp: true);
            SelectExpandedClassTalent(TalentEffect.ExplosionAgainstSlowed);
            yield return Until(() => coolHit > 0f && warmHit > 0f, "One Fireball explosion reaches cold and warm targets");
            AttackInstance cast = run.FindAttack(fireball);
            float extra = cast.Talents.Get(TalentEffect.ExplosionAgainstSlowed, fireball);
            Require(Mathf.Abs(warmHit - cast.Stats.damage) < .001f &&
                Mathf.Abs(coolHit - warmHit * (1f + extra)) < .001f,
                "The same explosion deals its thermal-shock bonus to the target chilled by Nova");
            yield return Observe();
        }

        private IEnumerator DemonstrateWebHunt()
        {
            HeroConfig spider = Load<HeroConfig>(SpiderMotherAsset);
            var brood = spider.startingAttacks.OfType<BroodAttackDefinition>().Single();
            var web = (WebAttackDefinition)Attack("SpiderWeb");
            yield return EnterBattle(SpiderMotherAsset, brood);
            ShowDemoTitle("Кладка + паутина · Охота по паутине");

            EquipSynergyAttack(brood, rankUp: true);
            EquipSynergyAttack(web);
            SelectExpandedClassTalent(TalentEffect.BroodPreferImmobilized);
            AttackInstance webAttack = run.FindAttack(web);
            webAttack.StartCooldown(brood.hatchSeconds + 5f);

            EnemyActor marked = Dummy(new Vector2(1.7f, .8f));
            EnemyActor nearer = Dummy(new Vector2(-3.05f, -.2f));
            Dummy(new Vector2(1.92f, -2.63f));
            var hatchlings = new List<EnemyActor>();
            float eggAt = -1f;
            spawner.Spawned += TrackBrood;
            try
            {
                yield return Until(() => eggAt >= 0f, "The Spider Mother lays a real allied egg");
                float flight = Vector2.Distance(hero.Origin.position, marked.Origin.position) / web.speed;
                float releaseWebAt = eggAt + brood.hatchSeconds - web.aimSeconds - flight - .31f;
                yield return Until(() => Time.time >= releaseWebAt, "The egg is nearly ready to hatch", brood.hatchSeconds);
                webAttack.StartCooldown(0f);
                yield return Until(() => marked.Health.Statuses.HasActive(StatusEffectKind.Immobilized),
                    "The live net catches the farther target just before the hatch");
                yield return Until(() => hatchlings.Any(SpotsWebbedInstead),
                    "Newborn spiders target the live webbed enemy even when a free enemy is closer");
                yield return Observe();
            }
            finally
            {
                spawner.Spawned -= TrackBrood;
            }

            bool SpotsWebbedInstead(EnemyActor unit) =>
                marked.Health.Statuses.HasActive(StatusEffectKind.Immobilized) && unit.TargetHealth == marked.Health &&
                (nearer.Origin.position - unit.Origin.position).sqrMagnitude <
                (marked.Origin.position - unit.Origin.position).sqrMagnitude;

            void TrackBrood(EnemyActor unit)
            {
                if (unit.Team != CombatTeam.Player)
                    return;
                if (unit.Config == brood.egg && eggAt < 0f)
                    eggAt = Time.time;
                if (unit.Config == brood.hatchling)
                    hatchlings.Add(unit);
            }
        }

        private IEnumerator DemonstrateWebBite()
        {
            AttackDefinition web = Attack("SpiderWeb");
            AttackDefinition bite = Attack("SpiderVenomBite");
            yield return EnterBattle(SpiderMotherAsset, web);
            ShowDemoTitle("Паутина + ядовитый укус · Охотница");

            EnemyActor marked = Dummy(Vector2.right * 1.15f);
            Dummy(new Vector2(2.65f, 1.35f));
            Dummy(new Vector2(2.8f, -1.35f));
            yield return Until(() => marked.Health.Statuses.HasActive(StatusEffectKind.Immobilized),
                "The live net immobilizes the close target");
            float hit = 0f;
            marked.Health.Damaged += value => { if (hit == 0f) hit = value; };

            EquipSynergyAttack(bite, rankUp: true);
            SelectExpandedClassTalent(TalentEffect.BiteAgainstImmobilized);
            yield return Until(() => hit > 0f, "The Spider Mother bites the target while it is still webbed");
            AttackInstance attack = run.FindAttack(bite);
            float bonus = attack.Talents.Get(TalentEffect.BiteAgainstImmobilized, bite);
            Require(Mathf.Abs(hit - attack.Stats.damage * (1f + bonus)) < .001f &&
                marked.Health.Statuses.Active.Any(effect => effect.Config == bite.StatusOnHit),
                "The actual bite gains direct damage and leaves its usual poison on the trapped opponent");
            yield return Observe();
        }

        private void EquipSynergyAttack(AttackDefinition definition, bool rankUp = false)
        {
            if (run.FindAttack(definition) == null)
                Require(run.AddAttack(definition), $"Equipped {definition.displayName} for the combination");
            if (rankUp)
                Require(run.UpgradeAttack(definition), $"Raised {definition.displayName} to the required second rank");
        }

        private void TriggerShowcaseShieldBlock()
        {
            Require(hero.Health.Statuses.HasActive(StatusEffectKind.DamageShield), "The shield is armed before the hit");
            float before = hero.Health.Current;
            new AttackImpact(null).Apply(hero.Health, 5f);
            Require(Mathf.Approximately(hero.Health.Current, before) && !hero.Health.Statuses.HasActive(StatusEffectKind.DamageShield),
                "The hit consumes the real shield and causes no damage to its owner");
        }

        private static float OrbitAngle(Transform blade) =>
            Mathf.Atan2(blade.localPosition.y, blade.localPosition.x) * Mathf.Rad2Deg;
    }
}
#endif
