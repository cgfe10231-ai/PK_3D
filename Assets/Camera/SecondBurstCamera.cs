using UnityEngine;

public class SecondBurstCamera : MonoBehaviour
{
    [Header("Camera")]
    public Camera cam;

    [Header("FOV")]
    public float normalFOV = 75f;
    public float secondAimFOV = 45f;
    public float fovSpeed = 15f;

    [Header("Overlay")]
    public SecondBurstOverlay overlay;

    private bool secondAimActive;
    private PlayerController player;
    private float? pendingFov;

    public bool OwnsFov => isActiveAndEnabled && secondAimActive && cam && player &&
        player.StateMachine?.currentState is SecondAimState;


    private void Awake()
    {
        secondAimActive = false;

        if(cam == null)
        {
            cam = Camera.main;
        }

        if(overlay == null)
        {
            overlay =
                FindObjectOfType<SecondBurstOverlay>();
        }

        if(overlay != null)
        {
            overlay.Hide();
        }

        // if(cam != null)
        // {
        //     cam.fieldOfView =
        //         normalFOV;
        // }
        if (cam)
            player = cam.GetComponentInParent<PlayerController>();
    }


    private void Update()
    {
        // if(cam == null)
        if (!OwnsFov)
            return;

        pendingFov = CalculateAimFov();
    }

    private float CalculateAimFov()
    {
        float targetFOV =
            secondAimActive
            ? secondAimFOV
            : normalFOV;

        return Mathf.Lerp(
            cam.fieldOfView,
            targetFOV,
            fovSpeed *
            Time.unscaledDeltaTime
        );
    }

    // 状态可能在本帧 Update 中切换，写入时再次确认权限。
    private void LateUpdate()
    {
        if (!OwnsFov)
            return;


        float before =
            cam.fieldOfView;


        // cam.fieldOfView =
        //     Mathf.Lerp(
        //         cam.fieldOfView,
        //         targetFOV,
        //         fovSpeed *
        //         Time.unscaledDeltaTime
        //     );
        cam.fieldOfView = pendingFov ?? CalculateAimFov();
        pendingFov = null;


        float after =
            cam.fieldOfView;


        if(Mathf.Abs(after - before) > 0.01f)
        {
            // Debug.Log(
            //     $"<color=#00FFFF>" +
            //     $"[SecondBurstCamera FOV]</color> " +
            //     $"Active={secondAimActive} " +
            //     $"Before={before:F2} " +
            //     $"After={after:F2} " +
            //     $"Target={targetFOV:F2}"
            // );
        }
    }


    public void BeginSecondAim()
    {
        // secondAimActive = true;
        secondAimActive = isActiveAndEnabled && cam && player &&
            player.StateMachine?.currentState is SecondAimState;
        pendingFov = null;


        // if(overlay != null)
        // {
        //     overlay.Show();
        // }


        Debug.Log(
            "<color=#00FF66>" +
            "[SecondBurstCamera BEGIN]" +
            "</color>"
        );
    }


    public void EndSecondAim()
    {
        secondAimActive = false;
        pendingFov = null;


        // if(overlay != null)
        // {
        //     overlay.Hide();
        // }


        Debug.Log(
            "<color=#FF8800>" +
            "[SecondBurstCamera END]" +
            "</color>"
        );
    }


    private void OnDisable()
    {
        ResetCamera();
    }

    public void ResetCamera()
    {
        secondAimActive = false;
        pendingFov = null;


        // if(overlay != null)
        // {
        //     overlay.Hide();
        // }


        // if(cam != null)
        // {
        //     cam.fieldOfView =
        //         normalFOV;
        // }
    }
}