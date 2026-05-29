using UnityEngine; // 【引用】引入 Unity 引擎核心命名空间，以使用 MonoBehaviour、MeshRenderer、Material 等组件和类

// 【类声明】继承自 MonoBehaviour，使其可以作为组件挂载到 Unity 的游戏对象（GameObject）上。该类负责管理绳子抓取目标点的逻辑与高光视觉表现
public class RopePoint : MonoBehaviour
{
    // 【特性标签】在 Unity 属性检查器（Inspector）中创建一个名为 "Visual" 的分组标题，方便美术或策划调参
    [Header("Visual")]

    // 【字段】公共的网格渲染器引用，用于在运行时动态修改该目标点的材质（外观）
    public MeshRenderer meshRenderer;

    // 【字段】公共的材质球引用，代表处于普通/闲置（Idle）状态下的材质
    public Material idleMaterial;

    // 【字段】公共的材质球引用，代表被玩家准星瞄准或激活（Target）状态下的高光材质
    public Material targetMaterial;

    // 【生命周期】当游戏对象被加载并第一次启用时，在第一帧更新前由 Unity 自动调用一次的初始化函数
    void Start()
    {
        // 【方法调用】初始化时默认关闭高光，让目标点回归到普通的闲置材质状态
        SetHighlight(false);
    } // 【结束】Start 方法结束

    // 【公共方法】用于控制目标点的高光开关，可被外部逻辑（如玩家的准星射线检测）调用，传入布尔值 on
    public void SetHighlight(bool on)
    {
        // 【防御性代码】安全检查：如果漏了在 Inspector 里拖入 meshRenderer 组件，直接退出，防止报空指针异常（NullReferenceException）
        if (meshRenderer == null) return;

        // 【三元表达式赋值】根据传入的 on。如果是 true 则应用目标高光材质，如果是 false 则应用闲置材质
        meshRenderer.material =
            on
            ? targetMaterial
            : idleMaterial;
    } // 【结束】SetHighlight 方法结束
} // 【结束】RopePoint 类作用域结束