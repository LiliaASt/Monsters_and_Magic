#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MonstersAndMagic.Verification
{
    public sealed partial class MechanicsDemoSession
    {
        private IEnumerator ShowcaseShaman()
        {
            yield return EnterBattle(ElfAsset, Attack("Elf_SwordSlash"));
            hero.enabled = false;
            EnemyActor target = Dummy(new Vector2(1.3f, 0f));
            target.Config.movement = EnemyMovement.Stationary;
            target.Health.SetMax(60f);
            EnemyActor bystander = Dummy(new Vector2(1.6f, -3.4f));
            EnemyActor shaman = Spawn("Enemy_Shaman", new Vector2(2.65f, .9f));
            var aura = shaman.Attacks.Select(attack => attack.Definition).OfType<RegenerationAuraAttackDefinition>().SingleOrDefault();
            Require(aura?.regeneration != null, "Shaman has its authored regeneration aura.");

            ShowDemoTitle("Герой ранит союзника шамана");
            yield return Observe();
            hero.enabled = true;
            yield return Until(() => target.Health.Current < target.Health.Max,
                "The hero attacks the stationary enemy next to the shaman.", 3f);
            float woundedHealth = target.Health.Current;
            hero.enabled = false;
            ShowDemoTitle("Шаман накладывает регенерацию");
            yield return Until(() => target.Health.Statuses.Active.Any(effect => effect.Config == aura.regeneration),
                "The shaman applies its regeneration aura to the wounded ally.", 4f);
            yield return Until(() => target.Health.Current > woundedHealth,
                "Regeneration restores the wounded ally's health.", 3f);
            Require(Mathf.Approximately(bystander.Health.Current, bystander.Health.Max),
                "The bystander remains unwounded throughout the demonstration.");
            yield return Observe();
        }

        private IEnumerator ShowcaseEnemyBrood()
        {
            yield return EnterUnarmedMonsterShowcase();
            var clutch = (BroodAttackDefinition)Attack("SpiderBrood");
            Require(clutch != null && clutch.egg != null && clutch.hatchling != null,
                "The spider mother has an authored egg and hatchling.");
            EnemyActor egg = null;
            var hatchlings = new List<EnemyActor>();
            void RecordBrood(EnemyActor actor)
            {
                if (actor.Config == clutch.egg)
                    egg = actor;
                if (actor.Config == clutch.hatchling)
                    hatchlings.Add(actor);
            }

            spawner.Spawned += RecordBrood;
            var heroBody = hero.GetComponent<Rigidbody2D>();
            bool originalSimulation = heroBody.simulated;
            heroBody.simulated = false;
            hero.enabled = false;
            try
            {
                EnemyActor mother = Spawn("Enemy_SpiderMother", new Vector2(2.7f, .15f));
                Dummy(new Vector2(1.5f, -2.05f));
                Dummy(new Vector2(3.05f, 2.45f));
                ShowDemoTitle("Мать пауков откладывает кладку");
                yield return Until(() => egg != null, "The enemy spider mother lays a clutch.");
                Require(egg.Team == CombatTeam.Enemy && !egg.Health.IsDead, "The clutch is an intact enemy entity.");
                mother.enabled = false;

                ShowDemoTitle("Из кладки вылупляются паучата");
                yield return Until(() => hatchlings.Count == clutch.hatchCount,
                    "The intact egg hatches the configured number of spiders.", clutch.hatchSeconds + 2f);
                Require(hatchlings.TrueForAll(spider => spider.Team == CombatTeam.Enemy),
                    "Hatchlings inherit the enemy mother's team.");
                Require(run.Kills == 0, "Hatching an egg does not credit a kill.");
                yield return Observe();
            }
            finally
            {
                heroBody.simulated = originalSimulation;
                spawner.Spawned -= RecordBrood;
            }
        }

        private IEnumerator ShowcaseSpiderAndFox()
        {
            yield return EnterUnarmedMonsterShowcase();
            var spiderConfig = Load<EnemyConfig>(Configs + "Enemies/Enemy_Spider.asset");
            ShowDemoTitle("Паук перебегает за край экрана, возвращается и кусает");
            yield return VerifySpiderRetreat(spiderConfig);

            EnemyActor mother = SpawnMotherReadyToWeb(new Vector2(-3.1f, 0f));
            var foxConfig = Copy(Load<EnemyConfig>(Configs + "Enemies/Enemy_Runner.asset"));
            var sprint = Copy((MovementAttackDefinition)Attack("FoxSprint"));
            sprint.charge.cooldownStagger = 0f;
            foxConfig.attacks = new[] { new EnemyAttackSlot { definition = sprint, rank = 1 } };
            EnemyActor fox = Place(foxConfig, new Vector2(2f, 0f));
            EnemyActor grunt = Spawn("Enemy_Grunt", new Vector2(0f, 2.9f));
            mother.enabled = false;
            fox.enabled = false;
            grunt.enabled = false;

            ShowDemoTitle("Мать пауков ловит героя паутиной");
            yield return Observe();
            mother.enabled = true;
            yield return Until(() => hero.Health.Statuses.HasActive(StatusEffectKind.Immobilized),
                "The Spider Mother's projectile roots the hero.", 4f);
            Require(FindFirstObjectByType<SpiderSnareVisual>() != null,
                "The web creates the snare visual.");
            mother.enabled = false;

            var heroBody = hero.GetComponent<Rigidbody2D>();
            Vector2 trappedPosition = heroBody.position;
            float trappedHealth = hero.Health.Current;
            fox.enabled = true;
            ShowDemoTitle("Лиса пробегает сквозь героя и толкает его");
            yield return Until(() => ((ICombatBody)fox).Body.IsPhasing && heroBody.position.x < trappedPosition.x - .06f,
                "The fox phases through the rooted hero and pushes them.", 2f);
            Require(hero.Health.Statuses.HasActive(StatusEffectKind.Immobilized), "The fox push occurs while the hero is still rooted.");
            Require(Mathf.Approximately(hero.Health.Current, trappedHealth), "The fox sprint deals no damage.");
            yield return Until(() => fox.transform.position.x < trappedPosition.x - .65f,
                "The fox continues past the hero along its fixed path.", 2f);
            fox.enabled = false;
            yield return Observe();

            Vector2 gruntStart = grunt.transform.position;
            grunt.enabled = true;
            ShowDemoTitle("Гоблин догоняет героя и бьёт вблизи");
            yield return Until(() => hero.Health.Current < trappedHealth,
                "The ordinary grunt reaches and strikes the hero.", 5f);
            Require(Vector2.Distance(gruntStart, grunt.transform.position) > .5f,
                "The grunt approaches the hero before its melee hit.");
            yield return Observe();
        }

        private IEnumerator ShowcaseOgreAndFire()
        {
            yield return EnterUnarmedMonsterShowcase();
            EnemyActor blocker = Dummy(new Vector2(1.6f, 0f));
            blocker.Config.movement = EnemyMovement.Stationary;
            EnemyActor ogre = Spawn("Enemy_Brute", new Vector2(3.2f, 0f));
            var fireBreatherConfig = Copy(Load<EnemyConfig>(Configs + "Enemies/Enemy_Cinderbreath.asset"));
            AttackDefinition breath = DeterministicStatus(Attack("FireCone"));
            fireBreatherConfig.attacks = new[] { new EnemyAttackSlot { definition = breath, rank = 1 } };
            fireBreatherConfig.movement = EnemyMovement.Stationary;
            EnemyActor fireBreather = Place(fireBreatherConfig, new Vector2(-2.5f, 1.9f));
            fireBreather.enabled = false;

            Vector2 blockerStart = blocker.transform.position;
            float heroHealth = hero.Health.Current;
            ShowDemoTitle("Громила идёт на таран и расталкивает союзников");
            yield return Until(() => GameObject.Find("Ram warning") != null,
                "The ogre telegraphs its shoulder charge.", 4f);
            yield return Until(() => Mathf.Abs(blocker.transform.position.y - blockerStart.y) > .35f,
                "The ogre shoves its ally aside.", 3f);
            Require(Mathf.Approximately(blocker.Health.Current, blocker.Health.Max) && !blocker.Health.Statuses.IsStunned,
                "The ally takes no damage and no stun from the shove.");
            Require(ogre.Health.IsInvulnerable, "The ogre is invulnerable during its charge.");

            ShowDemoTitle("Таран оглушает героя");
            yield return Until(() => hero.Health.Statuses.IsStunned && hero.Health.Current < heroHealth,
                "The ogre's charge damages and stuns the hero.", 3f);
            fireBreather.enabled = true;
            ShowDemoTitle("Огнедыш готовит огненный конус");
            yield return Until(() => GameObject.Find("Fire cone warning") != null,
                "The fire breather telegraphs its cone.", 4f);
            yield return Until(() => hero.Health.Statuses.Active.Any(effect => effect.Config == breath.StatusOnHit),
                "The cone applies the burn status to the hero.", 4f);
            ShowDemoTitle("Герой горит");
            yield return Observe();
        }

        private IEnumerator EnterUnarmedMonsterShowcase()
        {
            AttackDefinition sword = Copy(Attack("Elf_SwordSlash"));
            sword.ranks = new[] { new AttackStats { range = 0f, damage = 0f } };
            yield return EnterBattle(ElfAsset, sword);
        }
    }
}
#endif
