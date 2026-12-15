using UnityEngine;
// 环境检测 检测层

[RequireComponent(typeof(PlayerController))]
public class PlayerEnvironmentSensor : MonoBehaviour
{
    private PlayerController player;
    private CharacterController controller;
    private bool hasStableStandFoot;
    private float stableStandFootY;
    public bool isHeadBlocked;

    [Header("Ground Check")]
    public Transform groundCheck;
    public float groundDistance = 0.1f;
    public LayerMask groundMask;

    [Header("Ground & Slope")]
    public bool isGrounded;
    public bool isOnSlope;
    public float slopeAngle;

    [Header("Wall")]
    public Vector3 wallNormal;

    void Awake()
    {
        player = GetComponent<PlayerController>();
        controller = GetComponent<CharacterController>();
    }

    void Update()
    {      
        CheckGround();
        CheckSlope();
        CheckWall();
        CheckHeadSpace();
    }


// 存疑？
    void CheckGround()
    {
        isGrounded = Physics.CheckSphere(groundCheck.position, groundDistance, groundMask);
    }

    void CheckSlope()
    {
        RaycastHit hit;
        if (Physics.Raycast(transform.position, Vector3.down, out hit, 1.5f))
        {
            slopeAngle = Vector3.Angle(hit.normal, Vector3.up);
            isOnSlope = slopeAngle > 5f;
        }
        else
        {
            isOnSlope = false;
        }
    }


    public void CheckHeadSpace()
{
    float radius = controller.radius;

    Vector3 bottom =
        transform.position +
        controller.center -
        Vector3.up * (controller.height * 0.5f)
        + Vector3.up * radius;


    Vector3 top =
        bottom +
        Vector3.up *
        (player.baseHeight - radius * 2f);


    isHeadBlocked =
        Physics.CheckCapsule(
            bottom,
            top,
            radius,
            groundMask
        );


}

    void CheckWall()
    {
        // 留空待扩展
    }

    public bool CanSlide()
    {
        return isGrounded;
    }

     public bool CheckWallBelow()
    {

        RaycastHit hit;

        Vector3 origin = transform.position + Vector3.up * 0.2f;

        // 👉 向玩家“贴墙方向”检测
        if (Physics.Raycast(origin, -wallNormal, out hit, 1.2f, player.wallConfig.wallLayer))
        {
            return true;
        }

        return false;
    }

 
    public void RecomputeHeight(float newHeight, float baseHeight, float baseCenterY)
    {

    }

   public bool CanStand(string source = "Unknown")
{
    float radius = controller.radius;
    float standHeight = player.baseHeight;

    // Original raw foot calculation is kept in CanStand_UnstableOriginal below.
    // This version guards against the frame where transform.position.y drops
    // underground before CharacterController.Move() corrects it.
    Vector3 rawFoot =
        transform.position +
        Vector3.down *
        (controller.height * 0.5f - controller.center.y);

    bool footDropped = hasStableStandFoot && rawFoot.y < stableStandFootY - 0.25f;

    Vector3 foot = rawFoot;
    if (footDropped)
    {
        foot.y = stableStandFootY;
    }

    Vector3 bottom =
        foot +
        Vector3.up * radius;

    Vector3 top =
        bottom +
        Vector3.up *
        (standHeight - radius * 2f);

    bool blocked =
        Physics.CheckCapsule(
            bottom,
            top,
            radius,
            groundMask
        );

    if (!footDropped && (blocked || isGrounded))
    {
        stableStandFootY = rawFoot.y;
        hasStableStandFoot = true;
    }

    // string statusColor = blocked ? "#FF3333" : "#33FF77";
    // string dropColor = footDropped ? "#FFAA00" : "#66CCFF";
    // string groundMaskStatus = blocked
    //     ? "<color=#FF3333>[HIT / 命中 GroundMask] 有障碍物阻挡</color>"
    //     : "<color=#33FF77>[MISS / 未命中 GroundMask] 空间干净</color>";

    // Debug.Log(
    //     $"<color={statusColor}><b>[CanStand]</b></color> Time={Time.time:F2} Source=<color=#FFFF00>{source}</color> Result=<color={statusColor}><b>{!blocked}</b></color> Blocked={blocked}\n" +
    //     $"-> <color={dropColor}>FootDropFix={footDropped}</color> RawFootY={rawFoot.y:F3} UsedFootY={foot.y:F3} StableFootY={(hasStableStandFoot ? stableStandFootY.ToString("F3") : "NONE")}\n" +
    //     $"-> GroundMask State: {groundMaskStatus}\n" +
    //     $"-> Pos: <color=#66CCFF>{transform.position}</color>\n" +
    //     $"-> Controller: height={controller.height}, center={controller.center}, radius={radius}\n" +
    //     $"-> Player: standHeight={standHeight}\n" +
    //     $"-> Calculated: rawFoot={rawFoot}, usedFoot={foot}, bottom={bottom}, top={top}");

    return !blocked;
}

   private bool CanStand_UnstableOriginal(string source = "Unknown")
{
    float radius = controller.radius;

    float standHeight = player.baseHeight;


    Vector3 foot =
        transform.position +
        Vector3.down * 
        (controller.height * 0.5f - controller.center.y);


    Vector3 bottom =
        foot +
        Vector3.up * radius;


    Vector3 top =
        bottom +
        Vector3.up *
        (standHeight - radius * 2f);


    bool blocked =
        Physics.CheckCapsule(
            bottom,
            top,
            radius,
            groundMask
        );


    Debug.Log(
    $"CanStand={!blocked} Blocked={blocked} Source={source}"
    );

// 【新增】单独提取并明确 GroundMask 的命中状态描述
    string groundMaskStatus = blocked 
        ? "<color=#FF5555>【HIT / 已命中 GroundMask】(有障碍物阻挡)</color>" 
        : "<color=#55FF55>【MISS / 未命中 GroundMask】(空间干净)</color>";

    string statusColor = blocked ? "#FF5555" : "#55FF55";
    // 【新增】高频详细日志，建议在 Inspector 观察或配合条件断点
    // 如果只需要看跳变瞬间，可以加上条件判断，例如只在 blocked 从 true 变成 false 时打印
    Debug.Log(
        $"[CanStand Debug] Time: {Time.time:F2} | Source={source} | CanStand=<color={statusColor}>{!blocked}</color>\n" +
        $"-> GroundMask State: {groundMaskStatus} \n" +
        $"-> Pos: {transform.position} \n" +
        $"-> Controller: height={controller.height}, center={controller.center}, radius={radius} \n" +
        $"-> Player: standHeight={standHeight} \n" +
        $"-> Calculated: foot={foot}, bottom={bottom}, top={top}");


    return !blocked;
}




    public bool CheckHeadHit(
        out RaycastHit hit,
        float distance = 0.25f)
    {
        // 角色头顶附近
        Vector3 origin =
            transform.position +
            Vector3.up * (controller.height * 0.5f - 0.05f);

        // 调试红线
        Debug.DrawRay(
            origin,
            Vector3.up * distance,
            Color.red);

        return Physics.Raycast(
            origin,
            Vector3.up,
            out hit,
            distance,
            player.wallConfig.wallLayer);
    }

    // public float BottomY
    // {
    //     get
    //     {
    //         return transform.position.y
    //             + controller.center.y
    //             - controller.height * 0.5f;
    //     }
    // }

    // 最近一次 Move 的下方碰撞才表示接触。近地探测与预测都不改变该结果。
    public bool HasBurstGroundContact =>
        controller.enabled && (controller.collisionFlags & CollisionFlags.Below) != 0;

    private float BurstWorldRadius
    {
        get
        {
            Vector3 scale = controller.transform.lossyScale;
            return controller.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
        }
    }

    public Vector3 GetBurstFoot()
    {
        Transform body = controller.transform;
        float halfHeight = Mathf.Max(BurstWorldRadius,
            0.5f * controller.height * Mathf.Abs(body.lossyScale.y));
        return body.TransformPoint(controller.center) - Vector3.up * halfHeight;
    }

    private bool IsBurstGround(RaycastHit hit)
    {
        return hit.collider != null && !hit.collider.transform.IsChildOf(transform) &&
            hit.normal.y > 0f && hit.normal.y >= Mathf.Cos(controller.slopeLimit * Mathf.Deg2Rad);
    }

    // 在指定水平位置垂直下探脚底半球。抬高起点避免 skinWidth 内的初始重叠，
    // 从结果扣除抬高量，不把皮肤宽度当成输入缓冲或实际接触。
    public float GetBurstGroundGap(Vector3 horizontalOffset)
    {
        horizontalOffset.y = 0f;
        float radius = BurstWorldRadius;
        float lift = radius + controller.skinWidth;
        Vector3 origin = GetBurstFoot() + horizontalOffset + Vector3.up * (radius + lift);
        float gap = float.PositiveInfinity;
        foreach (RaycastHit hit in Physics.SphereCastAll(origin, radius, Vector3.down,
            Mathf.Infinity, groundMask, QueryTriggerInteraction.Ignore))
        {
            if (hit.distance > 0f && IsBurstGround(hit))
                gap = Mathf.Min(gap, hit.distance - lift);
        }
        return gap;
    }

    // 只查询本次位移经过的空间，避免把起点平台无限延伸到边缘之外。
    public bool CrossesBurstGround(Vector3 step, float epsilon)
    {
        float distance = step.magnitude;
        if (distance <= 0f)
            return false;

        float radius = BurstWorldRadius;
        Vector3 origin = GetBurstFoot() + Vector3.up * (radius - epsilon);
        foreach (RaycastHit hit in Physics.SphereCastAll(origin, radius, step / distance,
            distance, groundMask, QueryTriggerInteraction.Ignore))
        {
            // 初始重叠时扫掠法线可能是反向运动方向，起点由垂直探测单独处理。
            if (hit.distance > 0f && IsBurstGround(hit))
                return true;
        }
        return false;
    }

    void OnDrawGizmos()
    {
        Gizmos.color = Color.red;

        if (player != null && groundCheck != null)
        {
            Gizmos.DrawWireSphere(
                groundCheck.position,
                groundDistance
            );
        }
    }
}
