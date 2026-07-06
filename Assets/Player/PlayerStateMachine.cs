using UnityEngine;

public class PlayerStateMachine
{
    public IPlayerState currentState; // ✅ 必须 public

   public void SwitchState(IPlayerState newState)
{

     Debug.Log($"Before : {currentState?.GetType().Name} -> {newState?.GetType().Name}");


    if (currentState != null)
        currentState.Exit();

    currentState = newState;

       Debug.Log($"After : {currentState?.GetType().Name}");

    if (currentState != null)
        currentState.Enter();


}
    public void Update()
    {
        currentState?.Update();
    }
}