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

        if(cam != null)
        {
            cam.fieldOfView =
                normalFOV;
        }
    }


    private void Update()
    {
        if(cam == null)
            return;


        float targetFOV =
            secondAimActive
            ? secondAimFOV
            : normalFOV;


        float before =
            cam.fieldOfView;


        cam.fieldOfView =
            Mathf.Lerp(
                cam.fieldOfView,
                targetFOV,
                fovSpeed *
                Time.unscaledDeltaTime
            );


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
        secondAimActive = true;


        if(overlay != null)
        {
            overlay.Show();
        }


        Debug.Log(
            "<color=#00FF66>" +
            "[SecondBurstCamera BEGIN]" +
            "</color>"
        );
    }


    public void EndSecondAim()
    {
        secondAimActive = false;


        if(overlay != null)
        {
            overlay.Hide();
        }


        Debug.Log(
            "<color=#FF8800>" +
            "[SecondBurstCamera END]" +
            "</color>"
        );
    }


    public void ResetCamera()
    {
        secondAimActive = false;


        if(overlay != null)
        {
            overlay.Hide();
        }


        if(cam != null)
        {
            cam.fieldOfView =
                normalFOV;
        }
    }
}