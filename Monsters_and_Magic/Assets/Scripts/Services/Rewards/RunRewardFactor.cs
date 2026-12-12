using System;
using UnityEngine;

[Serializable]
public class RunRewardFactor
{
    [SerializeField] private RunRewardMetric metric;
    [SerializeField] private AnimationCurve amount = AnimationCurve.Linear(0f, 0f, 1f, 1f);
    [SerializeField, Min(0f)] private float unitsPerStep;
    [SerializeField] private bool useMetricValue;

    public float Evaluate(RunResult result)
    {
        float value = GetValue(result);
        if (unitsPerStep > 0f)
            value = Mathf.Floor(value / unitsPerStep);

        return useMetricValue ? value : amount.Evaluate(value);
    }

    private float GetValue(RunResult result)
    {
        switch (metric)
        {
            case RunRewardMetric.Kills:
                return result.Kills;

            case RunRewardMetric.Xp:
                return result.Xp;

            case RunRewardMetric.CrystalsCollected:
                return result.CrystalsCollected;

            default:
                return result.Elapsed;
        }
    }
}
