using UnityEngine; // 【引用】引入 Unity 引擎核心命名空间，以使用 Vector3、Input、RaycastHit、Mathf 等基础数学与物理类

// 【类声明】实现 IPlayerState 接口，专门负责处理玩家的滑铲（Slide）状态，包含高度减半、斜坡加减速及平滑起身逻辑
public class SlideState : IPlayerState
{
    // 【私有字段】持有玩家控制器的引用，用于读取全局配置、改变高度、调用移动等
    private PlayerController player;

    // 【私有字段】计时器与总持续时间，用于配合滑铲速度曲线（AnimationCurve）进行时间插值
    private float timer;
    private float duration;

    // 【私有字段】滑铲的锁定三维方向，以及进入滑铲前玩家的原始碰撞体高度
    private Vector3 direction;
    private float originalHeight;

    // 【私有字段】复用射线检测的结构体变量，用于存储每帧向下探测地面的碰撞信息
    private RaycastHit hit;

    // 【构造函数】通过依赖注入接收并缓存玩家控制器的实例引用
    public SlideState(PlayerController player)
    {
        // 【赋值】将外部传入的玩家实例缓存到本地
        this.player = player;
    } // 【结束】构造函数结束

    // 【生命周期】进入滑铲状态时执行一次的初始化函数
    public void Enter()
    {
        // 【状态初始化】计时器清零，滑铲总持续时间同步自玩家控制器的配置数据
        timer = 0f;
        duration = player.slideTime;

        // 【状态保存】保存玩家的原始碰撞体高度，方便滑铲结束时还原
        originalHeight = player.baseHeight;

        // 【输入读取】获取玩家当前的原始输入轴数据（不带平滑过滤，响应更敏锐）
        float x = Input.GetAxisRaw("Horizontal");
        float z = Input.GetAxisRaw("Vertical");

        // 【方向组合】结合玩家角色的朝向，将屏幕相对输入转化为基于玩家自身坐标系的世界空间移动方向向量
        Vector3 inputDir = player.transform.right * x + player.transform.forward * z;
        // 【三元方向判定】如果玩家几乎没有输入（原地滑铲），则默认向玩家正前方滑，否则将输入向量归一化作为滑铲方向
        direction = inputDir.magnitude < 0.1f ? player.transform.forward : inputDir.normalized;

        // 【高度缩减】立即将角色的碰撞体高度裁剪为原始高度的 0.5 倍（实现钻低矮通道或躲避高处子弹的视觉与物理效果）
        player.SetControllerHeight(originalHeight * 0.5f);

        // ✅ 冲击FOV
        player.playerCamera.fieldOfView += 8f;
    } // 【结束】Enter 方法结束

    // 【生命周期】每帧执行一次的更新函数
    public void Update()
    {
        // 【输入检测】如果玩家在滑铲期间按下了空格键
        if (Input.GetKeyDown(KeyCode.Space))
        {
            // ExitToStand();
            // 【状态中断】强制打断滑铲，直接调用玩家控制器切入跳跃状态
            player.SwitchToJump();
            // 【提前退出】结束本帧后续逻辑，防止与滑铲位移产生冲突
            return;
        } // 【结束】跳跃打断判定结束

        // 【输入检测】如果玩家已经松开了下蹲键（通常是按住下蹲才能持续滑铲的机制）
        if (!player.isCrouchingInput)
        {
            // 【起身逻辑】调用专门的退出判定方法，决定是恢复站立还是恢复下蹲
            ExitToStand();
            // 【提前退出】结束本帧后续逻辑
            return;
        } // 【结束】下蹲键松开判定结束

        // 【时间累加】计时器加上当前帧的步长时间
        timer += Time.deltaTime;
        // 【比率计算】计算滑铲进度的百分比（0.0 到 1.0 之间）
        float t = Mathf.Clamp01(timer / duration);

        // 【曲线读取】根据滑铲进度百分比，在动画曲线（AnimationCurve）中求值，并乘以基础滑铲速度，实现先快后慢的物理质感
        float baseSpeed = player.slideSpeedCurve.Evaluate(t) * player.slideSpeed;

        // 【斜坡判定】从玩家当前位置向下发射长度为 2 米的射线，检测脚下是否存在地面
        if (Physics.Raycast(player.transform.position, Vector3.down, out hit, 2f))
        {
            // 【斜坡切线计算】通过平面投影，将最初锁定的滑铲方向投影到地面的法线平面上，得到完美的沿斜坡移动的切线向量
            Vector3 slopeDir = Vector3.ProjectOnPlane(direction, hit.normal).normalized;

            // 【坡度系数计算】将斜坡切线与世界向下向量做点积：结果为正代表下坡，结果为负代表上坡
            float slopeFactor = Vector3.Dot(slopeDir, Vector3.down);

            // 【速度初始化】声明最终移动速度变量，初始状态等同于曲线计算出的速度
            float finalSpeed = baseSpeed;

            // 【分支判定】根据坡度系数的正负，决定加速还是减速
            if (slopeFactor > 0)
                finalSpeed += slopeFactor * 10f;   // 下坡加速
            else
                finalSpeed += slopeFactor * 15f;   // 上坡减速

            // 【速度截断】使用 Mathf.Max 保证哪怕在上坡减速极快的情况下，滑铲也有最低 2f 的保底推进速度
            finalSpeed = Mathf.Max(finalSpeed, 2f);

            // 【物理位移】利用 CharacterController 组件，让玩家沿着斜坡切线方向以最终计算出来的速度进行移动
            player.controller.Move(slopeDir * finalSpeed * Time.deltaTime);

            // ✅ 关键：让镜头知道真实速度
            player.currentSpeed = finalSpeed;
        } // 【结束】斜坡射线处理结束

        // ✅ 强制贴地
        player.controller.Move(Vector3.down * 5f * Time.deltaTime);

        // 【时间超时判定】如果时间进度超过或等于 1.0（说明预设的滑铲时间已到）
        if (t >= 1f)
        {
            // 【状态机切换】强制切入标准的下蹲状态（RopeCrouchState 或类似状态）
            player.SwitchToCrouch();
        } // 【结束】超时判定结束
    } // 【结束】Update 方法结束

    // 【私有方法】当玩家主动中断或由于输入取消滑铲时，智能判定起身的姿态
    private void ExitToStand()
    {
        // 【头顶检测判定】如果玩家头顶没有障碍物遮挡（由 CanStand() 方法通过射线检测判断）
        if (player.CanStand())
            // 【状态机切换】头顶安全，直接顺畅切换到奔跑状态
            player.SwitchToRun();
        else
            // 【状态机切换】头顶有天花板等障碍物遮挡，被迫强制切换到下蹲状态，防止穿模
            player.SwitchToCrouch();
    } // 【结束】ExitToStand 方法结束

    // 【生命周期】离开滑铲状态时执行一次的清理函数
    public void Exit()
    {   
        // 【携程启动】开启平滑起身的携程逻辑，防止瞬间变高导致视觉和物理上的突变闪烁
        player.StartCoroutine(SmoothStand());
    } // 【结束】Exit 方法结束

    // 【携程迭代器】用于在多帧之内平滑恢复 CharacterController 的碰撞体高度
    private System.Collections.IEnumerator SmoothStand()
    {
        // 【局部计时】携程本地计时器初始化
        float t = 0f;
        // 【总耗时配置】定义平滑起身花费的时间为 0.15 秒
        float duration = 0.15f;

        // 【高度采样】记录当前（滑铲中）的半矮高度作为插值起点
        float startH = player.controller.height;
        // 【高度采样】将玩家原始的正常站立高度作为插值终点
        float targetH = player.baseHeight;

        // 【循环更新】在携程内部进行 0.15 秒的帧循环
        while (t < duration)
        {
            // 【时间递增】累加每帧的流逝时间
            t += Time.deltaTime;
            // 【进度映射】计算平滑起身的时间比例系数
            float k = t / duration;
            // 【数学公式】应用平滑插值三次方程（SmoothStep 原理：$k * k * (3 - 2k)$），让高度恢复过程带有两头慢、中间快的曲线质感
            k = k * k * (3f - 2f * k);

            // 【线性插值】根据计算出的曲线系数，计算出当前帧应该对应的过渡高度值
            float h = Mathf.Lerp(startH, targetH, k);
            // 【高度应用】将过渡高度动态设置到 CharacterController 上
            player.SetControllerHeight(h);

            // 【帧挂起】将当前携程挂起，等到下一帧继续执行 while 内部逻辑
            yield return null;
        } // 【结束】while 循环结束

        // 【最终校准】携程循环结束后，强行将高度写死为目标站立高度，彻底校准浮点数微小误差
        player.SetControllerHeight(targetH);
    } // 【结束】SmoothStand 携程结束
} // 【结束】SlideState 类作用域结束