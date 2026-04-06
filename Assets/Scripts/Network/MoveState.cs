using UnityEngine;

[System.Serializable]
public struct MoveState
{
    public Vector3 position;
    public float verticalVelocity;
    public float rotationVelocity;
    public Vector3 momentum; //空中水平惯性
    public EPlayerState fsmState;   //当前FSM状态类型
    public bool isGrounded;
    public bool isAir;
    public float yaw;

    //服务器回传时附带的tick编号
    public uint lastProcessedTick;
}
