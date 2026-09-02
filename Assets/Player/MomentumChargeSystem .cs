using UnityEngine;
// 动量槽脚本   是槽
public class MomentumChargeSystem : MonoBehaviour
{


    [Header("Charge")]
    public float maxCharge = 100f;
    public float currentCharge;

      [Header("Cooldown")]
    public float cooldownTime = 2f;

    private float cooldownTimer;


    [Header("Gain")]
    public float gainSpeed = 20f;

    public bool IsFull =>
        currentCharge >= maxCharge;



    public bool IsCoolingDown =>
        cooldownTimer > 0f;



    void Update()
    {
        if(cooldownTimer > 0)
        {
            cooldownTimer -= Time.deltaTime;
        }
    }


    public void AddMomentum(float amount)
    {
        currentCharge += amount;

        currentCharge = Mathf.Clamp(
            currentCharge,
            0,
            maxCharge
        );
    }


    public void Consume()
    {
        currentCharge = 0;
    }
}