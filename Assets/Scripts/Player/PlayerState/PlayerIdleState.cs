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

        base.OnUpdate();

        // if (Controller.enabled)
        // {
        //     if (!Owner.CheckIsGrounded(Owner.transform.position)) 
        //     {
        //         SwitchState(EPlayerState.FallenState);
        //         return;
        //     }
        //     Owner.VerticalVelocity = -2f; 
        // }

        // if(!Owner.isAir) Input.jumpPressed = false;

        // if (Input.jumpPressed)
        // {
        //     Input.jumpPressed = false; // 消费掉跳跃指令
        //     SwitchState(EPlayerState.AirState);
        //     return; // 切换状态后立刻 return，不再执行后面的重置参数逻辑
        // }

        float axisX = Animator.GetFloat("AxisX");
        float axisY = Animator.GetFloat("AxisY");
        axisX = Mathf.MoveTowards(axisX,0f,animParamSmooth*Time.deltaTime);
        axisY = Mathf.MoveTowards(axisY,0f,animParamSmooth*Time.deltaTime);

        Animator.SetFloat(AnimAxisX,axisX);
        Animator.SetFloat(AnimAxisY,axisY);

        // if (Input.moveInput.sqrMagnitude > 0.01f)
        // {
        //     //如果有移动输入，切换到移动状态
        //     SwitchState(EPlayerState.MoveState); 
        // }
    }
}
