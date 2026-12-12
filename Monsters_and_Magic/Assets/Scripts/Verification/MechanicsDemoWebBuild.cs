#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using UnityEngine;

namespace MonstersAndMagic.Verification
{
    public sealed partial class MechanicsDemoSession
    {
        private IEnumerator VerifyWebBuild()
        {
            yield return VerifyWideWebAndPoison();
            yield return VerifySplittingWeb();
        }

        private IEnumerator VerifyWideWebAndPoison()
        {
            yield return EnterBattle(SpiderMotherAsset);
            var web = (WebAttackDefinition)Attack("SpiderWeb");
            AttackDefinition venomousBite = Attack("SpiderVenomBite");
            SelectSecondaryBuildForm(web, TalentEffect.ProjectileStatusRadius);
            SelectExpandedClassTalent(TalentEffect.ProjectileStatusDurationOnMarked);
            Require(web.statusDurationTrigger == venomousBite.StatusOnHit && web.GetStatusDurationMultiplier(CombatTeam.Enemy) == 1f,
                "The poison synergy uses the real bite status and the player duration bonus does not affect hostile webs");

            AttackInstance webAttack = run.FindAttack(web);
            AttackInstance bite = run.FindAttack(venomousBite);
            PostponeClutch();
            webAttack.StartCooldown(30f);

            ShowDemoTitle("Паутина + яд · Отравленная добыча");
            EnemyActor primary = Dummy(Vector2.right * .75f);
            yield return Until(() => primary.Health.Statuses.Find(venomousBite.StatusOnHit, bite) != null,
                "The live bite poisons the primary target before the first wide web");

            float castRange = webAttack.Stats.range;
            Park(primary.GetComponent<Rigidbody2D>(), (Vector2)hero.Origin.position + Vector2.right * (castRange - .65f));
            EnemyActor near = Dummy(new Vector2(castRange + .38f, .61f));
            EnemyActor far = Dummy(new Vector2(castRange + .38f, -2.75f));
            webAttack.StartCooldown(0f);
            yield return Until(() => Webbed(primary, web) != null && Webbed(near, web) != null,
                "A single wide net roots the marked primary and the unpoisoned neighbor beyond direct cast range");

            Require(near.Health.Current == near.Health.Max && far.Health.Current == far.Health.Max && Webbed(far, web) == null,
                "The web's area applies control without impact damage and leaves the distant enemy mobile");
            float expectedDuration = web.StatusOnHit.duration * webAttack.Stats.statusDurationMultiplier *
                                     web.GetStatusDurationMultiplier(CombatTeam.Player);
            float poisonBonus = webAttack.Talents.Get(TalentEffect.ProjectileStatusDurationOnMarked, web);
            Require(poisonBonus > 0f && Mathf.Abs(FullDuration(Webbed(near, web)) - expectedDuration) < .02f &&
                Mathf.Abs(FullDuration(Webbed(primary, web)) - expectedDuration * (1f + poisonBonus)) < .02f,
                "The authored poison synergy extends a real web only on its poisoned target");
            yield return Observe();
        }

        private IEnumerator VerifySplittingWeb()
        {
            yield return EnterBattle(SpiderMotherAsset);
            var web = (WebAttackDefinition)Attack("SpiderWeb");
            SelectSecondaryBuildForm(web, TalentEffect.ProjectileSplit);
            PostponeClutch();

            ShowDemoTitle("Паутина · Рассыпная сеть");
            AttackInstance webAttack = run.FindAttack(web);
            float range = webAttack.Stats.range;
            EnemyActor primary = Dummy(Vector2.right * (range - .65f));
            EnemyActor upper = Dummy(new Vector2(range + .65f, 1.8f));
            EnemyActor lower = Dummy(new Vector2(range + .5f, -1.65f));

            yield return Until(() => Webbed(primary, web) != null, "The primary target is caught by the cast projectile");
            Require(Webbed(upper, web) == null && Webbed(lower, web) == null,
                "The splitting form needs its secondary nets to travel before they root another target");
            yield return Until(() => Webbed(upper, web) != null && Webbed(lower, web) != null,
                "Two real secondary nets fly to distinct targets outside direct cast range");
            float primaryDamage = primary.Health.Max - primary.Health.Current;
            float upperDamage = upper.Health.Max - upper.Health.Current;
            float lowerDamage = lower.Health.Max - lower.Health.Current;
            Require(upperDamage > 0f && upperDamage < primaryDamage && Mathf.Abs(upperDamage - lowerDamage) < .02f,
                "The two secondary projectiles apply their own reduced damage and subdue both enemies");
            yield return Observe();
        }

        private void PostponeClutch()
        {
            var brood = hero.Hero.Config.startingAttacks.OfType<BroodAttackDefinition>().Single();
            run.FindAttack(brood).StartCooldown(30f);
        }

        private static ActiveStatusEffect Webbed(EnemyActor target, WebAttackDefinition web) => target.Health.Statuses.Find(web.StatusOnHit, null);

        private static float FullDuration(ActiveStatusEffect status) => status.RemainingSeconds / status.RemainingRatio;
    }
}
#endif
