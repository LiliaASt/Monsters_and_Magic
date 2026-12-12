using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class TakenUpgradeTile : MonoBehaviour
{
    [SerializeField] private Image artwork;
    [SerializeField] private Image cooldown;
    [SerializeField] private TMP_Text countLabel;

    private AttackInstance attack;

    public void Bind(Sprite icon, int upgradeCount, AttackInstance attack)
    {
        this.attack = attack;
        artwork.sprite = cooldown.sprite = icon;
        artwork.enabled = icon != null;
        cooldown.enabled = icon != null && attack != null;

        bool repeated = upgradeCount > 1;
        if (repeated)
            countLabel.SetText("×{0}", upgradeCount);
        countLabel.gameObject.SetActive(repeated);
        RefreshCooldown();
    }

    public void RefreshCooldown()
    {
        if (attack != null)
            cooldown.fillAmount = attack.CooldownRemainingRatio;
    }

    public void Hide()
    {
        attack = null;
        gameObject.SetActive(false);
    }
}
