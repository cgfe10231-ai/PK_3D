// 状态机具体实现
public class RopeStateMachine
{
    public IRopeState currentState;
    public RopeController rope;

    public RopeStateMachine(RopeController rope)
    {
        this.rope = rope;
    }

    

    public void SwitchState(IRopeState newState)
    {
        // bool released = currentState is RopeSwingState && newState is RopeIdleState &&
        // bool released = (currentState is RopeSwingState || currentState is RopeSteeringState) &&
        bool released = (currentState is RopeSwingState || currentState is RopeSteeringState ||
            currentState is RopeLaunchState) &&
            newState is RopeIdleState &&
            !rope.isSwinging;

        currentState?.Exit();
        currentState = newState;
        // if (newState is RopeSwingState)
        // if (newState is RopeSwingState || newState is RopeSteeringState)
        if (newState is RopeSwingState || newState is RopeSteeringState || newState is RopeLaunchState)
            rope.player.StateMachine.RevokeDynamicGravity();

        currentState.Enter();

        if (released)
            rope.player.StateMachine.OnRopeReleased(rope.player);
    }

   public void Update()
    {   
    currentState?.Update();

    if (currentState is RopeLaunchState launch)
    {
        if (launch.Elapsed >= launch.AutoReleaseTime || rope.player.inputData.ropeReleased ||
            launch.AtAnchor)
        {
            launch.ReleaseMomentum();
            SwitchState(new RopeIdleState(rope));
        }
        return;
    }

    if (currentState is RopeSteeringState steering)
    {
        if (steering.Elapsed >= steering.AutoReleaseTime || rope.player.inputData.ropeReleased)
        {
            steering.ReleaseMomentum();
            SwitchState(new RopeIdleState(rope));
        }
        return;
    }

    if (currentState is RopeIdleState idle)
    {
        // if (rope.player.inputData.ropeSwitchPressed && rope.currentRope)
        if (rope.player.inputData.ropeSwitchPressed)
        {
            // rope.SelectRope(rope.currentRope.ropeType == RopeType.Basic
            //     ? RopeType.Steering : RopeType.Basic);
            RopeData previous = rope.currentRope;
            int index = previous ? (int)previous.ropeType : -1;
            for (int step = 1; step <= 3; step++)
            {
                rope.SelectRope((RopeType)((index + step) % 3));
                if (rope.currentRope != previous)
                    break;
            }
        }

        if (rope.swingRequest)
        {
            rope.swingRequest = false;

            RopePoint target = idle.GetTarget();

            // ⭐ 核心条件：必须是“当前射线锁定目标”
            if (target != null)
            {
                rope.currentPoint = target;
                rope.grapplePoint = target.transform.position;
                rope.isSwinging = true;

                // SwitchState(new RopeSwingState(rope));
                if (rope.currentRope && rope.currentRope.ropeType == RopeType.Steering)
                    SwitchState(new RopeSteeringState(rope));
                else if (rope.currentRope && rope.currentRope.ropeType == RopeType.Launch)
                    SwitchState(new RopeLaunchState(rope));
                else
                    SwitchState(new RopeSwingState(rope));
                  }
             }
          }
    }
}