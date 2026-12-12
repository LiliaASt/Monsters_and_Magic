#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace MonstersAndMagic.Verification
{
    public sealed partial class MechanicsDemoSession
    {
        private IEnumerator VerifyForestXpPacing()
        {
            yield return EnterBattle(ElfAsset);

            StageConfig forest = Load<StageConfig>(Configs + "Stage_1.asset");
            var sceneStage = new SerializedObject(manager).FindProperty("config").objectReferenceValue;
            Require(sceneStage == forest && forest.waveCount == 10 && run.Goal is WaveGoal,
                "The actual Game scene starts the ten-wave forest with its authored XP settings");

            // This case exercises the scene's XP wiring and curve. The round-end UI is tested separately.
            var choices = FindFirstObjectByType<LevelUpController>();
            bool choicesEnabled = choices != null && choices.enabled;
            if (choicesEnabled)
                choices.enabled = false;

            var earnedLevels = new List<int>();
            int grantedXp = 0;
            run.LevelUp += earnedLevels.Add;
            try
            {
                int[] openingThresholds = { 12, 17, 22, 30, 40, 54, 73 };
                foreach (int threshold in openingThresholds)
                {
                    Require(run.XpToNext == threshold, $"The opening level {run.Level} keeps its {threshold} XP threshold");
                    GrantThrough(grantedXp + threshold);
                }

                GrantThrough(606 - 1);
                Require(run.Level == 11 && run.XpToNext - run.Xp == 1, "A cumulative 606 XP is required for level 12");
                GrantThrough(1634 - 1);
                Require(run.Level == 19 && run.XpToNext - run.Xp == 1, "A cumulative 1634 XP is required for level 20");
                GrantThrough(3504 - 1);
                Require(run.Level == 29 && run.XpToNext - run.Xp == 1, "A cumulative 3504 XP is required for level 30");
                GrantThrough(3504 + 11);
                Require(run.Level == 30 && run.Xp == 11 && run.XpToNext == 223 &&
                    earnedLevels.SequenceEqual(Enumerable.Range(2, 29)),
                    "Pickups reach level 30 through the real hero event, carry surplus XP and report every earned level in order");

                int clearingBudget = EstimateForestClearingXp(forest);
                Run projection = new(new WaveGoal(), Array.Empty<AttackDefinition>(), forest.levelBaseXp, forest.levelGrowth,
                    levelLinearGrowthAfter: forest.levelLinearGrowthAfter, levelLinearXpPerLevel: forest.levelLinearXpPerLevel);
                int partialYield = Mathf.FloorToInt(clearingBudget * .9f);
                projection.AddXp(partialYield);
                Require(projection.Level >= 28,
                    $"Collecting 90% of a {clearingBudget} XP one-roster-per-wave estimate approaches level 30");
                projection.AddXp(clearingBudget - partialYield);
                Require(projection.Level is >= 30 and <= 31,
                    $"Clearing one roster per wave estimates level {projection.Level} from {clearingBudget} XP");
            }
            finally
            {
                run.LevelUp -= earnedLevels.Add;
                if (choicesEnabled)
                    choices.enabled = true;
            }

            yield return Observe();

            void GrantThrough(int cumulativeXp)
            {
                hero.GainXP(cumulativeXp - grantedXp);
                grantedXp = cumulativeXp;
            }
        }

        private static int EstimateForestClearingXp(StageConfig stage)
        {
            var generator = new WaveGenerator();
            double totalXp = 0;
            for (int number = 1; number <= stage.waveCount; number++)
            {
                WaveState wave = generator.Create(number, stage.Waves);
                // Count one full edge roster per wave, with its quota for special enemies.
                // Exclude replacement kills during the timer, portal groups and hostile hatchlings.
                int rosterSize = stage.Waves.TimedEdgeCapacity(wave.MaxAlive, wave.Duration, wave.Duration);
                int specialCount = rosterSize / (stage.Waves.ordinaryPerSpecial + 1);
                double ordinaryXp = AverageXp(wave, special: false);
                double specialXp = AverageXp(wave, special: true);
                totalXp += specialXp > 0
                    ? (rosterSize - specialCount) * ordinaryXp + specialCount * specialXp
                    : rosterSize * ordinaryXp;
            }

            return (int)Math.Floor(totalXp);
        }

        private static double AverageXp(WaveState wave, bool special)
        {
            double weightedUnits = 0;
            double weightedXp = 0;
            foreach (EnemySpawnEntry entry in wave.SpawnTable.entries)
            {
                if (entry.enemy == null || entry.enemy.isSpecial != special)
                    continue;

                double weight = entry.GetWeight(wave.Number) * (special ? 1 : Math.Max(1, entry.packSize));
                weightedUnits += weight;
                weightedXp += weight * new Enemy(entry.enemy).ExperienceReward;
            }

            return weightedUnits > 0 ? weightedXp / weightedUnits : 0;
        }
    }
}
#endif
