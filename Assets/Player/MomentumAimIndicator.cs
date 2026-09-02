using UnityEngine;

// 不允许动 只是指示线
public class MomentumAimIndicator : MonoBehaviour
{

    public Camera cam;

    public LineRenderer line;

    public float maxDistance = 30f;


    private Vector3 direction;

    public bool locked;

    public bool isAiming;



    public void LockDirection()
    {
        locked = true;
    }


    public void UnlockDirection()
    {
        locked = false;
    }



    void Awake()
    {
        // 防止忘记挂 LineRenderer
        if(line == null)
        {
            Debug.LogError(
                "MomentumAimIndicator 没有绑定 LineRenderer"
            );

            enabled = false;
            return;
        }


        line.positionCount = 2;

        line.enabled = false;
    }



    void Start()
    {
        line.enabled = false;
    }


void Update()
{

    if(!isAiming)
        return;

    if(locked)
        return;


    Ray ray =
        cam.ScreenPointToRay(
            Input.mousePosition
        );


    Vector3 target;


    if(Physics.Raycast(
        ray,
        out RaycastHit mouseHit,
        100))
    {
        target = mouseHit.point;
    }
    else
    {
        target =
            ray.origin +
            ray.direction * 100f;
    }


    Vector3 startPos =
        transform.position;


    direction =
        (target - startPos).normalized;


    // 第一段检测
    if(Physics.SphereCast(
        startPos,
        0.3f,
        direction,
        out RaycastHit hit,
        maxDistance,
        ~0,
        QueryTriggerInteraction.Ignore))
    {

        MomentumAnchor anchor =
            hit.collider.GetComponent<MomentumAnchor>();


        if(anchor != null)
        {

            // 第一段终点
            Vector3 hitPoint = hit.point;


            // 反射方向
            Vector3 reflectDir =
                Vector3.Reflect(
                    direction,
                    hit.normal
                ).normalized;


            // 第二段终点
            Vector3 secondEnd =
                hitPoint +
                reflectDir * (maxDistance * 0.5f);


            line.positionCount = 3;

            line.SetPosition(0, startPos);
            line.SetPosition(1, hitPoint);
            line.SetPosition(2, secondEnd);

            return;
        }


        // 普通墙体：只画到墙
        line.positionCount = 2;

        line.SetPosition(0, startPos);
        line.SetPosition(1, hit.point);

        return;
    }


    // 没撞到东西：普通直线
    line.positionCount = 2;

    line.SetPosition(0, startPos);

    line.SetPosition(
        1,
        startPos + direction * maxDistance
    );

}


    public void StartAim()
    {
        isAiming = true;

        locked = false;

        line.enabled = true;

        line.positionCount = 2;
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