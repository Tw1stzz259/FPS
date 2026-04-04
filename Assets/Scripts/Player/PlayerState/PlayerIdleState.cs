using UnityEngine;

public class PlayerIdleState : PlayerBaseState
{
    private float animParamSmooth = 5f;
    public PlayerIdleState(PlayerEntity owner) : base(owner)
    {
    }

    public override void OnEnter(object data)
    {
    }
    public override void OnUpdate()
    {
        if (!Owner.networkPlayer.isServer) return;

        base.OnUpdate();

        if (Controller.enabled)
        {
            if (!Owner.CheckIsGrounded()) 
            {
                SwitchState(EPlayerState.FallenState);
                return;
            }
            Owner.VerticalVelocity = -2f; 
            // 关键：把垂直速度真正应用到 CharacterController
            Controller.Move(new Vector3(0, 0, 0) * Time.deltaTime);
        }

        if(!Owner.isAir) Input.jumpPressed = false;

        if (Input.jumpPressed)
        {
            Debug.Log("进入空中状态");
            Input.jumpPressed = false; // 消费掉跳跃指令！
            SwitchState(EPlayerState.AirState);
            return; // 切换状态后立刻 return，不再执行后面的重置参数逻辑
        }

        float axisX = Animator.GetFloat("AxisX");
        float axisY = Animator.GetFloat("AxisY");
        axisX = Mathf.MoveTowards(axisX,0f,animParamSmooth*Time.deltaTime);
        axisY = Mathf.MoveTowards(axisY,0f,animParamSmooth*Time.deltaTime);

        Animator.SetFloat(AnimAxisX,axisX);
        Animator.SetFloat(AnimAxisY,axisY);

        // 使用基类提供的 Input 快捷访问
        if (Input.moveInput.sqrMagnitude > 0.01f)
        {
            //如果有移动输入，切换到移动状态
            SwitchState(EPlayerState.MoveState); 
        }
    }
}
