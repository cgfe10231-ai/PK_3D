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

    [Header("Control")]
    public float swingControl = 2f;

    [Header("Special")]
    public bool canBreak;

    public float breakAngle = 120f;
}