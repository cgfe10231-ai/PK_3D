using UnityEngine;

public class PlayerStateMachine
{
    public IPlayerState currentState; // ✅ 必须 public

    private bool dynamicGravityEligible;

    public void RevokeDynamicGravity()
    {
        dynamicGravityEligible = false;
    }

    public void OnRopeReleased(PlayerController player)
    {
        dynamicGravityEligible = CanUseDynamicGravity(player, player.GetComponent<DynamicGravity>());
    }

    private bool AllowsDynamicGravity()
    {
        return (currentState is RunState || currentState is JumpState) &&
            !(currentState is IGravityProvider);
    }

    private bool CanUseDynamicGravity(PlayerController player, DynamicGravity gravity)
    {
        return AllowsDynamicGravity() && gravity && gravity.isActiveAndEnabled &&
            !player.sensor.isGrounded && player.motionData.useGravity &&
            !player.state.ropeOverrideMovement && !player.state.isStateLocked;
    }

    public bool TryGetDynamicGravity(PlayerController player, DynamicGravity gravity,
        float verticalSpeed, out GravityProfile profile, out float maxFallSpeed)
    {
        if (!dynamicGravityEligible || !CanUseDynamicGravity(player, gravity))
        {
            RevokeDynamicGravity();
            profile = GravityProfile.Default;
            maxFallSpeed = 0f;
            return false;
        }

        profile = gravity.Evaluate(verticalSpeed);
        maxFallSpeed = gravity.MaxFallSpeed;
        return true;
    }

   public void SwitchState(IPlayerState newState)
{

    if (currentState != null)
        currentState.Exit();

    currentState = newState;
    if (!AllowsDynamicGravity())
        RevokeDynamicGravity();

    if (currentState != null)
        currentState.Enter();


}
    public void Update()
    {
        currentState?.Update();
    }
}