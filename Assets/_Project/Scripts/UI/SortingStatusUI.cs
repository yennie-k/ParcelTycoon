using TMPro;
using UnityEngine;

// Reads waiting queues only. The box currently being sorted is not an input item.
[DefaultExecutionOrder(100)]
public sealed class SortingStatusUI : MonoBehaviour
{
    [SerializeField] private SortingStation sortingStation;
    [SerializeField] private TMP_Text inputText;
    [SerializeField] private TMP_Text outputText;

    private int lastInput = -1, lastOutput = -1, lastMaxInput = -1, lastMaxOutput = -1;

    private void OnEnable()
    {
        lastInput = lastOutput = lastMaxInput = lastMaxOutput = -1;
        Refresh();
    }

    private void LateUpdate() { Refresh(); }

    public void Refresh()
    {
        if (sortingStation == null) return;
        int input = sortingStation.InputCount, output = sortingStation.OutputCount;
        int maxInput = sortingStation.MaxInputCount, maxOutput = sortingStation.MaxOutputCount;
        if (inputText != null && (input != lastInput || maxInput != lastMaxInput))
            UpdateLabel(inputText, true, input, maxInput);
        if (outputText != null && (output != lastOutput || maxOutput != lastMaxOutput))
            UpdateLabel(outputText, false, output, maxOutput);
        lastInput = input;
        lastOutput = output;
        lastMaxInput = maxInput;
        lastMaxOutput = maxOutput;
    }

    private static void UpdateLabel(TMP_Text label, bool input, int count, int capacity)
    {
        // Keep each queue's role color even when full; emphasize only the current count.
        label.color = input ? new Color(0.27f, 0.88f, 0.81f, 1f) : new Color(1f, 0.83f, 0.42f, 1f);
        label.outlineColor = new Color(0.025f, 0.04f, 0.06f, 1f);
        label.outlineWidth = 0.18f;
        label.alignment = TextAlignmentOptions.Center;
        string countColor = count >= capacity ? "#FF786E" : input ? "#45E0CF" : "#FFD46B";
        string title = input ? "INPUT" : "OUTPUT";
        label.SetText("<line-height=110%><size=55%><b>" + title + "</b></size>\n" +
            "<size=110%><b><color=" + countColor + ">{0}</color></b></size> " +
            "<size=55%><color=#DDE7F1>/ {1}</color></size></line-height>", count, capacity);
    }
}
