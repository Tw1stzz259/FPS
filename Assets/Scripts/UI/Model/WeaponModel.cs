using UnityEngine;

public class WeaponModel : BaseManager<WeaponModel>
{
    public int maxAmmos = 90;
    public int MagNum = 3;
    public int curAmmos = 30;

    public void Init(int maxAmmos)
    {
        curAmmos = maxAmmos/MagNum;
    }

    public void Reload()
    {
        maxAmmos -= maxAmmos/MagNum;
        AmmosChanged(maxAmmos/MagNum,--MagNum,maxAmmos);
    }

    public void Comsume()
    {
        if(curAmmos > 0)
        {
            AmmosChanged(--curAmmos,MagNum,maxAmmos);
        }
    }

    public void AmmosChanged(int newAmmos,int newMagNum,int newMaxAmmos)
    {
        curAmmos = newAmmos;
        MagNum = newMagNum;
        maxAmmos = newMaxAmmos;
        EventCenter.GetInstance().EventTrigger(E_EventType.AmmosConsume.ToString());
    }

}
