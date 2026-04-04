using UnityEngine;

public class WeaponController : MonoBehaviour
{
    private Vector3 originalPosition;   //武器的原始位置
    private Vector3 originalRotation;    //武器的原始旋转

    //当前因为后坐力产生的偏移
    private Vector3 positionalRecoil;
    private Vector3 rotationalRecoil;
    
    // 是否正在恢复后坐力
    private bool isRecovering = false;

    [Header("Recoil Settings")]
    [Tooltip("每次开火位置向后退的距离")]
    public float positionalRecoilZ = -0.02f; // 原本是 -0.05f
    [Tooltip("每次开火位置左右偏移波动的范围")]
    public float positionalRecoilXY = 0.005f; // 原本是 0.01f
    
    [Tooltip("每次开火枪口固定上抬的角度")]
    public float rotationalRecoilX = -1f; // 原本是 -2f
    [Tooltip("每次开火枪口左右随机偏转的角度")]
    public float rotationalRecoilYZ = 0.5f; // 原本是 1f
    
    [Tooltip("后坐力恢复的速度，越大恢复越快")]
    public float recoilRecoverSpeed = 15f; 

    [Tooltip("武器伤害")]
    public int damage = 10;
    void Start()
    {
        // 必须在Start中记录武器初始位置，否则originalPosition默认是(0,0,0)
        originalPosition = transform.localPosition;
        originalRotation = transform.localEulerAngles;
    }

    void Update()
    {
        // 只有在开火后坐力未完全恢复时，才去干涉枪械的Transform
        if (isRecovering)
        {
            positionalRecoil = Vector3.Lerp(positionalRecoil, Vector3.zero, Time.deltaTime * recoilRecoverSpeed);
            rotationalRecoil = Vector3.Lerp(rotationalRecoil, Vector3.zero, Time.deltaTime * recoilRecoverSpeed);

            transform.localPosition = originalPosition + positionalRecoil;
            transform.localEulerAngles = originalRotation + rotationalRecoil;

            // 当后坐力非常小时，停止更新，把Transform控制权还给动画/IK系统
            if (positionalRecoil.sqrMagnitude < 0.00001f && rotationalRecoil.sqrMagnitude < 0.00001f)
            {
                transform.localPosition = originalPosition;
                transform.localEulerAngles = originalRotation;
                isRecovering = false;
            }
        }
    }

    public void AppleyRecoil()
    {
        // 开启Update中的后坐力计算
        isRecovering = true;
        
        // 应用能在Inspector面板调节的后坐力
        positionalRecoil += new Vector3(
            Random.Range(-positionalRecoilXY, positionalRecoilXY), 
            Random.Range(-positionalRecoilXY, positionalRecoilXY), 
            positionalRecoilZ); // 向后和稍微左右偏移
            
        rotationalRecoil += new Vector3(
            rotationalRecoilX, 
            Random.Range(-rotationalRecoilYZ, rotationalRecoilYZ), 
            Random.Range(-rotationalRecoilYZ, rotationalRecoilYZ)); // 随机旋转偏移
    }

    [Header("Weapon Settings")]
    [Tooltip("子弹射程")]
    public float range = 100f;
    [Tooltip("枪口位置，用于生成枪口火焰和弹道起点")]
    public Transform muzzlePoint; 
    
    [Header("VFX Events")]
    public VfxEvent muzzleFlashEvent = VfxEvent.FireFlash; 
    public VfxEvent tracerEvent = VfxEvent.Bullet;
    public VfxEvent impactEvent = VfxEvent.None;
    
    public LayerMask hitMask;

    /// <summary>
    /// 模拟开火逻辑（射线检测、伤害、后坐力等），可在服务端或本地权威端执行
    /// </summary>
    // public void SimulateVisionFire(Vector3 aimPos, Vector3 aimForward)
    // {
    //     AppleyRecoil();

    //     // Vector3 hitPos = aimPos + aimForward * range;
    //     // Vector3 hitNormal = Vector3.forward;
    //     // bool hasHit = false;

    //     // // 射线检测
    //     // Ray ray = new Ray(aimPos, aimForward);
    //     // if (Physics.Raycast(ray, out RaycastHit hit, range, hitMask))
    //     // {
    //     //     hitPos = hit.point;
    //     //     hitNormal = hit.normal;
    //     //     hasHit = true;

    //     //     // TODO: 处理伤害逻辑
    //     // }

    //     // 触发表现
    //     // PlayFireVFX(hitPos, hitNormal, hasHit);
    // }

    /// <summary>
    /// 播放开火表现（由服务器广播给所有客户端执行，或者本地单机直接执行）
    /// </summary>
    public void PlayFireVFX(Vector3 hitPos, Vector3 hitNormal, bool hasHit)
    {
        Vector3 spawnPos = muzzlePoint != null ? muzzlePoint.position : transform.position;

        // 1. 枪口火焰
        if (muzzleFlashEvent != VfxEvent.None)
        {
            // 注意：如果特效需要跟随枪管移动，可能需要修改 VfxService 支持设置 parent
            VfsService.Play(muzzleFlashEvent, spawnPos, transform.forward); 
        }

        // 2. 弹道轨迹
        if (tracerEvent != VfxEvent.None)
        {
             VfsService.PlayTracer(tracerEvent, spawnPos, hitPos);
        }

        // 3. 击中特效
        if (hasHit && impactEvent != VfxEvent.None)
        {
             VfsService.Play(impactEvent, hitPos, hitNormal);
        }
    }
}
