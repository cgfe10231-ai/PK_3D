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
    private Rigidbody rb;
    private Vector3 lastPosition;


    [Header("Momentum")]
    public float momentumDecay = 30f;
    public float momentumStop = 0.05f;


    private void Awake()
    {
        player = GetComponent<PlayerController>();
        controller = GetComponent<CharacterController>();
        motionData = GetComponent<PlayerMotionData>();
        rb = GetComponent<Rigidbody>();

        if (rb != null && (!rb.isKinematic || rb.useGravity))
        {
            rb.isKinematic = true;
            rb.useGravity = false;

            Debug.LogWarning(
                "<color=#FFAA00><b>[PlayerMotor]</b></color> Disabled Rigidbody physics on Player because CharacterController owns movement."
            );
        }
    }

    void Update()
    {
        HandleGravity();

        HandleMomentum();

        Vector3 finalVelocity =
            motionData.moveVelocity +
            motionData.gravityVelocity +
            motionData.momentumVelocity +
            motionData.externalVelocity;

        // motionData.finalVelocity = finalVelocity;

        // controller.Move(finalVelocity * Time.deltaTime);

        // motionData.currentVelocity =
        //     (transform.position - lastPosition) /
        //     Time.deltaTime;



        motionData.finalVelocity = finalVelocity;


Vector3 before = transform.position;



// Original gray log:
// Debug.Log(
// $"gravity:{motionData.gravityVelocity.y} " +
// $"momentum:{motionData.momentumVelocity.y} " +
// $"external:{motionData.externalVelocity.y}"
// );
Debug.Log(
    $"<color=#88DDFF>[Motor Velocity]</color> gravity=<color=#FFFF00>{motionData.gravityVelocity.y:F3}</color> " +
    $"momentumY=<color=#FFFF00>{motionData.momentumVelocity.y:F3}</color> " +
    $"externalY=<color=#FFFF00>{motionData.externalVelocity.y:F3}</color> " +
    $"posYBeforeMove=<color=#66CCFF>{before.y:F3}</color>"
);



controller.Move(finalVelocity * Time.deltaTime);

Vector3 after = transform.position;


if(Mathf.Abs(after.y - before.y) > 0.01f)
{
    string moveColor = after.y > before.y ? "#FFAA00" : "#FF3333";

    // Original gray log:
    // Debug.Log(
    //     $"[Motor Move Y Change] {before.y} -> {after.y} \n" +
    //     $"finalVelocity={finalVelocity}"
    // );
    Debug.Log(
        $"<color={moveColor}><b>[Motor Move Y Change]</b></color> beforeY=<color=#FFAA00>{before.y:F3}</color> -> afterY=<color=#33FF77>{after.y:F3}</color>\n" +
        $"finalVelocity=<color=#FFFF00>{finalVelocity}</color>"
    );
}


motionData.currentVelocity =
    (transform.position - lastPosition) /
    Time.deltaTime;

// ===== 原来的速度计算 =====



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
            motionData.gravityVelocity.y += player.moveConfig.gravity * Time.deltaTime;
        }

    }

    void HandleMomentum()
    {

// 防PlayerMotor 把 Slide 自己的速度吃掉了
 if (player.GetCurrentState() is SlideState)
        return;

        motionData.momentumVelocity =
            Vector3.MoveTowards(
                motionData.momentumVelocity,
                Vector3.zero,
                momentumDecay * Time.deltaTime);

        if (motionData.momentumVelocity.sqrMagnitude <
            momentumStop * momentumStop)
        {
            motionData.momentumVelocity = Vector3.zero;
        }
    }

}
