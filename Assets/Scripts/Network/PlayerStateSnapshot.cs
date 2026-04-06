using UnityEngine;

[System.Serializable]
public struct PlayerStateSnapshot
{
    public EPlayerState state;
    public Vector3 position;
    public Vector3 momentum;
    public float verticalVelocity;
    public float rotationVelocity;
    public float axisX;
    public float axisY;
    public bool isGrounded;
    public float cameraYaw;
    public float yaw;
    public uint lastProcessedTick;

    public bool Equals(PlayerStateSnapshot other)
    {
        return position == other.position &&
           verticalVelocity == other.verticalVelocity &&
           state == other.state &&
           axisX == other.axisX &&
           axisY == other.axisY &&
           isGrounded == other.isGrounded &&
           cameraYaw == other.cameraYaw &&
           yaw == other.yaw &&
           lastProcessedTick == other.lastProcessedTick &&
           momentum == other.momentum;
    }
}

