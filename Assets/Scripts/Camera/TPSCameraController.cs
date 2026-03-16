using UnityEngine;
using Unity.Cinemachine;
using Network.Player;
/// <summary>
/// 第三人称相机控制器。
/// 挂载在 Cinemachine 虚拟相机所在的物体上。
/// 自动寻找带 "Player" 标签的玩家，找到玩家下面的 CameraRoot，
/// 并将其设置为 Cinemachine 的 Tracking Target。
/// 同时负责处理鼠标输入控制 CameraRoot 的旋转。
/// </summary>
public class TPSCameraController : MonoBehaviour
{
    [Header("鼠标设置")]
    public float mouseSensitivity = 0.5f;
    
    [Header("视角限制")]
    public float minPitch = -45f;  // 最大仰角
    public float maxPitch = 60f;   // 最大俯角

    [Header("跟随偏移")]
    public Vector3 followOffset = new Vector3(0f, 1.5f, 0f); // CameraRoot 相对于玩家根节点的高度偏移

    public Transform _player;        // 跟随的目标玩家
    public Transform _cameraRoot;    // 玩家下面的 CameraRoot (Cinemachine 的 Tracking Target)
    public PlayerInputBuffer _input; // 玩家的输入缓冲
    private CinemachineCamera _cinemachineCamera; // Cinemachine 3.x 组件

    private float _cameraPitch;       // 上下旋转 (X轴)
    private float _cameraYaw;         // 左右旋转 (Y轴)

    public NetworkPlayer networkPlayer;

    void Start()
    {
        // 获取同物体上的 Cinemachine 组件
        // _cinemachineCamera = GetComponent<CinemachineCamera>();
        networkPlayer = GetComponent<NetworkPlayer>();
        // FindAndBindPlayer();
    }

    //  void Update()
    // {
    // // 还没找到玩家就持续寻找
    // if (_player == null)
    // {
    //     FindAndBindPlayer();
    //     return; // 这一帧先不做别的
    // }
    // }

    /// <summary>
    /// 自动查找场景中带 "Player" 标签的玩家，
    /// 找到其下面名为 "CameraRoot" 的子物体，
    /// 并绑定为 Cinemachine 的 Tracking Target。
    /// </summary>
    // public void FindAndBindPlayer()
    // {
    //     // 1. 通过 Tag 找到玩家
    //     GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
    //     if (playerObj == null)
    //     {
    //         Debug.LogWarning("[TPSCamera] 未找到带 'Player' 标签的物体！");
    //         return;
    //     }

    //     _player = playerObj.transform;
    //     _input = playerObj.GetComponent<PlayerInputBuffer>();

    //     // 2. 在玩家的子层级中找到 CameraRoot
    //     _cameraRoot = _player.Find("CameraRoot");
    //     if (_cameraRoot == null)
    //     {
    //         // 如果玩家下面没有名为 CameraRoot 的子物体，就自动创建一个
    //         GameObject camRootObj = new GameObject("CameraRoot");
    //         camRootObj.transform.SetParent(_player);
    //         camRootObj.transform.localPosition = followOffset;
    //         _cameraRoot = camRootObj.transform;
    //         Debug.Log("[TPSCamera] 玩家下未找到 CameraRoot，已自动创建。");
    //     }

    //     // 3. 将 CameraRoot 绑定为 Cinemachine 的 Tracking Target
    //     if (_cinemachineCamera != null)
    //     {
    //         _cinemachineCamera.Target.TrackingTarget = _cameraRoot;
    //         Debug.Log($"[TPSCamera] 已将 CameraRoot 绑定为 Cinemachine Tracking Target");
    //     }

    //     Debug.Log($"[TPSCamera] 已找到并绑定玩家: {playerObj.name}");
    // }

    void LateUpdate()
    {
        if(!networkPlayer.isLocalPlayer) return; // 只有本地玩家的相机才执行后续逻辑
        if (_cameraRoot == null || _input == null) return;

        // 1. 获取鼠标输入
        Vector2 look = _input.lookInput * mouseSensitivity;

        // 2. 累加旋转角度
        _cameraYaw += look.x;
        _cameraPitch -= look.y;

        // 3. 限制上下看的角度
        _cameraPitch = Mathf.Clamp(_cameraPitch, minPitch, maxPitch);

        // 4. 将计算好的角度赋给 CameraRoot（Cinemachine 会自动跟踪它的旋转）
        _cameraRoot.rotation = Quaternion.Euler(_cameraPitch, _cameraYaw, 0f);

        // 5. CameraRoot 跟随玩家位置
        _cameraRoot.position = _player.position + followOffset;
    }
}
