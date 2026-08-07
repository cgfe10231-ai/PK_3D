using UnityEngine;
public class PlayerWallConfig : MonoBehaviour
{
    [Header("Wall Run Settings")]
    public float wallRunSpeed = 8f;
    public float wallCheckDistance = 1.5f;
    public float wallGravity = -5f;
    public LayerMask wallLayer;

    [Header("Wall Run Stability")]
    public float wallStickTime = 0.15f;
    public float wallStickForce = 10f;

    [Header("Wall Run Physics")]
    public float verticalInfluenceStrength = 5f;
    public float exitVelocityDamp = 0.3f;

    [Header("Wall Jump Lock")]
    public float wallJumpLockTime = 0.2f;

    [Header("Wall Jump Tuning")]
    public float wallJumpNormalForce = 1.2f;
    public float wallJumpUpForce = 1.0f;
    public float wallJumpForwardForce = 0.5f;

    [Header("Wall Jump Velocity")]
    public float wallJumpStrength = 10f;
    public float wallJumpMomentumKeep = 0.3f;

    [Header("Wall Run Buffer")]
    public float wallRunBufferTime = 0.15f;

    [Header("Wall Run Jump Gate")]
    public float jumpToWallRunTime = 0.25f;

    [Header("Wall Exit Buffer")]
    public float wallExitCooldown = 0.15f;

}