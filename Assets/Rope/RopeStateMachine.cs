// 【声明】定义一个公共类，名为 RopeStateMachine，用于管理绳子的状态机逻辑
public class RopeStateMachine
{
    // 【字段】持有当前状态的引用，接口类型为 IRopeState，方便实现多态切换
    public IRopeState currentState;

    // 【方法】公共切换状态方法，接收一个实现了 IRopeState 接口的新状态对象
    public void SwitchState(IRopeState newState)
    {
        // 【安全调用】如果当前状态不为 null，则调用其 Exit 方法，执行当前状态的清理/退出逻辑
        currentState?.Exit();

        // 【赋值】将传入的新状态赋值给当前状态变量，正式完成状态引用的更替
        currentState = newState;

        // 【调用】由于上一步已赋值，此处直接调用新状态的 Enter 方法，执行新状态的初始化/进入逻辑
        currentState.Enter();
    } // 【结束】SwitchState 方法作用域结束

    // 【方法】公共更新方法，通常在游戏的主循环（如 Unity 的 Update）中被每帧调用
    public void Update()
    {
        // 【安全调用】如果当前状态不为 null，则调用其 Update 方法，执行当前状态的每帧逻辑更新
        currentState?.Update();
    } 
} 