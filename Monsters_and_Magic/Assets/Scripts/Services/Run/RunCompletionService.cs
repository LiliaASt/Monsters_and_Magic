public class RunCompletionService
{
    private readonly ProfileService profile;

    public RunCompletionService(ProfileService profile)
    {
        this.profile = profile;
    }

    public RunRewards Complete(
        RunResult result,
        RunRewardProvider rewardProvider)
    {
        RunRewards rewards = rewardProvider.GetRewards(result);

        profile.Player.ApplyRun(result, rewards, result.RunId);
        profile.Save();
        return rewards;
    }
}
