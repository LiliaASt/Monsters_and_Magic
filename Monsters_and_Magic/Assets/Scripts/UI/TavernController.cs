using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class TavernController : MonoBehaviour
{
    [SerializeField] private TavernPreviewView heroPreview;
    [SerializeField] private Button backButton;
    [SerializeField] private RectTransform portraitList;
    [SerializeField] private TavernPortraitView portraitPrefab;
    [SerializeField] private TavernStatsView heroDetails;

    private readonly List<TavernPortraitView> rows = new();
    private GameContext context;
    private Player displayedPlayer;
    private bool leaving;

    private void Start()
    {
        context = GameContext.Instance;
        backButton.onClick.AddListener(Close);
        ShowAvailableHeroes();
    }

    private void Update()
    {
        if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            Close();

        if (!leaving && displayedPlayer != context.Player)
            ShowAvailableHeroes();
    }

    private void ShowAvailableHeroes()
    {
        foreach (TavernPortraitView row in rows)
        {
            row.gameObject.SetActive(false);
            Destroy(row.gameObject);
        }
        rows.Clear();

        displayedPlayer = context.Player;
        var ownedHeroes = displayedPlayer.Heroes.ToDictionary(hero => hero.Id);
        foreach (HeroConfig entry in GameCatalog.Load().heroes)
        {
            if (!ownedHeroes.TryGetValue(entry.id, out Hero hero) || hero.Config.portrait == null)
                continue;

            TavernPortraitView row = Instantiate(portraitPrefab, portraitList);
            row.Bind(hero.Id, hero.Config.portrait, SelectHero);
            rows.Add(row);
        }

        ShowSelectedHero();
    }

    private void SelectHero(string id)
    {
        if (leaving || !context.Player.SelectHero(id))
            return;

        context.Save();
        ShowSelectedHero();
    }

    private void ShowSelectedHero()
    {
        Hero selected = context.Player.SelectedHero;
        heroPreview.Bind(selected);
        AttackDefinition[] starting = selected.StartingAttacks.Where(attack => attack != null).Distinct().ToArray();
        IEnumerable<AttackDefinition> upgrades = (selected.Config.availableAttacks ?? Array.Empty<AttackDefinition>())
            .Where(attack => attack != null)
            .Except(starting)
            .OrderBy(attack => attack.displayName, StringComparer.CurrentCulture)
            .ThenBy(attack => attack.id, StringComparer.Ordinal);
        heroDetails.Show(selected, starting, upgrades);

        foreach (TavernPortraitView row in rows)
            row.SetSelected(row.HeroId == selected.Id);
    }

    private void Close()
    {
        if (leaving)
            return;

        leaving = context.Flow.OpenMenu();
    }

    private void OnDestroy()
    {
        if (backButton != null)
            backButton.onClick.RemoveListener(Close);
    }
}
