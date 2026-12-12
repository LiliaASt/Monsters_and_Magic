using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "EnemySet", menuName = "Monsters and Magic/Enemy Set")]
public class EnemySet : ScriptableObject
{
    private readonly List<EnemyActor> enemies = new();
    private readonly List<EnemyActor> allies = new();
    public IReadOnlyList<EnemyActor> Items => enemies;

    internal IReadOnlyList<EnemyActor> OnTeam(CombatTeam team) => GetTeam(team);

    internal IReadOnlyList<EnemyActor> OpponentsOf(CombatTeam team) =>
        GetTeam(team == CombatTeam.Player ? CombatTeam.Enemy : CombatTeam.Player);

    public void Add(EnemyActor actor)
    {
        GetTeam(actor.Team).Add(actor);
    }

    public void Remove(EnemyActor actor)
    {
        GetTeam(actor.Team).Remove(actor);
    }

    private List<EnemyActor> GetTeam(CombatTeam team) => team == CombatTeam.Player ? allies : enemies;
}
