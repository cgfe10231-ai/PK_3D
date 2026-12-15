using UnityEngine;

public class RunCamera : MonoBehaviour
{
    public Camera cam;

    public float currentTargetFov;

    [Header("FOV")]
    public float normalFov = 60f;
    public float dashFov = 80f;

    public float smoothSpeed = 10f;
    public float slideFov = 75f;

    private SlideCameraEffect slide;
    private WallRunCamera wall;
    private PlayerController player;

    void Awake()
    {
        currentTargetFov = normalFov;
        player = GetComponentInParent<PlayerController>();
        slide = GetComponent<SlideCameraEffect>();
        wall = GetComponent<WallRunCamera>();
    }

    // void Update()
    void LateUpdate()
    {
        SecondBurstCamera aim = player ? player.secondBurstCamera : null;
        if ((slide && slide.OwnsFov) || (wall && wall.OwnsFov) ||
            (aim && aim.OwnsFov))
            return;

        cam.fieldOfView = Mathf.Lerp(
            cam.fieldOfView,
            currentTargetFov,
            smoothSpeed * Time.deltaTime
        );
    }

    public void SetNormal()
    {
        
    if (cam == null) 
        {
            Debug.LogError("🚨 破案了！RunCamera 里面的 'cam' 变量是空的！");
            return;
        }

        currentTargetFov = normalFov;
    }

    public void SetDash()
    {
        currentTargetFov = dashFov;
    }

    public void SetSlide()
    {
        currentTargetFov = slideFov;
    }
}