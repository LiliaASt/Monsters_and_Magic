#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace MonstersAndMagic.Verification
{
    public sealed partial class MechanicsDemoSession
    {
        private IEnumerator ProgressionThirty()
        {
            yield return VerifyForestXpPacing();
            yield return VerifyLevelThirtyBuilds();
            yield return VerifyLateTalentCombat();
        }

        private IEnumerator VerifyLevelThirtyBuilds()
        {
            var forest = Load<StageConfig>(Configs + "Stage_1.asset");
            var spider = Load<HeroConfig>(SpiderMotherAsset);
            VerifyBuildRoutes(Load<HeroConfig>(ElfAsset), forest,
                new BuildRoute(TalentEffect.AttackRange, Attack("Elf_OrbitalSwords"), TalentEffect.OrbitalGuardSpin, Attack("Elf_Shield")),
                new BuildRoute(TalentEffect.SlashEcho, Attack("Elf_Shield"), TalentEffect.ShieldCounter, Attack("Elf_OrbitalSwords")));
            VerifyBuildRoutes(Load<HeroConfig>(MageAsset), forest,
                new BuildRoute(TalentEffect.ProjectilePierce, Attack("Hero1_Fireball"), TalentEffect.ExplosionAgainstSlowed, Attack("Hero1_Nova")),
                new BuildRoute(TalentEffect.ProjectileSplit, Attack("Hero1_ChainLightning"), TalentEffect.ChainOnSlowed, Attack("Hero1_Nova")));
            VerifyBuildRoutes(spider, forest,
                new BuildRoute(TalentEffect.PoisonSpread, spider.startingAttacks.OfType<BroodAttackDefinition>().Single(),
                    TalentEffect.BroodPreferImmobilized, Attack("SpiderWeb")),
                new BuildRoute(TalentEffect.PoisonConsume, Attack("SpiderWeb"), TalentEffect.ProjectileStatusDurationOnMarked,
                    spider.startingAttacks.OfType<BroodAttackDefinition>().Single()));
            yield break;
        }

        private static void VerifyBuildRoutes(HeroConfig config, StageConfig stage, BuildRoute first, BuildRoute second)
        {
            foreach (int seed in new[] { 17, 103, 411 })
            {
                var left = FollowBuildRoute(config, stage, first, seed);
                var right = FollowBuildRoute(config, stage, second, seed);
                Require(!left.SetEquals(right), config.displayName + " has two distinct level-thirty builds");
            }
        }

        private static HashSet<string> FollowBuildRoute(HeroConfig config, StageConfig stage, BuildRoute route, int seed)
        {
            Run draft = BuildDraft(config, rankBase: false, stage: stage);
            var random = new System.Random(seed);
            bool sawLateSkillPair = false;
            for (int level = 2; level <= 30; level++)
            {
                draft.AddXp(draft.XpToNext);
                IReadOnlyList<Run.UpgradeOffer> offers = draft.RollUpgrades(random.Next);
                Require(draft.Level == level && offers.Any(offer => offer.Stat != null) &&
                    offers.Any(offer => offer.Definition != null || offer.Talent != null),
                    $"{config.displayName} gets a general upgrade and a build choice at level {level}");
                sawLateSkillPair |= level >= 13 && offers.Any(offer => !offer.IsRankMilestone && offer.Alternate != null &&
                    offer.Talent?.rarity != TalentRarity.Epic);
                Run.UpgradeOffer card = offers.SelectMany(CardsInSlot).OrderByDescending(Score).First();
                Require(draft.TryChooseUpgrade(card), $"{config.displayName} applies the chosen level {level} card");
            }

            var picked = draft.Talents.Ranks.Keys.ToArray();
            Require(sawLateSkillPair && picked.Any(talent => talent.minimumLevel >= 15) &&
                picked.Any(talent => talent.rarity == TalentRarity.Epic && talent.attack == config.baseAttack && talent.effect == route.BaseForm) &&
                picked.Any(talent => talent.rarity == TalentRarity.Epic && talent.attack == route.Secondary) &&
                picked.Any(talent => talent.effect == route.ClassSynergy),
                $"{config.displayName} develops {route.BaseForm}/{route.Secondary.displayName} through level 30 (seed {seed}): " +
                string.Join(", ", picked.Select(talent => talent.id)));
            return picked.Select(talent => talent.id).ToHashSet();

            int Score(Run.UpgradeOffer offer)
            {
                if (offer.Talent is RunTalent talent)
                {
                    if (talent.rarity == TalentRarity.Epic)
                    {
                        if (talent.attack == config.baseAttack)
                            return talent.effect == route.BaseForm ? 120 : 0;
                        return talent.attack == route.Secondary ? 115 : 77;
                    }

                    if (offer.IsClassTalent && talent.effect == route.ClassSynergy)
                        return draft.Talents.GetRank(talent) == 0 ? 105 : 57;
                    if (talent.minimumLevel >= 15 && (talent.attack == route.Secondary || talent.attack == config.baseAttack))
                        return 93;
                    if (!string.IsNullOrEmpty(talent.prerequisiteTalentId))
                        return talent.attack == route.Secondary ? 88 : 68;
                    return talent.attack == route.Secondary ? 55 : 38;
                }

                if (offer.Definition == route.Secondary || offer.Definition == route.Support)
                {
                    if (offer.Rank == 1 || offer.Rank == 2)
                        return offer.Definition == route.Secondary ? 100 : 76;
                    return offer.Definition == route.Secondary ? 71 : 42;
                }

                if (offer.Definition == config.baseAttack && offer.Rank == 2)
                    return 79;

                return offer.Definition != null ? 23 : 8;
            }
        }

        private static IEnumerable<Run.UpgradeOffer> CardsInSlot(Run.UpgradeOffer offer)
        {
            yield return offer;
            if (offer.Alternate != null)
                yield return offer.Alternate;
        }

        private readonly struct BuildRoute
        {
            public readonly TalentEffect BaseForm;
            public readonly AttackDefinition Secondary;
            public readonly TalentEffect ClassSynergy;
            public readonly AttackDefinition Support;

            public BuildRoute(TalentEffect baseForm, AttackDefinition secondary, TalentEffect classSynergy, AttackDefinition support)
            {
                BaseForm = baseForm;
                Secondary = secondary;
                ClassSynergy = classSynergy;
                Support = support;
            }
        }
    }
}
#endif
