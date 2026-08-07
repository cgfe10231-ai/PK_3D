using UnityEngine;


public class MomentumBurstState : IPlayerState
{

    private PlayerController player;


    private Vector3 direction;


    private float timer;


    public float duration = 1f;

    public float burstSpeed = 35f;



    public MomentumBurstState(
        PlayerController player)
    {
        this.player = player;
    }



    public void SetDirection(Vector3 dir)
    {
        direction = dir.normalized;
    }



    public void Enter()
    {

        timer = 0;


        player.motionData.momentumVelocity =
            direction * burstSpeed;

    }



    public void Update()
    {

        timer += Time.deltaTime;



        if(timer >= duration)
        {
            EndBurst();
        }

    }


    private void EndBurst()
    {

        player.motionData.momentumVelocity =
            Vector3.zero;


        player.StateMachine.SwitchState(
            player.runState
        );

    }



    public void Exit()
    {

    }

}