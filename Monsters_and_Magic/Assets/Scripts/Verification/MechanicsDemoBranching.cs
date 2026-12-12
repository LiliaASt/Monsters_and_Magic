#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace MonstersAndMagic.Verification
{
    public sealed partial class MechanicsDemoSession
    {
        private IEnumerator Branching()
        {
            VerifyAuthoredTalentForks();
            yield return VerifyGeneralBranchDraft();
            yield return VerifyWarriorBranchCombat();
        }

        private static void VerifyAuthoredTalentForks()
        {
            foreach (string heroPath in new[] { ElfAsset, MageAsset, SpiderMotherAsset })
            {
                HeroConfig config = Load<HeroConfig>(heroPath);
                var skillTalents = config.availableAttacks.Append(config.baseAttack).Distinct()
                    .SelectMany(attack => attack.talents).ToArray();
                VerifyForkPool(config, skillTalents, isClass: false);
                VerifyForkPool(config, config.classTalents, isClass: true);

                Require(config.availableAttacks.Append(config.baseAttack).Distinct().All(attack =>
                    attack.talents.Count(talent => talent.rarity == TalentRarity.Epic) == 2 &&
                    attack.talents.Where(talent => talent.rarity == TalentRarity.Epic).All(form =>
                        attack.talents.Count(talent => talent.prerequisiteTalentId == form.id &&
                            !string.IsNullOrEmpty(talent.choiceGroup)) == 2)),
                    config.displayName + " has two forms per ability and two visible follow-ups for each form");
            }
        }

        private static void VerifyForkPool(HeroConfig config, RunTalent[] talents, bool isClass)
        {
            foreach (var group in talents.Where(talent => !string.IsNullOrEmpty(talent.choiceGroup)).GroupBy(talent => talent.choiceGroup))
            {
                RunTalent[] siblings = group.ToArray();
                Require(siblings.Length == 2 && siblings[0].prerequisiteTalentId == siblings[1].prerequisiteTalentId &&
                    siblings[0].effect != siblings[1].effect, $"{group.Key} offers two distinct specializations");
                RunTalent parent = talents.Single(talent => talent.id == siblings[0].prerequisiteTalentId);
                RunTalent mastery = talents.Single(talent => talent.prerequisiteChoiceGroup == group.Key);
                foreach (RunTalent selected in siblings)
                {
                    Run draft = BuildDraft(config, rankBase: false);
                    foreach (RunTalent talent in new[] { parent, siblings[0], siblings[1], mastery })
                        EquipPrerequisites(draft, talent);

                    int parentLevel = isClass ? 7 : parent.attack == config.baseAttack ? 5 : 10;
                    if (!isClass && parent.attack != config.baseAttack)
                    {
                        Run.UpgradeOffer baseForm = draft.RollUpgrades(_ => 0, 5).Single(offer => offer.Talent?.rarity == TalentRarity.Epic);
                        Require(draft.TryChooseUpgrade(baseForm), "The authored base form can be selected before the second skill form");
                    }
                    Run.UpgradeOffer root = FindTalentCard(draft, parentLevel, offer => offer.Talent == parent);
                    Require(root != null && draft.TryChooseUpgrade(root), $"The draft offers the parent of {group.Key}");

                    Run.UpgradeOffer pair = FindTalentCard(draft, parentLevel + 1, offer => offer.Talent?.choiceGroup == group.Key &&
                        offer.Alternate?.Talent?.choiceGroup == group.Key, includeAlternate: false);
                    Require(pair != null && pair.IsClassTalent == isClass && pair.Alternate.IsClassTalent == isClass,
                        $"Both options of {group.Key} appear together in the correct slot");
                    Run.UpgradeOffer selectedCard = CardsInSlot(pair).Single(offer => offer.Talent == selected);
                    Run.UpgradeOffer rejectedCard = CardsInSlot(pair).Single(offer => offer.Talent != selected);
                    Require(draft.TryChooseUpgrade(selectedCard) && !draft.TryChooseUpgrade(rejectedCard),
                        $"Choosing {selected.id} commits its branch for the run");
                    Require(FindTalentCard(draft, mastery.minimumLevel, offer => offer.Talent == rejectedCard.Talent) == null,
                        $"The other option in {group.Key} stays unavailable after the choice");
                    Run.UpgradeOffer continuation = FindTalentCard(draft, mastery.minimumLevel, offer => offer.Talent == mastery);
                    Require(continuation != null && draft.TryChooseUpgrade(continuation), $"Either path in {group.Key} unlocks its mastery");
                }
            }
        }

        private static void EquipPrerequisites(Run draft, RunTalent talent)
        {
            foreach (AttackDefinition required in talent.requiredAttacks.Append(talent.attack).Where(attack => attack != null).Distinct())
                if (draft.FindAttack(required) == null)
                    Require(draft.AddAttack(required), $"The draft can equip {required.displayName}");

            AttackInstance equipped = draft.FindAttack(talent.attack);
            while (equipped != null && equipped.Rank < talent.requiredAttackRank)
                Require(draft.UpgradeAttack(equipped.Definition), $"{equipped.Definition.displayName} reaches the required rank");
        }

        private static Run.UpgradeOffer FindTalentCard(Run draft, int level, System.Func<Run.UpgradeOffer, bool> predicate,
            bool includeAlternate = true)
        {
            var random = new System.Random(223);
            for (int attempt = 0; attempt < 32; attempt++)
            {
                IReadOnlyList<Run.UpgradeOffer> offers = draft.RollUpgrades(random.Next, level);
                Run.UpgradeOffer card = (includeAlternate ? offers.SelectMany(CardsInSlot) : offers).FirstOrDefault(predicate);
                if (card != null)
                    return card;
            }
            return null;
        }
    }
}
#endif
