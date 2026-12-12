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
        private IEnumerator VerifyTimedSpecialMix()
        {
            yield return EnterBattle(ElfAsset);
            hero.enabled = false;

            var rules = Copy(Load<StageConfig>(Configs + "Stage_1.asset").Waves);
            rules.duration = AnimationCurve.Constant(1f, 1f, 7f);
            rules.spawnInterval = AnimationCurve.Constant(1f, 1f, .16f);
            rules.maxAlive = AnimationCurve.Constant(1f, 1f, 100f);
            rules.ordinaryPerSpecial = 10;
            rules.timedReinforcementReserve = 0;
            rules.portalInterval = 1f;
            rules.portalDelay = .55f;
            rules.portalBatchSize = 3;
            rules.groups = Array.Empty<SpawnGroupConfig>();

            EnemyConfig edgeOrdinary = Stationary("Enemy_Grunt", false);
            EnemyConfig edgeSpecial = Stationary("Enemy_Runner", true);
            EnemyConfig portalOrdinary = Stationary("Enemy_Grunt", false);
            EnemyConfig firstPortalSpecial = Stationary("Enemy_Brute", true);
            EnemyConfig secondPortalSpecial = Stationary("Enemy_Shaman", true);
            var edgeSpecialEntry = new EnemySpawnEntry
            {
                enemy = edgeSpecial,
                packSize = 8,
                weight = AnimationCurve.Constant(1f, 1f, 0f)
            };
            rules.spawnTable = Copy(rules.spawnTable);
            rules.spawnTable.entries = new[] { edgeSpecialEntry, new EnemySpawnEntry { enemy = edgeOrdinary, packSize = 4 } };

            var specialGroup = ScriptableObject.CreateInstance<SpawnGroupConfig>();
            var mixedGroup = ScriptableObject.CreateInstance<SpawnGroupConfig>();
            var forced = ScriptableObject.CreateInstance<PeriodicWaveModifier>();
            fixtures.Add(specialGroup);
            fixtures.Add(mixedGroup);
            fixtures.Add(forced);
            specialGroup.entries = new[] { new SpawnGroupEntry { enemy = firstPortalSpecial, count = 5 } };
            mixedGroup.entries = new[]
            {
                new SpawnGroupEntry { enemy = secondPortalSpecial, count = 5 },
                new SpawnGroupEntry { enemy = portalOrdinary, count = 2 }
            };
            forced.forcedGroups = new[] { specialGroup, mixedGroup };
            rules.modifiers = new[] { forced };

            var arrivals = new List<EnemyConfig>();
            int previewEdgeArrivals = 0;
            spawner.Spawned += Track;
            try
            {
                manager.Waves.Initialize(rules, 1);
                yield return Until(() => arrivals.Count(enemy => enemy == portalOrdinary) >= 2,
                    "Both forced portals release their eligible members");
                int firstPortalSpecials = arrivals.Count(enemy => enemy == firstPortalSpecial);
                int secondPortalSpecials = arrivals.Count(enemy => enemy == secondPortalSpecial);
                Require(firstPortalSpecials == 1 && secondPortalSpecials == 1 && previewEdgeArrivals > 0,
                    $"Forced portals limit five requested specialists to one and leave edge arrivals running during previews " +
                    $"({firstPortalSpecials}, {secondPortalSpecials} portal specialists and {previewEdgeArrivals} preview edge arrivals)");

                edgeSpecialEntry.weight = AnimationCurve.Constant(1f, 1f, 1f);
                yield return Until(() => arrivals.Contains(edgeSpecial), "The weighted edge stream can also deliver a specialist");
                int ordinary = 0, special = 0;
                bool previousSpecial = false;
                bool obeysRatio = true;
                foreach (EnemyConfig enemy in arrivals)
                {
                    if (enemy.isSpecial)
                    {
                        special++;
                        obeysRatio &= !previousSpecial && special * rules.ordinaryPerSpecial <= ordinary;
                    }
                    else
                        ordinary++;
                    previousSpecial = enemy.isSpecial;
                }

                Require(obeysRatio && special >= 3 && spawner.OccupiedCount <= manager.Waves.CurrentWave.MaxAlive,
                    "Actual edge and portal arrivals share the same 1:10 allowance and specialists arrive individually");
            }
            finally
            {
                spawner.Spawned -= Track;
            }
            yield return ClearArena();

            void Track(EnemyActor enemy)
            {
                if (enemy.Team != CombatTeam.Enemy)
                    return;
                arrivals.Add(enemy.Config);
                if (enemy.Config == edgeOrdinary && spawner.HasPendingSpecial)
                    previewEdgeArrivals++;
            }

            EnemyConfig Stationary(string assetName, bool special)
            {
                var enemy = Copy(Load<EnemyConfig>(Configs + "Enemies/" + assetName + ".asset"));
                enemy.isSpecial = special;
                enemy.movement = EnemyMovement.Stationary;
                enemy.attack = null;
                enemy.attacks = Array.Empty<EnemyAttackSlot>();
                enemy.xpReward = 0;
                return enemy;
            }
        }
    }
}
#endif
