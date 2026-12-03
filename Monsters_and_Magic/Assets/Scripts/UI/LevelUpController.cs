using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[RequireComponent(typeof(LevelUpView))]
public class LevelUpController : MonoBehaviour
{
    private LevelUpView view;
    private RunManager runManager;
    private Run currentRun;
    private bool isShowing = false;
    private bool subscribed = false;

    private void Awake()
    {
        view = GetComponent<LevelUpView>();
    }

    private void Start()
    {
        runManager = FindFirstObjectByType<RunManager>();
    }

    private void Update()
    {
        if (!subscribed && runManager?.CurrentRun != null)
        {
            currentRun = runManager.CurrentRun;
            currentRun.LevelUp += OnLevelUp;
            subscribed = true;
        }
    }

    private void OnDestroy()
    {
        if (currentRun != null)
            currentRun.LevelUp -= OnLevelUp;
    }

    private void OnLevelUp(int newLevel)
    {
        if (isShowing) return;
        isShowing = true;

        Time.timeScale = 0f;

        var options = GetUpgradeOptions();

        if (options.Count == 0)
        {
            Debug.LogWarning("Нет доступных улучшений! Проверьте HeroConfig.");
            HideLevelUpScreen();
            return;
        }

        var displayOptions = options.OrderBy(x => Random.value).Take(3).ToList();

        view.SetCards(
            displayOptions.Count > 0 ? displayOptions[0].Title : "",
            displayOptions.Count > 0 ? displayOptions[0].Description : "",
            displayOptions.Count > 1 ? displayOptions[1].Title : "",
            displayOptions.Count > 1 ? displayOptions[1].Description : "",
            displayOptions.Count > 2 ? displayOptions[2].Title : "",
            displayOptions.Count > 2 ? displayOptions[2].Description : ""
        );

        view.SetCardClicks((index) => OnCardClicked(index, displayOptions));
        view.Show();

        Debug.Log($"Level Up! Новый уровень: {newLevel}");
    }

    private List<UpgradeOption> GetUpgradeOptions()
    {
        var options = new List<UpgradeOption>();

        var hero = GameContext.Instance.Player.SelectedHero;
        var heroConfig = hero.Config;

        if (heroConfig == null || currentRun == null)
            return options;

        foreach (var attackDef in heroConfig.availableAttacks)
        {
            bool alreadyHas = currentRun.Attacks.Any(a => a.Definition == attackDef);
            if (!alreadyHas)
            {
                options.Add(new UpgradeOption
                {
                    Title = $" {attackDef.id}",
                    Description = "Новая атака",
                    Definition = attackDef,
                    IsNew = true
                });
            }
        }

        foreach (var attackInstance in currentRun.Attacks)
        {
            if (attackInstance.Rank < attackInstance.Definition.MaxRank)
            {
                options.Add(new UpgradeOption
                {
                    Title = $"⬆️ {attackInstance.Definition.id} (Ур. {attackInstance.Rank + 1})",
                    Description = $"Улучшить до уровня {attackInstance.Rank + 1}",
                    Definition = attackInstance.Definition,
                    IsNew = false
                });
            }
        }

        return options;
    }

    private void OnCardClicked(int cardIndex, List<UpgradeOption> options)
    {
        if (cardIndex >= options.Count) return;

        var option = options[cardIndex];

        if (option.IsNew)
        {
            currentRun.AddAttack(option.Definition);
            Debug.Log($"Добавлена новая атака: {option.Definition.id}");
        }
        else
        {
            currentRun.UpgradeAttack(option.Definition);
            Debug.Log($"Улучшена атака: {option.Definition.id}");
        }

        HideLevelUpScreen();
    }

    private void HideLevelUpScreen()
    {
        view.Hide();
        Time.timeScale = 1f;
        isShowing = false;
    }

    private class UpgradeOption
    {
        public string Title;
        public string Description;
        public AttackDefinition Definition;
        public bool IsNew;
    }
}