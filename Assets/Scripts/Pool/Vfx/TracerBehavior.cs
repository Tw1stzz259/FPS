using UnityEngine;

[RequireComponent(typeof(PooledVfx))]
public class TracerBehavior : MonoBehaviour
{
    [Tooltip("弹道飞行速度，米每秒")]
    public float speed = 100f;

    private Vector3 _endPos;
    private bool isFlying;
    private PooledVfx _pooledVfx;

    void Awake()
    {
        _pooledVfx = GetComponent<PooledVfx>();
    }
    void Update()
    {
        if(!isFlying) return;

        float step = speed * Time.deltaTime;

        transform.position = Vector3.MoveTowards(transform.position, _endPos, step);

        if(Vector3.SqrMagnitude(transform.position - _endPos) < 1f)
        {
            isFlying = false;
            if(_pooledVfx != null)
            {
                _pooledVfx.ReturnToPool();
            }
            else
            {
                //如果没挂PooledVfx组件，直接销毁
                Destroy(gameObject);
            }
        }
    }

    public void Initialized(Vector3 start,Vector3 end)
    {
        this.transform.position = start;
        _endPos = end;

        Vector3 dir = (end - start).normalized;
        if(dir != Vector3.zero)     //防止起点终点重合
        {
            transform.rotation = Quaternion.LookRotation(dir);
        }

        isFlying = true;
    }


}
