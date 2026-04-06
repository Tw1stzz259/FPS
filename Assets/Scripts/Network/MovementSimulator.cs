using System;
using UnityEngine;



public static class MovementSimulator
{
    //移动参数
    public struct Config
    {
        public float moveSpeed;
        public float gravity;
        public float TerminalVelocity;   //最大下落速度
        public float JumpHeight; //最大跳跃高度
        public float walkSpeedLimit;
        public float rotationSmoothTime;
    }

    // 固定时间步长，确保客户端和服务器完全一致
    public const float FIXED_TIMESTEP = 0.02f; // 50Hz

    public static MoveState Simulate(MoveState current,TickInput input,float deltaTime,Config config,System.Func<Vector3,bool> groundCheck)
    {
        MoveState next = current;

        // 强制使用固定时间步长，忽略传入的 deltaTime（避免双端不一致）
        deltaTime = FIXED_TIMESTEP;

        switch (current.fsmState)
        {
            case EPlayerState.IdleState:
                next = SimulateIdle(current, input, deltaTime, config, groundCheck);
                break;
            case EPlayerState.MoveState:
                next = SimulateMove(current, input, deltaTime, config, groundCheck);
                break;
            case EPlayerState.AirState:
                next = SimulateAir(current, input, deltaTime, config, groundCheck);
                break;
            case EPlayerState.FallenState:
                next = SimulateFallen(current, input, deltaTime, config, groundCheck);
                break;
            case EPlayerState.LandState:
                next = SimulateLand(current, input, deltaTime, config);
                break;
        }
        
        return next;
    }

    private static MoveState SimulateLand(MoveState current, TickInput input, float deltaTime, Config config)
    {
        //着陆状态是过渡状态，不执行物理移动，只决定下一个状态
        current.isGrounded = true;
        current.isAir = false;
        current.verticalVelocity = -2f; //地面吸附力

        //根据输入决定下一个状态
        if (input.moveInput.sqrMagnitude > 0.01f)
        {
            current.fsmState = EPlayerState.MoveState;
        }
        else
        {
            current.fsmState = EPlayerState.IdleState;
        }

        return current;
    }

    private static MoveState SimulateFallen(MoveState current, TickInput input, float deltaTime, Config config, Func<Vector3, bool> groundCheck)
    {
        //继续下落，应用重力
        if (current.verticalVelocity > config.TerminalVelocity)
        {
            current.verticalVelocity += config.gravity * deltaTime;
        }

        //计算位移：水平动量 + 垂直速度
        Vector3 finalVelocity = current.momentum + new Vector3(0f, current.verticalVelocity, 0f);
        Vector3 displacement = finalVelocity * deltaTime;
        current.position += displacement;

        //检测是否着地
        if (groundCheck(current.position))
        {
            current.verticalVelocity = -2f; //地面吸附力
            current.fsmState = EPlayerState.LandState;
            current.isGrounded = true;
            current.isAir = false;
        }
        else
        {
            current.isGrounded = false;
        }

        return current;
    }

    private static MoveState SimulateAir(MoveState current, TickInput input, float deltaTime, Config config, Func<Vector3, bool> groundCheck)
    {
        //空中状态：起跳后的上升阶段
        current.isAir = true;
        current.isGrounded = false;

        //应用重力
        if (current.verticalVelocity > config.TerminalVelocity)
        {
            current.verticalVelocity += config.gravity * deltaTime;
        }
        //处理空中旋转
        if (input.moveInput.magnitude > 0.01f)
        {
            float targetYaw = input.cameraYaw;
            current.yaw = Mathf.SmoothDampAngle(current.yaw, targetYaw, ref current.rotationVelocity, config.rotationSmoothTime * 1.5f);
        }

        //计算位移：水平动量（起跳时保存）+ 垂直速度
        Vector3 finalVelocity = current.momentum + new Vector3(0f, current.verticalVelocity, 0f);
        Vector3 displacement = finalVelocity * deltaTime;
        current.position += displacement;

        //垂直速度降到0以下时，进入下落状态
        if (current.verticalVelocity <= 0f)
        {
            current.fsmState = EPlayerState.FallenState;
        }

        return current;
    }

    private static MoveState SimulateMove(MoveState current, TickInput input, float deltaTime, Config config, Func<Vector3, bool> groundCheck)
    {
        //跳跃检测
        if (input.jump)
        {
            current.fsmState = EPlayerState.AirState;
            current.verticalVelocity = Mathf.Sqrt(2f*config.JumpHeight*Mathf.Abs(config.gravity));
            current.isAir = true;

            if(input.moveInput.sqrMagnitude > 0.01f)
            {
                Vector3 dir = new Vector3(input.moveInput.x,0f,input.moveInput.y).normalized;
                Vector3 worldDir = Quaternion.Euler(0,input.cameraYaw,0)*dir;
                current.momentum = worldDir * config.moveSpeed;
            }
            else
            {
                current.momentum = Vector3.zero;
            }
            return current;
        }
        //离地检测
        if (!groundCheck(current.position))
        {
            current.fsmState = EPlayerState.FallenState;
            return current;
        }
        //无输入
        if(input.moveInput.sqrMagnitude < 0.01f)
        {
            current.fsmState = EPlayerState.IdleState;
            return current;
        }
        //处理旋转（视觉朝向）
        float targetYaw = input.cameraYaw;
        current.yaw = Mathf.SmoothDampAngle(current.yaw, targetYaw, ref current.rotationVelocity, config.rotationSmoothTime);
        
        //计算位移
        current.isGrounded = true;
        current.verticalVelocity = -2f;

        Vector3 inputDir = new Vector3(input.moveInput.x,0f,input.moveInput.y).normalized;
        // 方案B：位移方向永远朝向相机，无视角色模型朝向（消除转向延迟）
        Vector3 worldDir2 = Quaternion.Euler(0f,input.cameraYaw,0f)*inputDir;

        float speed = config.moveSpeed;
        //非纯前进方向时降低速度
        if(input.moveInput.y <= 0 || Mathf.Abs(input.moveInput.x) > 0.1f)
            speed *= config.walkSpeedLimit;
        
        Vector3 displacement = worldDir2 * speed * deltaTime + new Vector3(0f,current.verticalVelocity*deltaTime,0f);
        current.position += displacement;

        return current;
    }

    private static MoveState SimulateIdle(MoveState current, TickInput input, float deltaTime, Config config, Func<Vector3, bool> groundCheck)
    {
        //离地检测
        if (!groundCheck(current.position))
        {
            current.fsmState = EPlayerState.FallenState;
            return current;
        }

        current.verticalVelocity = -2f;
        current.isGrounded = true;
        //跳跃检测
        if (input.jump)
        {
            current.fsmState = EPlayerState.AirState;
            current.verticalVelocity = Mathf.Sqrt(2f*config.JumpHeight*Mathf.Abs(config.gravity));
            current.isAir = true;

            if(input.moveInput.sqrMagnitude > 0.01f)
            {
                Vector3 dir = new Vector3(input.moveInput.x,0f,input.moveInput.y).normalized;
                Vector3 worldDir = Quaternion.Euler(0,input.cameraYaw,0)*dir;
                current.momentum = worldDir * config.moveSpeed;
            }
            else
            {
                current.momentum = Vector3.zero;
            }
            current.yaw = input.cameraYaw;
            input.jump = false;
            return current;
        }
        //移动输入
        if(input.moveInput.sqrMagnitude > 0.01f)
        {
            current.fsmState = EPlayerState.MoveState;
        }
        return current;
    }
}
