using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RoomWaitView : BasePanel
{
   public Image playerA_Img;
   public Image playerB_Img;
   public TextMeshProUGUI playerA_ready;
   public TextMeshProUGUI playerB_ready;
   public Button button_ready;
   public TextMeshProUGUI time;
   public event Action OnReadyEvent;

    protected override void Awake()
    {
        base.Awake();
        playerA_Img = GetControl<Image>("PlayerA_Img");
        playerB_Img = GetControl<Image>("PlayerB_Img");
        playerA_ready = GetControl<TextMeshProUGUI>("Aready");
        playerB_ready = GetControl<TextMeshProUGUI>("Bready");
        button_ready = GetControl<Button>("Ready");
        time = GetControl<TextMeshProUGUI>("time");

        button_ready.onClick.AddListener(()=> OnReadyEvent?.Invoke());
    }

    public override void ShowMe()
    {
        base.ShowMe();
    }

    public override void HideMe()
    {
        base.HideMe();

        button_ready.onClick.RemoveAllListeners();
    }

    public void UpdatePlayerInfo(bool isLeft,Sprite Img,string text)
    {
        Color textColor = (text == "READY") ? Color.green : Color.red;

        if (isLeft)
        {
            playerA_Img.sprite = Img;
            playerA_ready.text = text;
            playerA_ready.color = textColor;
        }
        else
        {
            playerB_Img.sprite = Img;
            playerB_ready.text = text;
            playerB_ready.color = textColor;
        }
    }

    public void UpdateCountdown(int second)
    {
        time.text = second.ToString();
    }
}
