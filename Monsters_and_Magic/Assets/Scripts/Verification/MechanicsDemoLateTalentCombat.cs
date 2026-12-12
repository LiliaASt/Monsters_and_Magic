#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using UnityEngine;

namespace MonstersAndMagic.Verification
{
    public sealed partial class MechanicsDemoSession
    {
        private IEnumerator VerifyLateTalentCombat()
        {
            yield return VerifyShieldBlockRestoration();
            yield return VerifyWideFrostNova();
        }

        private IEnumerator VerifyShieldBlockRestoration()
        {
            yield return EnterBattle(ElfAsset);
            AttackDefinition shield = Attack("Elf_Shield");
            SelectSecondaryBuildForm(shield, TalentEffect.ShieldRestore);
            ChooseLateSkill("shield_mend_follow", 11);
            Require(run.UpgradeAttack(shield), "The healing shield reaches the mastery rank");
            Require(run.RollUpgrades(_ => 0, 21).SelectMany(CardsInSlot)
                .All(offer => offer.Talent?.id != "shield_mend_mastery"),
                "Restorative mastery is held until its authored level");
            ChooseLateSkill("shield_mend_mastery", 22);
            float restore = run.Talents.Get(TalentEffect.ShieldRestore, shield);
            Require(Mathf.Approximately(restore, .065f), "The healing form and two refinements are active");

            var health = hero.Health;
            health.SetRegen(0f);
            health.SetMax(health.Max + 20f, refill: false);
            var shieldAttack = run.FindAttack(shield);
            run.FindAttack(hero.Hero.Config.baseAttack).StartCooldown(30f);
            yield return Until(IsShielded, "The hero equips the healing shield before the strike");

            ShowDemoTitle("Живой щит · Лечение при блоке");
            EnemyActor enemy = Spawn("Enemy_Grunt", Vector2.right * .55f);
            enemy.enabled = false;
            AttackInstance enemyAttack = enemy.Attacks.Single();
            IAttack melee = enemyAttack.Definition.Create();
            melee.Initialize(enemy, enemyAttack);
            float wounded = health.Current;
            Require(melee.Tick() && !IsShielded() && shieldAttack.IsCoolingDown &&
                Mathf.Approximately(health.Current, wounded + health.Max * restore),
                "A real melee hit consumes the shield, restores the selected amount and starts the next recharge");
            yield return Observe();

            bool IsShielded() => health.Statuses.Active.Any(status => status.Kind == StatusEffectKind.DamageShield);
        }

        private IEnumerator VerifyWideFrostNova()
        {
            yield return EnterBattle(MageAsset);
            var nova = (NovaAttackDefinition)Attack("Hero1_Nova");
            SelectSecondaryBuildForm(nova, TalentEffect.AttackRange);
            ChooseLateSkill("nova_wide_follow", 11);
            float scale = 1f + run.Talents.Get(TalentEffect.AttackRange, nova);
            Require(Mathf.Approximately(scale, 1.24f), "The widened form and its refinement are active");
            run.FindAttack(hero.Hero.Config.baseAttack).StartCooldown(30f);

            ShowDemoTitle("Широкая нова · Увеличенный радиус");
            EnemyActor inner = Dummy(Vector2.right * (nova.radius + .45f));
            EnemyActor outer = Dummy(Vector2.left * (nova.radius * scale + .85f));
            yield return Until(() => inner.Health.Statuses.Active.Any(status => status.Config == nova.StatusOnHit),
                "A target beyond the original radius triggers the real nova and is slowed");
            Require(inner.Health.Current < inner.Health.Max && outer.Health.Current == outer.Health.Max &&
                outer.Health.Statuses.MovementSpeedMultiplier == 1f,
                "The wider nova damages the added reach and leaves the target beyond it untouched");
            VfxEffect effect = FindObjectsByType<VfxEffect>(FindObjectsSortMode.None)
                .SingleOrDefault(candidate => candidate.name == nova.castEffect.name + "(Clone)");
            Require(effect != null && Vector3.Distance(effect.transform.localScale, nova.castEffect.transform.localScale * scale) < .02f,
                "The caster's nova effect scales with the selected radius");
            yield return Observe();
        }

        private void ChooseLateSkill(string id, int level)
        {
            for (int candidate = 0; candidate < 24; candidate++)
            {
                int index = candidate;
                Run.UpgradeOffer card = run.RollUpgrades(count => index % count, level).SelectMany(CardsInSlot)
                    .SingleOrDefault(offer => offer.Talent?.id == id);
                if (card != null && run.TryChooseUpgrade(card))
                    return;
            }

            Require(false, $"The live level-{level} upgrade draft offers {id}");
        }
    }
}
#endif
