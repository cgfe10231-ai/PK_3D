public class PlayerStateMachine
{
    public IPlayerState currentState; // ✅ 必须 public

    public void SwitchState(IPlayerState newState)
    {
        if (currentState != null)
            currentState.Exit();

        currentState = newState;

        if (currentState != null)
            currentState.Enter();
    }

    public void Update()
    {
        currentState?.Update();
    }
}