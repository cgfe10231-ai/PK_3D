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

    void Update()
    {
        cam.fieldOfView = Mathf.Lerp(
            cam.fieldOfView,
            currentTargetFov,
            smoothSpeed * Time.deltaTime
        );
    }

    public void SetNormal()
    {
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