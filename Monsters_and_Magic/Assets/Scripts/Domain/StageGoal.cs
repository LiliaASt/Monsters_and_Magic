using System;

public abstract class StageGoal
{
    public abstract bool Reached(float elapsed, int kills);
    public virtual bool RequiresClearing => false;
}

public class KillGoal : StageGoal
{
    private readonly int quota;

    public KillGoal(int quota)
    {
        this.quota = quota;
    }

    public int Remaining(int kills) => (int)Math.Clamp((long)quota - kills, 0L, int.MaxValue);

    public override bool Reached(float elapsed, int kills)
    {
        return kills >= quota;
    }

    public override bool RequiresClearing => true;
}

public class SurviveGoal : StageGoal
{
    private readonly float duration;

    public SurviveGoal(float duration)
    {
        this.duration = duration;
    }

    public float Remaining(float elapsed) => Math.Max(0f, duration - elapsed);

    public override bool Reached(float elapsed, int kills)
    {
        return elapsed >= duration;
    }
}

public class WaveGoal : StageGoal
{
    public override bool Reached(float elapsed, int kills)
    {
        return false;
    }
}
