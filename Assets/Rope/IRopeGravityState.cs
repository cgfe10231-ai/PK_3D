// 功能：定义绳索状态与统一重力积分的协作接口。
// 使用位置：RopeStateMachine 与五种绳索运动状态，无需挂载。
// 负责：通过 IGravityProvider 提供配置，接收本次 Update 的重力速度增量。
// 不负责：生命周期调度、重力积分或运动计算。
using UnityEngine;

public interface IRopeGravityState : IGravityProvider
{
    void SetGravityDelta(Vector3 delta);
}
