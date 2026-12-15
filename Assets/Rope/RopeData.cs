using UnityEngine;
// 绳索配置数据

[CreateAssetMenu(menuName = "Rope/Rope Data")]
public class RopeData : ScriptableObject
{
    [Header("Info")]
    public string ropeName;

    [Header("Physics")]
    public float ropeLength = 10f;

    public float pullForce = 20f;

    public float damping = 0.98f;

    public float elasticity = 0f;

    [Header("Basic Swing")]
    public float autoReleaseTime = 0.8f;

    [Range(0f, 1f)]
    public float totalVelocityRetain = 0.6f;

    public float minimumForwardSpeed = 12f;

    public float gravityScale = 1f;

    public float minLengthPadding = 0.1f;

    [Min(0f)]
    [Tooltip("连续入绳时最低前向切向速度的倍率。1 表示沿用首次入绳目标。")]
    public float chainEnterBoostMultiplier = 1.1f;

    [Min(0f)]
    [Tooltip("释放后在空中连接另一个锚点的有效时间，单位为秒。")]
    public float chainReconnectWindow = 0.5f;

    [Header("Control")]
    public float swingControl = 2f;

    [Header("Special")]
    public bool canBreak;

    public float breakAngle = 120f;
}
