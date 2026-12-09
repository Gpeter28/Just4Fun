# Playground 中的 Timeline 电梯

打开 `Assets/Scenes/Playground.unity` 并点击 Play。新增对象位于 `GDC_TimelineLift` 下，平台中心在世界坐标 `(4, 0.1, 4.5)`。它复制原电梯的网格、材质和碰撞体，玩家使用场景已有的 `PlayerArmature`、第三人称镜头、交互提示和对话窗口。

## 体验流程

1. 出生点向前找到「[新电梯] 与维修员通话」。靠近授权终端按 F，在原对话 UI 选择「开始检修」，继续到对话结束。选择「稍后再来」会保留未授权状态。
2. 靠近左右两个供电机关，分别按 F 接通。它们位于 `(1, 0.48, 3)` 和 `(7, 0.48, 3)`。
3. 走上新平台，选中「[新电梯] 上行 / 返回」并按 F。平台先警示一秒，然后上升六秒。
4. 平台与现有建筑约 6.016 米高的上层对齐，到站事件触发维修员对话。结束对话后可走上建筑，也可留在平台上按 F 返回。
5. 停止并重新进入 Play Mode，可以重新体验授权和供电流程。

左上角显示本流程的目标和供电状态。F 提示沿用现有的交互列表，多个物件同时可交互时可以用鼠标滚轮切换。

## GDC 的思路怎样用在这里

参考 Evan Moran（Bungie）在 GDC 2018 的《Walking, Talking, and Projectiles: Storytelling Tools in 'Destiny 2'》，其中第 12 页介绍了任务脚本、场景编排和 Timeline 的分工。[官方演讲页面](https://www.gdcvault.com/play/1025526/Walking-Talking-and-Projectiles-Storytelling) · [演讲 PDF，第 12 页](https://media.gdcvault.com/gdc2018/presentations/Moran_Evan_Walking_Talking_And_Projectiles.pdf#page=12)

本实现将条件编排写成 C#，在 Unity Timeline 中编辑平台的运动曲线。该分享提供的是系统分工思路，本例的电梯实现是针对 Just4Fun 的工程选择。

```mermaid
flowchart TD
    A[原 F 键交互系统] --> B[授权终端]
    B --> C[原 DialogueSystem 显示剧情选择]
    C --> D[确认授权节点并等待对话结束]
    D --> E[A、B 机关接通]
    E --> F[关卡流程检查玩家已登梯]
    F --> G[电梯接受明确目标楼层]
    G --> H[警示与 Timeline 平台运动]
    H --> I[Arrived 到站事件]
    I --> J[原 DialogueSystem 播放到站剧情]
```

| 文件 | 职责 |
| --- | --- |
| `Assets/Scipts/PlaygroundLift/PlaygroundLiftFlow.cs` | 保存授权、机关和关卡阶段，监听剧情结果并请求发车，到站后触发下一段剧情 |
| `TimelineLiftDevice.cs` | 管理 Ready、Warning、Travelling 状态，拒绝忙碌请求，推进 Timeline 并报告到站 |
| `PlaygroundLiftControl.cs` | 将原交互系统的请求转给指定机关或电梯流程 |
| `PlaygroundLiftHud.cs` | 显示流程目标和供电状态 |
| `PlatformTravel.playable` | Timeline 资产。AnimationTrack 绑定复制的原电梯模型 |
| `PlatformHeight.anim` | 一秒警示停留后，六秒缓入缓出上升的局部坐标曲线 |
| `Assets/Dialogue/lift_briefing.json` | 授权和拒绝两种剧情分支 |
| `Assets/Dialogue/lift_arrival.json` | 上层到站后播放的对话 |

在 Inspector 选中 `GDC_TimelineLift`，可查看关卡流程、装置和 PlayableDirector 的引用。打开 `PlatformTravel.playable` 可查看平台轨道。当前装置会主动采样 Timeline，运行时由装置推进时间。上行正向采样，下行反向采样，两个方向都有警示等待。

## 平台怎样带动原角色

原 `ThirdPersonController` 已有载人逻辑，角色向脚下做 SphereCast，取得平台本帧的世界位移，再加入 `CharacterController.Move`。本次在这一个入口增加对 `TimelineLiftDevice` 的识别。

新装置先记录平台本帧运动前的位置，再调用 `PlayableDirector.Evaluate` 应用动画，计算 `DeltaPosition`，同步碰撞体。角色随后读取位移，与玩家输入、跳跃和重力一起移动。平台保持原来的尺寸、碰撞体和材质。

发车条件使用平台碰撞体世界包围盒，确认玩家脚下位置在平台范围内。机关负责记录接通事实，关卡流程负责同时检查授权和双机关。各装置的运动逻辑无需知道剧情文本。

## 你的原实现哪里值得改

你的 `ElevatorSystem` 使用插值改变平台位置，再把平台位移加给角色。这对垂直平移电梯是可行的。新实现的主要区别在运行控制和内容编排。

| 方面 | 原实现 | 本次实现 |
| --- | --- | --- |
| 位移来源 | Update 中计算 Lerp | Timeline 的 AnimationTrack 与动画曲线 |
| 启动命令 | MoveElevator 切换目标 | TryTravel 接收明确的目标楼层 |
| 重复请求 | 移动中也会重新记录起点和清零计时 | 仅 Ready 状态接受新行程 |
| 剧情接入 | 外部直接调用运动方法 | 授权节点、对话结束、双机关和登梯共同决定能否启动 |
| 到站结果 | 保存停靠点 | 发布 Arrived，流程据此触发到站剧情 |
| 载人 | 原角色读取平台位移 | 原角色同一移动入口读取新装置的位移 |

原代码中 `MoveFromTo` 每次都会清零计时，连续操作会重启移动。原场景配置为 10 单位 / 0.5 秒，30 FPS 时每帧约移动 0.67 单位，脚下探测能否持续命中需要特别验证。新平台的较慢行程降低了这方面的要求。

原代码同时写 `transform.position` 和 `rb.position`，效果接近逐帧传送。若后续需要运输动态刚体或让平台推挤角色，应围绕固定物理步与运动学 Rigidbody 重新验证。当前 Timeline 实现服务单人 CharacterController 的垂直平台，旋转平台、跳离惯性和网络同步还需各自的处理。

## 验证

本轮使用原 Playground、原 PlayerArmature 和实际 DialogueSystem，在 Play Mode 中通过原 Interactable / InteractionManager 入口推进授权、机关与电梯。验证包含拒绝授权、单机关缺失、平台外发车、运行中重复请求、角色随平台上升和下降，以及到站触发实际对话。自动操作通过业务调用与定位角色完成，键盘手动完整走图尚未验证。
