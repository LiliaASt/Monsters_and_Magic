using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class BestiaryView : MonoBehaviour
{
    [SerializeField] private RectTransform roster;
    [SerializeField] private BestiaryIconView portraitTemplate;
    [SerializeField] private Image illustration;
    [SerializeField] private TMP_Text enemyName;
    [SerializeField] private TMP_Text description;
    [SerializeField] private Graphic[] dangerStars;
    [SerializeField] private RectTransform abilityList;
    [SerializeField] private BestiaryIconView abilityTemplate;

    private readonly Dictionary<EnemyConfig, BestiaryIconView> portraits = new();
    private readonly List<BestiaryIconView> abilityRows = new();

    public void Initialize(IEnumerable<EnemyConfig> entries, Action<EnemyConfig> onInspect)
    {
        foreach (EnemyConfig enemy in entries)
        {
            SpriteRenderer visual = GetPortraitRenderer(enemy);
            BestiaryIconView portrait = Instantiate(portraitTemplate, roster);
            portrait.name = $"Enemy {enemy.name}";
            portrait.Bind(visual != null ? visual.sprite : null, enemy.displayName, visual != null ? visual.color : Color.white);
            portrait.BindClick(() => onInspect(enemy));
            portrait.gameObject.SetActive(true);
            portraits.Add(enemy, portrait);
        }
    }

    public void Show(EnemyConfig enemy)
    {
        foreach (var entry in portraits)
            entry.Value.SetSelected(entry.Key == enemy);

        SpriteRenderer visual = GetPortraitRenderer(enemy);
        illustration.sprite = visual != null ? visual.sprite : null;
        illustration.color = visual != null ? visual.color : Color.white;
        illustration.enabled = illustration.sprite != null;
        enemyName.text = enemy.displayName;
        description.text = enemy.Description;

        for (int i = 0; i < dangerStars.Length; i++)
            dangerStars[i].gameObject.SetActive(i < enemy.DangerLevel);

        foreach (BestiaryIconView row in abilityRows)
            row.gameObject.SetActive(false);

        int next = 0;
        foreach (EnemyAttackSlot slot in enemy.GetAttackSlots())
        {
            if (next == abilityRows.Count)
                abilityRows.Add(Instantiate(abilityTemplate, abilityList));

            BestiaryIconView row = abilityRows[next++];
            row.name = $"Ability {slot.definition.id}";
            row.Bind(slot.definition.Icon, slot.definition.displayName);
            row.gameObject.SetActive(true);
        }
    }

    private static SpriteRenderer GetPortraitRenderer(EnemyConfig enemy)
    {
        EnemyActor prefab = enemy.prefab;
        if (prefab == null)
            return null;

        return ActorVisual.FindSprite(prefab.transform, includeInactive: true);
    }
}
