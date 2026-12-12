#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace MonstersAndMagic.Verification
{
    public sealed partial class MechanicsDemoSession
    {
        private IEnumerator GeneralUpgrades()
        {
            RunStatUpgrade[] definitions = GameCatalog.Load().runStatUpgrades;
            Require(definitions.Length == 5 && definitions.Select(definition => definition.stat).Distinct().Count() == 5 &&
                definitions.All(definition => definition.icon != null && definition.percent > 0f &&
                    AssetDatabase.GetAssetPath(definition.icon).EndsWith(".svg", StringComparison.OrdinalIgnoreCase)),
                "The five common upgrades use the imported SVG sprites from the actual game catalog");

            var commonOnly = new Run(new WaveGoal(), Array.Empty<AttackDefinition>(), statUpgrades: definitions);
            var commonChoices = commonOnly.RollUpgrades(_ => 0);
            Require(commonChoices.Count == 3 && commonChoices.All(choice => choice.Stat != null) &&
                commonChoices.Select(choice => choice.Stat.stat).Distinct().Count() == 3,
                "When skill choices run out, the three slots can be filled with different common upgrades");

            yield return EnterBattle(ElfAsset);
            Run originalRun = run;
            string originalProfile = context.Profile.Serialize();
            float originalMax = hero.Health.Max;
            float originalRegen = hero.Health.Regen;
            float originalSpeed = hero.MoveSpeed;
            float originalArmor = hero.Health.Armor;
            AttackInstance basic = run.FindAttack(hero.Hero.Config.baseAttack);
            var spell = Attack("Hero1_Fireball");
            Require(run.AddAttack(spell), "A secondary spell is equipped for the attack-speed comparison");
            AttackInstance secondary = run.FindAttack(spell);
            float originalBasicCooldown = basic.Stats.cooldown;
            float originalSecondaryCooldown = secondary.Stats.cooldown;
            hero.Health.TakeDamage(12f);
            Require(Mathf.Approximately(hero.Health.Max - hero.Health.Current, 12f),
                "The hero is wounded before buying maximum health");

            foreach (RunStatUpgrade definition in definitions.OrderBy(definition => definition.stat))
                yield return ChooseCommonUpgrade(definition, basic);

            var grid = FindFirstObjectByType<TakenUpgradeGrid>();
            var passiveIcons = grid.GetComponentsInChildren<TakenUpgradeTile>()
                .Select(tile => tile.GetComponentInChildren<Image>())
                .Where(artwork => artwork.enabled && !artwork.transform.Find("Cooldown").GetComponent<Image>().enabled)
                .Select(artwork => artwork.sprite).ToHashSet();
            Require(definitions.All(definition => passiveIcons.Contains(definition.icon)),
                "The actual HUD keeps all five purchased common icons without attack cooldown overlays");

            float expectedRegen = originalRegen + hero.Health.Max * run.GetStatBonus(RunStat.Regeneration);
            Require(Mathf.Approximately(hero.Health.Max, originalMax * (1f + run.GetStatBonus(RunStat.MaxHealth))) &&
                Mathf.Approximately(hero.Health.Regen, expectedRegen) && expectedRegen > originalRegen,
                "The common health and regeneration upgrades change the actual hero and activate regeneration from zero");
            float wounded = hero.Health.Current;
            hero.Health.Tick(1f);
            Require(Mathf.Approximately(hero.Health.Current, wounded + expectedRegen),
                "The hero's real health tick restores the upgraded percentage of maximum health");

            Require(Mathf.Approximately(basic.Stats.cooldown, originalBasicCooldown / (1f + run.GetStatBonus(RunStat.BaseAttackSpeed))) &&
                Mathf.Approximately(basic.Stats.cooldown, run.GetEffectiveStats(basic.Definition, basic.Rank).cooldown) &&
                Mathf.Approximately(secondary.Stats.cooldown, originalSecondaryCooldown),
                "Attack speed changes only the base attack's live cooldown and preview, leaving the equipped spell alone");

            float expectedSpeed = originalSpeed * (1f + run.GetStatBonus(RunStat.MoveSpeed));
            var movement = (Vector2Channel)new SerializedObject(hero).FindProperty("move").objectReferenceValue;
            var body = hero.GetComponent<Rigidbody2D>();
            movement.Publish(Vector2.right);
            try
            {
                yield return Until(() => Mathf.Approximately(body.linearVelocity.x, expectedSpeed),
                    "The mobile movement channel drives the real hero at the upgraded speed");
            }
            finally
            {
                movement.Publish(Vector2.zero);
            }

            float armor = originalArmor + run.GetStatBonus(RunStat.Armor);
            Require(Mathf.Approximately(hero.Health.Armor, armor) &&
                Mathf.Approximately(hero.Health.PhysicalDamageReduction, armor / (1f + armor)),
                "The common armor upgrade reaches the hero's damage calculation with diminishing reduction");
            VerifyArmoredDamage();

            Require(definitions.All(definition => run.GetStatRank(definition.stat) == 1) &&
                context.Profile.Serialize() == originalProfile, "Common ranks stay in the run and leave the profile unchanged");
            yield return Observe();

            yield return SceneManager.LoadSceneAsync("Game");
            yield return Until(() => FindFirstObjectByType<RunManager>()?.CurrentRun != null, "A fresh Game scene starts a new run");
            BindBattle();
            Require(run != originalRun && definitions.All(definition => run.GetStatRank(definition.stat) == 0) &&
                Mathf.Approximately(hero.Health.Max, originalMax) && Mathf.Approximately(hero.Health.Regen, originalRegen) &&
                Mathf.Approximately(hero.MoveSpeed, originalSpeed) && Mathf.Approximately(hero.Health.Armor, originalArmor) &&
                Mathf.Approximately(run.FindAttack(basic.Definition).Stats.cooldown, originalBasicCooldown),
                "A new run restores the original stats and base attack cooldown");
        }

        private IEnumerator ChooseCommonUpgrade(RunStatUpgrade definition, AttackInstance basic)
        {
            GainXpWithOffer(offer => offer.Stat?.stat == definition.stat);
            var view = FindFirstObjectByType<LevelUpView>();
            yield return Until(() => view.CanChoose, "The common " + definition.stat + " choice is interactable");
            var row = view.transform.Find("Modal/Upgrade panel/Upgrade choices");
            Transform card = row.Cast<Transform>().Single(node => node.gameObject.activeSelf && IsCommonUpgradeCard(node) &&
                node.Find("Spell icon").GetComponent<Image>().sprite == definition.CardArt);
            var description = card.Find("Description").GetComponent<TMP_Text>();
            description.ForceMeshUpdate();
            Require(Time.timeScale == 0f && description.text.Contains("%") && !description.isTextTruncated,
                "The selected common card fits its percentage and pauses the run");

            float missingHealth = hero.Health.Max - hero.Health.Current;
            if (definition.stat == RunStat.BaseAttackSpeed)
            {
                basic.StartCooldown(basic.Stats.cooldown);
                basic.TickCooldown(basic.Stats.cooldown * .4f);
            }
            float cooldownRatio = basic.CooldownRemainingRatio;
            Click(card.GetComponent<Button>());
            Require(run.GetStatRank(definition.stat) == 1 && Mathf.Approximately(run.GetStatBonus(definition.stat), definition.percent),
                "Clicking the actual card applies exactly one authored common rank");
            if (definition.stat == RunStat.MaxHealth)
                Require(Mathf.Approximately(hero.Health.Max - hero.Health.Current, missingHealth),
                    "A maximum-health choice grants the added health while keeping the prior wound");
            if (definition.stat == RunStat.BaseAttackSpeed)
                Require(Mathf.Approximately(basic.CooldownRemainingRatio, cooldownRatio),
                    "Changing attack speed preserves the fraction already spent on an active cooldown");
            yield return Until(() => Time.timeScale == 1f, "The run resumes after a common choice");
        }

        private void VerifyArmoredDamage()
        {
            hero.Health.Tick(hero.Hero.Config.hitProtectionSeconds + .01f);
            Require(run.AddAttack(Attack("Elf_Shield")), "The real shield is equipped on the armored hero");
            Require(hero.Health.Statuses.Active.Any(effect => effect.Kind == StatusEffectKind.DamageShield),
                "The shield arms before testing incoming damage");
            float heroHealth = hero.Health.Current;
            hero.Health.TakeDamage(10f, DamageType.Physical);
            Require(Mathf.Approximately(hero.Health.Current, heroHealth) &&
                !hero.Health.Statuses.Active.Any(effect => effect.Kind == StatusEffectKind.DamageShield),
                "The real shield absorbs one full hit on an armored hero");
            hero.Health.TakeDamage(10f, DamageType.Physical);
            Require(Mathf.Approximately(hero.Health.Current, heroHealth - 10f / (1f + hero.Health.Armor)),
                "After the shield is consumed, the hero's armor reduces the next physical hit");

            var armoredConfig = Copy(Load<EnemyConfig>(Configs + "Enemies/Enemy_Grunt.asset"));
            armoredConfig.armor = .25f;
            EnemyActor enemy = Place(armoredConfig, Vector2.left * 10f);
            enemy.Health.SetMax(100f);
            Require(Mathf.Approximately(enemy.Health.Armor, armoredConfig.armor) &&
                Mathf.Approximately(enemy.Health.PhysicalDamageReduction, .2f),
                "A real spawned enemy receives armor from its configuration");

            var slash = new AttackInstance(Attack("Elf_SwordSlash"));
            Require(slash.Impact.Apply(enemy.Health, 10f) && Mathf.Approximately(enemy.Health.Current, 92f),
                "An authored physical attack takes 20 percent less health from the armored enemy");
            var missile = new AttackInstance(Attack("Hero1_MagicMissile"));
            Require(missile.Impact.Apply(enemy.Health, 10f) && Mathf.Approximately(enemy.Health.Current, 82f),
                "A real magic missile impact retains full damage against armor");

            var poison = Load<StatusEffectConfig>(Configs + "Statuses/Poison.asset");
            var clock = new StatusEffectSystem();
            clock.Track(enemy.Health);
            Require(enemy.Health.Statuses.TryApply(poison, 0f), "Poison is applied to the armored enemy");
            clock.Tick(poison.tickInterval, () => 0f);
            Require(Mathf.Approximately(enemy.Health.Current, 82f - poison.amountPerTick),
                "An actual poison tick retains its full damage through armor");
        }

        private static bool IsCommonUpgradeCard(Transform card) =>
            VisibleCardChoices(card).First().Find("Attack status").GetComponent<TMP_Text>().text.StartsWith("Общее ·", StringComparison.Ordinal);

        private static bool IsClassUpgradeCard(Transform card) =>
            VisibleCardChoices(card).First().Find("Attack status").GetComponent<TMP_Text>().text.StartsWith("Класс ·", StringComparison.Ordinal);

        private static IEnumerable<Transform> VisibleCardChoices(Transform slot)
        {
            if (slot.GetComponent<Button>().enabled)
            {
                yield return slot;
                yield break;
            }

            foreach (Transform child in slot)
                if (child.gameObject.activeSelf && child.TryGetComponent<Button>(out _))
                    yield return child;
        }

        private void GainXpWithOffer(Func<Run.UpgradeOffer, bool> predicate)
        {
            if (!TryGainXpWithOffer(predicate))
                throw new InvalidOperationException("The selected fixture has no suitable level-up roll.");
        }

        private bool TryGainXpWithOffer(Func<Run.UpgradeOffer, bool> predicate)
        {
            Random.State original = Random.state;
            try
            {
                for (int seed = 0; seed < 100; seed++)
                {
                    Random.InitState(seed);
                    if (!run.RollUpgrades(max => Random.Range(0, max), run.Level + 1)
                            .Any(offer => predicate(offer) || (offer.Alternate != null && predicate(offer.Alternate))))
                        continue;

                    Random.InitState(seed);
                    hero.GainXP(run.XpToNext);
                    return true;
                }
            }
            finally
            {
                Random.state = original;
            }

            return false;
        }
    }
}
#endif
