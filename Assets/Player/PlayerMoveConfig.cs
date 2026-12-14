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

    [Header("Second Burst")]
    [Min(0.001f)]
    [Tooltip("第二段爆发持续时间，单位为秒。")]
    public float secondBurstDuration = 0.25f;
}