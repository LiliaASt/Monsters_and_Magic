using System.Collections.Generic;
using System.Linq;

public class ResourceWallet
{
    private readonly List<ResourceState> states;
    private readonly Dictionary<string, ResourceState> resources;

    public ResourceWallet(List<ResourceState> states)
    {
        this.states = states;
        NormalizeCurrency(CurrencyIds.Crystals);
        NormalizeCurrency(CurrencyIds.Aether);
        resources = states.ToDictionary(state => state.id);
    }

    private void NormalizeCurrency(string currencyId)
    {
        int first = -1;
        long balance = 0;
        for (int i = 0; i < states.Count; i++)
        {
            if (CurrencyIds.Canonicalize(states[i].id) != currencyId)
                continue;

            if (first < 0)
                first = i;

            balance += states[i].amount;
        }

        if (first < 0)
        {
            states.Add(new ResourceState { id = currencyId });
            return;
        }

        ResourceState canonical = states[first];
        canonical.amount = checked((int)balance);
        canonical.id = currencyId;
        for (int i = states.Count - 1; i > first; i--)
            if (CurrencyIds.Canonicalize(states[i].id) == currencyId)
                states.RemoveAt(i);
    }

    public int Get(ResourceConfig resource)
    {
        return Get(resource.id);
    }

    public int Get(string id)
    {
        return resources.TryGetValue(CurrencyIds.Canonicalize(id), out ResourceState state)
            ? state.amount
            : 0;
    }

    public void Add(ResourceConfig resource, int amount)
    {
        Add(resource.id, amount);
    }

    public void Add(string id, int amount)
    {
        id = CurrencyIds.Canonicalize(id);
        if (!resources.TryGetValue(id, out ResourceState state))
        {
            state = new ResourceState { id = id };
            resources.Add(id, state);
            states.Add(state);
        }

        state.amount += amount;
    }

    public bool Spend(ResourceConfig resource, int amount)
    {
        return Spend(resource.id, amount);
    }

    public bool Spend(string id, int amount)
    {
        if (!resources.TryGetValue(CurrencyIds.Canonicalize(id), out ResourceState state) ||
            state.amount < amount)
        {
            return false;
        }

        state.amount -= amount;
        return true;
    }
}
