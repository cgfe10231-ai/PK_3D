using UnityEngine;

public class PlayerRuntimeData : MonoBehaviour
{
    [Header("Jump")]
    public float jumpBufferCounter;
    public float coyoteCounter;
    
    [Header("Wall")]
    public float jumpToWallRunTimer;
    public float wallRunBufferTimer;
    public float wallJumpLockTimer;
    public float wallExitTimer;
    public float wallTimer;
}