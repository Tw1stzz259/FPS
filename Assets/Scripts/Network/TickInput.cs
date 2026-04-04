using UnityEngine;

[System.Serializable]
public struct TickInput
{
   public int tick;
   public Vector2 moveInput;
   public float cameraYaw;
   public bool jump;
}
