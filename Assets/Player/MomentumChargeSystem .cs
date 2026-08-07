using UnityEngine;
// 动量槽脚本  
public class MomentumChargeSystem : MonoBehaviour
{


    [Header("Charge")]
    public float maxCharge = 100f;
    public float currentCharge;

    [Header("Gain")]
    public float gainSpeed = 20f;

    public bool IsFull =>
        currentCharge >= maxCharge;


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