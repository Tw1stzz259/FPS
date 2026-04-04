using UnityEngine;

[System.Serializable]
public struct PlayerStateSnapshot
{
    public Vector3 position;
    public float verticalVelocity;
    public EPlayerState state;
    public float axisX;
    public float axisY;
    public bool isGrounded;
    public float cameraYaw;

    public bool Equals(PlayerStateSnapshot other)
    {
        return position == other.position &&
           verticalVelocity == other.verticalVelocity &&
           state == other.state &&
           axisX == other.axisX &&
           axisY == other.axisY &&
           isGrounded == other.isGrounded &&
           cameraYaw == other.cameraYaw;
    }
}

