using UnityEngine;

public class WallRunCamera : MonoBehaviour
{
    public Camera cam;

    [Header("FOV")]
    public float normalFOV = 60f;
    public float wallRunFOV = 75f;
    public float fovSpeed = 10f;

    [Header("Tilt")]
    public float tiltAngle = 12f;
    public float tiltSpeed = 8f;

    [Header("Debug Settings")]
    public bool showDebugGUI = true; // 是否在屏幕左上角显示调试信息

    private float currentTilt;
    private bool isWallRunning;
    private Vector3 wallNormal;

    private PlayerController player;
    private float lookYaw;
    private float lookPitch;

    public bool OwnsRotation => isActiveAndEnabled && isWallRunning && cam && player &&
        player.StateMachine?.currentState is WallRunState;
    public bool OwnsFov => OwnsRotation;

    void Awake()
    {
        player = GetComponentInParent<PlayerController>();
    }

    void OnDisable()
    {
        SetWallRun(false, Vector3.zero);
    }

    // ===== 外部调用 =====
    public void SetWallRun(bool active, Vector3 normal)
    {
        // Debug.Log("Camera收到调用: " + active);
        // isWallRunning = active;
        // wallNormal = normal;
        bool wasOwner = OwnsRotation;
        isWallRunning = active && isActiveAndEnabled && cam && player &&
            player.StateMachine?.currentState is WallRunState;
        wallNormal = isWallRunning ? normal : Vector3.zero;
        if (OwnsRotation && !wasOwner)
        {
            Vector3 angles = cam.transform.localEulerAngles;
            lookPitch = Mathf.DeltaAngle(0f, angles.x);
            lookYaw = angles.y;
            currentTilt = Mathf.DeltaAngle(0f, angles.z);
        }
    }

    // void Update()
    void LateUpdate()
    {
        if (OwnsFov)
            UpdateFOV();
    }

    public void ApplyLookPitch(float pitch)
    {
        if (!OwnsRotation)
            return;

        lookPitch = pitch;
        UpdateTilt();
    }

    void UpdateFOV()
    {
        float target = isWallRunning ? wallRunFOV : normalFOV;

        cam.fieldOfView = Mathf.Lerp(
            cam.fieldOfView,
            target,
            fovSpeed * Time.deltaTime
        );
    }

    void UpdateTilt()
    {
        float targetTilt = 0f;

        if (isWallRunning)
        {
            float side = Vector3.Dot(transform.right, wallNormal);

            if (side > 0)
                targetTilt = -tiltAngle;
            else
                targetTilt = tiltAngle;
        }

        currentTilt = Mathf.Lerp(currentTilt, targetTilt, tiltSpeed * Time.deltaTime);

        cam.transform.localRotation = Quaternion.Euler(
            // cam.transform.localEulerAngles.x,
            // cam.transform.localEulerAngles.y,
            lookPitch,
            lookYaw,
            currentTilt
        );
    }

    // ===== 调试显示 =====
    private void OnGUI()
    {
        if (!showDebugGUI) return;

        // 设置简单的样式
        GUIStyle style = new GUIStyle();
        style.fontSize = 20;
        style.normal.textColor = isWallRunning ? Color.green : Color.white;

        // 显示状态
        string status = $"WallRunning: {isWallRunning}\n" +
                        $"Current FOV: {cam.fieldOfView:F2}\n" +
                        $"Current Tilt: {currentTilt:F2}";

        GUI.Label(new Rect(20, 20, 300, 100), status, style);
    }
}