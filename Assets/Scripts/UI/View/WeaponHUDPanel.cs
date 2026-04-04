using Mirror.Examples.Basic;
using TMPro;
using UnityEngine;

public class WeaponHUDPanel : BasePanel
{
    private TextMeshProUGUI curAmmos;
    private TextMeshProUGUI maxAmmos;

    protected override void Awake()
    {
        base.Awake();

        curAmmos = GetControl<TextMeshProUGUI>("CurAmmo");
        maxAmmos = GetControl<TextMeshProUGUI>("MaxAmmo");
    }

    public override void Init()
    {
        base.Init();

        curAmmos.text = WeaponModel.GetInstance().curAmmos.ToString();
        maxAmmos.text = WeaponModel.GetInstance().maxAmmos.ToString();
    }

    public override void ShowMe()
    {
        base.ShowMe();

        EventCenter.GetInstance().AddEventListener(E_EventType.AmmosConsume.ToString(),UpdateAmmosHUD);
        Init();
    }

    public override void HideMe()
    {
        base.HideMe();

        EventCenter.GetInstance().RemoveEventListener(E_EventType.AmmosConsume.ToString(),UpdateAmmosHUD);
    }

    public void UpdateAmmosHUD()
    {
        curAmmos.text = WeaponModel.GetInstance().curAmmos.ToString();
        maxAmmos.text = WeaponModel.GetInstance().maxAmmos.ToString();
    }

    public void Reload(int newMaxAmmos)
    {
        maxAmmos.text = newMaxAmmos.ToString();
    }
}