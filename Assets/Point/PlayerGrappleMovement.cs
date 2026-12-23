using UnityEngine;

public class PlayerGrappleMovement : MonoBehaviour
{

    [Header("Grapple")]
    public float grappleSpeed = 20f;
    public float grappleDuration = 0.25f;


    private PlayerController player;

    private bool isMoving;
    private float timer;

    private Vector3 startPos;
    private Vector3 targetPos;

    void Awake()
    {
        player = GetComponent<PlayerController>();
    }

    public void Tick()
    {

        if (!isMoving)
            return;

                timer += Time.deltaTime;

                float t = timer / grappleDuration;
                t = Mathf.Clamp01(t);
                t = t * t * (3f - 2f * t);

                Vector3 pos = Vector3.Lerp(startPos, targetPos, t);

                player.controller.enabled = false;
                RopeRuntimeTrace.PositionWrite("PlayerGrappleMovement.Before", transform.position);
                transform.position = pos;
                RopeRuntimeTrace.PositionWrite("PlayerGrappleMovement.After", transform.position);
                player.controller.enabled = true;

                if (t >= 1f)
                {
                    isMoving = false;
                    player.state.isStateLocked = false;
                }
    }

    public void StartMove(Vector3 target)
    {
  
        isMoving = true;
        timer = 0f;
        startPos = transform.position;
        targetPos = target;
        player.state.isStateLocked = true;
    
    }
}