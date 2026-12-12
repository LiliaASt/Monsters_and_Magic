using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LevelUpView : MonoBehaviour
{
    internal const int RankCardIndex = 3;

    public readonly struct Card
    {
        public readonly string Title;
        public readonly string Description;
        public readonly Sprite Icon;
        public readonly string Status;
        public readonly bool IsNew;
        public readonly TalentRarity Rarity;
        public readonly bool IsRankMilestone;

        public Card(string title, string description, Sprite icon, string status, bool isNew,
            TalentRarity rarity = TalentRarity.Common, bool isRankMilestone = false)
        {
            Title = title;
            Description = description;
            Icon = icon;
            Status = status;
            IsNew = isNew;
            Rarity = rarity;
            IsRankMilestone = isRankMilestone;
        }
    }

    private sealed class CardControls
    {
        public readonly Button Button;
        public readonly TMP_Text Title;
        public readonly TMP_Text Description;
        public readonly Image Icon;
        public readonly TMP_Text Status;

        public CardControls(Button button, TMP_Text title, TMP_Text description, Image icon, TMP_Text status)
        {
            Button = button;
            Title = title;
            Description = description;
            Icon = icon;
            Status = status;
        }
    }

    private sealed class CardSlot
    {
        public readonly CardControls Main;
        public readonly List<GameObject> NormalContent = new();
        public CardControls FirstForm;
        public CardControls SecondForm;

        public CardSlot(CardControls main) => Main = main;
    }

    private const float EnterDuration = 0.24f;
    private const float ExitDuration = 0.18f;
    private const float HiddenScale = 0.975f;
    private static readonly Vector2 HiddenOffset = Vector2.down * 22f;

    [SerializeField] private GameObject panelRoot;
    [SerializeField] private RectTransform animationTarget;
    [SerializeField] private GridLayoutGroup choiceLayout;
    [SerializeField] private TextMeshProUGUI levelLabel;
    [SerializeField] private Sprite fallbackIcon;
    [SerializeField] private Material newAttackMaterial;
    [SerializeField] private Button previousPage;
    [SerializeField] private Button nextPage;
    [SerializeField] private TextMeshProUGUI pageCount;

    [Header("Карточка 1")]
    [SerializeField] private Button card1Button;
    [SerializeField] private TextMeshProUGUI card1Title;
    [SerializeField] private TextMeshProUGUI card1Desc;
    [SerializeField] private Image card1Icon;
    [SerializeField] private TextMeshProUGUI card1Status;

    [Header("Карточка 2")]
    [SerializeField] private Button card2Button;
    [SerializeField] private TextMeshProUGUI card2Title;
    [SerializeField] private TextMeshProUGUI card2Desc;
    [SerializeField] private Image card2Icon;
    [SerializeField] private TextMeshProUGUI card2Status;

    [Header("Карточка 3")]
    [SerializeField] private Button card3Button;
    [SerializeField] private TextMeshProUGUI card3Title;
    [SerializeField] private TextMeshProUGUI card3Desc;
    [SerializeField] private Image card3Icon;
    [SerializeField] private TextMeshProUGUI card3Status;

    private CanvasGroup panelGroup;
    private Coroutine transition;
    private Vector2 restingPosition;
    private Vector3 restingScale;
    private Vector2 levelLabelSize;
    private Vector2 levelLabelPosition;
    private Vector2 choiceLayoutPosition;
    private CardSlot[] slots;
    private Action<int, bool> onCardClicked;
    private bool showRankSlot;
    private (bool Portrait, bool WithRanks)? appliedLayout;
    private float layoutScale = 1f;

    public bool CanChoose => isActiveAndEnabled && panelGroup != null && panelGroup.interactable;

    private void Awake()
    {
        if (panelRoot == null)
            return;

        panelGroup = panelRoot.GetComponent<CanvasGroup>();
        if (panelGroup == null)
            panelGroup = panelRoot.AddComponent<CanvasGroup>();

        if (animationTarget != null)
        {
            restingPosition = animationTarget.anchoredPosition;
            restingScale = animationTarget.localScale;
        }

        if (levelLabel != null)
        {
            levelLabelSize = levelLabel.rectTransform.sizeDelta;
            levelLabelPosition = levelLabel.rectTransform.anchoredPosition;
        }

        if (choiceLayout != null)
            choiceLayoutPosition = ((RectTransform)choiceLayout.transform).anchoredPosition;

        var third = new CardControls(card3Button, card3Title, card3Desc, card3Icon, card3Status);
        Button rankButton = Instantiate(third.Button, third.Button.transform.parent, false);
        rankButton.name = "Choice 4";
        rankButton.gameObject.SetActive(false);
        slots = new[]
        {
            new CardSlot(new CardControls(card1Button, card1Title, card1Desc, card1Icon, card1Status)),
            new CardSlot(new CardControls(card2Button, card2Title, card2Desc, card2Icon, card2Status)),
            new CardSlot(third),
            new CardSlot(GetClonedControls(rankButton, third))
        };
        for (int i = 0; i < slots.Length; i++)
            BindCardClick(slots[i].Main.Button, i);

        SetArrow(previousPage, "«");
        SetArrow(nextPage, "»");
        SetPage(0, 1);
        UpdateLayout();
        HideImmediately();
    }

    private void LateUpdate()
    {
        if (panelGroup != null && panelRoot.activeSelf)
            UpdateLayout();
    }

    private void UpdateLayout()
    {
        if (choiceLayout == null || animationTarget == null || animationTarget.parent is not RectTransform viewport)
            return;

        Vector2 available = viewport.rect.size;
        if (available.x <= 0f || available.y <= 0f)
            return;

        bool portrait = available.y >= available.x;
        if (appliedLayout != (portrait, showRankSlot))
        {
            appliedLayout = (portrait, showRankSlot);
            choiceLayout.constraintCount = portrait ? 1 : showRankSlot ? 2 : 3;
            choiceLayout.cellSize = showRankSlot
                ? (portrait ? new Vector2(928f, 224f) : new Vector2(456f, 228f))
                : (portrait ? new Vector2(928f, 264f) : new Vector2(292f, 474f));

            var cards = (RectTransform)choiceLayout.transform;
            cards.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, portrait ? (showRankSlot ? 960f : 824f) : 502f);
            cards.anchoredPosition = choiceLayoutPosition + (portrait && showRankSlot ? Vector2.down * 18f : Vector2.zero);
            animationTarget.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, portrait ? (showRankSlot ? 1300f : 1152f) : 836f);

            foreach (CardSlot slot in slots)
            {
                LayoutCard(slot.Main, portrait, showRankSlot);
                if (slot.FirstForm != null)
                    LayoutForms(slot, portrait, showRankSlot);
            }
        }

        Vector2 panel = animationTarget.rect.size;
        float fit = Mathf.Min(.94f * available.x / panel.x, .96f * available.y / panel.y);
        float scale = Mathf.Min(portrait ? 1f : 1.32f, fit);
        if (Mathf.Approximately(scale, layoutScale))
            return;

        float ratio = scale / layoutScale;
        restingScale *= ratio;
        animationTarget.localScale *= ratio;
        layoutScale = scale;
    }

    private static void LayoutCard(CardControls card, bool portrait, bool compact)
    {
        if (compact)
        {
            LayoutCompactCard(card, portrait, false);
            return;
        }

        Image icon = card.Icon;
        if (icon != null)
        {
            PlaceCentered(icon.rectTransform, portrait ? new Vector2(-344f, 0f) : new Vector2(0f, 81f),
                Vector2.one * (portrait ? 176f : 210f));
        }

        HorizontalAlignmentOptions alignment = portrait ? HorizontalAlignmentOptions.Left : HorizontalAlignmentOptions.Center;
        if (portrait)
        {
            LayoutText(card.Title, new Vector2(105f, 40f), new Vector2(646f, 70f), 38f, 54f, alignment);
            LayoutText(card.Description, new Vector2(105f, -62f), new Vector2(646f, 130f), 29f, 42f, alignment);
            LayoutText(card.Status, new Vector2(105f, 96f), new Vector2(646f, 36f), 28f, 35f, alignment);
        }
        else
        {
            LayoutText(card.Title, new Vector2(0f, -66f), new Vector2(270f, 86f), 32f, 46f, alignment);
            LayoutText(card.Description, new Vector2(0f, -171f), new Vector2(268f, 122f), 23f, 36f, alignment);
            LayoutText(card.Status, new Vector2(0f, 207f), new Vector2(258f, 73f), 29f, 44f, alignment);
        }
    }

    private static void LayoutText(TMP_Text label, Vector2 position, Vector2 size,
        float minSize, float maxSize, HorizontalAlignmentOptions alignment)
    {
        if (label == null)
            return;

        PlaceCentered(label.rectTransform, position, size);
        SetTextSize(label, minSize, maxSize, alignment);
    }

    private static void PlaceCentered(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = Vector2.one * .5f;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static void LayoutCompactCard(CardControls card, bool portrait, bool halfHeight)
    {
        float textLeft = portrait ? .25f : halfHeight ? .27f : .36f;
        if (card.Icon != null)
            Anchor(card.Icon.rectTransform, .045f, .10f, textLeft - .035f, .90f);

        Anchor(card.Status.rectTransform, textLeft, .76f, .96f, .96f);
        Anchor(card.Title.rectTransform, textLeft, .49f, .96f, .76f);
        Anchor(card.Description.rectTransform, textLeft, .04f, .96f, .47f);
        SetTextSize(card.Status, halfHeight ? 16f : 22f, portrait ? 31f : halfHeight ? 23f : 28f, HorizontalAlignmentOptions.Left);
        SetTextSize(card.Title, halfHeight ? 19f : 28f, portrait ? 48f : halfHeight ? 27f : 38f, HorizontalAlignmentOptions.Left);
        SetTextSize(card.Description, halfHeight ? 16f : 21f, portrait ? 37f : halfHeight ? 22f : 28f, HorizontalAlignmentOptions.Left);
    }

    private static void SetTextSize(TMP_Text label, float minSize, float maxSize, HorizontalAlignmentOptions alignment)
    {
        label.horizontalAlignment = alignment;
        label.textWrappingMode = TextWrappingModes.Normal;
        label.enableAutoSizing = true;
        label.fontSizeMin = minSize;
        label.fontSizeMax = maxSize;
        label.overflowMode = TextOverflowModes.Ellipsis;
    }

    public void SetLevel(int level)
    {
        if (levelLabel != null)
            levelLabel.text = $"Ур. {level} · Выбери усиление";
    }

    public void SetCards((Card First, Card Alternate) first, (Card First, Card Alternate) second,
        (Card First, Card Alternate) third, (Card First, Card Alternate) rank)
    {
        showRankSlot = !string.IsNullOrEmpty(rank.First.Title);
        SetSlot(slots[0], first.First, first.Alternate, 0);
        SetSlot(slots[1], second.First, second.Alternate, 1);
        SetSlot(slots[2], third.First, third.Alternate, 2);
        SetSlot(slots[RankCardIndex], rank.First, rank.Alternate, RankCardIndex);
        UpdateLayout();
    }

    private void SetSlot(CardSlot slot, Card first, Card alternate, int index)
    {
        bool split = !string.IsNullOrEmpty(alternate.Title);
        if (split && slot.FirstForm == null)
            CreateForms(slot, index);

        if (slot.FirstForm != null)
        {
            foreach (GameObject child in slot.NormalContent)
                child.SetActive(!split);
            slot.FirstForm.Button.gameObject.SetActive(split);
            slot.SecondForm.Button.gameObject.SetActive(split);
        }

        slot.Main.Button.enabled = !split;
        if (split)
        {
            SetCard(slot.FirstForm, first);
            SetCard(slot.SecondForm, alternate);
            slot.Main.Button.gameObject.SetActive(true);
        }
        else
        {
            SetCard(slot.Main, first);
        }
    }

    private void CreateForms(CardSlot slot, int index)
    {
        Button original = slot.Main.Button;
        foreach (Transform child in original.transform)
            if (child.gameObject.activeSelf)
                slot.NormalContent.Add(child.gameObject);

        // Clone before parenting either form to keep both copies identical to the authored card.
        Button first = Instantiate(original, original.transform.parent, false);
        Button second = Instantiate(original, original.transform.parent, false);
        string prefix = index == RankCardIndex ? "Rank choice" : "Epic choice";
        slot.FirstForm = PrepareForm(first, slot.Main, prefix + " 1", index, false);
        slot.SecondForm = PrepareForm(second, slot.Main, prefix + " 2", index, true);
        LayoutForms(slot, appliedLayout?.Portrait ?? false, showRankSlot);
    }

    private CardControls PrepareForm(Button button, CardControls source, string name, int index, bool alternate)
    {
        button.name = name;
        button.transform.SetParent(source.Button.transform, false);
        BindCardClick(button, index, alternate);

        return GetClonedControls(button, source);
    }

    private static CardControls GetClonedControls(Button button, CardControls source)
    {
        return new CardControls(button, Match(source.Title), Match(source.Description), Match(source.Icon), Match(source.Status));

        T Match<T>(T control) where T : Component => control == null ? null : MatchTransform(control.transform).GetComponent<T>();

        Transform MatchTransform(Transform original) => original == source.Button.transform
            ? button.transform : MatchTransform(original.parent).GetChild(original.GetSiblingIndex());
    }

    private static void LayoutForms(CardSlot slot, bool portrait, bool compact)
    {
        const float gap = 5f;
        RectTransform first = (RectTransform)slot.FirstForm.Button.transform;
        RectTransform second = (RectTransform)slot.SecondForm.Button.transform;
        if (portrait)
        {
            Anchor(first, 0f, 0f, 0.5f, 1f);
            Anchor(second, 0.5f, 0f, 1f, 1f);
            first.offsetMax = Vector2.left * gap;
            second.offsetMin = Vector2.right * gap;
        }
        else
        {
            Anchor(first, 0f, 0.5f, 1f, 1f);
            Anchor(second, 0f, 0f, 1f, 0.5f);
            first.offsetMin = Vector2.up * gap;
            second.offsetMax = Vector2.down * gap;
        }

        if (compact && !portrait)
        {
            LayoutCompactCard(slot.FirstForm, false, true);
            LayoutCompactCard(slot.SecondForm, false, true);
        }
        else
        {
            LayoutForm(slot.FirstForm, portrait);
            LayoutForm(slot.SecondForm, portrait);
        }
    }

    private static void LayoutForm(CardControls card, bool portrait)
    {
        Anchor(card.Icon.rectTransform, 0.05f, 0.49f, 0.34f, 0.94f);
        Anchor(card.Status.rectTransform, 0.37f, 0.77f, 0.95f, 0.94f);
        Anchor(card.Title.rectTransform, 0.37f, 0.49f, 0.95f, 0.77f);
        Anchor(card.Description.rectTransform, 0.06f, 0.08f, 0.94f, 0.46f);
        SetTextSize(card.Status, 19f, portrait ? 29f : 24f, HorizontalAlignmentOptions.Left);
        SetTextSize(card.Title, 23f, portrait ? 36f : 28f, HorizontalAlignmentOptions.Left);
        SetTextSize(card.Description, 19f, portrait ? 32f : 25f, HorizontalAlignmentOptions.Left);
    }

    private static void Anchor(RectTransform rect, float left, float bottom, float right, float top)
    {
        rect.anchorMin = new Vector2(left, bottom);
        rect.anchorMax = new Vector2(right, top);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    public void SetPage(int page, int count)
    {
        if (previousPage == null || nextPage == null || pageCount == null)
            return;

        bool showPages = count > 1;
        previousPage.gameObject.SetActive(showPages);
        nextPage.gameObject.SetActive(showPages);
        pageCount.gameObject.SetActive(showPages);
        previousPage.interactable = page > 0;
        nextPage.interactable = page + 1 < count;
        pageCount.text = showPages ? $"{page + 1} / {count}" : string.Empty;

        if (levelLabel != null)
        {
            levelLabel.rectTransform.sizeDelta = showPages ? new Vector2(620f, 50f) : levelLabelSize;
            levelLabel.rectTransform.anchoredPosition = showPages
                ? levelLabelPosition + Vector2.up * 13f : levelLabelPosition;
        }
    }

    public void SetPageClicks(Action<int> onPageClicked)
    {
        if (previousPage != null)
            SetClick(previousPage, onPageClicked, -1);
        if (nextPage != null)
            SetClick(nextPage, onPageClicked, 1);
    }

    private static void SetArrow(Button button, string arrow)
    {
        if (button == null)
            return;

        TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
        if (label != null)
        {
            label.text = arrow;
            label.fontSize = 55f;
            label.alignment = TextAlignmentOptions.Center;
        }
    }

    private void SetCard(CardControls controls, Card card)
    {
        controls.Button.gameObject.SetActive(!string.IsNullOrEmpty(card.Title));
        controls.Title.text = card.Title ?? string.Empty;
        controls.Description.text = card.Description ?? string.Empty;

        TMP_Text status = controls.Status;
        if (status != null)
        {
            status.text = card.Rarity switch
            {
                TalentRarity.Rare => $"<color=#D3B7FF>{card.Status}</color>",
                TalentRarity.Epic => $"<color=#FFE09C>{card.Status}</color>",
                _ => card.Status ?? string.Empty
            };
            if (status.TryGetComponent(out GameUiStyledElement style))
                style.SetRole(card.IsNew ? GameUiStyleRole.Accent : GameUiStyleRole.Body);
            else
                status.fontSharedMaterial = card.IsNew && newAttackMaterial != null
                    ? newAttackMaterial : controls.Description.fontSharedMaterial;
            status.fontStyle = card.IsNew ? FontStyles.Bold | FontStyles.UpperCase
                : card.IsRankMilestone || card.Rarity != TalentRarity.Common ? FontStyles.Bold : FontStyles.Normal;
            status.characterSpacing = card.IsNew ? 3f : 0f;
        }

        Image icon = controls.Icon;
        if (icon != null)
        {
            icon.sprite = card.Icon != null ? card.Icon : fallbackIcon;
            icon.enabled = icon.sprite != null;
            icon.preserveAspect = true;
        }
    }

    public void SetCardClicks(Action<int, bool> callback) => onCardClicked = callback;

    private void BindCardClick(Button button, int index, bool alternate = false)
    {
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() => onCardClicked?.Invoke(index, alternate));
    }

    private static void SetClick(Button button, Action<int> onClick, int value)
    {
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() => onClick(value));
    }

    public bool Show(float delay = 0f)
    {
        if (panelGroup == null || !isActiveAndEnabled)
            return false;

        if (CanChoose)
            return true;

        UpdateLayout();
        StopTransition();
        if (!panelRoot.activeSelf)
        {
            panelGroup.alpha = 0f;
            if (animationTarget != null)
            {
                restingPosition = animationTarget.anchoredPosition;
                restingScale = animationTarget.localScale;
                animationTarget.anchoredPosition = restingPosition + HiddenOffset;
                animationTarget.localScale = restingScale * HiddenScale;
            }
        }

        panelRoot.SetActive(true);
        panelGroup.blocksRaycasts = true;
        panelGroup.interactable = false;
        transition = StartCoroutine(Animate(true, null, delay));
        return true;
    }

    public void Hide(Action onHidden)
    {
        if (panelGroup == null || !panelRoot.activeSelf || !isActiveAndEnabled)
        {
            HideImmediately();
            onHidden();
            return;
        }

        StopTransition();
        panelGroup.interactable = false;
        transition = StartCoroutine(Animate(false, onHidden));
    }

    public void HideImmediately()
    {
        StopTransition();
        if (panelGroup == null)
            return;

        panelGroup.alpha = 0f;
        panelGroup.blocksRaycasts = false;
        panelGroup.interactable = false;
        if (animationTarget != null)
        {
            animationTarget.anchoredPosition = restingPosition;
            animationTarget.localScale = restingScale;
        }

        panelRoot.SetActive(false);
    }

    private IEnumerator Animate(bool show, Action onHidden, float delay = 0f)
    {
        if (delay > 0f)
            yield return new WaitForSecondsRealtime(delay);

        float duration = show ? EnterDuration : ExitDuration;
        float startAlpha = panelGroup.alpha;
        float endAlpha = show ? 1f : 0f;
        Vector2 startPosition = animationTarget != null ? animationTarget.anchoredPosition : Vector2.zero;
        Vector2 endPosition = show ? restingPosition : restingPosition + HiddenOffset;
        float startScale = animationTarget != null && restingScale.x != 0f ? animationTarget.localScale.x / restingScale.x : 1f;
        float endScale = show ? 1f : HiddenScale;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            yield return null;
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            float inverse = 1f - progress;
            float easing = show ? 1f - inverse * inverse * inverse : Mathf.SmoothStep(0f, 1f, progress);
            panelGroup.alpha = Mathf.Lerp(startAlpha, endAlpha, easing);
            if (animationTarget != null)
            {
                animationTarget.anchoredPosition = Vector2.Lerp(startPosition, endPosition, easing);
                animationTarget.localScale = restingScale * Mathf.Lerp(startScale, endScale, easing);
            }
        }

        transition = null;
        if (show)
        {
            panelGroup.interactable = true;
        }
        else
        {
            HideImmediately();
            onHidden();
        }
    }

    private void StopTransition()
    {
        if (transition == null)
            return;

        StopCoroutine(transition);
        transition = null;
    }
}
