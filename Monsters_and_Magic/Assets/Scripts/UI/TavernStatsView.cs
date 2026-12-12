using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class TavernStatsView : MonoBehaviour
{
    [Serializable]
    private sealed class AbilitySection
    {
        [SerializeField] private GameObject heading;
        [SerializeField] private RectTransform icons;
        private string defaultHeading;

        public void Show(IEnumerable<AttackDefinition> attacks, string summary = null)
        {
            foreach (Transform child in icons)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }

            bool hasIcons = false;
            foreach (AttackDefinition attack in attacks)
            {
                if (attack.Icon == null)
                    continue;

                var tile = new GameObject(attack.id, typeof(RectTransform), typeof(Image));
                tile.layer = icons.gameObject.layer;
                tile.transform.SetParent(icons, false);
                Image image = tile.GetComponent<Image>();
                image.sprite = attack.Icon;
                image.preserveAspect = true;
                image.raycastTarget = false;
                hasIcons = true;
            }

            if (heading.TryGetComponent(out TMP_Text label))
            {
                defaultHeading ??= label.text;
                label.text = summary ?? defaultHeading;
            }

            heading.SetActive(hasIcons || summary != null);
            icons.gameObject.SetActive(hasIcons);
        }
    }

    [SerializeField] private TMP_Text heroName;
    [SerializeField] private TMP_Text statValues;
    [SerializeField] private AbilitySection starting;
    [SerializeField] private AbilitySection upgrades;

    public void Show(Hero hero, IEnumerable<AttackDefinition> startingAttacks, IEnumerable<AttackDefinition> upgradesInRun)
    {
        heroName.text = hero.DisplayName;
        statValues.text = $"{hero.MaxHealth:0.#}\n{hero.RegenPerSec:0.##}\n{hero.MoveSpeed:0.##}\n×{hero.DamageMultiplier:0.##}\n×{hero.AttackSpeedMultiplier:0.##}";
        starting.Show(startingAttacks);
        if (hero.Config.chooseFromAllAttacks)
            upgrades.Show(Array.Empty<AttackDefinition>(), "Все умения");
        else
            upgrades.Show(upgradesInRun);
    }
}
