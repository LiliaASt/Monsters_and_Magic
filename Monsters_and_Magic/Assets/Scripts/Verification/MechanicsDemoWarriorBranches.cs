#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MonstersAndMagic.Verification
{
    public sealed partial class MechanicsDemoSession
    {
        private IEnumerator VerifyWarriorBranchCombat()
        {
            yield return VerifyPiercingWarriorThrust();
            yield return VerifyWarriorThrustRhythm();
            yield return VerifyRearWarriorEcho();
            yield return VerifyWideWarriorEcho();
        }

        private IEnumerator VerifyPiercingWarriorThrust()
        {
            yield return EnterBattle(ElfAsset);
            var sword = (SlashAttackDefinition)hero.Hero.Config.baseAttack;
            SelectBuildForm(TalentEffect.AttackRange);
            Require(run.Talents.GetRank(sword.GetThrustTalent()) == 1,
                "The warrior chooses the authored piercing thrust form");

            AttackStats stats = run.FindAttack(sword).Stats;
            float ordinaryReach = sword.GetStats(1).range;
            EnemyActor front = Dummy(Vector2.right * (stats.range * .42f));
            EnemyActor nextInLine = Dummy(Vector2.right * ((ordinaryReach + stats.range) * .5f));
            EnemyActor flank = Dummy(new Vector2(stats.range * .65f, sword.thrustHalfWidth + .16f));
            EnemyActor rear = Dummy(Vector2.left * (stats.range * .8f));
            EnemyActor beyondTip = Dummy(Vector2.right * (stats.range + .16f));
            float dealt = 0f;
            float dealtFarther = 0f;
            front.Health.Damaged += amount => dealt = amount;
            nextInLine.Health.Damaged += amount => dealtFarther = amount;

            ShowDemoTitle("Пронзающий выпад · Цели на одной линии");
            yield return Until(() => dealt > 0f, "The piercing form attacks the nearest enemy");
            Require(dealt > stats.damage && Mathf.Approximately(dealt, stats.damage * sword.thrustDamageMultiplier) &&
                Mathf.Approximately(dealtFarther, dealt),
                "The same thrust hits through the first enemy and deals increased damage beyond the original reach");
            Require(flank.Health.Current == flank.Health.Max && rear.Health.Current == rear.Health.Max &&
                beyondTip.Health.Current == beyondTip.Health.Max,
                "Its side, rear and maximum distance stay outside the piercing lane");
            VfxEffect effect = FindObjectsByType<VfxEffect>(FindObjectsSortMode.None)
                .SingleOrDefault(candidate => candidate.name == sword.castEffect.name + "(Clone)");
            SwordSlashVisual visual = effect != null ? effect.GetComponent<SwordSlashVisual>() : null;
            Require(visual != null && Vector2.Dot(effect.transform.right, Vector2.right) > .99f &&
                Vector3.Distance(effect.transform.position, hero.Origin.position) < .02f &&
                Mathf.Approximately(visual.Reach, stats.range) &&
                Mathf.Approximately(visual.Extent, sword.thrustHalfWidth),
                "The effect points down the lane and uses the selected reach and width");
            yield return Observe();

            ChooseSwordBranch(TalentEffect.SlashThrustWave);
            EnemyActor beyondWave = Dummy(Vector2.right * (stats.range + .55f));
            float waveDamage = 0f;
            beyondTip.Health.Damaged += amount => waveDamage = amount;
            run.FindAttack(sword).StartCooldown(0f);
            yield return Until(() => waveDamage > 0f, "The blade wave hits from the tip of a successful thrust");
            Require(Mathf.Approximately(waveDamage, stats.damage * .45f) &&
                beyondWave.Health.Current == beyondWave.Health.Max,
                "Only the short continuation damages targets past the regular thrust");

            Require(run.AddAttack(Attack("Elf_Shield")) && run.UpgradeAttack(sword),
                "The warrior adds the shield and raises the sword rank for the counter branch");
            ChooseCounterTalent("warrior_counter", 7);
            ChooseCounterTalent("warrior_counter_riposte", 8);
            var swordAttack = run.FindAttack(sword);
            float counterBonus = run.Talents.Get(TalentEffect.ShieldCounterDamage, sword);
            float counterDamage = 0f;
            rear.Health.Damaged += amount => counterDamage = amount;
            float healthBeforeBlock = hero.Health.Current;

            ShowDemoTitle("Ответный удар · Усиленный отпор");
            new AttackImpact(null).Apply(hero.Health, 5f);
            Require(hero.Health.Current == healthBeforeBlock && counterBonus > 0f,
                "A shield block primes the selected riposte improvement");
            swordAttack.StartCooldown(0f);
            yield return Until(() => counterDamage > 0f, "The primed counter replaces the piercing lane with a full circle");
            Require(Mathf.Approximately(counterDamage, swordAttack.Stats.damage * (1f + counterBonus)),
                "The counter receives the riposte bonus independently of the ordinary thrust damage");
            yield return Observe();
        }

        private IEnumerator VerifyWarriorThrustRhythm()
        {
            yield return EnterBattle(ElfAsset);
            var sword = (SlashAttackDefinition)hero.Hero.Config.baseAttack;
            SelectBuildForm(TalentEffect.AttackRange);
            ChooseSwordBranch(TalentEffect.SlashThrustHasteOnPierce);

            AttackStats stats = run.FindAttack(sword).Stats;
            EnemyActor first = Dummy(Vector2.right * (stats.range * .35f));
            EnemyActor second = Dummy(Vector2.right * (stats.range * .75f));
            var hitTimes = new List<float>();
            first.Health.Damaged += _ => hitTimes.Add(Time.fixedTime);

            yield return Until(() => hitTimes.Count >= 2, "Rhythm speeds up a thrust that hit two enemies");
            Require(Mathf.Abs(hitTimes[1] - hitTimes[0] - stats.cooldown * .82f) <= Time.fixedDeltaTime + .001f,
                "Two pierced enemies give the authored cooldown reduction");
            second.gameObject.SetActive(false);
            yield return Until(() => hitTimes.Count >= 4, "The warrior keeps attacking a single enemy");
            Require(Mathf.Abs(hitTimes[3] - hitTimes[2] - stats.cooldown) <= Time.fixedDeltaTime + .001f,
                "A single hit uses the normal cooldown even with Rhythm selected");
        }

        private IEnumerator VerifyRearWarriorEcho()
        {
            yield return EnterBattle(ElfAsset);
            var sword = (SlashAttackDefinition)hero.Hero.Config.baseAttack;
            SelectBuildForm(TalentEffect.SlashEcho);
            ChooseSwordBranch(TalentEffect.SlashEchoReturn);
            AttackStats stats = run.FindAttack(sword).Stats;
            EnemyActor front = Dummy(Vector2.right * (stats.range * .4f));
            EnemyActor flank = Dummy(new Vector2(stats.range * .6f, sword.thrustHalfWidth + .16f));
            EnemyActor rear = Dummy(Vector2.left * (stats.range * .8f));
            float damage = 0f;
            rear.Health.Damaged += amount => damage = amount;

            ShowDemoTitle("Обратный взмах · Широкая дуга и удар сзади");
            yield return Until(() => front.Health.Current < front.Health.Max,
                "The echo form opens with the normal forward slash");
            Require(flank.Health.Current < flank.Health.Max && rear.Health.Current == rear.Health.Max,
                "The opening sweep reaches sideways before the reverse strike");
            yield return Until(() => damage > 0f, "The second strike hits behind the warrior");
            Require(Mathf.Approximately(damage, stats.damage * run.Talents.Get(TalentEffect.SlashEcho, sword)),
                "The reverse strike deals its authored share of the ordinary slash damage");
            yield return Until(() => front.Health.Max - front.Health.Current > stats.damage, "The selected branch adds a third cut facing forward");
            float expectedFrontDamage = stats.damage * (1f + run.Talents.Get(TalentEffect.SlashEchoReturn, sword));
            Require(Mathf.Approximately(front.Health.Max - front.Health.Current, expectedFrontDamage),
                "The third cut stacks exactly one extra hit on the forward enemy");
            yield return Observe();
        }

        private IEnumerator VerifyWideWarriorEcho()
        {
            yield return EnterBattle(ElfAsset);
            var sword = (SlashAttackDefinition)hero.Hero.Config.baseAttack;
            SelectBuildForm(TalentEffect.SlashEcho);
            ChooseSwordBranch(TalentEffect.SlashWidth);

            float reach = run.FindAttack(sword).Stats.range;
            float alongEdge = sword.arcDegrees * .5f + 4f;
            Vector2 sideOffset = Quaternion.Euler(0f, 0f, alongEdge) * Vector2.right * (reach * .8f);
            Dummy(Vector2.right * (reach * .3f));
            EnemyActor frontFlank = Dummy(sideOffset);
            EnemyActor rearFlank = Dummy(-sideOffset);
            yield return Until(() => frontFlank.Health.Current < frontFlank.Health.Max && rearFlank.Health.Current < rearFlank.Health.Max,
                "The wider branch reaches beyond the original arc in both directions");
        }

        private void ChooseSwordBranch(TalentEffect effect)
        {
            Run.UpgradeOffer offer = FindTalentCard(run, 6, candidate => candidate.Talent != null &&
                candidate.Talent.effect == effect && !string.IsNullOrEmpty(candidate.Talent.choiceGroup));
            Require(offer != null && run.TryChooseUpgrade(offer), $"The sword draft offers {effect} after its form");
        }

        private void ChooseCounterTalent(string id, int level)
        {
            for (int candidate = 0; candidate < hero.Hero.Config.classTalents.Length; candidate++)
            {
                int index = candidate;
                Run.UpgradeOffer offer = run.RollUpgrades(count => index % count, level).SelectMany(CardsInSlot)
                    .SingleOrDefault(card => card.IsClassTalent && card.Talent.id == id);
                if (offer != null && run.TryChooseUpgrade(offer))
                    return;
            }

            Require(false, $"The warrior's level-{level} class draft offers {id}");
        }
    }
}
#endif
