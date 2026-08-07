using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerColliderMotor : MonoBehaviour
{
    private CharacterController controller;
    private PlayerController player;

    [Header("高度变化速度")]
    public float heightSmooth = 12f;

    [Header("防穿地保护")]
    public float minHeightLimit = 0.4f;
    [Header("视觉网格（白色的胶囊体壳）")]
    public Transform visualTransform; // 把挂着 MeshRenderer 的那个子物体拖进来
    private float baseVisualScaleY;

    private float targetHeight;
    private float baseHeight;
    private float baseCenterY;

    // 辅助用于检测状态切换瞬间的 Debug 缓存
    private bool lastIsSliding;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        player = GetComponent<PlayerController>();

        baseHeight = controller.height;
        baseCenterY = controller.center.y;
        targetHeight = baseHeight;

        if (visualTransform != null)
        {
            baseVisualScaleY = visualTransform.localScale.y;
        }
    }

    void Update()
    {
        if (player == null || controller == null) return;


    if (Input.GetKeyDown(KeyCode.Q))
    {
        bool grounded = controller.isGrounded;
    }

        bool isSliding = player.GetCurrentState() == player.slideState;
        bool isCrouching = player.GetCurrentState() == player.crouchState;

        // 🔴 关键 Debug：捕获刚刚尝试进入滑铲（或按键触发）的瞬间
        if (isSliding && !lastIsSliding)
        {
            // 检测当前地面状态
            bool grounded = controller.isGrounded; // 或者用你的 player.sensor.IsGrounded
            float currentSpeed = player.motionData.currentSpeed;
            float verticalVel = controller.velocity.y;

            if (grounded)
            {
          
            }
            else
            {

            }
        }

        lastIsSliding = isSliding;

        // 目标高度控制
        if (isSliding || isCrouching)
        {
            targetHeight = Mathf.Max(baseHeight * 0.5f, minHeightLimit);
        }
        else
        {
            targetHeight = baseHeight;
        }

        ApplyHeight();
    }

    void ApplyHeight()
    {
        if (Mathf.Approximately(controller.height, targetHeight))
            return;

Debug.Log(
$"[ColliderMotor] BEFORE height={controller.height} center={controller.center} posY={transform.position.y}"
);

            

        float currentHeight = controller.height;

        float newHeight = Mathf.MoveTowards(
            currentHeight,
            targetHeight,
            heightSmooth * Time.deltaTime
        );


// 这一段是把碰撞体压下去的逻辑  

        float heightDelta = baseHeight - newHeight;
        float newCenterY = baseCenterY - (heightDelta * 0.5f);

        controller.height = newHeight;
        controller.center = new Vector3(
            controller.center.x,
            newCenterY,
            controller.center.z
        );

// 碰撞体压下去逻辑结束

        if (visualTransform != null)

        // // 站起来时整体往上顶，防止插进地板
        if (newHeight > currentHeight)
        {
            float upwardOffset = (newHeight - currentHeight) * 0.5f;
            transform.position += Vector3.up * upwardOffset;
        }
    
    Debug.Log(
$"HEIGHT CHANGE height:{controller.height} center:{controller.center.y} posY:{transform.position.y}"
);
    
    
    
    }
    
}