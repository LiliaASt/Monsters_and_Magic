using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class EndScreenView : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI statsText;
    [SerializeField] private TextMeshProUGUI valuesText;
    [SerializeField] private GameObject rewardSection;
    [SerializeField] private TMP_Text rewardHeading;
    [SerializeField] private RunRewardRow rewardTemplate;

    private readonly List<RunRewardRow> rewardRows = new();

    public void Show(RunCompletion completion)
    {
        RunResult result = completion.Result;
        int minutes = Mathf.FloorToInt(result.Elapsed / 60f);
        int seconds = Mathf.FloorToInt(result.Elapsed % 60f);
        string title = result.State == RunState.Won ? "Победа" : "Поражение";
        string time = $"{minutes:00}:{seconds:00}";

        if (titleText != null)
            titleText.text = title;

        if (valuesText != null)
        {
            statsText.text = "Время\nПобеждено\nОпыт забега";
            valuesText.text = $"{time}\n{result.Kills}\n{result.Xp}";
        }
        else
        {
            statsText.text = $"{title}\nВремя: {time}\nПобеждено: {result.Kills}\nОпыт забега: {result.Xp}";
        }

        if (rewardSection != null && rewardTemplate != null)
        {
            IReadOnlyList<ResourceAmount> items = completion.Rewards.Items;
            IReadOnlyList<(ResourceAmount Reward, string Reason)> lines = completion.Rewards.Lines;
            int count = lines?.Count ?? items.Count;
            while (rewardRows.Count < count)
                rewardRows.Add(Instantiate(rewardTemplate, rewardTemplate.transform.parent));

            for (int i = 0; i < count; i++)
            {
                (ResourceAmount reward, string reason) = lines == null ? (items[i], null) : lines[i];
                rewardRows[i].Set(reward, reason);
                rewardRows[i].gameObject.SetActive(true);
            }

            for (int i = count; i < rewardRows.Count; i++)
                rewardRows[i].gameObject.SetActive(false);

            string hint = completion.Rewards.DefeatHint;
            bool showHint = count == 0 && result.State == RunState.Lost &&
                rewardHeading != null && !string.IsNullOrEmpty(hint);

            if (rewardHeading != null)
                rewardHeading.text = showHint ? hint : "Награды";

            rewardSection.SetActive(count > 0 || showHint);
        }
    }
}
