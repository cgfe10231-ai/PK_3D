using UnityEngine;

public class PlayerJumpSystem : MonoBehaviour
{
    private PlayerController player;

    void Awake()
    {
        player = GetComponent<PlayerController>();
        
         Debug.Log(player.runtime);;
    }

    public void Tick()
    {
        HandleSlide();

        HandleJumpBuffer();

        HandleCoyoteTime();
    }

    void HandleSlide()
    {
        // 产生buffer和清掉buffer
        if (player.inputData.jumpPressed)
        {
            player.runtime.jumpBufferCounter =
                player.moveConfig.jumpBufferTime;

          
        }
        else
        {
            player.runtime.jumpBufferCounter -= Time.deltaTime;

            if(player.runtime.jumpBufferCounter < 0)
                player.runtime.jumpBufferCounter = 0;
        }
    }

    void HandleJumpBuffer()
    {
         if (player.inputData.jumpPressed)
    {
        Debug.Log("按下空格");

        player.runtime.jumpBufferCounter =
            player.moveConfig.jumpBufferTime;
    }

    if (player.runtime.jumpBufferCounter > 0f)
    {
        player.runtime.jumpBufferCounter -= Time.deltaTime;


// Debug.Log(player.runtime.jumpBufferCounter);
        
        
        if (player.runtime.jumpBufferCounter < 0f)
            player.runtime.jumpBufferCounter = 0f;
    }
    }

    void HandleCoyoteTime()
    {
        if (player.sensor.isGrounded)
        {
            player.runtime.coyoteCounter =
                player.moveConfig.coyoteTime;
        }
        else
        {
            player.runtime.coyoteCounter -= Time.deltaTime;
        }
    }
}