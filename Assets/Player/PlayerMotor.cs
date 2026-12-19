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
    private DynamicGravity dynamicGravity;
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
        dynamicGravity = GetComponent<DynamicGravity>();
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

    internal CollisionFlags ExecuteDisplacement(Vector3 displacement)
    {
        return controller.Move(displacement);
    }

    void Update()
    {

        // GravityProfile gravityProfile = GetGravityProfile();
        GravityProfile gravityProfile = GetGravityProfile(out float? maxFallSpeed);

        HandleGravity(gravityProfile);

        HandleMomentum();

        Vector3 finalVelocity =
            motionData.moveVelocity +
            motionData.gravityVelocity +
            motionData.momentumVelocity +
            motionData.externalVelocity;
            
        if (maxFallSpeed.HasValue)
            LimitFallSpeed(ref finalVelocity, maxFallSpeed.Value);

            motionData.finalVelocity = finalVelocity;


            Vector3 before = transform.position;

            // controller.Move(finalVelocity * Time.deltaTime);
            ExecuteDisplacement(finalVelocity * Time.deltaTime);

            Vector3 after = transform.position;


        motionData.currentVelocity =
            (transform.position - lastPosition) /
            Time.deltaTime;

        // ===== 原来的速度计算 =====



                motionData.currentSpeed =
                    motionData.currentVelocity.magnitude;

                lastPosition = transform.position;
            }


    private void LimitFallSpeed(ref Vector3 velocity, float maxFallSpeed)
    {
        float minimumY = -maxFallSpeed;
        if (velocity.y >= minimumY)
            return;

        float otherY = motionData.moveVelocity.y + motionData.momentumVelocity.y +
            motionData.externalVelocity.y;
        // 其他槽单独超限时只裁剪本帧输出。
        if (otherY >= minimumY && motionData.gravityVelocity.y < 0f)
            motionData.gravityVelocity.y = Mathf.Min(0f, minimumY - otherY);

        velocity.y = minimumY;
    }

    // private GravityProfile GetGravityProfile()
    private GravityProfile GetGravityProfile(out float? maxFallSpeed)
    {
        float verticalSpeed = motionData.moveVelocity.y + motionData.gravityVelocity.y +
            motionData.momentumVelocity.y + motionData.externalVelocity.y;
        if (player.StateMachine.TryGetDynamicGravity(player, dynamicGravity, verticalSpeed,
            out GravityProfile profile, out float limit))
        {
            maxFallSpeed = limit;
            return profile;
        }

        maxFallSpeed = null;
        if (player.GetCurrentState() is IGravityProvider provider)
        {
            return provider.GetGravityProfile();
        }

        return GravityProfile.Default;
    }


    private int gravityFrame = -1;

    internal Vector3 ConsumeGravityDelta(GravityProfile profile, float deltaTime)
    {
        // 同帧入绳或脱绳时，先执行的积分已计入运动速度。
        if (gravityFrame == Time.frameCount)
            return Vector3.zero;

        gravityFrame = Time.frameCount;
        return Vector3.up * player.moveConfig.gravity * profile.accelerationScale * deltaTime;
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

        // motionData.gravityVelocity.y +=
        //     player.moveConfig.gravity *
        //     profile.accelerationScale *
        //     Time.deltaTime;
        motionData.gravityVelocity.y += ConsumeGravityDelta(profile, Time.deltaTime).y;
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
