using GoalId = ProgressionManager.GoalId;
using TMPro;
using UnityEngine;

public class GoalUI : MonoBehaviour
{
    [SerializeField] private TMP_Text goalText;
    [SerializeField] private ProgressionManager progressionManager;

    private ProgressionManager.GoalId? checkedGoal;
    private TMP_FontAsset checkedFont;
    private (int A, int B, int C, int D, int E, int F, int G, int H) checkedProgress;

    private void OnEnable()
    {
        checkedGoal = null;
    }

    private void Update() { RefreshGoal(); }

    public void RefreshGoal()
    {
        if (!SaveManager.GameplayReady || goalText == null || progressionManager == null) return;
        GoalId goal = progressionManager.CurrentGoal;
        var progress = ReadProgress(goal);
        var font = goalText.font;
        if (checkedGoal == goal && checkedFont == font && checkedProgress.Equals(progress)) return;
        checkedGoal = goal;
        checkedFont = font;
        checkedProgress = progress;

        string title = progressionManager.GetGoalText(goal);
        if (!Supports(title)) title = progressionManager.GetGoalText(goal, false);
        if (title.StartsWith("목표: ")) title = title.Substring(4);
        else if (title.StartsWith("Goal: ")) title = title.Substring(6);

        bool complete = goal == GoalId.Complete;
        string header = complete ? "GROWTH COMPLETE" : "NEXT GOAL";
        string color = complete ? "#F5C86C" : "#45E0CE";
        string text = $"<size=18><color={color}>{header}</color></size>\n<color=#FFFFFF>{title}</color>";
        string detail = FormatProgress(goal, progress, true);
        if (!Supports(detail)) detail = FormatProgress(goal, progress, false);
        if (detail.Length > 0) text += $"\n<size=24><color=#DDE7F1>{detail}</color></size>";
        if (goalText.text != text) goalText.text = text;
    }

    // Probe existing glyphs only. Do not populate or save the shared font atlas here.
    private bool Supports(string text) => text.Length == 0 ||
        (checkedFont != null && checkedFont.HasCharacters(text, out _, true, false));

    private (int, int, int, int, int, int, int, int) ReadProgress(GoalId goal)
    {
        if (goal == GoalId.SortingLevel2 || goal == GoalId.SortingLevel3)
            return progressionManager.UpgradeLevels;
        if (goal == GoalId.BuyTwoUpgrades) return (progressionManager.PurchasedUpgradeCount, 0, 0, 0, 0, 0, 0, 0);
        if (goal == GoalId.AllUpgradesLevel2 || goal == GoalId.AnyUpgradeMax || goal == GoalId.AllUpgradesMax)
            return progressionManager.UpgradeLevels;
        var purchase = progressionManager.GetGoalPurchase(goal);
        return purchase == null ? default : (purchase.PurchaseCost, purchase.PaidAmount, 1, 0, 0, 0, 0, 0);
    }

    private string FormatProgress(GoalId goal, (int A, int B, int C, int D, int E, int F, int G, int H) p, bool korean)
    {
        if (goal == GoalId.SortingLevel2 || goal == GoalId.SortingLevel3)
            return $"Lv.{p.A} / Lv.{(goal == GoalId.SortingLevel2 ? 2 : 3)}";
        if (goal == GoalId.BuyTwoUpgrades) return $"{p.A} / {ProgressionManager.RequiredUpgradePurchases}";
        if (goal == GoalId.AllUpgradesLevel2 || goal == GoalId.AnyUpgradeMax || goal == GoalId.AllUpgradesMax)
        {
            bool showMax = goal != GoalId.AllUpgradesLevel2;
            string sorting = Level(p.A, p.D, showMax);
            string carry = Level(p.B, p.E, showMax);
            string worker = Level(p.C, p.F, showMax);
            return korean ? $"분류 속도 {sorting} · 플레이어 운반량 {carry}\n직원 이동 속도 {worker} · 직원 운반량 {Level(p.G, p.H, showMax)}" :
                $"Sorting speed {sorting} / Player carry {carry}\nStaff speed {worker} / Staff carry {Level(p.G, p.H, showMax)}";
        }
        if (p.C == 0) return "";
        string symbol = korean || Supports("₩") ? "₩" : "KRW ";
        string price = $"{symbol}{Mathf.Max(0, p.A - p.B):N0}";
        return p.B == 0 ? price : (korean ? "남은 금액 " : "Remaining ") + price;
    }

    private static string Level(int current, int max, bool showMax) =>
        !showMax ? $"Lv.{current}" : current >= max ? "MAX" : $"Lv.{current}/{max}";
}
