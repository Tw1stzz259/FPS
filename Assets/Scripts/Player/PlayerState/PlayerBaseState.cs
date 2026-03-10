using FSM;
using UnityEngine;

public abstract class PlayerBaseState : EntityStateBase<EPlayerState, PlayerEntity>
{
    // --- 子状态专用快捷访问 ---
    protected CharacterController Controller => Owner.Controller;
    protected Animator Animator => Owner.Animator;
    protected PlayerInputBuffer Input => Owner.InputBuffer;

    // --- 字符串哈希 (传递给动画状态机) ---
    protected static readonly int AnimAxisX = Animator.StringToHash("AxisX");
    protected static readonly int AnimAxisY = Animator.StringToHash("AxisY");

    public PlayerBaseState(PlayerEntity owner) : base(owner)
    {
    }

    public override void OnEnter(object data)
    {
        base.OnEnter(data);
    }

    public override void OnUpdate()
    {
        base.OnUpdate();
    }

    public override void OnLeave()
    {
        base.OnLeave();
    }

    // --- 状态切换辅助 ---
    protected void SwitchState(EPlayerState newState)
    {
        Owner.ChangeState(newState);
    }
}
