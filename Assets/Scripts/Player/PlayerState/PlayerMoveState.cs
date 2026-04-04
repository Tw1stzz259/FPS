using UnityEngine;


public class PlayerMoveState : PlayerBaseState
{

    private float rotationSmoothTime = 0.1f;
    private float animParamSmooth = 5f;
    private float rotationVelocity;
    private float targetRot;
    private float walkSpeedLimit = 0.7f;
    public PlayerMoveState(PlayerEntity owner) : base(owner)
    {

    }
    

    public override void OnUpdate()
    {
         if (!Owner.networkPlayer.isServer) return;

        base.OnUpdate();

        if(Owner.isAir) Input.jumpPressed = false;

        if (Input.jumpPressed)
        {
            Debug.Log("进入空中状态");
            Input.jumpPressed = false; // 消费掉跳跃指令！
            SwitchState(EPlayerState.AirState);
            return;
        }

        if(Controller.enabled && !Owner.CheckIsGrounded())
        {
            SwitchState(EPlayerState.FallenState);
            return;
        }

        TickFreeMove(Input.moveInput);

        if(Input.moveInput.magnitude < 0.01f)
        {
            SwitchState(EPlayerState.IdleState);
        }
    }

    private void TickFreeMove(Vector2 move)
    {
        // ------------- 1. 旋转朝向处理 -------------Owner
            float camYaw = Owner.NetworkCameraYaw; // 从 PlayerEntity 的网络同步数据中获取相机 Yaw
            float SmoothYaw = Mathf.SmoothDampAngle(Owner.transform.eulerAngles.y, camYaw, ref rotationVelocity, rotationSmoothTime);
            Owner.transform.rotation = Quaternion.Euler(0f, SmoothYaw, 0f);
            // ------------- 2. 物理位移处理 -------------
            Vector3 inputDir = new Vector3(move.x, 0f, move.y).normalized;
            Quaternion yawRot = Quaternion.Euler(0f, camYaw, 0f);
            Vector3 worldDir = yawRot * inputDir; // 必须是 Vector3
            // 计算当前该用什么物理移动速度？
            float currentMaxSpeed = Owner.MoveSpeed;
            bool isFiring = Owner.Animator.GetBool("IsFire");
            // 如果开火，或者 不是正前方的跑动，物理速度要降下来 (模拟步行)
            if (isFiring || move.y <= 0 || Mathf.Abs(move.x) > 0.1f)
            {
                currentMaxSpeed = Owner.MoveSpeed * walkSpeedLimit; // 让物理速度也减半
            }
            if (move != Vector2.zero)
            {
                if (Controller.enabled)
                {
                    // 计算重力
                    if (Owner.CheckIsGrounded()) 
                    {
                        Owner.VerticalVelocity = -2f; 
                    }
                    else 
                    {   
                        Owner.VerticalVelocity += Owner.Gravity * Time.deltaTime;
                    }

                    // 水平 + 垂直合并后一起交给 CC，否则纯水平移动会在台阶边缘被当成撞墙
                    Vector3 moveVelocity = worldDir * currentMaxSpeed + new Vector3(0f, Owner.VerticalVelocity, 0f);
                    Controller.Move(moveVelocity * Time.deltaTime);
                }
            }
            
        // ------------- 3. 动画参数压制处理 -------------
        float targetAnimX = move.x;
        float targetAnimY = move.y;
        bool isFiringAnim = Owner.Animator.GetBool("IsFire");
        // 只有【不处于开火状态】且【纯粹按着W往前走】时，才允许 Y 到达 1 (Run)
        // 其他所有情况（开火、左右扫射、后退），X 和 Y 的强度统统压制在 0.5 (Walk)
        if (isFiringAnim || move.y <= 0 || Mathf.Abs(move.x) > 0.1f)
        {
            // 注意这里：如果是 0（不按），Clamp 完还是 0。保证了你只按 A 时，Y 绝对为 0！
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
    }
}
