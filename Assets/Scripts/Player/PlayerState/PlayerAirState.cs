using System;
using System.Buffers;
using UnityEngine;

public class PlayerAirState : PlayerBaseState
{
    private float rotationVelocity;
    public PlayerAirState(PlayerEntity owner) : base(owner)
    {
        
    }

    public override void OnEnter(object data)
    {
        base.OnEnter(data);

        Animator.SetTrigger("Jump");

        Owner.isAir = true;

        //赋予向上的初速度 (注意 Gravity 是负数，必须取绝对值，否则 Sqrt 负数会得出 NaN 导致卡死)
        Owner.VerticalVelocity = MathF.Sqrt(2f * Owner.JumpHeight * Mathf.Abs(Owner.Gravity));

        //截取水平动量
        Vector2 move = Input.moveInput;

        if(move.sqrMagnitude > 0.01f)
        {
            //算出世界坐标下的移动方向
            Vector3 inputDir = new Vector3(move.x,0f,move.y).normalized;
            float camYaw = Owner.NetworkCameraYaw; // 从 PlayerEntity 的网络同步数据中获取相机 Yaw
            Vector3 worldDir = Quaternion.Euler(0f,camYaw,0f) * inputDir;

            Owner.Momentum = worldDir * Owner.MoveSpeed;
        }
        else
        {
            //原地起跳，没有水平动量
            Owner.Momentum = Vector3.zero;
        }
    }

    public override void OnUpdate()
    {
         if (!Owner.networkPlayer.isServer) return;

        base.OnUpdate();

        //1.处理空中转向
        Vector2 move = Input.moveInput;

        //只有当玩家在空中按了按键，且有相机时，才处理转向
        if(move.magnitude > 0.01f && Owner.CameraTransform != null)
        {
            float camYaw = Owner.NetworkCameraYaw; // 从 PlayerEntity 的网络同步数据中获取相机 Yaw
            Vector3 inputDir = new Vector3(move.x, 0f, move.y).normalized;
            Quaternion yawRot = Quaternion.Euler(0f, camYaw, 0f);
            Vector3 worldDir = yawRot * inputDir;

            //计算目标朝向平滑旋转
            float targetYaw = MathF.Atan2(worldDir.x,worldDir.z)* Mathf.Rad2Deg;

            float currentYaw = Owner.transform.eulerAngles.y;

            float smoothYaw = Mathf.SmoothDampAngle(currentYaw,targetYaw,ref rotationVelocity,0.1f);

            //改变角色朝向
            Owner.transform.rotation = Quaternion.Euler(0f,smoothYaw,0f);
        }

        //处理物理下落和平抛
        if(Owner.VerticalVelocity > Owner.TerminalVelocity)
        {
            Owner.VerticalVelocity += Owner.Gravity * Time.deltaTime;
        }

        //移动的动量 = 起跳时保存的水平惯性 + 当前算出来的垂直重力
        Vector3 finalVelocity = Owner.Momentum + new Vector3(0f,Owner.VerticalVelocity,0f);

        //应用位移
        if (Controller.enabled)
        {
            Controller.Move(finalVelocity * Time.deltaTime);
        }

        if(Owner.VerticalVelocity <= 0)
        {
            Debug.Log("进入下落状态");
            SwitchState(EPlayerState.FallenState);
        }
    }


}
