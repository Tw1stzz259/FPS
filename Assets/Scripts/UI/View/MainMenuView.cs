using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MainMenuView : BasePanel
{
  [Header("UI元素")]
  public Button JoinButton;
  public Button CreateButton;
  public TMP_InputField RoomIdField;

  public event Action OnCreateRoomEvent;  //创建房间按钮点击事件
  public event Action<string> OnJoinRoomEvent;  //加入房间按钮点击
  protected override void Awake()
  {
    base.Awake(); //自动收集子控件
    JoinButton = GetControl<Button>("JoinButton");
    CreateButton = GetControl<Button>("CreateButton");
    RoomIdField = GetControl<TMP_InputField>("RoomIdInput");

    JoinButton.onClick.AddListener(() => OnJoinRoomEvent?.Invoke(RoomIdField.text));
    CreateButton.onClick.AddListener(()=> OnCreateRoomEvent?.Invoke());
  }

  public override void Init()
  {
      base.Init();
  }

    public override void ShowMe()
    {
        base.ShowMe();
        Init();
    }

    public override void HideMe()
    {
        base.HideMe();
        JoinButton.onClick.RemoveAllListeners();
        CreateButton.onClick.RemoveAllListeners();
    }

}
