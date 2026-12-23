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
        RopeRuntimeTrace.Stack("Move.Stack");
        Vector3 traceBefore = transform.position;
        if (RopeRuntimeTrace.Active)
            RopeRuntimeTrace.Line("Move.Before", $"position={traceBefore:G9} submitted={displacement:G9}");
        // return controller.Move(displacement);
        CollisionFlags flags = controller.Move(displacement);
        if (RopeRuntimeTrace.Active)
            RopeRuntimeTrace.Line("Move.After", $"position={transform.position:G9} actual={transform.position - traceBefore:G9} flags={flags}");
        return flags;
    }

    void Update()
    {

        // GravityProfile gravityProfile = GetGravityProfile();
        RopeRuntimeTrace.Slots("Motor.Update", player);
        GravityProfile gravityProfile = GetGravityProfile(out float? maxFallSpeed);
        if (RopeRuntimeTrace.Active)
            RopeRuntimeTrace.Line("Motor.Profile", $"useGravity={motionData.useGravity} grounded={player.sensor.isGrounded} accelerationScale={gravityProfile.accelerationScale:G9} velocityScale={gravityProfile.velocityScale:G9} maxFallSpeed={maxFallSpeed:G9} gravityFrame={gravityFrame}");

        HandleGravity(gravityProfile);
        RopeRuntimeTrace.Slots("Motor.AfterGravity", player);

        HandleMomentum();

        Vector3 finalVelocity =
            motionData.moveVelocity +
            motionData.gravityVelocity +
            motionData.momentumVelocity +
            motionData.externalVelocity;
            
        if (RopeRuntimeTrace.Active)
            RopeRuntimeTrace.Line("Motor.Sum", $"sum={finalVelocity:G9} gravityFrame={gravityFrame}");
        RopeRuntimeTrace.Slots("Motor.AfterMomentum", player);
        if (maxFallSpeed.HasValue)
            LimitFallSpeed(ref finalVelocity, maxFallSpeed.Value);

            motionData.finalVelocity = finalVelocity;
            RopeRuntimeTrace.Slots("Motor.Submit", player);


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
                RopeRuntimeTrace.Slots("Motor.Done", player);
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
        RopeRuntimeTrace.Stack("Gravity.Stack");
        // 同帧入绳或脱绳时，先执行的积分已计入运动速度。
        if (RopeRuntimeTrace.Active)
            RopeRuntimeTrace.Line("Gravity.Call", $"useGravity={motionData.useGravity} gravityFrame={gravityFrame} gravity={player.moveConfig.gravity:G9} accelerationScale={profile.accelerationScale:G9} velocityScale={profile.velocityScale:G9} dt={deltaTime:G9}");
        if (gravityFrame == Time.frameCount)
        {
            if (RopeRuntimeTrace.Active)
                RopeRuntimeTrace.Line("Gravity.Return", $"sameFrame=True gravityFrame={gravityFrame} delta={Vector3.zero:G9}");
            return Vector3.zero;
        }

        gravityFrame = Time.frameCount;
        // return Vector3.up * player.moveConfig.gravity * profile.accelerationScale * deltaTime;
        Vector3 delta = Vector3.up * player.moveConfig.gravity * profile.accelerationScale * deltaTime;
        if (RopeRuntimeTrace.Active)
            RopeRuntimeTrace.Line("Gravity.Return", $"sameFrame=False gravityFrame={gravityFrame} delta={delta:G9}");
        return delta;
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
