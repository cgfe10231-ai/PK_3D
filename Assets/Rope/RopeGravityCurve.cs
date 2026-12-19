// 功能：评价绳索阶段重力倍率曲线。
// 使用位置：绳索运动状态的 GetGravityProfile，无需挂载。
// 负责：将非负阶段倍率与原重力倍率组合为 GravityProfile。
// 不负责：阶段计算、重力积分、速度修改或状态切换。
using UnityEngine;

public static class RopeGravityCurve
{
    public static GravityProfile Evaluate(RopeData config, float phase)
    {
        GravityProfile profile = GravityProfile.Default;
        float multiplier = Mathf.Max(0f, config.gravityPhaseCurve.Evaluate(phase));
        profile.accelerationScale = config.gravityScale * multiplier;
        return profile;
    }
}
