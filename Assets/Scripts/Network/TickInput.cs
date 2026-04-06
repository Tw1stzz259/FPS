using UnityEngine;

[System.Serializable]
public struct TickInput
{
   public uint tick;
   public Vector2 moveInput;
   public float cameraYaw;
   public bool jump;
}
