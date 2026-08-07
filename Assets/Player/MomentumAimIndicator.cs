using UnityEngine;

// 不允许动 只是指示线

public class MomentumAimIndicator : MonoBehaviour
{

    public Camera cam;

    public LineRenderer line;

    public float maxDistance = 30f;


    private Vector3 direction;
    public bool locked ;


    public bool isAiming;



        public void LockDirection()
    {
        locked = true;
    }


    public void UnlockDirection()
    {
        locked = false;
    }


    void Start()
    {
        line.enabled = false;
    }


    void Update()
    {

        if(!isAiming || locked)
            return;


        Ray ray =
            cam.ScreenPointToRay(
            Input.mousePosition);


        Vector3 target;


        if(Physics.Raycast(ray,out RaycastHit hit,100))
        {
            target = hit.point;
        }
        else
        {
            target =
            ray.origin +
            ray.direction * 100f;
        }



        direction =
        (target-transform.position)
        .normalized;



        line.SetPosition(
            0,
            transform.position);


        line.SetPosition(
            1,
            transform.position +
            direction *
            maxDistance);

    }



    public void StartAim()
    {
        isAiming = true;

        line.enabled = true;
    }



    public void StopAim()
    {
        isAiming = false;

        line.enabled = false;
    }



    public Vector3 GetDirection()
    {
        return direction;
    }

}