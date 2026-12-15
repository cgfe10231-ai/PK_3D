using UnityEngine;

public class SlideCameraEffect : MonoBehaviour
{
    public PlayerController player;
    public Camera cam;

   [Header("Height")]

    public float crouchOffset = -0.6f;

    // 速度降到多少之前完成下沉
    [Range(0f,1f)]
    public float heightFinishPercent = 0.4f;

    public float heightSmooth = 10f;


    [Header("FOV")]

    public float normalFOV = 60;

    public float maxFOV = 85;

    // 开始拉伸
    [Range(0f,1f)]
    public float fovExpandStart = 1.0f;

    // 开始缩回
    [Range(0f,1f)]
    public float fovRecoverStart = 0.35f;

    public float fovSmooth = 10;


    [Header("Roll")]

    public float maxTilt = 8;

    public float tiltSmooth = 10;


    private float currentTilt;
    private float currentY;
    
    void Start()
    {
        if (player == null)
            player = GetComponentInParent<PlayerController>();

        if (cam == null)
            cam = GetComponent<Camera>();
    }

    private bool hadHeight;
    private bool hadTilt;

    private bool CanWrite => isActiveAndEnabled && cam && player && player.StateMachine != null;
    private bool Sliding => CanWrite && player.slideState != null &&
        ReferenceEquals(player.GetCurrentState(), player.slideState);
    public bool OwnsTilt => Sliding;
    public bool OwnsFov => Sliding;
    public bool OwnsHeight => Sliding || (CanWrite && player.crouchState != null &&
        ReferenceEquals(player.GetCurrentState(), player.crouchState));

    void OnDisable()
    {
        hadHeight = false;
        hadTilt = false;
    }

    // void Update()
    void LateUpdate()
    {
        // if (player == null || cam == null) return;
        bool height = OwnsHeight;
        bool tilt = OwnsTilt;
        if (height && !hadHeight)
            currentY = transform.localPosition.y;
        if (tilt && !hadTilt)
            currentTilt = Mathf.DeltaAngle(0f, transform.localEulerAngles.z);

        hadHeight = height;
        hadTilt = tilt;

        if (height)
            HandleHeight();
        if (tilt)
            HandleSlideFX();
    }

    void HandleHeight()

    {
        
        float targetY = 0f;

#pragma warning disable CS0252 // 可能非有意的引用比较；左侧需要强制转换
        if (player.GetCurrentState() == player.slideState)
        {
            float percent =
                player.slideState.SlidePercent;

            float heightPercent =
                Mathf.InverseLerp(
                    1f,
                    0.4f,
                    percent);

            targetY =
                Mathf.Lerp(
                    0f,
                    crouchOffset,
                    heightPercent);
        }
        else if (player.GetCurrentState() == player.crouchState)
        {
            targetY = crouchOffset;
        }
#pragma warning restore CS0252 // 可能非有意的引用比较；左侧需要强制转换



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



        float speedFactor = 0f;
        if (player.GetCurrentState() == player.slideState)
        {
            speedFactor =
                player.slideState.SlidePercent;
        }
        


        speedFactor = Mathf.Clamp01(speedFactor);

        float targetFov = normalFOV;
        float targetTilt = 0f;

        if (isSliding)
        {
          
            const float openNode = 0.85f;
            const float closeNode = 0.15f;

            float fovFactor = 0f;

            if (speedFactor > openNode)
            {
                fovFactor =
                    Mathf.InverseLerp(
                        1f,
                        openNode,
                        speedFactor);
            }
            else if (speedFactor > closeNode)
            {
                fovFactor = 1f;
            }
            else
            {
                fovFactor =
                    Mathf.InverseLerp(
                        0f,
                        closeNode,
                        speedFactor);
            }

            targetFov =
            Mathf.Lerp(
                normalFOV,
                maxFOV,
                fovFactor);

        
        }

        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFov, Time.deltaTime * fovSmooth);

        float previousTilt = currentTilt;
        currentTilt = Mathf.Lerp(currentTilt, targetTilt, Time.deltaTime * tiltSmooth);

        // transform.localRotation = Quaternion.Euler(0, 0, currentTilt);
        if (isSliding || previousTilt != 0f || currentTilt != 0f)
        {
            Vector3 angles = transform.localEulerAngles;
            angles.z = currentTilt;
            transform.localEulerAngles = angles;
        }
    }
}