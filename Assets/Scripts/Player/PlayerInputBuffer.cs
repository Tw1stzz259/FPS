using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInputBuffer : MonoBehaviour
{
    [Header("移动缓存")]
    public Vector2 moveInput;       //移动缓存
    public Vector2 lookInput;       //旋转视角
    public bool sprintHeld;         //冲刺

    public bool firePressed;        //按下开火
    public bool fireHeld;           //持续开火
    public bool fireReleased;       //松开开火
    public bool jumpPressed;        //跳跃
    public bool isPaper;            //弦化

    public bool FixedOver = false;

    public void OnMove(InputAction.CallbackContext ctx)
    {
        moveInput = ctx.ReadValue<Vector2>(); 
    }

    public void OnLook(InputAction.CallbackContext ctx)
    {
        lookInput = ctx.ReadValue<Vector2>();
    }

    public void OnSprint(InputAction.CallbackContext ctx)
    {
        if(ctx.performed) sprintHeld = true;
        else if(ctx.canceled) sprintHeld = false;
    }

    public void OnFire(InputAction.CallbackContext ctx)
    {
        if (ctx.started)    //刚按下的那一刻
        {
            fireHeld = true;
            firePressed = true;
        }else if (ctx.canceled)
        {
            fireHeld = false;
            fireReleased = true;
        }
    }

    public void OnJump(InputAction.CallbackContext ctx)
    {
        if(ctx.performed) jumpPressed = true;
    }

    public void OnPaper(InputAction.CallbackContext ctx)
    {
        if(ctx.performed) isPaper = true;
    }
}
