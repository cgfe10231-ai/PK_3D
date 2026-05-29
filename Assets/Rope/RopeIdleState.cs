using UnityEngine; 
// 射线检测  缓冲读取  命中目标  切换目标 衔接swing脚本
public class RopeIdleState : IRopeState
{
    private RopeController rope;

    // 【私有字段】缓存当前被锁定的绳子目标点组件，用于控制高光显隐
    private RopePoint currentTarget;

    // ===== 检测缓冲 =====
    // 【私有字段】倒计时计时器，用于记录准星离开目标点后的流逝时间
    private float targetLoseTimer;

    // 【私有字段】缓冲宽限总时间（0.12秒），防止玩家准星因微小抖动瞬间丢失目标，提升操作手感
    private float targetLoseGrace = 0.12f;

    public RopeIdleState(RopeController rope)
    {
        this.rope = rope;
    }

  
    // 【生命周期】进入空闲状态时调用
    public void Enter()
    {
        // 【状态解除】关闭绳子对运动的接管，恢复玩家正常的移动控制权
        rope.player.ropeOverrideMovement = false;
    } // 【结束】Enter 方法结束

   
    public void Update()
    {
        // 【核心调用】执行每帧的射线检测与目标点筛选逻辑
        DetectRopePoint();

        // ===== 开始摆荡 =====
        // 【条件判定】如果当前有成功锁定的有效目标点
        if (currentTarget != null)
        {
            // 【输入判定】检测玩家是否在当前帧按下了鼠标右键（键位1）
            if (Input.GetMouseButtonDown(1))
            {
                // 【状态引发】执行开始摆荡的初始化与状态切换
                StartSwing();
            } 
        } 
    } 

    // 【生命周期】离开空闲状态时调用
    public void Exit()
    {
        // 【清理调用】调用清除目标逻辑，确保离开状态时高光正确关闭，引用清空
        ClearTarget();
    } // 【结束】Exit 方法结束

    // 【私有方法】处理核心的射线检测、缓冲倒计时以及目标动态切换逻辑
    void DetectRopePoint()
    {
        // 【射线构建】以玩家相机的世界坐标为起点，相机正前方为方向，创建一条视线射线
        Ray ray = new Ray(
            rope.player.playerCamera.transform.position,
            rope.player.playerCamera.transform.forward);

        // 【结构体定义】声明一个射线命中信息变量，用于接收物理引擎返回的碰撞数据
        RaycastHit hit;

        // 【调试绘制】在 Scene 视图中绘制一条长50米、绿色的调试射线，方便开发者预览瞄准方向
        Debug.DrawRay(
            ray.origin,
            ray.direction * 50f,
            Color.green);

        // 【局部变量】定义一个临时的目标点变量，默认设为 null，用于存储本帧的射线结果
        RopePoint newTarget = null;

        // ===== 检测 =====
        // 【物理射线】发射一颗长度50米、只对指定绳子图层（ropeLayer）生效的物理射线
        if (Physics.Raycast(
            ray,
            out hit,
            50f,
            rope.player.ropeLayer))
        {
            // 【组件获取】从射线击中的碰撞体上获取挂载的 RopePoint 脚本组件
            newTarget =
                hit.collider.GetComponent<RopePoint>();

            // 【调试日志】在控制台打印成功命中目标点的文本信息
            Debug.Log("命中 RopePoint");
        } // 【结束】if 射线检测判定结束

        // ===== 命中目标 =====
        // 【条件判定】如果本帧确实照到了带有 RopePoint 组件的物体
        if (newTarget != null)
        {
            // 【缓冲重置】只要射中，就瞬间将丢失计时器刷新回最大宽限时间（0.12秒）
            targetLoseTimer = targetLoseGrace;

            // 新目标
            // 【条件判定】如果本帧命中的目标和上一帧缓存的目标不是同一个（说明玩家转动了视线切换了目标）
            if (newTarget != currentTarget)
            {
                // 清旧目标
                // 【条件判定】如果之前已经存在旧的目标点
                if (currentTarget != null)
                {
                    // 【高光解除】将旧目标点的高光材质关闭，还原为普通材质
                    currentTarget.SetHighlight(false);
                }

                // 【引用更新】将本帧获取的新目标点正式赋值给当前的核心目标变量
                currentTarget = newTarget;

                // 【高光激活】开启新目标点的高光材质，给玩家明确的锁定视觉反馈
                currentTarget.SetHighlight(true);
            } 
        } 
        else
        {
            // ===== 未命中 =====
            // 【缓冲递减】射线脱靶时，计时器开始扣减上一帧到本帧消耗的时间（秒）
            targetLoseTimer -= Time.deltaTime;

            // 真正超时才清
            // 【条件判定】当倒计时递减到0或负数时，说明脱靶时间已经超出了宽限期
            if (targetLoseTimer <= 0f)
            {
                // 【条件判定】如果当前依然残留着目标引用
                if (currentTarget != null)
                {
                    // 【高光解除】正式关闭该目标的高光表现
                    currentTarget.SetHighlight(false);
                } // 【结束】内部目标非空判定结束

                // 【完全释放】将核心目标变量置空，玩家正式失去可摆荡的目标
                currentTarget = null;
            } 
        } 
    } 

    void ClearTarget()
    {
        // 【条件判定】如果当前目标点引用不为空
        if (currentTarget != null)
        {
            // 【高光解除】关闭当前目标点的高光
            currentTarget.SetHighlight(false);
        } // 【结束】目标非空判定结束

        // 【清除引用】彻底断开与该目标点的联系
        currentTarget = null;
    } 

    // 【私有方法】初始化摆荡所需参数，并切换到摆荡状态
    void StartSwing()
    {
        // 【数据传递】将当前锁定的目标点实例跨脚本同步给玩家控制器
        rope.currentPoint = currentTarget;

        // 【坐标同步】将目标点的三维坐标作为摆荡悬挂的物理锚点
        rope.grapplePoint =
            currentTarget.transform.position;

        // 【状态标记】在玩家控制器中开启正在摆荡的标志位
        rope.isSwinging = true;

        // 【状态机切换】调用状态机，强行中断当前的 Idle 状态，实例化并进入 Swing 状态
        rope.stateMachine.SwitchState(
            new RopeSwingState(rope));
    } 
} 