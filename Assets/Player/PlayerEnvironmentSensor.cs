using UnityEngine;
// 环境检测 检测层

[RequireComponent(typeof(PlayerController))]
public class PlayerEnvironmentSensor : MonoBehaviour
{
    private PlayerController player;
    private CharacterController controller;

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
    }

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

    void CheckWall()
    {
        // 留空待扩展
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

        Debug.Log($@"
        Before

        Position = {transform.position.y}

        Height = {controller.height}

        Center = {controller.center.y}

        Bottom =
        {transform.position.y + controller.center.y - controller.height * 0.5f}");


        Debug.Log($@"
        After

        Position = {transform.position.y}

        Height = {controller.height}

        Center = {controller.center.y}

        Bottom =
        {transform.position.y + controller.center.y - controller.height * 0.5f}");

    }

   
    public bool CanStand(float baseHeight, LayerMask groundMask)
    {
        float radius = controller.radius;
        // 严格使用角色基础站立高度进行检测
        float targetHeight = baseHeight; 
 
        // 胶囊体底部球心（基于脚底世界坐标向上提一个半径）
        Vector3 bottom = transform.position + Vector3.up * radius;
        // 胶囊体顶部球心
        Vector3 top = bottom + Vector3.up * (targetHeight - radius * 2f);

        // 仅在头顶圆柱体空间内做圆柱胶囊体检测，排查站立卡死或穿透隐患
        return !Physics.CheckCapsule(bottom, top, radius, groundMask);
    }

    public float BottomY
    {
        get
        {
            return transform.position.y
                + controller.center.y
                - controller.height * 0.5f;
        }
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