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

    [Header("Control")]
    public float swingControl = 2f;

    [Header("Special")]
    public bool canBreak;

    public float breakAngle = 120f;
}
