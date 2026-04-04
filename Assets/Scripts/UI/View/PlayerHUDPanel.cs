using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class PlayerHUDPanel : BasePanel
{
    private Image HpBg;
    private Slider HpFill;
    // private TextMeshProUGUI HpText;

    protected override void Awake()
    {
        base.Awake(); //自动收集子控件

        HpBg = GetControl<Image>("HpBk");
        HpFill = GetControl<Slider>("HpSlider");
    }
    public override void Init()
    {
        base.Init();

        HpFill.value = PlayerModel.GetInstance().GetHPPercent();

        UpdateHpUI(PlayerModel.GetInstance().GetCurrentHp());
    }


    public override void ShowMe()
    {
        base.ShowMe();
        EventCenter.GetInstance().AddEventListener<int>(E_EventType.PlayerHpChanged.ToString(),OnHpChanged);
        Init();
    }

    public override void HideMe()
    {
        base.HideMe();

        EventCenter.GetInstance().RemoveEventListener<int>(E_EventType.PlayerHpChanged.ToString(),OnHpChanged);
    }

    private void OnHpChanged(int hp)
    {
        UpdateHpUI(hp);
    }

    private void UpdateHpUI(int hp)
    {
        if (HpFill != null)
            HpFill.value = hp;
    }
}
