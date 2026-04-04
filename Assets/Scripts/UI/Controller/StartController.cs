using UnityEngine;

public class StartController : MonoBehaviour
{
    void Start()
    {
        UIManager.GetInstance().ShowPanel<GameBeginPanel>("GameBeginPanel",E_UI_Layer.Top);
    }
}
