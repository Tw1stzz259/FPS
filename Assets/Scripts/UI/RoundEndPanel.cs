using TMPro;
using UnityEngine;

public class RoundEndPanel : BasePanel
{
    private TextMeshProUGUI countdownText;

    protected override void Awake()
    {
        base.Awake();
        countdownText = GetControl<TextMeshProUGUI>("countdownText");
    }

    public void UpdateCountdown(int seconds)
    {
        if (countdownText != null)
        {
            countdownText.text = $"{seconds}";
        }
    }

    public override void ShowMe()
    {
        base.ShowMe();
    }

    public override void HideMe()
    {
        base.HideMe();
    }
}
