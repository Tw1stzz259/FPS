
using System;
using UnityEngine;

public class PlayerModel : BaseManager<PlayerModel>
{
    private int currentHP = 100;
    private int maxHP = 100;
    private int currentArmor = 100;
    private int maxArmor = 100;
    private bool isAlive = true;

    public void Init(int maxHP,int maxArmor)
    {
        this.maxHP = maxHP;
        this.maxArmor = maxArmor;
        currentHP = maxHP;
        currentArmor = maxArmor;
        isAlive = true;
    }

    public void SetHP(int value)
    {
        value = Mathf.Clamp(value,0,maxHP);
        
        if(value == currentHP) return;

        currentHP = value;

        //广播事件
        EventCenter.GetInstance().EventTrigger(E_EventType.PlayerHpChanged.ToString(),currentHP);

        if(currentHP == 0 && isAlive)
        {
            isAlive = false;
            EventCenter.GetInstance().EventTrigger(E_EventType.PlayerDied.ToString());
        }
    }

    public void TakeDamage(int amount)
    {
        int newHp = currentHP - amount;
        if(newHp <= 0) SetHP(0);
        else SetHP(newHp);
    }

    public int GetCurrentHp() {return currentHP;}
    public int GetMaxHp() {return maxHP;}
    public float GetHPPercent() {return Mathf.Clamp((float)currentHP/maxHP,0,1);}

}
