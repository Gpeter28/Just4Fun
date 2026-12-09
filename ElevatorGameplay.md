# 电梯、机关和剧情触发

这份说明以 Just4Fun 的 `Playground` 为基线。场景里已有可交互的 3D 电梯和第三人称角色。下文的维修员授权、双机关和上层门属于拟新增的演示流程。

## 先看现有电梯

打开 `Assets/Scenes/Playground.unity`。在 Hierarchy 里找到 `Elevator`。它的起点是世界坐标 `(0, 0, 0)`，终点是 `(0, 10, 0)`，移动时间是 0.5 秒。进入 Play Mode，靠近电梯、选中「启动电梯」提示并按 F。站到轿厢地板上再启动，就能观察角色如何跟随。K 是当前脚本里的调试入口。

### F 键怎样让电梯移动

1. [PlayerInteractor](Assets/Scipts/Interaction/PlayerInteractor.cs) 找到附近的 `Interactable`。F 提交当前选中的对象。
2. [ElevatorInteractionHandler](Assets/Scipts/Interaction/ElevatorInteractionHandler.cs) 从交互目标往父级查找 `ElevatorSystem`，调用 `MoveElevator()`。
3. [ElevatorSystem](Assets/Scipts/ElevatorSystem.cs) 选择与上次停靠点相反的目标，每帧用 `Vector3.Lerp` 计算位置，同时记录 `DeltaPosition = 本帧平台位置 - 上帧平台位置`。
4. 到站后，电梯将停靠点写入 `PlayerPrefs`。重进场景时它可能从上层开始，取决于上次停靠位置。

### 角色怎样随电梯一起移动

[ThirdPersonController](Assets/StarterAssets/ThirdPersonController/Scripts/ThirdPersonController.cs) 沿当前重力方向向脚下做球形探测。接地且脚下碰撞体属于电梯时，从电梯读取本帧位移，加到角色自身移动上。两者一起交给一次 `CharacterController.Move`。

```text
电梯先更新位置，计算 DeltaPosition
         ↓
角色探测脚下的电梯碰撞体
         ↓
CharacterController.Move(电梯帧位移 + 玩家输入和重力产生的帧位移)
```

现有电梯用 `DefaultExecutionOrder(-100)` 先计算位移。地板碰撞体需命中角色的 `GroundLayers`。脚下探测决定是否跟随，轿厢范围触发器负责另一件事，即判断玩家是否在允许发车的范围内。角色跳离后如何处理平台惯性、旋转平台如何跟随，都取决于额外的移动规则。这里的演示只做垂直平移。

## 剧情、机关和地图怎样接起来

演示场景采用单人流程。玩家进入检修区触发维修员对话，得到授权后激活两个供电机关。玩家走进轿厢按 F，电梯关门升到上层，满足开门条件后放行。踏入上层区域会再次触发一段剧情。

| 步骤 | 谁负责 | 交给下一步的结果 |
| --- | --- | --- |
| 玩家进入检修区 | 地图里的 Trigger 识别玩家，关卡流程检查当前阶段 | 从 `WaitingForIntro` 进入 `InIntro`，调用 `DialogueSystem.StartDialogue` |
| 维修员授权 | [DialogueSystem](Assets/Scipts/Dialogue/DialogueSystem.cs) 发出节点变化，关卡流程记录结果 | 匹配本段对话和明确的 `access_granted` 节点，正常收尾后解锁操作 |
| 玩家激活 A、B 开关 | 各开关持有自己的启用状态 | 两个开关都开启后，流程进入 `ReadyToBoard`，HUD 更新目标 |
| 玩家登梯并按 F | 关卡流程检查授权、供电、登梯区域及当前电梯状态 | 发出明确的上行请求。轿厢门关闭后开始移动 |
| 电梯到上层 | 电梯报告抵达目标停靠点，地图提供出口就绪状态 | 既已到上层又具备可通行出口时开门 |
| 玩家进入出口区 | 上层 Trigger 在已放行阶段接受首次进入 | 关卡完成，可调用 `SequenceSystem.PlaySequence` 播镜头或起下一段剧情 |

`DialogueEnded(dialogueId)` 表示对话关闭。当前实现遇到缺失节点也会结束对话。授权最好绑定一个明确的剧情结果，比如匹配 `DialogueNodeChanged(dialogueId, nodeId)` 中的成功节点，再等对话收尾。流程需要同时检查当前阶段和对话 ID，避免别处的对话误触发电梯。如果重复进入触发区，或者一次进入带来多次碰撞回调，阶段检查可以防止重复开场。

现有 [SequenceSystem](Assets/Scipts/Sequence/SequenceSystem.cs) 可以用 `start_dialogue` 启动对话，时间轴会继续播放。让关卡流程等剧情结果、门关好或电梯到站，再用时间轴表现灯光、音效和镜头。楼层就绪在灰盒里来自已加载的上层场景。将来做分区加载时，可以换成场景加载和出口初始化结果，保留原来的放行条件。

## 独立演示的实现方案

1. 从 `Playground` 的第三人称配置搭一个独立灰盒场景。场景里放下层、轿厢、上层出口以及剧情、登梯、出口三个触发区。场景引用和剧情 ID 由 Inspector 指定。
2. 对电梯增加明确的目标停靠点命令和到站通知，保留项目原有的 `MoveElevator()` 入口供旧场景使用。演示里的按钮通过关卡流程请求发车。移动中重复发车应返回失败，避免重新计时。演示初始状态固定在下层，使用独立的存档策略。
3. 用一个关卡流程组件编排授权、供电、登梯、关门、到站和放行。电梯不知道剧情 ID，开关不知道楼层，HUD 从流程状态读取当前目标。现有电梯脚下探测继续负责载人。
4. 在 Unity 中从开场实际走到上层。检查对话未授权、仅开启一个开关、人在轿厢外、移动中重复按键、出口未就绪、抵达后离梯，以及重新开始时各装置是否回到一致状态。若后续加入战斗，放行条件再加上遭遇清场，清怪先发生或到站先发生都应得到相同结果。

现状依据是脚本和场景配置。本次尚未进行 Play Mode 验证，独立复合玩法场景待实现。
