using UnityEngine;
// 绳索配置数据

public enum RopeType
{
    [InspectorName("基础绳")]
    Basic = 0,
    [InspectorName("转向绳")]
    Steering = 1,
    [InspectorName("弹射绳")]
    Launch = 2,
    [InspectorName("短绳")]
    Short = 3,
    [InspectorName("断裂绳")]
    Break = 4
}

[CreateAssetMenu(menuName = "Rope/Rope Data")]
public class RopeData : ScriptableObject
{
    // [Header("Info")]
    [Header("基本信息")]
    public string ropeName;
    public RopeType ropeType = RopeType.Basic;

    // [Header("Physics")]
    [Header("绳索物理")]
    public float ropeLength = 10f;

    public float pullForce = 20f;

    public float damping = 0.98f;

    // [Tooltip("弹射绳的弹性牵引加速度系数（s⁻²）。")]
    [Tooltip("弹射绳和短绳的弹性牵引加速度系数（s⁻²）。")]
    public float elasticity = 0f;

    [Header("基础绳")]
    [Range(0f, 1f)]
    [Tooltip("每次从下降转为上升时保留的速度比例。")]
    public float basicLowestPointVelocityRetain = 0.95f;

    [Header("转向绳")]
    // [Tooltip("转向绳持续时间（秒）。")]
    // public float steeringDuration = 2f;
    [Min(0f)]
    [Tooltip("左右转向累计消耗的最大角度（度）。用完后保留的速度比例由速度保留比例控制。")]
    public float steeringMaxAngle = 120f;
    
    [Min(0.01f)]
    [Tooltip("进入水平转向后，竖直惯性逐渐归零的制动加速度。")]
    public float steeringVerticalBrake = 12f;

    // [Header("Launch")]
    [Header("弹射绳")]
    [Tooltip("弹射绳持续时间（秒）。")]
    public float launchDuration = 1f;

    [Min(0f)]
    [Tooltip("弹射绳牵引力从零平滑建立到全强度的时间（秒）。")]
    public float launchWindupTime = 0.08f;

    // [Header("Short Rope")]
    [Header("短绳")]
    [Tooltip("短绳持续时间（秒）。")]
    public float shortDuration = 0.35f;

    [Min(0f)]
    [Tooltip("短绳主动收绳速度（m/s），目标长度使用绳长。")]
    public float shortReelSpeed = 24f;

    // [Header("Basic Swing")]
    [Header("摆荡与释放")]
    [Range(0f, 1f)]
    public float totalVelocityRetain = 0.6f;

    public float minimumForwardSpeed = 12f;

    public float gravityScale = 1f;

    [Tooltip("横轴为归一化运动阶段（0 至 1），纵轴为重力倍率，负值按 0 处理。")]
    public AnimationCurve gravityPhaseCurve = new AnimationCurve(
        new Keyframe(0f, 1f, 0f, 0f),
        new Keyframe(1f, 0.3f, 0f, 0f))
    {
        preWrapMode = WrapMode.ClampForever,
        postWrapMode = WrapMode.ClampForever
    };

    public float minLengthPadding = 0.1f;

    [Min(0f)]
    [Tooltip("连续入绳时最低前向切向速度的倍率。1 表示沿用首次入绳目标。")]
    public float chainEnterBoostMultiplier = 1.1f;

    [Min(0f)]
    [Tooltip("释放后在空中连接另一个锚点的有效时间，单位为秒。")]
    public float chainReconnectWindow = 0.5f;

    // [Header("Control")]
    [Header("转向控制")]
    // [Tooltip("转向绳 A/D 左右方向偏置强度。")]
    [Tooltip("转向绳和短绳的 A/D 左右方向偏置强度。")]
    public float swingControl = 2f;

    [Min(0f)]
    // [Tooltip("转向绳每秒最大转向角度（度/秒）。")]
    [Tooltip("转向绳和短绳每秒最大转向角度（度/秒）。")]
    public float steeringTurnRate = 180f;

    [Tooltip("横轴为当前切向速度（m/s），纵轴为目标转向半径（m）。")]
    public AnimationCurve steeringRadiusCurve = new AnimationCurve(
        new Keyframe(0f, 2f, 0.16666667f, 0.16666667f),
        new Keyframe(6f, 3f, 0.25f, 0.25f),
        new Keyframe(12f, 5f, 0.41666667f, 0.41666667f),
        new Keyframe(20f, 9f, 0.55f, 0.55f),
        new Keyframe(30f, 15f, 0.6f, 0.6f))
    {
        preWrapMode = WrapMode.ClampForever,
        postWrapMode = WrapMode.ClampForever
    };

    // [Header("Special")]
    [Header("特殊属性")]
    public bool canBreak;

    public float breakAngle = 120f;

#if UNITY_EDITOR
    [Header("训练场预览")]
    [Tooltip("仅供编辑器按历史模型预测路线（秒），不控制实际摆荡。")]
    public float trainingPreviewDuration = 0.8f;
#endif

    [Header("断裂绳")]
    [Tooltip("断裂速度倍率曲线：横轴为实际释放角度（度），纵轴为完整速度倍率。")]
    public AnimationCurve breakSpeedMultiplierCurve = new AnimationCurve(
        new Keyframe(0f, 1.05f, 0.0025f, 0.0025f),
        new Keyframe(20f, 1.10f, 0.00375f, 0.00375f),
        new Keyframe(40f, 1.20f, 0.005f, 0.005f),
        new Keyframe(60f, 1.30f, 0.005f, 0.005f))
    {
        preWrapMode = WrapMode.ClampForever,
        postWrapMode = WrapMode.ClampForever
    };
}
