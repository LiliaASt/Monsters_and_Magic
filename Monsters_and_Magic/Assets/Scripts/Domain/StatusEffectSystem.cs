using System;
using System.Collections.Generic;

public sealed class StatusEffectSystem
{
    private readonly HashSet<Health> targets = new();
    private readonly List<Health> snapshot = new();
    private bool ticking;

    public void Track(Health health)
    {
        if (health != null)
            targets.Add(health);
    }

    public void Untrack(Health health)
    {
        targets.Remove(health);
    }

    public void Clear()
    {
        var tracked = new List<Health>(targets);
        targets.Clear();
        foreach (Health target in tracked)
            target.Statuses.Clear();
    }

    public void Tick(float seconds, Func<float> random)
    {
        if (ticking || seconds <= 0f || !float.IsFinite(seconds))
            return;

        if (random == null)
            throw new ArgumentNullException(nameof(random));

        ticking = true;
        try
        {
            snapshot.AddRange(targets);
            foreach (Health target in snapshot)
                if (!target.IsDead && targets.Contains(target))
                    target.Statuses.Tick(seconds, random);
        }
        finally
        {
            snapshot.Clear();
            ticking = false;
        }
    }
}
