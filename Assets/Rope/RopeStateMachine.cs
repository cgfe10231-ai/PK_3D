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
            // currentState is RopeLaunchState) &&
            currentState is RopeLaunchState || currentState is RopeShortState) &&
            newState is RopeIdleState &&
            !rope.isSwinging;

        currentState?.Exit();
        currentState = newState;
        // if (newState is RopeSwingState)
        // if (newState is RopeSwingState || newState is RopeSteeringState)
        // if (newState is RopeSwingState || newState is RopeSteeringState || newState is RopeLaunchState)
        if (newState is RopeSwingState || newState is RopeSteeringState ||
            newState is RopeLaunchState || newState is RopeShortState)
            rope.player.StateMachine.RevokeDynamicGravity();

        currentState.Enter();

        if (released)
            rope.player.StateMachine.OnRopeReleased(rope.player);
    }

   public void Update()
    {   
    // 短绳入绳帧已经输出运动，到时直接交接，避免多积算一帧牵引。
    if (currentState is RopeShortState shortState)
    {
        if (shortState.Elapsed >= shortState.AutoReleaseTime)
        {
            shortState.ReleaseMomentum();
            SwitchState(new RopeIdleState(rope));
        }
        else
            shortState.Update();
        return;
    }

    currentState?.Update();

    if (currentState is RopeLaunchState launch)
    {
        if (launch.Elapsed >= launch.AutoReleaseTime || launch.AtAnchor)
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
            // for (int step = 1; step <= 3; step++)
            for (int step = 1; step <= 4; step++)
            {
                // rope.SelectRope((RopeType)((index + step) % 3));
                rope.SelectRope((RopeType)((index + step) % 4));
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
                else if (rope.currentRope && rope.currentRope.ropeType == RopeType.Short)
                    SwitchState(new RopeShortState(rope));
                else
                    SwitchState(new RopeSwingState(rope));
                  }
             }
          }
    }
}