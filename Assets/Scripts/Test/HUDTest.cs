using UnityEngine;

public class HUDTest : MonoBehaviour
{
    void Start()
    {
        // 初始化玩家数据
        PlayerModel.GetInstance().Init(100, 100);
        
        // 显示 HUD 面板
        // UIManager.GetInstance().ShowPanel<PlayerHUDPanel>("PlayerHUDPanel");
    }

    void Update()
    {
        // 按空格键扣 10 点血
        if (Input.GetKeyDown(KeyCode.T))
        {
            PlayerModel.GetInstance().TakeDamage(10);
            Debug.Log("当前血量: " + PlayerModel.GetInstance().GetCurrentHp());
        }
        
        // 按 R 键回血 10 点
        if (Input.GetKeyDown(KeyCode.R))
        {
            int newHp = PlayerModel.GetInstance().GetCurrentHp() + 10;
            PlayerModel.GetInstance().SetHP(newHp);
            Debug.Log("当前血量: " + PlayerModel.GetInstance().GetCurrentHp());
        }
    }
}
