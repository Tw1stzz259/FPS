using Unity.VisualScripting;
using UnityEngine;

public class CharacterSelectController : MonoBehaviour
{
    private CharacterSelectView view;
    private int selectCharacterID;
    void Start()
    {
        
    }

    public void Init()                                          
    {
        UIManager.GetInstance().ShowPanel<CharacterSelectView>("CharacterSelectPanel",E_UI_Layer.Top,OnViewReady);

    }

    public void OnViewReady(CharacterSelectView panel)
    {
        view = panel;
        view.OnPlayerCharacterSelectedEvent += OnCharacterSelectID;
    }
    
    public void OnCharacterSelectID(int id)
    {
        selectCharacterID = id;
        UIManager.GetInstance().HidePanel("CharacterSelectPanel");

        GetComponent<RoomWaitController>().Init(selectCharacterID);
    }


    private void OnDestroy()
    {
        if (view != null) 
        {
            view.OnPlayerCharacterSelectedEvent -= OnCharacterSelectID;        
        }
    }
}
