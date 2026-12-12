using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class RunRewardRow : MonoBehaviour
{
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text resourceName;
    [SerializeField] private TMP_Text amount;

    public void Set(ResourceAmount reward, string reason = null)
    {
        icon.sprite = reward.resource.icon;
        icon.enabled = icon.sprite != null;
        resourceName.text = string.IsNullOrEmpty(reason) ? reward.resource.displayName : reason;
        amount.SetText("+{0}", reward.amount);
    }
}
