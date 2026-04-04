using UnityEngine;

public class PlayerPaperState : PlayerBaseState
{
    private bool isPaper = false;
    private float targetX = 1.0f;

    public PlayerPaperState(PlayerEntity owner) : base(owner)
    {
    }

    public override void OnUpdate()
    {
         if (!Owner.networkPlayer.isServer) return;

        base.OnUpdate();

        
        if (Owner.InputBuffer.isPaper)
        {
            isPaper = !Owner.InputBuffer.isPaper;
            targetX = isPaper ? 0.1f : 1.0f; // 变纸片就缩到 0.1
        }

        // 丝滑缩放过程
        float currentX = Mathf.Lerp(Owner.visualContainer.localScale.x, targetX, Time.deltaTime * 10f);
        Owner.visualContainer.localScale = new Vector3(currentX, 1, 1);
    }

}
