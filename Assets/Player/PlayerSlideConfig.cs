using UnityEngine;

public class PlayerSlideConfig : MonoBehaviour
{
    [Header("进入滑铲")]
    public float enterBoost = 8f;          // 额外爆发
    public float maxSlideSpeed = 18f;      // 最大滑铲速度

    [Header("衰减")]
    public float friction = 0.992f;        // 每帧衰减
    public float stopSpeed = 1.5f;         // 小于这个速度结束

    [Header("方向控制")]
    [Range(0f,1f)]
    public float steerPercent = 0.2f;      // 滑铲期间允许修正方向

    [Header("身体")]
    public float crouchHeight = 0.45f;

    [Header("Camera")]
    public AnimationCurve cameraCurve =
        AnimationCurve.EaseInOut(0,0,1,1);

    public float maxStretch = 0.08f;
}