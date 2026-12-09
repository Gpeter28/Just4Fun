# Just4Fun

Just4Fun 是一个用 Unity 和 C# 开发的玩法原型项目。项目包含 3D 第三人称和 2D 横版实验场景，用于练习角色控制、摄像机和游戏系统之间的协作。

## 项目内容

- **3D 第三人称**：基于 Unity Starter Assets 和 Input System，包含角色移动、镜头控制、重力切换和脚步音效。
- **2D 横版实验**：在独立场景中探索横版移动和摄像机跟随。
- **关卡交互**：包含物体交互、对话、事件序列和电梯系统，以及供玩法系统共用的生命值、伤害和全局事件机制。
- **随机路线地图**：生成从起点通往首领房间的分支路线，在地图选择窗口显示房间节点和连线，并支持重新生成。

## 在 Unity 中运行

1. 克隆仓库，在 Unity Hub 中添加项目根目录 `Just4Fun`。
2. 使用 Unity `6000.6.0f1` 打开项目，等待资源导入和包解析完成。
3. 在 Project 窗口打开 `Assets/Scenes/SampleScene.unity`，点击 **Play**。体验 2D 横版实验时，打开 `Assets/Scenes/2DScrolllLogic.unity`。

主要玩法脚本位于 `Assets/Scipts/`，场景位于 `Assets/Scenes/`。系统架构和配置说明见 [System.md](System.md)，电梯玩法见 [ElevatorGameplay.md](ElevatorGameplay.md)。
