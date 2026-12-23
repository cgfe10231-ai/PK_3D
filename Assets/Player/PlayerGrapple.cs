using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerGrapple : MonoBehaviour
{
    public Camera cam;
    public float maxDistance = 10f;
    public float pullSpeed = 3f;

    [Header("检测优化")]
    public float sphereRadius = 0.8f;
    public float aimDotThreshold = 0.85f;

    private Transform currentTarget;
    private GrapplePoint currentPoint;
    private GrapplePoint lastPoint;

    private bool isPulling;
    private float t;

    private Vector3 startPos;
    private Vector3 targetPos;

    private CharacterController controller;
    private PlayerController player;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        player = GetComponent<PlayerController>();
    }

    void Update()
    {
        DetectTarget();

        if (Input.GetKeyDown(KeyCode.F) && currentTarget != null && !isPulling)
        {
            Debug.Log("抓到目标！");
            StartPull();
        }

        if (isPulling)
        {
            t += Time.deltaTime * pullSpeed;
            float k = t * t * (3f - 2f * t);

            // 🔥 动态弧线（距离越远越高）
            float distance = Vector3.Distance(startPos, targetPos);
            float arcHeight = distance * 0.35f;

            Vector3 mid = (startPos + targetPos) / 2 + Vector3.up * arcHeight;

            Vector3 m1 = Vector3.Lerp(startPos, mid, k);
            Vector3 m2 = Vector3.Lerp(mid, targetPos, k);
            Vector3 finalPos = Vector3.Lerp(m1, m2, k);

            // 🔴 彻底接管位置
            controller.enabled = false;
            RopeRuntimeTrace.PositionWrite("PlayerGrapple.Before", transform.position);
            transform.position = finalPos;
            RopeRuntimeTrace.PositionWrite("PlayerGrapple.After", transform.position);
            controller.enabled = true;

            if (t >= 1f)
            {
                FinishPull(distance);
            }
        }
    }

    void DetectTarget()
    {
        Ray ray = new Ray(cam.transform.position, cam.transform.forward);

        if (Physics.SphereCast(ray, sphereRadius, out RaycastHit hit, maxDistance))
        {
            GrapplePoint point = hit.collider.GetComponent<GrapplePoint>();

            if (point != null)
            {
                // 🔥 视角修正（必须对准）
                Vector3 dir = (point.targetPoint.position - cam.transform.position).normalized;
                float dot = Vector3.Dot(cam.transform.forward, dir);

                if (dot < aimDotThreshold) return;

                currentPoint = point;
                currentTarget = point.targetPoint;

                if (lastPoint != point)
                {
                    if (lastPoint != null) lastPoint.Highlight(false);

                    point.Highlight(true);
                    lastPoint = point;
                }

                return;
            }
        }

        // ❌ 没检测到
        currentTarget = null;
        currentPoint = null;

        if (lastPoint != null)
        {
            lastPoint.Highlight(false);
            lastPoint = null;
        }
    }

    void StartPull()
    {
        isPulling = true;
        t = 0f;

        startPos = transform.position;
        targetPos = currentPoint.targetPoint.position;

        // 🔴 清掉旧速度（关键）
        player.motionData.momentumVelocity = Vector3.zero;
    }

    void FinishPull(float distance)
    {
        isPulling = false;

        // 🔥 距离越远 → 弹得越高
        float jumpForce = Mathf.Lerp(8f, 16f, distance / maxDistance);

        // 🔴 清水平速度，只给竖直
        player.motionData.momentumVelocity = Vector3.up * jumpForce;
    }
}