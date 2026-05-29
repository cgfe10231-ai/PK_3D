using UnityEngine;

public class PlayerRayDebugger : MonoBehaviour
{
    [Header("Reference")]
    public Transform viewPoint;

    [Header("Wall Detect")]
    public LayerMask wallLayer;

    public float wallDistance = 0.8f;

    [Header("Debug")]
    public bool drawDebug = true;

    public Color rightColor = Color.red;

    public Color leftColor = Color.blue;

    // ===== 检测结果 =====

    public bool hasWall;

    public Vector3 wallNormal;

    public RaycastHit currentHit;

    void Update()
    {
        DetectWall();
    }

    void DetectWall()
    {
        hasWall = false;

        wallNormal = Vector3.zero;

        Transform refTransform =
            viewPoint != null
            ? viewPoint
            : transform;

        Vector3 origin =
            refTransform.position;

        // ===== 右侧 =====

        Vector3 right =
            refTransform.right;

        if (drawDebug)
        {
            Debug.DrawRay(
                origin,
                right * wallDistance,
                rightColor);

            Debug.DrawRay(
                origin,
                -right * wallDistance,
                leftColor);
        }

        RaycastHit hit;

        // ===== 右边 =====

        if (Physics.Raycast(
            origin,
            right,
            out hit,
            wallDistance,
            wallLayer))
        {
            hasWall = true;

            wallNormal = hit.normal;

            currentHit = hit;

            Debug.Log(
                "右侧命中墙: "
                + hit.collider.name);

            return;
        }

        // ===== 左边 =====

        if (Physics.Raycast(
            origin,
            -right,
            out hit,
            wallDistance,
            wallLayer))
        {
            hasWall = true;

            wallNormal = hit.normal;

            currentHit = hit;

            Debug.Log(
                "左侧命中墙: "
                + hit.collider.name);

            return;
        }
    }

    public bool CheckWall(out Vector3 normal)
    {
        normal = wallNormal;

        return hasWall;
    }
}