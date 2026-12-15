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

        GravityProfile gravityProfile = GetGravityProfile();

        HandleGravity(gravityProfile);

        HandleMomentum();

        Vector3 finalVelocity =
            motionData.moveVelocity +
            motionData.gravityVelocity +
            motionData.momentumVelocity +
            motionData.externalVelocity;
            
            motionData.finalVelocity = finalVelocity;


            Vector3 before = transform.position;

            controller.Move(finalVelocity * Time.deltaTime);

            Vector3 after = transform.position;


        motionData.currentVelocity =
            (transform.position - lastPosition) /
            Time.deltaTime;

        // ===== 原来的速度计算 =====



                motionData.currentSpeed =
                    motionData.currentVelocity.magnitude;

                lastPosition = transform.position;
            }


    // 仅用于 BurstWindowState。从当前已提交的速度和位置向前看一次 Move。
    // 即使 Motor 已先更新，也只在副本上预测下一步，不回写或重放本帧积分。
    public BurstLandingPrediction.Result PredictBurstLanding()
    {
        PlayerEnvironmentSensor sensor = player.sensor;
        float dt = Mathf.Max(0f, Time.deltaTime);
        Vector3 gravity = motionData.gravityVelocity;
        float acceleration = 0f;
        GravityProfile profile = GetGravityProfile();

        // 与 HandleGravity 的开关、覆盖和近地分支一致。isGrounded 仅决定重力规则。
        if (motionData.useGravity)
        {
            if (profile.accelerationScale == 0f && profile.velocityScale == 0f)
                gravity = Vector3.zero;
            else if (sensor.isGrounded)
            {
                if (gravity.y < 0f)
                    gravity.y = -2f;
            }
            else
                acceleration = player.moveConfig.gravity * profile.accelerationScale;
        }

        Vector3 momentum = motionData.momentumVelocity;
        float downSpeed = -(motionData.moveVelocity.y + gravity.y +
            momentum.y + motionData.externalVelocity.y);

        // 窗口内依次执行重力积分、通用动量衰减、四分量合成和 Move。
        gravity.y += acceleration * dt;
        momentum = Vector3.MoveTowards(momentum, Vector3.zero, momentumDecay * dt);
        if (momentum.sqrMagnitude < momentumStop * momentumStop)
            momentum = Vector3.zero;

        Vector3 step = BurstLandingPrediction.NextDisplacement(
            motionData.moveVelocity + gravity + momentum + motionData.externalVelocity, dt);
        if (step.magnitude < controller.minMoveDistance)
            step = Vector3.zero;

        float epsilon = Mathf.Max(0f, player.moveConfig.burstLandingBufferMm) * 0.001f;
        float gap = sensor.GetBurstGroundGap(Vector3.zero);
        float destinationGap = step.x == 0f && step.z == 0f
            ? gap : sensor.GetBurstGroundGap(step);
        return BurstLandingPrediction.Evaluate(sensor.HasBurstGroundContact, gap, destinationGap,
            sensor.CrossesBurstGround(step, epsilon), epsilon, step, downSpeed, -acceleration);
    }

    private GravityProfile GetGravityProfile()
    {
        if (player.GetCurrentState() is IGravityProvider provider)
        {
            return provider.GetGravityProfile();
        }

        return GravityProfile.Default;
    }


    void HandleGravity(GravityProfile profile)
    {
        if (!motionData.useGravity)
            return;

        // Gravity 被当前状态完全覆盖
        if (profile.accelerationScale == 0f &&
            profile.velocityScale == 0f)
        {
            motionData.gravityVelocity = Vector3.zero;
            return;
        }

        if (player.sensor.isGrounded)
        {
            if (motionData.gravityVelocity.y < 0f)
            {
                motionData.gravityVelocity.y = -2f;
            }

            return;
        }

        motionData.gravityVelocity.y +=
            player.moveConfig.gravity *
            profile.accelerationScale *
            Time.deltaTime;
    }
    void HandleMomentum()
    {
        if (player.burstLandingMomentum.TryBrake(Time.deltaTime))
            return;

// 防PlayerMotor 把 Slide 自己的速度吃掉了
 if (player.GetCurrentState() is SlideState)
        return;


    if (player.GetCurrentState() is MomentumBurstState)
        return;


        // =====================================
        // 第二段爆发自己维护 MomentumVelocity
        // =====================================

        if (player.GetCurrentState() is SecondBurstState)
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

        player.burstLandingMomentum.RecordVelocity();
    }

}
