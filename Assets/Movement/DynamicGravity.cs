// 功能：根据带符号的垂直速度计算动态重力配置。
// 挂载对象：Player。
// 负责：保存倍率曲线、评价曲线、返回 GravityProfile 和最大下落速度配置。
// 不负责：判断运动状态、接地、绳索连接或生效条件，管理权限，
//         切换状态、积分重力、写入速度或移动角色。
using UnityEngine;

public sealed class DynamicGravity : MonoBehaviour
{
    [SerializeField, Tooltip("横轴为垂直速度（m/s，上正下负），纵轴为重力加速度倍率。")]
    private AnimationCurve gravityMultiplierCurve = new AnimationCurve(
        new Keyframe(-18f, 1f),
        new Keyframe(-10f, 0.85f),
        new Keyframe(-5f, 0.65f),
        new Keyframe(-2.5f, 0.5f),
        new Keyframe(0f, 0.4f),
        new Keyframe(2.5f, 0.55f),
        new Keyframe(5f, 0.75f),
        new Keyframe(10f, 0.85f))
    {
        preWrapMode = WrapMode.ClampForever,
        postWrapMode = WrapMode.ClampForever
    };

    [SerializeField, Min(0f), Tooltip("最大下落速度大小，单位为 m/s。")]
    private float maxFallSpeed = 18f;

    public float MaxFallSpeed => Mathf.Max(0f, maxFallSpeed);

    public GravityProfile Evaluate(float verticalSpeed)
    {
        return new GravityProfile
        {
            accelerationScale = Mathf.Max(0f, gravityMultiplierCurve.Evaluate(verticalSpeed)),
            velocityScale = 1f
        };
    }
}
