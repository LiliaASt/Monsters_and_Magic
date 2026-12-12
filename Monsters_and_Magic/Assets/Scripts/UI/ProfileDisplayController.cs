using System;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(ProfileDisplayView))]
public class ProfileDisplayController : MonoBehaviour
{
    [SerializeField] private StageConfig[] bestiaryStages;

    private ProfileDisplayView view;
    private EnemyConfig inspectedEnemy;
    private bool leaving;

    private void Awake()
    {
        view = GetComponent<ProfileDisplayView>();
    }

    private void Start()
    {
        view.SetBackButtonClick(OnBackClicked);
        var player = GameContext.Instance.Player;

        view.SetName(player.Name);

        view.SetHeroLevel(player.SelectedHero.GlobalLevel);

        view.SetCrystals(player.Resources.Get(CurrencyIds.Crystals));
        view.SetAether(player.Resources.Get(CurrencyIds.Aether));

        view.SetStats(
            player.Stats.totalRuns,
            player.Stats.wins,
            player.Stats.deaths,
            player.Stats.totalKills
        );

        EnemyConfig[] entries = bestiaryStages
            .SelectMany(stage => stage != null && stage.Waves != null
                ? stage.Waves.GetEnemyRoster()
                : Enumerable.Empty<EnemyConfig>())
            .Distinct()
            .OrderBy(enemy => enemy.DangerLevel)
            .ThenBy(enemy => enemy.displayName, StringComparer.CurrentCulture)
            .ToArray();
        inspectedEnemy = entries.FirstOrDefault();
        view.Bestiary.Initialize(entries, SelectEnemy);
        view.BindTabs(() => view.ShowBestiary(false), OpenBestiary, entries.Length > 0);
        view.ShowBestiary(false);
    }

    private void Update()
    {
        if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            OnBackClicked();
    }

    private void OnBackClicked()
    {
        if (leaving)
            return;

        leaving = GameContext.Instance.Flow.OpenMenu();
    }

    private void OpenBestiary()
    {
        view.ShowBestiary(true);
        view.Bestiary.Show(inspectedEnemy);
    }

    private void SelectEnemy(EnemyConfig enemy)
    {
        if (inspectedEnemy == enemy)
            return;

        inspectedEnemy = enemy;
        view.Bestiary.Show(enemy);
    }
}
