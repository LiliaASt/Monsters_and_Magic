using System;
using System.Collections.Generic;
using UnityEngine;

public enum EnemyMovement
{
    ChaseHero,
    KeepDistance,
    SupportAllies,
    InterceptHero,
    ChargeHero,
    ArcApproach,
    SprintAlongHeading,
    SkitterApproach,
    Stationary
}

[Serializable]
public struct EnemyChargeSettings
{
    [Min(.05f)] public float minRange;
    [Min(.05f)] public float maxRange;
    [Min(.05f)] public float anticipation;
    [Tooltip("Maximum time spent rushing, including when a sprint is blocked on the way to its target.")]
    [Min(.05f)] public float duration;
    [Min(.1f)] public float speed;
    [Min(.05f)] public float recovery;
    [Tooltip("Travel distance for a directional sprint.")]
    [Min(.1f)] public float distance;
    [Tooltip("Time after a directional sprint before it can begin another windup.")]
    [Min(0f)] public float cooldown;
    [Tooltip("Additional delay between sprints, distributed across a pack's approaches.")]
    [Min(0f)] public float cooldownStagger;
    [Tooltip("Half-width of the sprint warning on the ground, in world units.")]
    [Min(.1f)] public float warningHalfWidth;
    public Material warningMaterial;
}

[Serializable]
public struct EnemySidestepSettings
{
    public bool enabled;
    [Tooltip("Random delay between flanking runs, in seconds.")]
    public Vector2 cooldownRange;
    [Min(.1f)] public float speed;
    [Tooltip("Distance past the side of the screen, as a fraction of viewport width.")]
    [Range(.03f, .25f)] public float offscreenPadding;
}

[Serializable]
public struct EnemyAttackSlot
{
    public AttackDefinition definition;
    [Min(1)] public int rank;
}

[CreateAssetMenu(fileName = "Enemy", menuName = "Monsters and Magic/Enemies/Enemy")]
public class EnemyConfig : ScriptableObject
{
    public string displayName = "Enemy";
    [Range(1, 5)] public int dangerLevel = 1;
    [Tooltip("This enemy uses a special arrival slot in timed waves with a mixed roster.")]
    public bool isSpecial;
    [TextArea] public string description;
    public EnemyActor prefab;
    public float maxHealth = 20f;
    [Min(0f)] public float regenPerSec;
    [Min(0f)] public float armor;
    public float moveSpeed = 1f;
    public EnemyMovement movement;
    [Min(0.1f)] public float preferredDistance = 2f;
    [Tooltip("Maximum time ahead of the hero to target when intercepting or flanking.")]
    [Min(0f)] public float leadSeconds = .75f;
    [Tooltip("Sideways component while maintaining attack range.")]
    [Range(0f, 1f)] public float rangedStrafe;
    [Tooltip("Distance inside which an approach uses no flank offset.")]
    [Min(.1f)] public float approachDirectDistance = 1.65f;
    [Tooltip("Distance at which an approach reaches its maximum flank offset.")]
    [Min(.1f)] public float approachOuterDistance = 8f;
    [Tooltip("Far approach speed for circling enemies intercepting a moving target.")]
    [Min(1f)] public float interceptionSpeedMultiplier = 1f;
    [Range(0f, 2f)] public float approachSideways = 1.25f;
    [Tooltip("Maximum sideways distance from the hero's predicted position when flanking.")]
    [Min(0f)] public float approachFlankWidth;
    public EnemyChargeSettings charge = new()
    {
        minRange = 2.1f,
        maxRange = 5.2f,
        anticipation = .38f,
        duration = .9f,
        speed = 5.4f,
        recovery = .68f,
        distance = 7f,
        cooldown = 1.8f,
    };
    public EnemySidestepSettings sidestep = new()
    {
        cooldownRange = new Vector2(4f, 9f),
        speed = 7.4f,
        offscreenPadding = .09f,
    };
    [Tooltip("Used by existing enemies when the attack list is empty.")]
    public AttackDefinition attack;
    public EnemyAttackSlot[] attacks = Array.Empty<EnemyAttackSlot>();
    [Min(0), Tooltip("Total experience carried by this enemy's dropped orbs.")]
    public int xpReward = 2;
    [Range(0, 5), Tooltip("Number of experience orbs to drop. Zero uses the enemy's danger level.")]
    public int xpOrbCountOverride;
    public GameObject deathEffect;

    public int DangerLevel => Mathf.Clamp(dangerLevel, 1, 5);
    public string Description => description ?? string.Empty;

    public IEnumerable<EnemyAttackSlot> GetAttackSlots()
    {
        var definitions = new HashSet<AttackDefinition>();
        if (attacks != null)
        {
            foreach (EnemyAttackSlot slot in attacks)
            {
                AttackDefinition definition = slot.definition;
                if (definition == null || definition.MaxRank == 0 || !definitions.Add(definition))
                    continue;

                yield return new EnemyAttackSlot
                {
                    definition = definition,
                    rank = Mathf.Clamp(slot.rank, 1, definition.MaxRank)
                };
            }
        }

        if (definitions.Count == 0 && attack != null && attack.MaxRank > 0)
            yield return new EnemyAttackSlot { definition = attack, rank = 1 };
    }
}
