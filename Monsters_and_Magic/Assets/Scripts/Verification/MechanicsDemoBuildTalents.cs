#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MonstersAndMagic.Verification
{
    public sealed partial class MechanicsDemoSession
    {
        private IEnumerator BuildTalents()
        {
            VerifyBuildDraft(ElfAsset, TalentEffect.AttackRange, TalentEffect.SlashEcho);
            VerifyBuildDraft(MageAsset, TalentEffect.ProjectilePierce, TalentEffect.ProjectileSplit);
            VerifyBuildDraft(SpiderMotherAsset, TalentEffect.PoisonSpread, TalentEffect.PoisonConsume);
            VerifyRankProgression(ElfAsset, "Elf_OrbitalSwords", TalentEffect.OrbitalRadius, TalentEffect.OrbitalCount);
            VerifyRankProgression(MageAsset, "Hero1_Fireball", TalentEffect.ExplosionRadius, TalentEffect.ExplosionIgnite);
            VerifyRankProgression(SpiderMotherAsset, Load<HeroConfig>(SpiderMotherAsset).startingAttacks.OfType<BroodAttackDefinition>().Single(),
                TalentEffect.BroodHatchlingCount, TalentEffect.BroodHatchWeb);
            VerifyBoundedSwordReach();

            yield return EnterBattle(ElfAsset);
            yield return VerifyRankCards();
            yield return EnterBattle(ElfAsset);
            yield return SelectWarriorForm();
            yield return EnterBattle(ElfAsset);
            yield return VerifyWarriorReachAndCounter();
            yield return EnterBattle(MageAsset);
            yield return VerifyPiercingMissile();
            yield return EnterBattle(MageAsset);
            yield return VerifySplittingMissile();
            yield return VerifyFrostConductor();
            yield return EnterBattle(SpiderMotherAsset);
            yield return VerifyPoisonTransfer();
            yield return EnterBattle(SpiderMotherAsset);
            yield return VerifyPoisonConsumption();
            yield return VerifyExpandedBuildCombat();
        }

        private static void VerifyBuildDraft(string heroPath, TalentEffect firstForm, TalentEffect secondForm)
        {
            HeroConfig config = Load<HeroConfig>(heroPath);
            string heroName = config.displayName;
            Run draft = BuildDraft(config);
            Require(SkillAt(draft, 3).Talent?.rarity == TalentRarity.Rare,
                heroName + " has an eligible rare skill at the first rare milestone");
            Require(SkillAt(draft, 6).Talent?.rarity == TalentRarity.Rare,
                heroName + " still offers a rare at the second scheduled rare milestone");
            Require(SkillAt(draft, 15).Talent?.rarity == TalentRarity.Epic,
                heroName + " prioritizes an available epic on a shared rare and epic milestone");

            Run.UpgradeOffer opening = SkillAt(draft, 5);
            Run.UpgradeOffer alternative = opening.Alternate;
            Require(opening.Talent?.rarity == TalentRarity.Epic && alternative?.Talent?.rarity == TalentRarity.Epic &&
                opening.Talent.attack == config.baseAttack && alternative.Talent.attack == config.baseAttack &&
                new[] { opening.Talent.effect, alternative.Talent.effect }.ToHashSet().SetEquals(new[] { firstForm, secondForm }),
                heroName + " has two distinct epic forms of the starting attack");
            Require(HasFormArtwork(opening.Talent) && HasFormArtwork(alternative.Talent),
                heroName + " reuses the established spell icon for both forms");
            Require(draft.TryChooseUpgrade(alternative) && draft.Talents.GetRank(alternative.Talent) == 1 &&
                !draft.TryChooseUpgrade(opening) && draft.Talents.GetRank(opening.Talent) == 0,
                heroName + " can pick the alternate and commits a single form per level");

            bool continued = false;
            for (int level = 6; level <= 8 && !continued; level++)
            {
                var offers = draft.RollUpgrades(max => max - 1, level);
                Run.UpgradeOffer skill = offers.Single(offer => offer.Stat == null && !offer.IsClassTalent && !offer.IsRankMilestone);
                Require(skill.Talent != opening.Talent && skill.Alternate?.Talent != opening.Talent,
                    heroName + " never sees the sibling form after choosing its alternative");
                continued = skill.Talent?.prerequisiteTalentId == alternative.Talent.id;
                if (continued)
                    Require(draft.TryChooseUpgrade(skill) && draft.Talents.GetRank(skill.Talent) == 1,
                        heroName + " can take a continuation of its form within three levels");
                else
                    Require(draft.TryChooseUpgrade(offers.Single(offer => offer.Stat != null)),
                        "A non-skill choice advances the current draft");
            }
            Require(continued, heroName + " gets a follow-up to its chosen form by level eight");
            Require(SkillAt(draft, 15).Talent != opening.Talent, heroName + " cannot recover the rejected sibling at a later epic");

            Run anotherDraft = BuildDraft(config);
            Run.UpgradeOffer otherBuild = SkillAt(anotherDraft, 5);
            Require(anotherDraft.TryChooseUpgrade(otherBuild) && otherBuild.Talent == opening.Talent &&
                anotherDraft.Talents.GetRank(alternative.Talent) == 0,
                heroName + " can choose the opposite build when starting a new run");

            VerifyClassPrerequisites(config);
            VerifySkippedSkill(config);
        }

        private static bool HasFormArtwork(RunTalent talent) =>
            talent.attack != null && talent.CardArt != null && talent.CardArt == talent.attack.Icon;

        private static void VerifyBoundedSwordReach()
        {
            HeroConfig config = Load<HeroConfig>(ElfAsset);
            AttackDefinition sword = config.baseAttack;
            Run draft = BuildDraft(config, rankBase: false);
            AttackInstance attack = draft.FindAttack(sword);
            Require(attack.Stats.range <= 1.75f, "The starting sword only reaches close enemies");
            while (attack.Rank < sword.MaxRank)
                Require(draft.UpgradeAttack(sword), "The sword can reach its final authored rank");

            RunTalent classReach = config.classTalents.Single(talent => talent.effect == TalentEffect.AttackRange && talent.attack == sword);
            Require(classReach.maxRank == 2, "The warrior class reach talent is capped at two ranks");
            for (int level = 2; level <= 3; level++)
            {
                Run.UpgradeOffer rank = FindClassTalent(draft, level, talent => talent == classReach);
                Require(rank != null && draft.TryChooseUpgrade(rank), "The warrior can buy each of the two reach ranks");
            }

            var pair = draft.RollUpgrades(max => max - 1, 5).Single(offer => offer.Talent?.rarity == TalentRarity.Epic);
            Run.UpgradeOffer lunge = pair.Talent.effect == TalentEffect.AttackRange ? pair : pair.Alternate;
            Require(lunge != null && draft.TryChooseUpgrade(lunge), "The extended sword form still increases melee reach");
            RunTalent finish = sword.talents.Single(talent => talent.prerequisiteTalentId == lunge.Talent.id && talent.effect == TalentEffect.SlashThrustWave);
            foreach (int level in new[] { 6, 9 })
            {
                var offers = draft.RollUpgrades(max => max - 1, level);
                Run.UpgradeOffer refinement = offers.SelectMany(CardsInSlot).Single(offer => offer.Talent == finish);
                Require(draft.TryChooseUpgrade(refinement), "The selected sword form can still be refined");
            }

            Require(attack.Stats.range > sword.GetStats(sword.MaxRank).range && attack.Stats.range <= 2.65f,
                "A fully built range sword remains a melee attack");
            Require(attack.Talents.Get(TalentEffect.SlashThrustWave, sword) <= .8f,
                "The two blade wave ranks stay within a short extension past the thrust");
            Require(Enumerable.Range(10, 21).All(level => draft.RollUpgrades(_ => 0, level)
                    .All(offer => offer.Talent != classReach && offer.Talent != finish)),
                "Later levels cannot keep offering capped sword reach bonuses");
        }

        private static void VerifyRankProgression(string heroPath, string ability, TalentEffect firstForm, TalentEffect secondForm)
        {
            VerifyRankProgression(heroPath, Attack(ability), firstForm, secondForm);
        }

        private static void VerifyRankProgression(string heroPath, AttackDefinition secondary, TalentEffect firstForm, TalentEffect secondForm)
        {
            HeroConfig config = Load<HeroConfig>(heroPath);
            Run draft = BuildDraft(config, rankBase: false);

            Run.UpgradeOffer rankTwo = draft.RollUpgrades(max => max - 1, 2).Single(offer => offer.IsRankMilestone);
            Require(rankTwo.Definition == config.baseAttack && rankTwo.Rank == 2 && draft.TryChooseUpgrade(rankTwo),
                config.displayName + " can always upgrade the starting attack at level two");
            if (draft.FindAttack(secondary) == null)
                Require(draft.AddAttack(secondary), "The secondary ability can be learned separately from its ranks");

            Run.UpgradeOffer rankFour = draft.RollUpgrades(max => max - 1, 4).Single(offer => offer.IsRankMilestone);
            Run.UpgradeOffer secondaryRank = rankFour.Alternate;
            Require(secondaryRank?.Definition == secondary && secondaryRank.IsRankMilestone && secondaryRank.Rank == 2 &&
                draft.TryChooseUpgrade(secondaryRank) && !draft.TryChooseUpgrade(rankFour),
                config.displayName + " can spend the level four choice on a learned ability instead");

            Run.UpgradeOffer baseForm = SkillAt(draft, 5);
            Require(baseForm.Talent.attack == config.baseAttack && draft.TryChooseUpgrade(baseForm),
                config.displayName + " still gets the first form for the base attack");
            var six = draft.RollUpgrades(max => max - 1, 6);
            var rankSix = six.Single(offer => offer.IsRankMilestone);
            Require(six.Any(offer => offer.Talent?.rarity == TalentRarity.Rare) && rankSix.Definition == config.baseAttack &&
                rankSix.Rank == 3 && draft.TryChooseUpgrade(rankSix),
                config.displayName + " keeps rank progression and rare choices on level six");

            var ten = draft.RollUpgrades(max => max - 1, 10);
            Run.UpgradeOffer pair = ten.Single(offer => offer.Talent?.rarity == TalentRarity.Epic);
            Require(ten.Any(offer => offer.IsRankMilestone) && pair.Talent.attack == secondary &&
                pair.Alternate?.Talent?.attack == secondary && HasFormArtwork(pair.Talent) && HasFormArtwork(pair.Alternate.Talent) &&
                new[] { pair.Talent.effect, pair.Alternate.Talent.effect }.ToHashSet().SetEquals(new[] { firstForm, secondForm }),
                config.displayName + " offers two distinct secondary forms alongside ranks on level ten");
            Require(draft.TryChooseUpgrade(pair.Alternate) && !draft.TryChooseUpgrade(pair),
                "Selecting a secondary form commits the choice for that attack");
            Run.UpgradeOffer next = SkillAt(draft, 11);
            Require(next.Talent?.prerequisiteTalentId == pair.Alternate.Talent.id,
                "The draft follows through with a talent for the selected secondary form");
        }

        private static Run BuildDraft(HeroConfig config, bool rankBase = true, StageConfig stage = null)
        {
            AttackDefinition[] starting = new[] { config.baseAttack }.Concat(config.startingAttacks ?? Array.Empty<AttackDefinition>())
                .Where(attack => attack != null).Distinct().ToArray();
            AttackDefinition[] available = config.availableAttacks ?? Array.Empty<AttackDefinition>();
            var talents = starting.Concat(available).Where(attack => attack != null).Distinct()
                .SelectMany(attack => attack.talents ?? Array.Empty<RunTalent>());
            var draft = new Run(new WaveGoal(), starting, stage?.levelBaseXp ?? 12f, stage?.levelGrowth ?? 1.35f,
                availableAttacks: available,
                statUpgrades: GameCatalog.Load().runStatUpgrades, baseAttack: config.baseAttack,
                classTalents: config.classTalents, skillTalents: talents,
                levelLinearGrowthAfter: stage?.levelLinearGrowthAfter ?? 0, levelLinearXpPerLevel: stage?.levelLinearXpPerLevel ?? 0f);
            if (rankBase)
                draft.UpgradeAttack(config.baseAttack);
            return draft;
        }

        private static Run.UpgradeOffer SkillAt(Run draft, int level)
        {
            var offers = draft.RollUpgrades(max => max - 1, level);
            Require((offers.Count == 3 || offers.Count == 4 && offers[3].IsRankMilestone) &&
                offers[0].Stat != null && offers[1].IsClassTalent && offers[2].Stat == null && !offers[2].IsClassTalent,
                "The draft preserves separate general, class and skill slots at level " + level);
            return offers[2];
        }

        private static void VerifyClassPrerequisites(HeroConfig config)
        {
            foreach (RunTalent synergy in config.classTalents.Where(talent => talent.requiredAttacks.Length > 0 &&
                         string.IsNullOrEmpty(talent.prerequisiteTalentId) && string.IsNullOrEmpty(talent.prerequisiteChoiceGroup)))
                VerifyClassPrerequisites(config, synergy);
        }

        private static void VerifyClassPrerequisites(HeroConfig config, RunTalent synergy)
        {
            var draft = BuildDraft(config, rankBase: false);
            foreach (AttackDefinition required in synergy.requiredAttacks.Append(synergy.attack).Where(attack => attack != null).Distinct())
            {
                if (draft.FindAttack(required) != null)
                    continue;

                Require(draft.RollUpgrades(_ => 0, 4).SelectMany(CardsInSlot).All(offer => offer.Talent != synergy),
                    config.displayName + " cannot draw the class synergy while a required ability is missing");
                Require(draft.AddAttack(required), "The requisite ability can be equipped in the run");
            }

            AttackInstance linked = draft.FindAttack(synergy.attack);
            if (linked != null && linked.Rank < synergy.requiredAttackRank)
            {
                Require(draft.RollUpgrades(_ => 0, 4).SelectMany(CardsInSlot).All(offer => offer.Talent != synergy),
                    config.displayName + " cannot draw the class synergy while the linked ability is below the required rank");
                while (linked.Rank < synergy.requiredAttackRank)
                    Require(draft.UpgradeAttack(synergy.attack), "The linked ability can reach the class synergy's prerequisite");
            }

            Run.UpgradeOffer combo = FindClassTalent(draft, 4, talent => talent == synergy);
            Require(combo != null && draft.TryChooseUpgrade(combo) && draft.Talents.GetRank(synergy) == 1,
                config.displayName + " draws and activates " + synergy.id + " when all requirements are equipped");
            Run.UpgradeOffer continuation = FindClassTalent(draft, 5, talent => talent.prerequisiteTalentId == synergy.id);
            Require(continuation != null && draft.TryChooseUpgrade(continuation),
                config.displayName + " can deepen the class synergy independently of the epic form");
        }

        private static Run.UpgradeOffer FindClassTalent(Run draft, int level, Func<RunTalent, bool> predicate)
        {
            for (int index = 0; index < 8; index++)
            {
                Run.UpgradeOffer offer = draft.RollUpgrades(count => index % count, level)
                    .SelectMany(CardsInSlot)
                    .FirstOrDefault(candidate => candidate.IsClassTalent && predicate(candidate.Talent));
                if (offer != null)
                    return offer;
            }
            return null;
        }

        private static void VerifySkippedSkill(HeroConfig config)
        {
            Run draft = BuildDraft(config, rankBase: false);
            var offers = draft.RollUpgrades(max => max - 1, 2);
            Run.UpgradeOffer skipped = offers[2];
            Require(skipped.Definition != null && draft.TryChooseUpgrade(offers[0]),
                config.displayName + " can decline a normal skill in favor of a stat");
            // Odd non-milestone levels can put starter ranks next to the only remaining unlock.
            Run.UpgradeOffer nextSkill = SkillAt(draft, 7);
            Require(nextSkill.Definition != skipped.Definition,
                config.displayName + " sees a different skill after declining a card when alternatives are in the skill slot");
        }

        private IEnumerator VerifyRankCards()
        {
            AttackDefinition slash = hero.Hero.Config.baseAttack;
            AttackDefinition orbitals = Attack("Elf_OrbitalSwords");
            Require(run.AddAttack(orbitals), "The rank demonstration has both a starting and a learned attack");
            LevelUpView view = FindFirstObjectByType<LevelUpView>();
            GainXpWithOffer(offer => offer.IsRankMilestone && offer.Definition == orbitals);
            yield return Until(() => view.CanChoose, "Level two visibly offers the two rank choices");

            Transform row = view.transform.Find("Modal/Upgrade panel/Upgrade choices");
            Transform baseChoice = row.Find("Choice 4/Rank choice 1");
            Transform learnedChoice = row.Find("Choice 4/Rank choice 2");
            var safeArea = (RectTransform)view.transform.Find("Modal");
            Require(run.Level == 2 && baseChoice.Find("Title").GetComponent<TMP_Text>().text == slash.displayName &&
                learnedChoice.Find("Title").GetComponent<TMP_Text>().text == orbitals.displayName &&
                learnedChoice.Find("Attack status").GetComponent<TMP_Text>().text == "Ранг 2" &&
                learnedChoice.Find("Description").GetComponent<TMP_Text>().text.Contains("→") &&
                learnedChoice.Find("Spell icon").GetComponent<Image>().sprite == orbitals.Icon,
                "The rank block labels its starting and learned attacks and reuses their original icons");
            foreach (Transform choice in new[] { baseChoice, learnedChoice })
            {
                Rect bounds = RectIn((RectTransform)choice, safeArea);
                Require(safeArea.rect.Contains(bounds.min) && safeArea.rect.Contains(bounds.max),
                    "Each rank choice fits within the existing modal safe area");
            }
            Click(learnedChoice.GetComponent<Button>());
            yield return Until(() => Time.timeScale == 1f && run.FindAttack(orbitals).Rank == 2 && run.FindAttack(slash).Rank == 1,
                "Clicking the learned rank upgrades that live ability and keeps the original sword rank");

            yield return ChooseBuildCommon(view, expectRare: true);
            GainXpWithOffer(offer => offer.IsRankMilestone && offer.Definition == slash);
            yield return Until(() => view.CanChoose, "The starting attack still has a visible rank on level four");
            Click(row.Find("Choice 4/Rank choice 1").GetComponent<Button>());
            yield return Until(() => Time.timeScale == 1f && run.FindAttack(slash).Rank == 2,
                "Clicking the next rank upgrades the live starting attack");
        }

        private IEnumerator SelectWarriorForm()
        {
            LevelUpView view = FindFirstObjectByType<LevelUpView>();
            yield return ChooseBuildCommon(view);
            yield return ChooseBuildCommon(view, expectRare: true);
            yield return ChooseBuildCommon(view);
            Require(run.Level == 4, "The real warrior run is one level away from the Epic milestone");

            AttackDefinition slash = hero.Hero.Config.baseAttack;
            RunTalent echo = slash.talents.Single(talent => talent.effect == TalentEffect.SlashEcho);
            GainXpWithOffer(offer => offer.Alternate?.Talent == echo);
            yield return Until(() => view.CanChoose, "The live milestone card displays and animates both forms");
            var modal = (RectTransform)view.transform.Find("Modal");
            Transform choices = modal.Find("Upgrade panel/Upgrade choices");
            Transform first = choices.Find("Choice 3/Epic choice 1");
            Transform second = choices.Find("Choice 3/Epic choice 2");
            Button firstButton = first.GetComponent<Button>();
            Button secondButton = second.GetComponent<Button>();
            RunTalent longSlash = slash.talents.Single(talent => talent.rarity == TalentRarity.Epic && talent != echo);
            Require(run.Level == 5 && Time.timeScale == 0f && firstButton.IsInteractable() && secondButton.IsInteractable() &&
                first.Find("Title").GetComponent<TMP_Text>().text == longSlash.displayName &&
                second.Find("Title").GetComponent<TMP_Text>().text == echo.displayName &&
                first.Find("Spell icon").GetComponent<Image>().sprite == longSlash.CardArt &&
                second.Find("Spell icon").GetComponent<Image>().sprite == echo.CardArt &&
                IsCommonUpgradeCard(choices.Find("Choice 1")) && IsClassUpgradeCard(choices.Find("Choice 2")),
                "Each form has a separate button with its own title and artwork alongside class and general cards");
            foreach (Transform option in new[] { first, second })
            {
                Rect bounds = RectIn((RectTransform)option, modal);
                Require(modal.rect.Contains(bounds.min) && modal.rect.Contains(bounds.max),
                    "The Epic choice stays inside the active safe area");
            }

            yield return Observe();
            Click(secondButton);
            yield return Until(() => Time.timeScale == 1f && run.Talents.GetRank(echo) == 1,
                "Clicking the alternate form selects it in the real run and closes the modal");
            Sprite icon = echo.icon != null ? echo.icon : slash.Icon;
            HUDView hud = FindFirstObjectByType<HUDView>();
            Require(hud.GetComponentsInChildren<TakenUpgradeTile>().Count(tile =>
                tile.GetComponentsInChildren<Image>().Any(image => image.enabled && image.sprite == icon)) >= (icon == slash.Icon ? 2 : 1),
                "The selected talent is visible in the HUD beside the player's equipment");

            float reach = run.FindAttack(slash).Stats.range;
            EnemyActor front = Dummy(Vector2.right * (reach * .68f));
            EnemyActor rear = Dummy(Vector2.left * (reach * .88f));
            yield return Until(() => front.Health.Current < front.Health.Max, "The warrior damages the closest target with the starting swing");
            Require(rear.Health.Current == rear.Health.Max, "The target behind the warrior is untouched by the first cut");
            yield return Until(() => rear.Health.Current < rear.Health.Max, "The chosen form produces a delayed second cut behind the warrior", .75f);
            yield return Observe();
        }

        private IEnumerator ChooseBuildCommon(LevelUpView view, bool expectRare = false)
        {
            GainXpWithOffer(offer => offer.Stat?.stat == RunStat.Armor);
            yield return Until(() => view.CanChoose, "The actual upgrade screen animates into its selectable state");
            Transform row = view.transform.Find("Modal/Upgrade panel/Upgrade choices");
            if (expectRare)
                Require(row.Find("Choice 3/Attack status").GetComponent<TMP_Text>().text.Contains("Редкое"),
                    "The real third-level UI shows the rare skill label");
            Transform armorSlot = row.Cast<Transform>().First(card => card.gameObject.activeSelf && IsCommonUpgradeCard(card));
            Button armor = VisibleCardChoices(armorSlot).First().GetComponent<Button>();
            Click(armor);
            yield return Until(() => Time.timeScale == 1f, "The common choice returns to the game");
        }

        private IEnumerator VerifyWarriorReachAndCounter()
        {
            AttackDefinition slash = hero.Hero.Config.baseAttack;
            SelectBuildForm(TalentEffect.AttackRange);
            var slashInstance = run.FindAttack(slash);
            float normalReach = slash.GetStats(1).range;
            float longReach = slashInstance.Stats.range;
            EnemyActor front = Dummy(Vector2.right * ((normalReach + longReach) * .5f));
            EnemyActor rear = Dummy(Vector2.left * (longReach - .12f));
            yield return Until(() => front.Health.Current < front.Health.Max, "The long slash hits beyond ordinary sword reach");
            Require(rear.Health.Current == rear.Health.Max, "The thrust stays in its forward lane");

            Require(run.AddAttack(Attack("Elf_Shield")), "The warrior equips the authored shield alongside the sword");
            Run.UpgradeOffer counter = run.RollUpgrades(_ => 0, 6).Single(offer => offer.IsClassTalent);
            Require(counter.Talent.effect == TalentEffect.ShieldCounter && run.TryChooseUpgrade(counter),
                "The warrior activates the counterattack class synergy");
            float health = hero.Health.Current;
            new AttackImpact(null).Apply(hero.Health, 5f);
            Require(hero.Health.Current == health, "The shield absorbs the hit that primes the counter");
            yield return Until(() => rear.Health.Current < rear.Health.Max, "The next sword strike counters behind the warrior");
        }

        private IEnumerator VerifyPiercingMissile()
        {
            SelectBuildForm(TalentEffect.ProjectilePierce);
            EnemyActor first = Dummy(Vector2.right * 1.6f);
            EnemyActor second = Dummy(Vector2.right * 3f);
            EnemyActor third = Dummy(Vector2.right * 4.4f);
            EnemyActor fourth = Dummy(Vector2.right * 5.8f);
            yield return Until(() => third.Health.Current < third.Health.Max, "A live missile pierces through the first two targets to hit a third");
            Require(first.Health.Current < first.Health.Max && second.Health.Current < second.Health.Max &&
                fourth.Health.Current == fourth.Health.Max, "The piercing missile damages at most its configured three distinct targets");
            yield return Observe();
        }

        private IEnumerator VerifySplittingMissile()
        {
            SelectBuildForm(TalentEffect.ProjectileSplit);
            EnemyActor[] targets = { Dummy(new Vector2(2f, 0f)), Dummy(new Vector2(3f, 1.1f)), Dummy(new Vector2(3f, -1.1f)) };
            yield return Until(() => targets.All(target => target.Health.Current < target.Health.Max),
                "The first missile hit sends two live fragments into its neighboring targets");
            float originalDamage = run.FindAttack(hero.Hero.Config.baseAttack).Stats.damage;
            Require(targets.Count(target => Mathf.Approximately(target.Health.Max - target.Health.Current, originalDamage)) == 1 &&
                targets.Count(target => Mathf.Abs(target.Health.Max - target.Health.Current - originalDamage * .45f) < .001f) == 2,
                "Only the primary victim takes the original hit and each neighbor takes fragment damage");
            yield return Observe();
        }

        private IEnumerator VerifyFrostConductor()
        {
            AttackDefinition nova = Attack("Hero1_Nova");
            AttackDefinition chain = Attack("Hero1_ChainLightning");
            yield return EnterBattle(MageAsset, chain);
            Require(run.AddAttack(nova), "The mage equips both required skills through the shared loadout");
            Run.UpgradeOffer conductor = run.RollUpgrades(_ => 0, 6).Single(offer => offer.IsClassTalent);
            Require(conductor.Talent.effect == TalentEffect.ChainOnSlowed && run.TryChooseUpgrade(conductor),
                "The mage equips the class synergy for lightning and frost");
            EnemyActor first = Dummy(new Vector2(0f, 2f));
            Dummy(new Vector2(0f, 5.25f));
            Dummy(new Vector2(-2.75f, 5.25f));
            EnemyActor fourth = Dummy(new Vector2(-5.4f, 5.25f));
            Require(first.Health.Statuses.TryApply(nova.StatusOnHit, 0f, durationMultiplier: 3f),
                "The only target in direct cast range has the real frostbite status");
            yield return Until(() => fourth.Health.Current < fourth.Health.Max,
                "The mage's chain jumps beyond its baseline three targets through the slowed enemy");
            yield return Observe();
        }

        private IEnumerator VerifyPoisonTransfer()
        {
            SelectBuildForm(TalentEffect.PoisonSpread);
            StatusEffectConfig poison = Load<StatusEffectConfig>(Configs + "Statuses/Poison.asset");
            EnemyActor bitten = Dummy(Vector2.right * .45f);
            EnemyActor neighbor = Dummy(Vector2.right * 1.8f);
            yield return Until(() => bitten.Health.Statuses.Active.Any(effect => effect.Config == poison),
                "The live Spider Mother's default bite poisons the close enemy");
            Require(neighbor.Health.Statuses.Active.All(effect => effect.Config != poison),
                "The neighbor starts outside ordinary bite range without poison");
            bitten.Health.TakeDamage(bitten.Health.Max * 2f);
            yield return Until(() => neighbor.Health.Statuses.Active.Any(effect => effect.Config == poison),
                "Defeating the poisoned enemy passes the remaining poison to its neighbor");
            yield return Observe();
        }

        private IEnumerator VerifyPoisonConsumption()
        {
            SelectBuildForm(TalentEffect.PoisonConsume);
            EnemyActor bitten = Dummy(Vector2.right * .9f);
            AttackInstance bite = run.FindAttack(hero.Hero.Config.baseAttack);
            StatusEffectConfig poison = bite.Definition.StatusOnHit;
            yield return Until(() => bitten.Health.Statuses.Find(poison, bite) != null,
                "The consumed-poison form still applies poison on its first live bite");
            float bonus = 0f;
            bitten.Health.Damaged += damage =>
            {
                if (damage > bite.Stats.damage)
                    bonus = damage - bite.Stats.damage;
            };
            yield return Until(() => bonus > 0f, "The next live bite deals the remaining poison damage at once");
            Require(bitten.Health.Statuses.Find(poison, bite) == null, "The burst consumes that bite's ongoing poison");
            yield return Observe();
        }

        private void SelectBuildForm(TalentEffect effect)
        {
            Run.UpgradeOffer pair = SkillAt(run, 5);
            Run.UpgradeOffer choice = pair.Talent.effect == effect ? pair : pair.Alternate;
            Require(choice?.Talent?.effect == effect && run.TryChooseUpgrade(choice),
                hero.Hero.Config.displayName + " equips " + effect + " in the live scene");
        }
    }
}
#endif
