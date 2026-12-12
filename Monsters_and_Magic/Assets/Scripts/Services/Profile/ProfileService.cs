using UnityEngine;

using System.Collections.Generic;

public class ProfileService
{
    private readonly ILocalStorage<ProfileState> storage;
    private readonly ProfileFactory factory;
    private readonly IReadOnlyDictionary<string, HeroConfig> heroConfigs;
    private readonly IReadOnlyList<ResourceConfig> resourceConfigs;

    private ProfileState state;

    public Player Player { get; private set; }

    public ProfileService(
        ILocalStorage<ProfileState> storage,
        ProfileFactory factory,
        IReadOnlyDictionary<string, HeroConfig> heroConfigs,
        IReadOnlyList<ResourceConfig> resourceConfigs = null)
    {
        this.storage = storage;
        this.factory = factory;
        this.heroConfigs = heroConfigs;
        this.resourceConfigs = resourceConfigs ?? System.Array.Empty<ResourceConfig>();
    }

    public void Load()
    {
        bool exists = storage.Exists;

        state = exists
            ? storage.Load()
            : factory.Create();

        bool updated = PrepareState(state);
        Player = new Player(state, heroConfigs);

        if (!exists || updated)
            Save();
    }

    public void Save()
    {
        storage.Save(state);
    }

    public long CurrentRevision => state.sync.revision;

    public bool HasPendingChanges => state.sync.pending;

    public void MarkChanged()
    {
        state.sync.pending = true;
        state.sync.revision++;
    }

    public string Serialize()
    {
        return JsonUtility.ToJson(state);
    }

    public void MarkSynced()
    {
        state.sync.pending = false;
        Save();
    }

    public void ReplaceState(ProfileState replacement)
    {
        PrepareState(replacement);
        Player replacementPlayer = new Player(replacement, heroConfigs);
        storage.Save(replacement);
        state = replacement;
        Player = replacementPlayer;
    }

    private bool PrepareState(ProfileState profile)
    {
        bool updated = profile.Migrate();
        updated |= factory.AddMissingStartingHeroes(profile);
        foreach (ResourceConfig resource in resourceConfigs)
        {
            if (resource == null || string.IsNullOrEmpty(resource.id) ||
                profile.resources.Exists(balance => CurrencyIds.Canonicalize(balance.id) == resource.id))
                continue;

            profile.resources.Add(new ResourceState { id = resource.id });
            updated = true;
        }

        string selectedId = profile.selectedHeroId;
        if (selectedId != null && heroConfigs.ContainsKey(selectedId) && profile.heroes.Exists(hero => hero.id == selectedId))
            return updated;

        profile.selectedHeroId = factory.DefaultHeroId;
        profile.sync.pending = true;
        profile.sync.revision++;
        return true;
    }
}
