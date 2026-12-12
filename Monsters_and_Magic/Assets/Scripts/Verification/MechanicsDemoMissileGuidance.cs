#if UNITY_EDITOR
using System;
using System.Collections;
using UnityEngine;

namespace MonstersAndMagic.Verification
{
    public sealed partial class MechanicsDemoSession
    {
        private IEnumerator VerifyDistantGuidedMissile()
        {
            yield return EnterBattle(MageAsset);
            hero.enabled = false;

            var missile = (ProjectileAttackDefinition)Attack("Hero1_MagicMissile");
            AttackInstance attack = run.FindAttack(missile);
            float range = attack.Stats.range;
            Vector2 origin = hero.Origin.position;

            EnemyActor stationary = Dummy(Vector2.right * (range - .05f));
            yield return VerifyImpact(stationary, Vector2.zero, "The curved missile hits a stationary target at almost maximum cast range");
            stationary.gameObject.SetActive(false);
            Destroy(stationary.gameObject);

            RunTalent swift = Array.Find(missile.talents, talent => talent.effect == TalentEffect.ProjectileSpeed);
            for (int rank = 0; rank < swift.maxRank; rank++)
                attack.Talents.Add(swift);
            EnemyActor moving = Dummy(Vector2.right * (range - 1.2f));
            yield return VerifyImpact(moving, Vector2.down * 3f, "The upgraded missile follows a distant target across the original flight line");

            IEnumerator VerifyImpact(EnemyActor enemy, Vector2 velocity, string message)
            {
                Vector2 targetStart = enemy.Origin.position;
                Rigidbody2D targetBody = enemy.GetComponent<Rigidbody2D>();
                Projectile.Spawn(missile, hero, attack.Impact, attack.Stats.damage, range,
                    hero.Origin.position, hero.Origin.position, enemy.Origin, attack: attack);
                Projectile projectile = FindFirstObjectByType<Projectile>();
                Require(projectile != null, "The range check launches the authored Magic Missile");

                float start = Time.fixedTime;
                float widestArc = 0f;
                var fixedStep = new WaitForFixedUpdate();
                while (projectile != null && Time.fixedTime - start <= missile.duration + .1f)
                {
                    float elapsed = Time.fixedTime - start;
                    widestArc = Mathf.Max(widestArc, projectile.transform.position.y - origin.y);
                    if (velocity != Vector2.zero)
                        Park(targetBody, targetStart + velocity * Mathf.Min(elapsed, 1.65f));
                    yield return fixedStep;
                }

                Require(Mathf.Approximately(enemy.Health.Max - enemy.Health.Current, attack.Stats.damage), message);
                Require(widestArc > .3f, "The guided missile still leaves its launch line along the authored arc");
            }
        }
    }
}
#endif
