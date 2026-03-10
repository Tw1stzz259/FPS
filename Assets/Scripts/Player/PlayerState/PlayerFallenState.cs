using UnityEngine;

public class PlayerFallenState : PlayerBaseState
{
    [Header("Ground Check")]
    public float groundCheckOffset = -0.2f; // 从脚底稍微往上一点开始
    public float groundCheckRadius = 0.5f;  // 球体半径
    public LayerMask groundLayer;

    public PlayerFallenState(PlayerEntity owner) : base(owner)
    {
    }

    public override void OnEnter(object data)
    {
        Debug.Log("Enter Fallen State");
        base.OnEnter(data);
    }

    public override void OnUpdate()
    {
        base.OnUpdate();

        //继续下落
        if(Owner.VerticalVelocity > Owner.TerminalVelocity)
        {
            Owner.VerticalVelocity += Owner.Gravity * Time.deltaTime;
        }

        Vector3 finalVelocity = Owner.Momentum + new Vector3(0,Owner.VerticalVelocity,0);

        Controller.Move(finalVelocity * Time.deltaTime);


        if (Controller.isGrounded || CheckIsGrounded())
        {
            Owner.VerticalVelocity = -2f;

            SwitchState(EPlayerState.LandState);
        }
    }

    bool CheckIsGrounded() 
    {
    // 计算检测球体的起点
    Vector3 sphereOrigin = Owner.transform.position + Vector3.up * groundCheckRadius + Vector3.up * groundCheckOffset;
    
    // 向下投射一小段距离（比如 0.1 米）
    return Physics.SphereCast(sphereOrigin, groundCheckRadius, Vector3.down, out _, 0.1f, groundLayer);
    }

}
