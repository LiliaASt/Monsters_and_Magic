using System;
using System.Collections.Generic;
using UnityEngine;

public abstract class WaveModifier : ScriptableObject
{
    public virtual IReadOnlyList<SpawnGroupConfig> ForcedGroups => Array.Empty<SpawnGroupConfig>();

    public abstract bool Applies(int waveNumber);

    public void Apply(WaveState wave)
    {
        Adjust(wave);
        foreach (SpawnGroupConfig group in ForcedGroups)
            if (group != null)
                wave.AddForcedGroup(group);
    }

    protected abstract void Adjust(WaveState wave);
}
