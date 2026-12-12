#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MonstersAndMagic.Verification
{
    public sealed partial class MechanicsDemoSession
    {
        private IEnumerator VerifyHatchlingGrowth()
        {
            var brood = Load<BroodAttackDefinition>(Configs + "SpiderMotherBrood.asset");
            yield return EnterBattle(SpiderMotherAsset);
            Require(run.AddAttack(Attack("SpiderWeb")), "The brood support talents require the learned web");
            SelectSecondaryBuildForm(brood, TalentEffect.BroodHatchlingCount);

            var hatchlings = new List<EnemyActor>();
            int baseCapacity = brood.friendlySummonCapacity;
            Require(baseCapacity == 24, "The authored allied brood starts with 24 hatchling slots");
            spawner.Spawned += TrackHatchling;
            float previousTimeScale = Time.timeScale;
            Time.timeScale = batch ? 5f : 2f;
            try
            {
                ShowDemoTitle("Большой выводок заполняет армию");
                yield return Until(() => hatchlings.Count >= 5, "The actual Big Clutch hatches five friendly spiders");
                EnemyActor existing = hatchlings[0];
                Require(existing.SummonMarker != null && existing.SummonMarker.activeInHierarchy,
                    "A living controlled hatchling displays its ally marker");
                var markerRenderer = existing.SummonMarker.GetComponent<MeshRenderer>();
                Require(markerRenderer != null && markerRenderer.sharedMaterial != null &&
                    !UnityEditor.ShaderUtil.ShaderHasError(markerRenderer.sharedMaterial.shader),
                    "The ground marker uses a valid shared shader material");
                AttackInstance bite = existing.Attacks.Single(attack => attack.Definition is MeleeAttackDefinition);
                float baseHealth = existing.Health.Max;
                float baseDamage = bite.Stats.damage;
                float baseCooldown = bite.Stats.cooldown;
                existing.Health.TakeDamage(1f, DamageType.Magical);

                SelectBroodTalent(TalentEffect.BroodHatchlingHealth);
                SelectExpandedClassTalent(TalentEffect.BroodPreferImmobilized);
                SelectExpandedClassTalent(TalentEffect.BroodPreferImmobilized);
                SelectExpandedClassTalent(TalentEffect.BroodHatchlingDamage);
                SelectExpandedClassTalent(TalentEffect.BroodHatchlingAttackSpeed);
                float expectedHealth = baseHealth * (1f + run.Talents.Get(TalentEffect.BroodHatchlingHealth, brood));
                float expectedDamage = baseDamage * (1f + run.Talents.Get(TalentEffect.BroodHatchlingDamage, brood));
                float expectedCooldown = baseCooldown / (1f + run.Talents.Get(TalentEffect.BroodHatchlingAttackSpeed, brood));

                ShowDemoTitle("Живые паучки сразу получают улучшения");
                yield return Until(() => Mathf.Approximately(existing.Health.Max, expectedHealth),
                    "Health growth reaches a spider that hatched before selection");
                Require(expectedHealth > baseHealth && expectedDamage > baseDamage && expectedCooldown < baseCooldown &&
                    Mathf.Approximately(existing.Health.Current, expectedHealth - 1f) &&
                    Mathf.Approximately(bite.Stats.damage, expectedDamage) && Mathf.Approximately(bite.Stats.cooldown, expectedCooldown),
                    "The existing brood gains health, stronger bites and shorter attack cooldowns while retaining wounds");

                yield return Until(() => hatchlings.Count >= baseCapacity, "Five-spider clutches fill all 24 slots including the partial final clutch", 15f);
                Require(hatchlings.Count == baseCapacity && spawner.OccupiedCount == 0,
                    "The final allied clutch uses the remaining four slots and occupies no hostile wave slots");
                EnemyActor newborn = hatchlings[^1];
                AttackInstance newbornBite = newborn.Attacks.Single(attack => attack.Definition is MeleeAttackDefinition);
                Require(Mathf.Approximately(newborn.Health.Max, expectedHealth) && Mathf.Approximately(newborn.Health.Current, expectedHealth) &&
                    Mathf.Approximately(newbornBite.Stats.damage, expectedDamage) && Mathf.Approximately(newbornBite.Stats.cooldown, expectedCooldown),
                    "A hatchling born after selection starts with all its own improved stats");

                SelectBroodTalent(TalentEffect.BroodSummonCapacity);
                int raisedCapacity = baseCapacity + Mathf.RoundToInt(run.Talents.Get(TalentEffect.BroodSummonCapacity, brood));
                Require(raisedCapacity > baseCapacity, "The authored army-size card raises the limit");
                ShowDemoTitle("Талант увеличивает лимит армии");
                yield return Until(() => hatchlings.Count == raisedCapacity, "Additional real clutches grow the same army above 24 spiders", 12f);

                hero.enabled = false;
                Vector2 spareEggPosition = (Vector2)hero.Origin.position + Vector2.left * 3f;
                int testCapacity = raisedCapacity + 1;
                EnemyActor pending = spawner.TrySpawnHatchery(brood.egg, brood.hatchling, CombatTeam.Player,
                    spareEggPosition, 5, 1f, friendlyCapacity: testCapacity);
                Require(pending != null && pending.SummonMarker != null && pending.SummonMarker.activeInHierarchy,
                    "A controlled egg displays the same ground marker");
                Require(spawner.TrySpawnHatchery(brood.egg, brood.hatchling, CombatTeam.Player,
                    spareEggPosition, 5, 1f, friendlyCapacity: testCapacity) == null,
                    "A pending partial clutch reserves the last slot against another egg");
                pending.Health.TakeDamage(pending.Health.Current, DamageType.Magical);
                Require(pending.SummonMarker != null && !pending.SummonMarker.activeInHierarchy,
                    "An allied death hides the ground marker immediately");
                Require(spawner.TrySpawnHatchery(brood.egg, brood.hatchling, CombatTeam.Player, spareEggPosition, 5, .15f,
                    friendlyCapacity: testCapacity) != null, "Breaking an egg immediately releases its reservation to the next clutch");
                yield return Until(() => hatchlings.Count == testCapacity, "Only one spider hatches into the single freed slot");
                yield return new WaitForSeconds(1f);
                Require(hatchlings.Count == testCapacity, "The destroyed egg cannot contribute hatchlings later");

                EnemyActor hostileEgg = spawner.TrySpawnHatchery(brood.egg, brood.hatchling, CombatTeam.Enemy,
                    spareEggPosition, 12, 3f);
                Require(hostileEgg != null && hostileEgg.SummonMarker == null &&
                    spawner.TrySpawnHatchery(brood.egg, brood.hatchling, CombatTeam.Enemy,
                    spareEggPosition, 1, 3f, friendlyCapacity: 48) == null,
                    "The hostile roster keeps its independent limit of 12 and has no friendly marker");
                hostileEgg.Despawn();
                yield return Observe();
            }
            finally
            {
                spawner.Spawned -= TrackHatchling;
                Time.timeScale = previousTimeScale;
            }

            void TrackHatchling(EnemyActor unit)
            {
                if (unit.Team == CombatTeam.Player && unit.Config == brood.hatchling)
                    hatchlings.Add(unit);
            }

            void SelectBroodTalent(TalentEffect effect)
            {
                for (int candidate = 0; candidate < brood.talents.Length; candidate++)
                {
                    int index = candidate;
                    Run.UpgradeOffer offer = run.RollUpgrades(count => index % count, 15)
                        .SingleOrDefault(option => option.Talent?.attack == brood && option.Talent.effect == effect);
                    if (offer != null && run.TryChooseUpgrade(offer))
                        return;
                }

                Require(false, "The authored draft offers the brood talent " + effect);
            }
        }
    }
}
#endif
