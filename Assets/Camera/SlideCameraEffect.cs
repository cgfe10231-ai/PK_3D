using UnityEngine;

public class SlideCameraEffect : MonoBehaviour
{
    public PlayerController player;
    public Camera cam;

    [Header("高度（蹲）")]
    public float crouchOffset = -0.6f;
    public float heightSmooth = 8f;

    private float currentY;

    [Header("滑铲效果")]
    public float maxFOV = 85f;
    public float normalFOV = 60f;
    public float fovSmooth = 10f;

    public float maxTilt = 10f;
    public float tiltSmooth = 8f;

    private float currentTilt;

    void Start()
    {
        if (player == null)
            player = GetComponentInParent<PlayerController>();

        if (cam == null)
            cam = GetComponent<Camera>();
    }

    void Update()
    {
        if (player == null || cam == null) return;

        HandleHeight();
        HandleSlideFX();
    }

    void HandleHeight()

    {
        bool isLower =
            player.GetCurrentState() == player.crouchState ||
            player.GetCurrentState() == player.slideState;

        float targetY = isLower ? crouchOffset : 0f;

        currentY =
        Mathf.MoveTowards(
            currentY,
            targetY,
            heightSmooth * Time.deltaTime);

        Vector3 pos = transform.localPosition;
        pos.y = currentY;
        transform.localPosition = pos;
    }

    void HandleSlideFX()
    {
        bool isSliding = player.GetCurrentState() == player.slideState;

       float speedFactor =
    player.motionData.currentSpeed /
    player.moveConfig.maxSlideSpeed;
    
        speedFactor = Mathf.Clamp01(speedFactor);

        float targetFov = normalFOV;
        float targetTilt = 0f;

        if (isSliding)
        {
            float boost = Mathf.Pow(speedFactor, 1.5f);

            targetFov = Mathf.Lerp(normalFOV, maxFOV, boost);
            targetTilt = Mathf.Lerp(0f, maxTilt, boost);

            // ✅ 速度抖动
            float shake = Mathf.Sin(Time.time * 20f) * 0.05f * boost;

            // transform.localPosition += new Vector3(0, shake, 0);
        }

        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFov, Time.deltaTime * fovSmooth);

        currentTilt = Mathf.Lerp(currentTilt, targetTilt, Time.deltaTime * tiltSmooth);

        transform.localRotation = Quaternion.Euler(0, 0, currentTilt);
    }
}