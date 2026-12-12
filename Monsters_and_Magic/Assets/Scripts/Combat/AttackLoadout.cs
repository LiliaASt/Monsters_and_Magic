using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class AttackLoadout
{
    private readonly List<(IAttack Attack, AttackInstance Instance)> attacks = new();
    private readonly List<(IPassiveAttack Attack, AttackInstance Instance)> passiveAttacks = new();
    private (IWindupAttack Attack, AttackInstance Instance) windup;
    private int nextAttack;

    public bool IsWindingUp => windup.Attack?.IsWindingUp == true;
    public Vector2 AimDirection => IsWindingUp ? windup.Attack.AimDirection : Vector2.zero;
    internal Vector2? MovementVelocity => IsWindingUp && windup.Attack is IMovementAttack movement ? movement.MovementVelocity : null;

    internal bool TryGetWindupTelegraph(out AttackTelegraph telegraph)
    {
        if (IsWindingUp && windup.Attack is IAttackTelegraph provider)
            return provider.TryGetWindupTelegraph(out telegraph);

        telegraph = default;
        return false;
    }

    public void Add(IAttackSource source, AttackInstance instance)
    {
        IAttack attack = instance.Definition.Create();
        attack.Initialize(source, instance);
        if (attack is IPassiveAttack passive)
            passiveAttacks.Add((passive, instance));
        else
            attacks.Add((attack, instance));
    }

    public void Tick(Action<AttackInstance> onCast = null, bool actionsAllowed = true, bool passiveActionsAllowed = true,
        bool movementAllowed = true)
    {
        foreach (var slot in passiveAttacks)
        {
            if (passiveActionsAllowed)
                slot.Attack.Tick();
            else
                slot.Instance.TickCooldown(Time.deltaTime);
        }

        if (!actionsAllowed)
        {
            foreach (var slot in attacks)
                slot.Instance.TickCooldown(Time.deltaTime);
            return;
        }

        if (IsWindingUp)
        {
            var winding = windup;
            foreach (var slot in attacks)
                if (slot.Attack != winding.Attack)
                    slot.Instance.TickCooldown(Time.deltaTime);

            if (winding.Attack.Tick())
                onCast?.Invoke(winding.Instance);
            return;
        }

        int first = nextAttack;
        int count = attacks.Count;
        for (int offset = 0; offset < count; offset++)
        {
            int index = (first + offset) % count;
            var slot = attacks[index];
            if (IsWindingUp || (!movementAllowed && slot.Attack is IMovementAttack))
            {
                slot.Instance.TickCooldown(Time.deltaTime);
                continue;
            }

            bool castStarted = slot.Attack.Tick();
            if (slot.Attack is IWindupAttack next && next.IsWindingUp)
            {
                windup = (next, slot.Instance);
                // Give other ready abilities first use of the next free cast window.
                nextAttack = index + 1;
            }
            if (castStarted)
                onCast?.Invoke(slot.Instance);
        }
    }

    public void CancelWindup()
    {
        windup.Attack?.CancelWindup();
        windup = default;
    }
}
