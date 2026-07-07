using UnityEngine;

public class PlayerWallSystem : MonoBehaviour
{
    PlayerController player;

    void Awake()
    {
        player = GetComponent<PlayerController>();
    }

    public void Tick()
    {
        UpdateWallRunBuffer();
        UpdateTimers();
    }

    void UpdateWallRunBuffer()
    {
        bool hasInput =
            player.inputData.moveInput.sqrMagnitude > 0.01f;

        bool nearWall =
            player.rayDebugger.CheckWall(out _);

        if (!player.sensor.isGrounded &&
            hasInput &&
            nearWall &&
            player.runtime.wallRunBufferTimer <= 0f
            )
        {
            player.runtime.wallRunBufferTimer =
                player.wallConfig.wallRunBufferTime;
        }
        if (player.runtime.wallRunBufferTimer > 0f)
        {
            player.runtime.wallRunBufferTimer -= Time.deltaTime;

            if (player.runtime.wallRunBufferTimer < 0f)
                player.runtime.wallRunBufferTimer = 0f;
        }
    }

    void UpdateTimers()
    {
    if (player.runtime.jumpToWallRunTimer > 0)
        player.runtime.jumpToWallRunTimer -= Time.deltaTime;

    if (player.runtime.wallJumpLockTimer > 0)
        player.runtime.wallJumpLockTimer -= Time.deltaTime;

    if (player.runtime.wallExitTimer > 0)
        player.runtime.wallExitTimer -= Time.deltaTime;
    }
}