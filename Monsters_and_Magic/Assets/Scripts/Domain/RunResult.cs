using System;

public sealed class RunResult
{
    public string RunId { get; }
    public RunState State { get; }
    public float Elapsed { get; }
    public int Kills { get; }
    public int Xp { get; }
    public int CrystalsCollected { get; }

    public RunResult(
        RunState state,
        float elapsed,
        int kills,
        int xp,
        int crystalsCollected = 0,
        string runId = null)
    {
        RunId = runId ?? Guid.NewGuid().ToString("N");
        State = state;
        Elapsed = elapsed;
        Kills = kills;
        Xp = xp;
        CrystalsCollected = crystalsCollected;
    }
}
