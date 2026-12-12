using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

[RequireComponent(typeof(LevelUpView))]
public class LevelUpController : MonoBehaviour
{
    private const int CardsPerPage = LevelUpView.RankCardIndex;
    private const float FirstRevealDelay = 0.60f;
    private static readonly CultureInfo CardCulture = CultureInfo.GetCultureInfo("ru-RU");

    private readonly Queue<int> pendingLevels = new();

    private LevelUpView view;
    private RunManager runManager;
    private HUDView hud;
    private LevelUpPresenter levelEffect;
    private Run currentRun;
    private IReadOnlyList<Run.UpgradeOffer> options = Array.Empty<Run.UpgradeOffer>();
    private int page;
    private bool waitingForChoice;
    private float? previousTimeScale;

    public bool IsOpen => previousTimeScale.HasValue;
    private Run.UpgradeOffer RankMilestone => options.Count > 0 && options[^1].IsRankMilestone ? options[^1] : null;
    private int RegularOfferCount => options.Count - (RankMilestone != null ? 1 : 0);
    private int PageCount => (RegularOfferCount + CardsPerPage - 1) / CardsPerPage;

    private void Awake()
    {
        view = GetComponent<LevelUpView>();
        view.SetCardClicks(OnCardClicked);
        view.SetPageClicks(OnPageClicked);
    }

    private void Start()
    {
        runManager = FindFirstObjectByType<RunManager>();
        hud = FindFirstObjectByType<HUDView>();
        levelEffect = FindFirstObjectByType<LevelUpPresenter>();
    }

    private void Update()
    {
        Run run = runManager?.CurrentRun;
        if (run == currentRun)
        {
            if (IsOpen && !view.isActiveAndEnabled)
                CancelChoices();
            else if (!IsOpen && pendingLevels.Count > 0 && Time.timeScale > 0f)
                PresentNextLevel();
            return;
        }

        UnbindRun();
        currentRun = run;
        if (currentRun == null)
            return;

        currentRun.LevelUp += OnLevelUp;
        currentRun.Won += CancelChoices;
        currentRun.Lost += CancelChoices;
    }

    private void OnDisable()
    {
        UnbindRun();
    }

    private void UnbindRun()
    {
        if (currentRun == null)
            return;

        currentRun.LevelUp -= OnLevelUp;
        currentRun.Won -= CancelChoices;
        currentRun.Lost -= CancelChoices;
        CancelChoices();
        currentRun = null;
    }

    private void OnLevelUp(int level)
    {
        pendingLevels.Enqueue(level);
        if (!IsOpen && Time.timeScale > 0f)
            PresentNextLevel();
    }

    private void PresentNextLevel()
    {
        int level = pendingLevels.Peek();
        options = currentRun.RollUpgrades(max => UnityEngine.Random.Range(0, max), level);

        if (options.Count == 0)
        {
            if (hud != null)
                hud.ShowLevelNotice();
            CancelChoices();
            return;
        }

        page = 0;
        view.SetLevel(level);
        ShowPage();

        float revealDelay = IsOpen ? 0f : FirstRevealDelay;
        previousTimeScale ??= Time.timeScale;
        Time.timeScale = 0f;
        waitingForChoice = true;
        if (!view.Show(revealDelay))
        {
            CancelChoices();
            return;
        }

        levelEffect?.SetChoiceOpen(true);
    }

    private void ShowPage()
    {
        int first = page * CardsPerPage;
        view.SetCards(FormatChoice(first), FormatChoice(first + 1), FormatChoice(first + 2), FormatChoice(RankMilestone));
        view.SetPage(page, PageCount);
    }

    private (LevelUpView.Card First, LevelUpView.Card Alternate) FormatChoice(int index)
    {
        return index < RegularOfferCount ? FormatChoice(options[index]) : default;
    }

    private (LevelUpView.Card First, LevelUpView.Card Alternate) FormatChoice(Run.UpgradeOffer offer)
    {
        return offer != null ? (FormatCard(offer), offer.Alternate != null ? FormatCard(offer.Alternate) : default) : default;
    }

    private void OnPageClicked(int direction)
    {
        int next = page + direction;
        if (!waitingForChoice || !view.CanChoose || next < 0 || next >= PageCount)
            return;

        page = next;
        ShowPage();
    }

    private void OnCardClicked(int card, bool alternate)
    {
        int index = page * CardsPerPage + card;
        if (!waitingForChoice || !view.CanChoose || card < 0 || card > LevelUpView.RankCardIndex)
            return;

        Run.UpgradeOffer primary = card == LevelUpView.RankCardIndex
            ? RankMilestone : index < RegularOfferCount ? options[index] : null;
        Run.UpgradeOffer offer = alternate ? primary?.Alternate : primary;
        if (offer == null)
            return;

        waitingForChoice = false;
        Run run = currentRun;
        bool applied = run.TryChooseUpgrade(offer);

        if (!IsOpen || run.State != RunState.Active)
            return;

        if (!applied)
        {
            PresentNextLevel();
            return;
        }

        pendingLevels.Dequeue();
        view.Hide(OnHidden);
    }

    private void OnHidden()
    {
        if (pendingLevels.Count > 0)
            PresentNextLevel();
        else
        {
            options = Array.Empty<Run.UpgradeOffer>();
            RestoreTimeScale();
        }
    }

    private void CancelChoices()
    {
        pendingLevels.Clear();
        options = Array.Empty<Run.UpgradeOffer>();
        waitingForChoice = false;
        view.HideImmediately();
        RestoreTimeScale();
    }

    private void RestoreTimeScale()
    {
        if (IsOpen)
            levelEffect?.SetChoiceOpen(false);

        if (previousTimeScale.HasValue && currentRun?.State == RunState.Active && Time.timeScale == 0f)
            Time.timeScale = previousTimeScale.Value;

        previousTimeScale = null;
    }

    private LevelUpView.Card FormatCard(Run.UpgradeOffer option)
    {
        if (option.Stat != null)
            return FormatStatCard(option);
        if (option.Talent != null)
            return FormatTalentCard(option);

        AttackDefinition definition = option.Definition;
        string title = string.IsNullOrWhiteSpace(definition.displayName) ? definition.name : definition.displayName;
        AttackStats stats = currentRun.GetEffectiveStats(definition, option.Rank);
        if (option.IsRankMilestone)
        {
            AttackStats previous = currentRun.GetEffectiveStats(definition, option.Rank - 1);
            var oldValues = definition.DescribeStats(previous).ToDictionary(stat => stat.Metric, stat => stat.Value);
            string rankDescription = string.Join("\n", definition.DescribeStats(stats)
                .Select(stat => FormatMetric(stat.Metric, stat.Value,
                    oldValues.TryGetValue(stat.Metric, out float value) ? value : null)));
            return new LevelUpView.Card(title, rankDescription, definition.CardArt, $"Ранг {option.Rank}", false,
                isRankMilestone: true);
        }

        bool isNew = option.Rank == 1;
        string status = isNew ? "Новое" : $"Ранг {option.Rank}";
        string behavior = definition.Description?.Trim();
        bool hasBehavior = !string.IsNullOrEmpty(behavior);
        string description = string.Join(hasBehavior ? " · " : "\n", definition.DescribeStats(stats)
            .Select(stat => FormatMetric(stat.Metric, stat.Value)));
        if (hasBehavior)
            description = description.Length > 0 ? $"{behavior}\n{description}" : behavior;

        return new LevelUpView.Card(title, description, definition.CardArt, status, isNew);
    }

    private static LevelUpView.Card FormatTalentCard(Run.UpgradeOffer offer)
    {
        RunTalent talent = offer.Talent;
        string title = string.IsNullOrWhiteSpace(talent.displayName) ? talent.id : talent.displayName;
        string status = offer.IsClassTalent ? $"Класс · {offer.Rank}" : talent.rarity switch
        {
            TalentRarity.Rare => "Редкое",
            TalentRarity.Epic => "Эпическое",
            _ => "Талант"
        };
        if (!offer.IsClassTalent && talent.maxRank != 1)
            status += $" · {offer.Rank}";

        return new LevelUpView.Card(title, talent.description, talent.CardArt, status, false,
            offer.IsClassTalent ? TalentRarity.Common : talent.rarity);
    }

    private static LevelUpView.Card FormatStatCard(Run.UpgradeOffer offer)
    {
        RunStatUpgrade upgrade = offer.Stat;
        RunStatBranch branch = offer.StatBranch;
        float primary = branch?.PrimaryGain(upgrade) ?? upgrade.percent;
        (string title, string description) = DescribeStat(upgrade.stat, primary);
        if (branch != null)
        {
            title = branch.displayName;
            if (branch.secondaryPercent > 0f)
                description += "\n" + DescribeStat(branch.secondaryStat, branch.secondaryPercent).Description;
        }
        else if (upgrade.stat == RunStat.Armor)
            description = FormatArmorDescription(upgrade, FormatPercent(primary));

        return new LevelUpView.Card(title, description, upgrade.CardArt, $"Общее · {offer.Rank}", false);
    }

    private static (string Title, string Description) DescribeStat(RunStat stat, float gain)
    {
        string percent = FormatPercent(gain);
        return stat switch
        {
            RunStat.MaxHealth => ("Здоровье", $"+{percent} к макс. здоровью"),
            RunStat.Regeneration => ("Регенерация", $"+{percent} макс. здоровья в сек."),
            RunStat.MoveSpeed => ("Скорость бега", $"+{percent} к скорости бега"),
            RunStat.BaseAttackSpeed => ("Базовая атака", $"+{percent} к скорости базовой атаки"),
            RunStat.Armor => ("Броня", $"+{percent} брони"),
            _ => throw new ArgumentOutOfRangeException(nameof(stat))
        };
    }

    private static string FormatArmorDescription(RunStatUpgrade upgrade, string percent)
    {
        HeroActor hero = HeroActor.Instance;
        float currentArmor = hero != null ? hero.Health?.Armor ?? 0f : 0f;
        float reduction = Health.GetPhysicalDamageReduction(currentArmor + upgrade.percent);
        return $"+{percent} брони\nСнижение физ. урона {FormatPercent(reduction)}";
    }

    private static string FormatPercent(float value) =>
        (value * 100f).ToString("0.##", CardCulture) + "%";

    private static string FormatMetric(AttackMetric metric, float value, float? previous = null)
    {
        string format = metric switch
        {
            AttackMetric.Damage => "Урон {0}",
            AttackMetric.ContactDamage => "Урон касанием {0}",
            AttackMetric.Cooldown => "Откат {0} с",
            AttackMetric.HitInterval => "Интервал {0} с",
            AttackMetric.HealingPerTick => "Лечение {0} за тик",
            AttackMetric.BlockedHits => "Блокирует {0} удар",
            _ => throw new ArgumentOutOfRangeException(nameof(metric))
        };

        string precision = metric == AttackMetric.BlockedHits ? "0" : "0.##";
        string text = value.ToString(precision, CardCulture);
        if (previous is float oldValue)
        {
            string oldText = oldValue.ToString(precision, CardCulture);
            if (oldText != text)
                text = $"{oldText} → {text}";
        }

        return string.Format(CardCulture, format, text);
    }
}
