using System;
using System.Collections.Generic;
using System.Linq;

public class ProfileFactory
{
    private readonly IReadOnlyList<HeroConfig> startingHeroes;
    internal string DefaultHeroId => startingHeroes[0].id;

    public ProfileFactory(IEnumerable<HeroConfig> startingHeroes)
    {
        this.startingHeroes = startingHeroes.ToArray();
        if (this.startingHeroes.Count == 0)
            throw new ArgumentException("At least one hero must be available from the start.", nameof(startingHeroes));
    }

    public ProfileState Create()
    {
        List<HeroState> heroes = startingHeroes.Select(CreateHeroState).ToList();

        return new ProfileState
        {
            version = ProfileState.CurrentVersion,
            selectedHeroId = DefaultHeroId,
            resources = new List<ResourceState>(),
            heroes = heroes
        };
    }

    public bool AddMissingStartingHeroes(ProfileState state)
    {
        bool changed = false;
        foreach (HeroConfig config in startingHeroes)
        {
            if (state.heroes.Exists(hero => hero.id == config.id))
                continue;

            state.heroes.Add(CreateHeroState(config));
            changed = true;
        }

        return changed;
    }

    private static HeroState CreateHeroState(HeroConfig config)
    {
        return new HeroState
        {
            id = config.id,
            globalLevel = 1,
            completedLevels = 0,
            currentLevel = 1
        };
    }
}
