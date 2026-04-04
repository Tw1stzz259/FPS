using Mirror;
using UnityEngine;

public class PlayerWeapon : NetworkBehaviour
{
    [SyncVar(hook =nameof(OnAmmoChanged))]
    public int curAmmos = 30;
    // [SyncVar(hook =nameof(OnAmmoChanged))]
    public int MagNum = 3;
    [SyncVar(hook =nameof(OnAmmoChanged))]
    public int maxAmmos = 90;

    public override void OnStartLocalPlayer()
    {
        base.OnStartLocalPlayer();

        WeaponModel.GetInstance().Init(maxAmmos);
        
        UIManager.GetInstance().ShowPanel<WeaponHUDPanel>("PlayerWeaponPanel");
    }

    void OnAmmoChanged(int oldValue,int newValue)
    {
        if (isLocalPlayer)
        {
            WeaponModel.GetInstance().AmmosChanged(curAmmos,MagNum,maxAmmos);
        }
    }

    [Server]
    public void AmmosConsume()
    {
        if(curAmmos > 0)
        {
            --curAmmos;
        }
        else
        {
            Reload();
        }
    }

    [Server]
    public void Reload()
    {
        if(maxAmmos > 0 && MagNum > 0)
        {
            curAmmos = maxAmmos/MagNum;
            maxAmmos -= curAmmos;
            --MagNum;   
        }
    }
}
