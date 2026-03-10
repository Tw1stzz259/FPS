using UnityEngine;

//把动画事件转发给Entity
public class AnimationEvent : MonoBehaviour
{
    private PlayerEntity _entity;
    void Start()
    {
        _entity = GetComponentInParent<PlayerEntity>();
    }


    public void OnLand()
    {
        if (_entity != null)
        {
            _entity.OnLand();
        }
    }
}
