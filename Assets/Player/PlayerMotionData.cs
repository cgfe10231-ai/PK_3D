using UnityEngine;

public class PlayerMotionData : MonoBehaviour
{
      [Header("Input")]
    public Vector3 moveVelocity;

    [Header("Physics")]
    public Vector3 gravityVelocity;

    public Vector3 externalVelocity;

    [Header("Result")]
    public Vector3 actualVelocity;

    [Header("Velocity")]

    // 玩家真实速度   包含方向信息
    public Vector3 currentVelocity;
    // 最终速度  
    public Vector3 finalVelocity;

    // 玩家当前速度大小   不包含方向信息
    public float currentSpeed;
    // 动量继承
    public Vector3 momentumVelocity;
    public bool useGravity = true;
}