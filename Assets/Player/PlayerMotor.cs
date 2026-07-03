//  总移动  总重力  统一处理
// MoveVelocity
// GravityVelocity
// MomentumVelocity
// ExternalVelocity

// 负责：
// 最终Move

// 不负责：
// 状态判断
// 输入
// 墙跑
// 跳跃
// 绳索

using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerMotor : MonoBehaviour
{
    private PlayerController player;
    private CharacterController controller;
    private PlayerMotionData motionData;
    private Vector3 lastPosition;

    private void Awake()
    {
        player = GetComponent<PlayerController>();
        controller = GetComponent<CharacterController>();
        motionData = GetComponent<PlayerMotionData>();
    }

   void Update()
{
    HandleGravity();

    Vector3 finalVelocity =
        motionData.moveVelocity +
        motionData.gravityVelocity +
        motionData.momentumVelocity +
        motionData.externalVelocity;

        motionData.finalVelocity = finalVelocity;
        controller.Move(finalVelocity * Time.deltaTime);

    // ===== 真正移动结束以后统计 =====

    motionData.currentVelocity =
        (transform.position - lastPosition) /
        Time.deltaTime;

    motionData.currentSpeed =
        motionData.currentVelocity.magnitude;

    lastPosition = transform.position;
}

    void HandleGravity()
    {

        if (!motionData.useGravity)
        return;

        if (player.sensor.isGrounded)
        {
            if (motionData.gravityVelocity.y < 0)
            {
                motionData.gravityVelocity.y = -2f;
            }
        }
        else
        {
            motionData.gravityVelocity.y += player.gravity * Time.deltaTime;
        }


        // 🔴 加上这行，看看到底每帧加了多少重力
    // Debug.Log($"当前帧重力速度: {motionData.gravityVelocity.y}, 来源物体: {gameObject.name}");
    }
}