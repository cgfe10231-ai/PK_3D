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
        bool released = currentState is RopeSwingState && newState is RopeIdleState &&
            !rope.isSwinging;

        currentState?.Exit();
        currentState = newState;
        if (newState is RopeSwingState)
            rope.player.StateMachine.RevokeDynamicGravity();

        currentState.Enter();

        if (released)
            rope.player.StateMachine.OnRopeReleased(rope.player);
    }

   public void Update()
    {   
    currentState?.Update();

    if (currentState is RopeIdleState idle)
    {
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

                SwitchState(new RopeSwingState(rope));
                  }
             }
          }
    }
}