using UnityEngine;

public class MouseLook : MonoBehaviour
{
    public float mouseSensitivity = 100f;
    public Transform playerBody;

    float xRotation = 0f;
    private bool wasSecondBurstLocked;
    private WallRunCamera wall;
    private SlideCameraEffect slide;
    private bool hadWall;
    private bool hadSlide;
    private bool restoringHeight;
    private float recoveryTilt;
    private float recoverySpeed;
    private float pendingMouseY;
    private bool applyPitch;

    void Start()
    {
        wall = GetComponent<WallRunCamera>();
        slide = GetComponent<SlideCameraEffect>();
        Cursor.lockState = CursorLockMode.Locked;
    }

    void Update()
    {
        PlayerController player = playerBody.GetComponent<PlayerController>();
        SecondBurstBodyTurn bodyTurn = playerBody.GetComponent<SecondBurstBodyTurn>();
        bool secondBurstLocked =
            player != null
            && player.StateMachine != null
            && player.StateMachine.currentState is SecondBurstState
            && bodyTurn != null
            && bodyTurn.isActiveAndEnabled
            && bodyTurn.IsOwningYaw;

        bool handingOff = wasSecondBurstLocked && !secondBurstLocked;
#if UNITY_EDITOR // TASK08
        Task08Trace.Mouse(player, bodyTurn, secondBurstLocked, handingOff, xRotation, mouseSensitivity);
#endif // TASK08
        wasSecondBurstLocked = secondBurstLocked;
        applyPitch = false;
        if (secondBurstLocked)
            return;

        if (handingOff)
            xRotation = Mathf.DeltaAngle(0f, transform.localEulerAngles.x);

#if UNITY_EDITOR // TASK08
        Task08Trace.Log(player, "Mouse.AfterSync", $"xRotation={xRotation:R} ");
#endif // TASK08
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity * Time.deltaTime;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity * Time.deltaTime;

#if UNITY_EDITOR // TASK08
        Task08Trace.Log(player, "Mouse.Scaled", $"xRotation={xRotation:R} mouseX={mouseX:R} mouseY={mouseY:R} writeH={!handingOff || mouseX != 0f} writeV={!handingOff || mouseY != 0f}");
#endif // TASK08
        // if (!handingOff || mouseY != 0f)
        // 在状态更新结束后，按最终权限应用本帧的俯仰输入。
        pendingMouseY = mouseY;
        applyPitch = !handingOff || mouseY != 0f;

        // SecondBurstBodyTurn bodyTurn = playerBody.GetComponent<SecondBurstBodyTurn>();
        // if (!bodyTurn || !bodyTurn.IsOwningYaw)
        if (!handingOff || mouseX != 0f)
        {
#if UNITY_EDITOR // TASK08
        Task08Trace.Log(player, "Mouse.Body.Before", $"xRotation={xRotation:R} ");
#endif // TASK08
            playerBody.Rotate(Vector3.up * mouseX);
#if UNITY_EDITOR // TASK08
        Task08Trace.Log(player, "Mouse.Body.After", $"xRotation={xRotation:R} ");
#endif // TASK08
        }
    }

    void LateUpdate()
    {
        RestoreHeight();
        if (wasSecondBurstLocked)
            return;

        bool wallOwns = wall && wall.OwnsRotation;
        bool slideOwns = slide && slide.OwnsTilt;
        SyncRotationOwnership(wallOwns, slideOwns);

        if (!applyPitch)
            return;

#if UNITY_EDITOR // TASK08
        PlayerController player = playerBody.GetComponent<PlayerController>();
#endif // TASK08
        float mouseY = pendingMouseY;
        xRotation -= mouseY;
        xRotation = Mathf.Clamp(xRotation, -90f, 90f);

#if UNITY_EDITOR // TASK08
        Task08Trace.Log(player, "Mouse.Camera.Before", $"xRotation={xRotation:R} ");
#endif // TASK08
        if (wallOwns)
            wall.ApplyLookPitch(xRotation);
        else
            ApplyDefaultRotation(slideOwns);
#if UNITY_EDITOR // TASK08
        Task08Trace.Log(player, "Mouse.Camera.After", $"xRotation={xRotation:R} ");
#endif // TASK08
    }

    private void SyncRotationOwnership(bool wallOwns, bool slideOwns)
    {
        if (wallOwns && !hadWall)
            xRotation = Mathf.DeltaAngle(0f, transform.localEulerAngles.x);

        if ((hadWall && !wallOwns) || (hadSlide && !slideOwns))
        {
            Vector3 angles = transform.localEulerAngles;
            xRotation = Mathf.DeltaAngle(0f, angles.x);
            recoveryTilt = Mathf.DeltaAngle(0f, angles.z);
        }

        if (wallOwns)
            recoverySpeed = wall.tiltSpeed;
        else if (slideOwns)
            recoverySpeed = slide.tiltSmooth;

        if (wallOwns || slideOwns)
            recoveryTilt = 0f;
        hadWall = wallOwns;
        hadSlide = slideOwns;
    }

    private void ApplyDefaultRotation(bool slideOwns)
    {
        // transform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
        float roll = slideOwns ? transform.localEulerAngles.z : RestoreTilt();
        transform.localRotation = Quaternion.Euler(xRotation, 0f, roll);
    }

    private float RestoreTilt()
    {
        recoveryTilt = Mathf.Lerp(recoveryTilt, 0f, recoverySpeed * Time.deltaTime);
        return recoveryTilt;
    }

    private void RestoreHeight()
    {
        if (slide && slide.OwnsHeight)
        {
            restoringHeight = true;
            return;
        }
        if (!restoringHeight || !slide)
            return;

        Vector3 pos = transform.localPosition;
        pos.y = Mathf.MoveTowards(pos.y, 0f, slide.heightSmooth * Time.deltaTime);
        transform.localPosition = pos;
        restoringHeight = pos.y != 0f;
    }
}