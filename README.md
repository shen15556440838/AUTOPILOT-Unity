# AUTOPILOT 智驾测试场 · v1.2

这是一个 Unity 2D 三车道驾驶游戏。单关模式可以直接选择第 1 至 10 关，无尽模式每行驶 150 米提升一档车流强度，最高 10 档。

## 运行工程

1. 在 Unity Hub 中添加包含 `Assets`、`Packages`、`ProjectSettings` 的根目录。工程使用 Unity 2022.3.62f3c1。
2. 等待脚本编译完毕，在 Project 窗口双击 `Assets/Scenes/Main.unity`。
3. 点击 Play，在 Game 窗口选关。场景中的 AUTOPILOT 对象会在运行时创建车辆、道路和界面。
4. 若要构建 Windows x64 版本，安装对应的 Windows 构建模块，使用菜单 **AUTOPILOT → 2. 构建 Windows 版本**。构建脚本会重新生成 Main.unity，修改过场景时请先另存备份。成品位于 `Build/AUTOPILOT/`。

## 键位与规则

| 场合 | 操作 |
| --- | --- |
| 选关 | 点击关卡卡片，或用方向键选择后按回车。E 进入无尽模式。 |
| 行驶 | A、D 或左右方向键换道。空格触发制动，消耗 45 点能量。 |
| 暂停 | Esc 暂停或恢复。暂停后 R 重试，Q 返回菜单。 |
| 结算 | R 重试，Esc 返回菜单。通过第 1 至 9 关后可以按 N 前往下一关。 |

观察前车转向灯，提前留出并线空间。蓝色护盾抵挡一次碰撞，绿色电池补满能量并清除制动冷却，金色时钟使车流缓速 3 秒。连续收集数据球可获得最高 5 倍连击。

## 阅读源码

- [GameBootstrap.cs](Assets/Scripts/GameBootstrap.cs) 创建运行时对象。
- [GameManager.cs](Assets/Scripts/GameManager.cs) 管理状态、模式、计分、碰撞与记录。
- [StageConfig.cs](Assets/Scripts/StageConfig.cs) 保存各关里程、速度、车距和概率。
- [PlayerCar.cs](Assets/Scripts/PlayerCar.cs) 处理换道、制动和增益。
- [WorldSystems.cs](Assets/Scripts/WorldSystems.cs) 决定车流和道具的生成位置。
- [WorldObjects.cs](Assets/Scripts/WorldObjects.cs) 控制车辆移动、打灯并线与拾取物。
- [UIManager.cs](Assets/Scripts/UIManager.cs) 处理选关、行驶信息和结算界面。
- [BuildGame.cs](Assets/Editor/BuildGame.cs) 提供场景生成和构建菜单。

