using UnityEngine;

public class GroundCheckerDebugger : MonoBehaviour
{
    private CharacterController controller;
    private float logTimer = 0f;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (controller == null)
        {
            Debug.LogError("[GroundCheckerDebugger] 找不到 CharacterController 组件！");
        }
    }

    void Update()
    {
        if (controller == null) return;

        bool currentGrounded = controller.isGrounded;
        float verticalVelocity = controller.velocity.y;

        // 🔴 改为每 0.2 秒打印一次当前状态，既能看清实时情况，又不会让控制台直接卡死
        logTimer += Time.deltaTime;
        if (logTimer >= 0.2f)
        {
            logTimer = 0f;

            if (currentGrounded)
            {
                Debug.Log($"<color=#00FF00>[地面侦探-实时]</color> 当前贴地状态: <color=#00FF00>TRUE</color> | Y轴速度: <color=#FFFF00>{verticalVelocity:F3}</color>");
            }
            else
            {
                Debug.LogWarning($"<color=#FF3333>[地面侦探-实时]</color> 当前贴地状态: <color=#FF3333>FALSE (悬空!)</color> | Y轴速度: <color=#FF3333>{verticalVelocity:F3}</color>");
            }
        }
    }
}