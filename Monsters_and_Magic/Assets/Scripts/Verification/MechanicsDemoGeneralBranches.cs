#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MonstersAndMagic.Verification
{
    public sealed partial class MechanicsDemoSession
    {
        private IEnumerator VerifyGeneralBranchDraft()
        {
            RunStatUpgrade[] upgrades = GameCatalog.Load().runStatUpgrades;
            AttackDefinition basic = Attack("Elf_SwordSlash");
            Require(upgrades.Length == 5 && upgrades.All(upgrade => upgrade.branches.Length == 2),
                "Each authored general upgrade offers two directions");

            foreach (RunStatUpgrade upgrade in upgrades)
            {
                VerifyGeneralBranchPath(upgrade, upgrades, basic, false);
                VerifyGeneralBranchPath(upgrade, upgrades, basic, true);
            }

            var oldArmor = new RunStatUpgrade { stat = RunStat.Armor, percent = .08f };
            var legacy = new Run(new WaveGoal(), new[] { basic }, statUpgrades: new[] { oldArmor }, baseAttack: basic);
            var baseOffer = FindGeneralOffer(legacy, oldArmor, 2);
            Require(legacy.TryChooseUpgrade(baseOffer), "An older stat asset still offers a first rank");
            var next = FindGeneralOffer(legacy, oldArmor, 3);
            Require(next.StatBranch == null && next.Alternate == null && legacy.TryChooseUpgrade(next) &&
                Mathf.Approximately(legacy.GetStatBonus(RunStat.Armor), .16f),
                "A stat without authored directions keeps its original progression");

            var movement = upgrades.Single(upgrade => upgrade.stat == RunStat.MoveSpeed);
            yield return VerifyGeneralBranchButtons(movement);
        }

        private static void VerifyGeneralBranchPath(RunStatUpgrade upgrade, RunStatUpgrade[] upgrades,
            AttackDefinition basic, bool chooseHybrid)
        {
            var draft = new Run(new WaveGoal(), new[] { basic }, statUpgrades: upgrades, baseAttack: basic);
            var first = FindGeneralOffer(draft, upgrade, 2);
            Require(first.StatBranch == null && first.Alternate == null && draft.TryChooseUpgrade(first) &&
                Mathf.Approximately(draft.GetStatBonus(upgrade.stat), upgrade.percent),
                "The first rank of each general stat keeps its original amount");

            var pair = FindGeneralOffer(draft, upgrade, 3);
            var chosen = chooseHybrid ? pair.Alternate : pair;
            var rejected = chooseHybrid ? pair : pair.Alternate;
            Require(chosen?.StatBranch != null && rejected?.StatBranch != null &&
                chosen.StatBranch != rejected.StatBranch && pair.Rank == 2 && pair.Alternate.Rank == 2,
                "The second purchase offers two distinct directions in the same slot");

            var branch = chosen.StatBranch;
            AttackInstance liveAttack = draft.FindAttack(basic);
            float initialAttackCooldown = liveAttack.Stats.cooldown;
            liveAttack.StartCooldown(initialAttackCooldown);
            liveAttack.TickCooldown(initialAttackCooldown * .25f);
            float progress = liveAttack.CooldownRemainingRatio;
            var changed = new List<RunStat>();
            draft.StatUpgraded += changed.Add;

            Require(draft.TryChooseUpgrade(chosen) && !draft.TryChooseUpgrade(rejected) &&
                changed.Count == (chooseHybrid ? 2 : 1) && changed[0] == upgrade.stat &&
                (!chooseHybrid || changed[1] == branch.secondaryStat),
                "Choosing a direction commits it and notifies the hero of each changed stat");

            var continued = FindGeneralOffer(draft, upgrade, 4);
            Require(continued.Rank == 3 && continued.Alternate == null && continued.StatBranch == branch &&
                draft.TryChooseUpgrade(continued),
                "Future ranks advance the selected direction and leave the other path closed");

            float expectedPrimary = upgrade.percent + branch.PrimaryGain(upgrade) * 2f;
            Require(Mathf.Approximately(draft.GetStatBonus(upgrade.stat), expectedPrimary) &&
                (!chooseHybrid || Mathf.Approximately(draft.GetStatBonus(branch.secondaryStat), branch.secondaryPercent * 2f)),
                "The live model applies the chosen amounts to later ranks without changing rank one");

            if (upgrade.stat == RunStat.BaseAttackSpeed || chooseHybrid && branch.secondaryStat == RunStat.BaseAttackSpeed)
                Require(liveAttack.Stats.cooldown < initialAttackCooldown &&
                    Mathf.Approximately(liveAttack.CooldownRemainingRatio, progress),
                    "Both direct and hybrid attack speed shorten the actual cooldown and preserve its progress");
        }

        private static Run.UpgradeOffer FindGeneralOffer(Run draft, RunStatUpgrade upgrade, int level)
        {
            for (int attempt = 0; attempt < 5; attempt++)
            {
                int index = attempt;
                var match = draft.RollUpgrades(count => index % count, level).FirstOrDefault(offer => offer.Stat == upgrade);
                if (match != null)
                    return match;
            }

            throw new System.InvalidOperationException($"Expected an authored general offer for {upgrade.stat}");
        }

        private IEnumerator VerifyGeneralBranchButtons(RunStatUpgrade upgrade)
        {
            yield return EnterBattle(ElfAsset);
            AttackInstance basic = run.FindAttack(hero.Hero.Config.baseAttack);
            float initialSpeed = hero.MoveSpeed;
            float initialCooldown = basic.Stats.cooldown;
            yield return ChooseCommonUpgrade(upgrade, basic);

            GainXpWithOffer(offer => offer.Stat == upgrade && offer.StatBranch != null && offer.Alternate?.StatBranch != null);
            var view = FindFirstObjectByType<LevelUpView>();
            yield return Until(() => view.CanChoose, "The second purchase shows both general choices");
            var modal = (RectTransform)view.transform.Find("Modal");
            var row = modal.Find("Upgrade panel/Upgrade choices");
            var focused = FindButtonFor(upgrade.branches[0]);
            var hybrid = FindButtonFor(upgrade.branches[1]);
            var hybridDescription = hybrid.transform.Find("Description").GetComponent<TMP_Text>();
            Require(focused.transform.parent == hybrid.transform.parent &&
                focused.transform.Find("Attack status").GetComponent<TMP_Text>().text == "Общее · 2" &&
                hybridDescription.text.Count(character => character == '%') == 2,
                "The focused and hybrid choices share a slot and the hybrid card displays both bonuses");

            Vector2 previousMin = modal.anchorMin;
            Vector2 previousMax = modal.anchorMax;
            Vector2 previousOffsetMin = modal.offsetMin;
            Vector2 previousOffsetMax = modal.offsetMax;
            try
            {
                modal.anchorMin = modal.anchorMax = Vector2.one * .5f;
                modal.anchoredPosition = Vector2.zero;
                foreach (Vector2 phoneArea in new[] { new Vector2(684, 1410), new Vector2(1410, 684) })
                {
                    modal.sizeDelta = phoneArea / ResponsiveCanvasScaler.ScaleForSafeArea(phoneArea);
                    yield return null;
                    Canvas.ForceUpdateCanvases();
                    Rect a = RectIn((RectTransform)focused.transform, modal);
                    Rect b = RectIn((RectTransform)hybrid.transform, modal);
                    Require(modal.rect.Contains(a.min) && modal.rect.Contains(a.max) &&
                        modal.rect.Contains(b.min) && modal.rect.Contains(b.max) && !a.Overlaps(b),
                        $"The general branches fit separately inside the available phone area {phoneArea}");
                }
            }
            finally
            {
                modal.anchorMin = previousMin;
                modal.anchorMax = previousMax;
                modal.offsetMin = previousOffsetMin;
                modal.offsetMax = previousOffsetMax;
            }

            Click(hybrid);
            var branch = upgrade.branches[1];
            yield return Until(() => Time.timeScale == 1f && run.GetStatRank(upgrade.stat) == 2,
                "Clicking the alternate general direction commits it in the active run");
            Require(Mathf.Approximately(hero.MoveSpeed, initialSpeed * (1f + upgrade.percent + branch.PrimaryGain(upgrade))) &&
                Mathf.Approximately(basic.Stats.cooldown, initialCooldown / (1f + branch.secondaryPercent)),
                "The real hero receives the hybrid branch's move speed and base attack cooldown");

            Button FindButtonFor(RunStatBranch direction) => row.GetComponentsInChildren<Button>()
                .Single(button => button.isActiveAndEnabled && button.IsInteractable() &&
                    button.transform.Find("Title").GetComponent<TMP_Text>().text == direction.displayName);
        }
    }
}
#endif
