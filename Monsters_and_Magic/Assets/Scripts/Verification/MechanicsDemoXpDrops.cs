#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using UnityEngine;

namespace MonstersAndMagic.Verification
{
    public sealed partial class MechanicsDemoSession
    {
        private IEnumerator XpDrops()
        {
            yield return EnterBattle(ElfAsset);
            hero.enabled = false;
            Vector2 offset = Vector2.up * 10f;

            var presets = new[]
            {
                (Name: "Enemy_Grunt", Total: 3, Count: 1),
                (Name: "Enemy_Runner", Total: 5, Count: 2),
                (Name: "Enemy_Spider", Total: 2, Count: 1),
                (Name: "Enemy_Shaman", Total: 8, Count: 3),
                (Name: "Enemy_Brute", Total: 12, Count: 4),
                (Name: "Enemy_SpiderMother", Total: 12, Count: 4),
                (Name: "Enemy_SpiderEgg", Total: 0, Count: 0)
            };
            foreach (var preset in presets)
            {
                EnemyActor unit = Spawn(preset.Name, offset);
                XPOrb[] orbs = DropOrbs(unit, preset.Total, preset.Count);
                foreach (XPOrb orb in orbs)
                {
                    orb.gameObject.SetActive(false);
                    Destroy(orb.gameObject);
                }
            }

            var paid = Load<EnemyConfig>(Configs + "Enemies/Enemy_Runner.asset");
            EnemyActor ally = spawner.TrySpawnHatchery(paid, paid, CombatTeam.Player,
                (Vector2)hero.Origin.position + offset, 1, 4f);
            Require(ally != null && ally.Team == CombatTeam.Player && ally.Config.xpReward > 0,
                "The allied fixture uses a real enemy config that normally awards experience");
            DropOrbs(ally, 0, 0);

            EnemyActor elite = Spawn("Enemy_Cinderbreath", offset);
            XPOrb[] eliteOrbs = DropOrbs(elite, 18, 5);
            Vector2 dropCenter = elite.Origin.position;
            yield return new WaitForFixedUpdate();
            Vector2[] directions = eliteOrbs.Select(orb => orb.GetComponent<Rigidbody2D>().linearVelocity.normalized).ToArray();
            Require(directions.All(direction => direction.sqrMagnitude > .99f) &&
                directions.Select((direction, index) => directions.Skip(index + 1)
                    .All(other => Vector2.Dot(direction, other) < .8f)).All(spread => spread),
                "The elite's five experience pickups scatter in distinct directions");
            Require(eliteOrbs.All(orb => Vector2.Distance(orb.transform.position, dropCenter) < 1f) && run.Xp == 0,
                "The five pickups start at the enemy and award no experience before collection");

            bool collected = false;
            int xpToNext = run.XpToNext;
            manager.Waves.SweepBeforeCompletion(() => collected = true);
            var choices = FindFirstObjectByType<LevelUpView>();
            yield return Until(() => choices.CanChoose, "The existing wave sweep collects all five scattered experience pickups");
            Require(!collected && run.Level == 2 && run.Xp == 18 - xpToNext && Time.timeScale == 0f,
                "Experience from all five pickups is credited even when the shared sweep opens the level-up choice");
            yield return ChooseClosingWaveStat(choices);
            yield return Until(() => collected, "The sweep completes after the earned upgrade is chosen");
            yield return Observe();
        }

        private IEnumerator ChooseClosingWaveStat(LevelUpView choices)
        {
            yield return Until(() => choices.CanChoose, "A closing-wave upgrade is ready to select");
            Transform slot = choices.transform.Find("Modal/Upgrade panel/Upgrade choices/Choice 1");
            var common = slot.GetComponentsInChildren<UnityEngine.UI.Button>()
                .First(button => button.isActiveAndEnabled && button.IsInteractable());
            Click(common);
        }

        private static XPOrb[] DropOrbs(EnemyActor unit, int total, int count)
        {
            unit.Health.TakeDamage(unit.Health.Current, DamageType.Magical);
            XPOrb[] orbs = FindObjectsByType<XPOrb>(FindObjectsSortMode.None);
            Require(unit.IsDead && orbs.Length == count && orbs.Sum(orb => orb.Value) == total &&
                orbs.All(orb => orb.Value > 0),
                $"The actual drop from {unit.Config.displayName} ({unit.Team}) is {count} orbs carrying {total} XP");
            return orbs;
        }
    }
}
#endif
