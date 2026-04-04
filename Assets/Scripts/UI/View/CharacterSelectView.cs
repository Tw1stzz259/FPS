using System;
using UnityEngine;
using UnityEngine.UI;

public class CharacterSelectView : BasePanel
{
    [Header("UI控件")]
    public Button button_0;
    public Button button_1;
    public Button button_2;

    public event Action<int> OnPlayerCharacterSelectedEvent;
    protected override void Awake()
    {
        base.Awake();
        button_0 = GetControl<Button>("Button_0");
        button_1 = GetControl<Button>("Button_1");
        button_2 = GetControl<Button>("Button_2");

        button_0.onClick.AddListener(()=> OnPlayerCharacterSelectedEvent?.Invoke(0));
        button_1.onClick.AddListener(()=> OnPlayerCharacterSelectedEvent?.Invoke(1));
        button_2.onClick.AddListener(()=> OnPlayerCharacterSelectedEvent?.Invoke(2));
    }

    public override void ShowMe()
    {
        base.ShowMe();
    }

    public override void HideMe()
    {
        base.HideMe();

        button_0.onClick.RemoveAllListeners();
        button_1.onClick.RemoveAllListeners();
        button_2.onClick.RemoveAllListeners();
    }
}
