// 状态机具体实现
public class RopeStateMachine
{
    public IRopeState currentState;
    public RopeController rope;
    private readonly PlayerMotor motor;

    public RopeStateMachine(RopeController rope)
    {
        this.rope = rope;
        motor = rope.player.GetComponent<PlayerMotor>();
    }

    

    public void SwitchState(IRopeState newState)
    {
        // bool released = currentState is RopeSwingState && newState is RopeIdleState &&
        // bool released = (currentState is RopeSwingState || currentState is RopeSteeringState) &&
        bool released = (currentState is RopeSwingState || currentState is RopeSteeringState ||
            // currentState is RopeLaunchState) &&
            // currentState is RopeLaunchState || currentState is RopeShortState) &&
            currentState is RopeLaunchState || currentState is RopeShortState ||
            currentState is RopeBreakState) &&
            newState is RopeIdleState &&
            !rope.isSwinging;

        RopeRuntimeTrace.BeginConnection(rope, newState);
        RopeRuntimeTrace.Stack("Switch.Stack");
        RopeRuntimeTrace.State("Switch.BeforeExit", rope);
        currentState?.Exit();
        currentState = newState;
        // if (newState is RopeSwingState)
        // if (newState is RopeSwingState || newState is RopeSteeringState)
        // if (newState is RopeSwingState || newState is RopeSteeringState || newState is RopeLaunchState)
        if (newState is RopeSwingState || newState is RopeSteeringState ||
            // newState is RopeLaunchState || newState is RopeShortState)
            newState is RopeLaunchState || newState is RopeShortState || newState is RopeBreakState)
            rope.player.StateMachine.RevokeDynamicGravity();

        if (RopeRuntimeTrace.Active && (newState is RopeSwingState || newState is RopeSteeringState))
            RopeRuntimeTrace.Config(rope, motor);
        RopeRuntimeTrace.State("Enter.Before", rope);
        RopeRuntimeTrace.Stack("Enter.Stack");
        currentState.Enter();
        RopeRuntimeTrace.State("Enter.After", rope);

        // 连接当帧也接收主动输入，不额外派发运动。
        // if (currentState is RopeSteeringState connectedSteering)
        //     CheckSteeringInput(connectedSteering);

        if (released)
            rope.player.StateMachine.OnRopeReleased(rope.player);
        RopeRuntimeTrace.State("Switch.Done", rope);
        RopeRuntimeTrace.Slots("Switch.Slots", rope.player);
        if (released) RopeRuntimeTrace.EndConnection();
    }

    private void CheckSteeringInput(RopeSteeringState steering)
    {
        RopeRuntimeTrace.State("CheckSteeringInput.Before", rope);
        if (!steering.IsHorizontalSteering && rope.player.inputData.RopeSteeringInput)
            steering.TryBeginHorizontalSteering();
        RopeRuntimeTrace.State("CheckSteeringInput.After", rope);
    }

    private void UpdateMotion(IRopeState state)
    {
        if (state is IRopeGravityState provider)
        {
            RopeRuntimeTrace.State("Dispatch.BeforeProfile", rope);
            RopeRuntimeTrace.Stack("Dispatch.Profile.Stack");
            GravityProfile profile = provider.GetGravityProfile();
            if (RopeRuntimeTrace.Active)
                RopeRuntimeTrace.Line("Dispatch.Profile", $"accelerationScale={profile.accelerationScale:G9} velocityScale={profile.velocityScale:G9}");
            provider.SetGravityDelta(motor.ConsumeGravityDelta(profile, UnityEngine.Time.deltaTime));
        }
        RopeRuntimeTrace.State("Motion.Before", rope);
        state?.Update();
        RopeRuntimeTrace.State("Motion.After", rope);
        RopeRuntimeTrace.Slots("Motion.Slots", rope.player);
    }

    private void UpdateBreakRope(RopeBreakState state)
    {
        // 使用本次实际位置的同一份角度判断和结算，释放帧不再积分。
        float angle = state.CurrentAngle;
        if ((state.CanBreak && angle >= state.BreakAngle) || rope.player.inputData.ropeReleased)
        {
            state.ReleaseMomentum(angle);
            SwitchState(new RopeIdleState(rope));
            return;
        }
        // state.Update();
        UpdateMotion(state);
    }

    private void UpdateShortRope(RopeShortState state)
    {
        // 连接首帧与后续帧均先核对实际位置和释放条件。
        if (rope.player.inputData.ropeReleased || state.AtAnchor ||
            state.Elapsed >= state.AutoReleaseTime)
        {
            state.ReleaseMomentum();
            SwitchState(new RopeIdleState(rope));
            return;
        }
        // state.Update();
        UpdateMotion(state);
    }

   public void Update()
    {   
    RopeRuntimeTrace.InputFrame(rope);
    if (currentState is RopeBreakState breakState)
    {
        UpdateBreakRope(breakState);
        return;
    }

    /* 原短绳计时释放，保留供对照。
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

    */
    if (currentState is RopeShortState shortState)
    {
        UpdateShortRope(shortState);
        return;
    }

    // currentState?.Update();
    if (currentState is RopeSteeringState steering)
    {
        // 上次转向的移动槽已交给 Motor，本次派发前交接动量，避免清掉末帧位移。
        if (rope.player.inputData.ropeReleased || steering.RemainingAngle <= 0f)
        {
            steering.ReleaseMomentum();
            SwitchState(new RopeIdleState(rope));
        }
        else
        {
            CheckSteeringInput(steering);
            UpdateMotion(steering);
        }
        return;
    }

    // 空闲态需先完成选绳，再用新配置检测目标。
    if (!(currentState is RopeIdleState))
        // currentState?.Update();
        UpdateMotion(currentState);

    if (currentState is RopeSwingState swing)
    {
        if (rope.player.inputData.ropeReleased)
        {
            swing.ReleaseMomentum();
            SwitchState(new RopeIdleState(rope));
        }
        return;
    }

    if (currentState is RopeLaunchState launch)
    {
        if (launch.Elapsed >= launch.AutoReleaseTime || launch.AtAnchor)
        {
            launch.ReleaseMomentum();
            SwitchState(new RopeIdleState(rope));
        }
        return;
    }

    /* 原转向绳计时释放，保留供对照。
    if (currentState is RopeSteeringState steering)
    {
        if (steering.Elapsed >= steering.AutoReleaseTime || rope.player.inputData.ropeReleased)
        {
            steering.ReleaseMomentum();
            SwitchState(new RopeIdleState(rope));
        }
        return;
    }
    */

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
            // for (int step = 1; step <= 4; step++)
            for (int step = 1; step <= 5; step++)
            {
                // rope.SelectRope((RopeType)((index + step) % 3));
                // rope.SelectRope((RopeType)((index + step) % 4));
                rope.SelectRope((RopeType)((index + step) % 5));
                if (rope.currentRope != previous)
                    break;
            }
        }

        idle.Update();

        if (rope.swingRequest)
        {
            rope.swingRequest = false;

            RopePoint target = idle.GetTarget();

            // ⭐ 核心条件：必须是“当前射线锁定目标”
            // if (target != null)
            if (target != null && rope.currentRope &&
                UnityEngine.Vector3.Distance(rope.player.transform.position, target.transform.position)
                    <= rope.currentRope.ropeLength)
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
                {
                    // SwitchState(new RopeShortState(rope));
                    var shortRope = new RopeShortState(rope);
                    SwitchState(shortRope);
                    UpdateShortRope(shortRope);
                }
                else if (rope.currentRope && rope.currentRope.ropeType == RopeType.Break)
                {
                    var connected = new RopeBreakState(rope);
                    SwitchState(connected);
                    UpdateBreakRope(connected);
                }
                else
                    SwitchState(new RopeSwingState(rope));
                  }
             }
          }
    }
}