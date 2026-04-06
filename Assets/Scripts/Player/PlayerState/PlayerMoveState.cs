using UnityEngine;


public class PlayerMoveState : PlayerBaseState
{

    private float rotationSmoothTime = 0.1f;
    private float animParamSmooth = 5f;
    private float rotationVelocity;
    // private float targetRot;
    private float walkSpeedLimit = 0.7f;
    public PlayerMoveState(PlayerEntity owner) : base(owner)
    {

    }
    
    public override void OnUpdate()
    {
        base.OnUpdate();

        // if(Owner.isAir) Input.jumpPressed = false;

        // if(Controller.enabled && !Owner.CheckIsGrounded(Owner.transform.position))
        // {
        //     SwitchState(EPlayerState.FallenState);
        //     return;
        // }

        TickFreeMove(Input.moveInput);

        // if(Input.moveInput.magnitude < 0.01f)
        // {
        //     SwitchState(EPlayerState.IdleState);
        // }
    }

    //物理位移不再由状态管理，而是同一由Simulator执行，此函数弃用
    private void TickFreeMove(Vector2 move)
    {
        // ------------- 1. 旋转朝向处理 -------------Owner
            // float camYaw = Owner.NetworkCameraYaw; // 从 PlayerEntity 的网络同步数据中获取相机 Yaw
            // float SmoothYaw = Mathf.SmoothDampAngle(Owner.transform.eulerAngles.y, camYaw, ref rotationVelocity, rotationSmoothTime);
            // Owner.transform.rotation = Quaternion.Euler(0f, SmoothYaw, 0f);
            // // ------------- 2. 物理位移处理 -------------
            // Vector3 inputDir = new Vector3(move.x, 0f, move.y).normalized;
            // Quaternion yawRot = Quaternion.Euler(0f, camYaw, 0f);
            // Vector3 worldDir = yawRot * inputDir; // 必须是 Vector3

            // float currentMaxSpeed = Owner.MoveSpeed;
            // bool isFiring = Owner.Animator.GetBool("IsFire");
            // // 如果开火，或者 不是正前方的跑动，物理速度要降下来
            // if (isFiring || move.y <= 0 || Mathf.Abs(move.x) > 0.1f)
            // {
            //     currentMaxSpeed = Owner.MoveSpeed * walkSpeedLimit; // 让物理速度也减半
            // }
            // if (move != Vector2.zero)
            // {
            //     if (Controller.enabled)
            //     {
            //         // 计算重力
            //         if (Owner.CheckIsGrounded(Owner.transform.position)) 
            //         {
            //             Owner.VerticalVelocity = -2f; 
            //         }
            //         else 
            //         {   
            //             Owner.VerticalVelocity += Owner.Gravity * Time.deltaTime;
            //         }
            //         Vector3 moveVelocity = worldDir * currentMaxSpeed + new Vector3(0f, Owner.VerticalVelocity, 0f);
            //     }
            // }
            
        // ------------- 3. 动画参数压制处理 -------------
        float targetAnimX = move.x;
        float targetAnimY = move.y;
        bool isFiringAnim = Owner.Animator.GetBool("IsFire");
        // 只有【不处于开火状态】且【纯粹按着W往前走】时，才允许 Y 到达 1 (Run)
        // 其他所有情况（开火、左右扫射、后退），X 和 Y 的强度统统压制在 0.5 (Walk)
        if (isFiringAnim || move.y <= 0 || Mathf.Abs(move.x) > 0.1f)
        {
            targetAnimX = Mathf.Clamp(targetAnimX, -walkSpeedLimit, walkSpeedLimit);
            targetAnimY = Mathf.Clamp(targetAnimY, -walkSpeedLimit, walkSpeedLimit);
        }
        // 平滑过渡给动画机
        float axisX = Animator.GetFloat("AxisX");
        float axisY = Animator.GetFloat("AxisY");
        axisX = Mathf.MoveTowards(axisX, targetAnimX, animParamSmooth * Time.deltaTime);
        axisY = Mathf.MoveTowards(axisY, targetAnimY, animParamSmooth * Time.deltaTime);
        Animator.SetFloat(AnimAxisX, axisX);
        Animator.SetFloat(AnimAxisY, axisY);

        //本地处理旋转
        float targetYaw = Owner.NetworkCameraYaw;
        float currentYaw = Owner.transform.eulerAngles.y;
        float smoothYaw = Mathf.SmoothDampAngle(currentYaw, targetYaw, 
        ref rotationVelocity, rotationSmoothTime);
        Owner.transform.rotation = Quaternion.Euler(0f, smoothYaw, 0f);
    }
}
