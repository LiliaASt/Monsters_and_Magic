using UnityEngine;

public abstract class RunRewardRule : ScriptableObject
{
    [SerializeField] private ResourceConfig resource;
    [SerializeField] private string reason;

    public ResourceConfig Resource => resource;
    public string Reason => reason;

    public abstract int GetAmount(RunResult result);
}
