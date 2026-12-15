using UnityEngine;

public class PlayerMoveConfig : MonoBehaviour
{
    [Header("Move")]
    public float speed = 6f;

    [Header("Jump")]
    public float jumpForce = 8f;
    public float gravity = -20f;

    [Header("Jump Feel")]
    public float jumpBufferTime = 0.2f;
    public float coyoteTime = 0.1f;

    [Header("Dash")]
    public float dashSpeed = 15f;
    public float dashTime = 0.2f;

    [Header("Slide")]
    public float slideSpeed = 12f;
    public float slideTime = 0.6f;
    public float slideDeceleration = 10f;
    public float maxSlideSpeed = 20f;

    [Header("Slide Curve")]
    public AnimationCurve slideSpeedCurve;

    [Header("First Burst")]
    [Range(0f, 100f)]
    [Tooltip("第一段正常结束时的动量保留百分比")]
    public float firstBurstEndMomentumPercent = 100f;

    [Header("Burst Landing")]
    [Min(0f)]
    [Tooltip("第一段爆发落地制动最大持续时间，单位为秒。")]
    public float landingBrakeDuration = 0.2f;

    [Min(0f)]
    [Tooltip("第一段残余动量允许产生的最大额外制动位移，单位为米。")]
    public float landingMaxBrakeDistance = 2f;

    [Min(0f)]
    [Tooltip("第一段爆发后阻止二段右键的落地预测缓冲，单位为毫米。")]
    public float burstLandingBufferMm = 5f;

    [Header("Second Burst")]
    [Min(0.001f)]
    [Tooltip("第二段爆发持续时间，单位为秒。")]
    public float secondBurstDuration = 0.25f;
}