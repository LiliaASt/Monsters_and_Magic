using System;
using System.Collections.Generic;

[Serializable]
public class ProfileState
{
    public const int CurrentVersion = 5;

    public int version = CurrentVersion;
    public string playerName = "";
    public string selectedHeroId;
    public List<ResourceState> resources = new();
    public List<HeroState> heroes = new();
    public PlayerStatsState stats = new();
    public SyncState sync = new();

    public bool Migrate()
    {
        bool changed = version < CurrentVersion || resources == null;
        if (version < 3)
        {
            stats = new PlayerStatsState();
            sync = new SyncState();
        }

        if (version < CurrentVersion)
            version = CurrentVersion;

        resources ??= new List<ResourceState>();
        return changed;
    }
}

[Serializable]
public class PlayerStatsState
{
    public int totalRuns;
    public int wins;
    public int deaths;
    public int totalKills;
    public List<string> appliedRunIds = new();
}

[Serializable]
public class SyncState
{
    public long revision;
    public bool pending;
    public string lastSyncedHash;
}
