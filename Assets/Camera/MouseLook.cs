using UnityEngine;

public class MouseLook : MonoBehaviour
{
    public float mouseSensitivity = 100f;
    public Transform playerBody;

    float xRotation = 0f;
    private bool wasSecondBurstLocked;

    void Start()
    {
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
        if (!handingOff || mouseY != 0f)
        {
            xRotation -= mouseY;
            xRotation = Mathf.Clamp(xRotation, -90f, 90f);

#if UNITY_EDITOR // TASK08
        Task08Trace.Log(player, "Mouse.Camera.Before", $"xRotation={xRotation:R} ");
#endif // TASK08
            transform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
#if UNITY_EDITOR // TASK08
        Task08Trace.Log(player, "Mouse.Camera.After", $"xRotation={xRotation:R} ");
#endif // TASK08
        }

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
}