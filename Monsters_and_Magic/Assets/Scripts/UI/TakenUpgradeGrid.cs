using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public sealed class TakenUpgradeGrid : MonoBehaviour
{
    [SerializeField] private ScrollRect scroll;
    [SerializeField] private GridLayoutGroup layout;
    [SerializeField] private Image viewportHitArea;
    [SerializeField] private TakenUpgradeTile iconTemplate;
    [SerializeField] private Sprite fallbackIcon;
    [SerializeField, Min(1)] private int visibleRows = 4;

    private readonly List<TakenUpgradeTile> tiles = new();
    private IReadOnlyList<(Sprite Icon, int UpgradeCount, AttackInstance Attack)> displayedUpgrades;

    public void SetItems(IReadOnlyList<(Sprite Icon, int UpgradeCount, AttackInstance Attack)> upgrades)
    {
        int count = upgrades?.Count ?? 0;
        bool newList = !ReferenceEquals(displayedUpgrades, upgrades);
        displayedUpgrades = upgrades;

        int columns = layout.constraintCount;
        int rows = (count + columns - 1) / columns;
        float contentHeight = HeightForRows(rows);
        float visibleHeight = HeightForRows(Mathf.Min(visibleRows, rows));
        bool canScroll = rows > visibleRows;

        ((RectTransform)transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, visibleHeight);
        scroll.content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, contentHeight);
        viewportHitArea.raycastTarget = canScroll;

        while (tiles.Count < count)
            tiles.Add(Instantiate(iconTemplate, scroll.content));

        for (int i = 0; i < count; i++)
        {
            TakenUpgradeTile tile = tiles[i];
            var (icon, upgradeCount, attack) = upgrades[i];
            tile.Bind(icon != null ? icon : fallbackIcon, upgradeCount, attack);
            tile.gameObject.SetActive(true);
        }

        for (int i = count; i < tiles.Count; i++)
            tiles[i].Hide();

        Vector2 position = scroll.content.anchoredPosition;
        float y = newList ? 0f : Mathf.Clamp(position.y, 0f, contentHeight - visibleHeight);
        if (position.y != y)
        {
            scroll.StopMovement();
            position.y = y;
            scroll.content.anchoredPosition = position;
        }

        gameObject.SetActive(count > 0);
    }

    private void LateUpdate()
    {
        int count = displayedUpgrades?.Count ?? 0;
        for (int i = 0; i < count; i++)
            tiles[i].RefreshCooldown();
    }

    private float HeightForRows(int rows)
    {
        return rows == 0 ? 0f : rows * layout.cellSize.y + (rows - 1) * layout.spacing.y;
    }
}
