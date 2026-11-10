# 瞄准与发射手感

请先退出 Play 模式再修改，避免停止运行后参数被还原。

## 场景设置：Scenes/SC_Battle.unity

在 Hierarchy 搜索 `AimPreview`，查看同名组件：

| 参数 | 当前值 | 作用 |
| --- | --- | --- |
| Max Preview Length | 12 | 满力度时的总长度上限，包含反弹前后两段；拖拽较短时按蓄力比例缩短 |
| Show Bubbles | 开 | 显示拐点、终点泡泡 |
| Bubble Radius Scale | 1.15 | 泡泡大小，相对于角色碰撞半径 |
| Bubble Fill | 淡青，Alpha 0.16 | 内部填充颜色与透明度 |
| Bubble Rim | 浅青白，Alpha 0.78 | 外圈颜色与透明度 |
| Bubble Highlight | 白，Alpha 0.85 | 弧形高光、小星光颜色与透明度 |
| Bubble Rim Width | 0.022 | 边框宽度，世界单位 |

无碰撞时只显示终点泡泡；有一次反弹时显示拐点和终点。两点接近时合并显示，避免透明度叠加。第二次遇到障碍只截断线段，不增加第二次反弹。松手、取消或停用瞄准时泡泡一同隐藏。泡泡只用于显示，不参与碰撞。

在 Hierarchy 搜索 `PlayerInputController`，查看同名组件：

| 参数 | 当前值 | 作用 |
| --- | --- | --- |
| Impulse Per Unit | 10（原为 8） | 每单位拖拽距离的发射冲量；想更有力优先调大它 |
| Max Drag Distance | 2 | 拉到满力的距离，同时参与最大冲量计算 |

最大基础冲量 = Max Drag Distance × Impulse Per Unit，当前为 20。敌方 AI 也使用这个基础上限，三个难度的 50% / 60% / 100% 力度上限仍保留。瞄准线是受长度上限约束的方向提示，不是完整运动距离预测；改变力度或阻力不会自动改变它的上限。

## 角色阻力与个体力度

在 Project 中打开 `_Game/ScriptableObjects/Units`：

- `UD_Heavy`：重型角色。
- `UD_Elastic`：弹性角色。
- `UD_Support`：辅助角色。

三个资产的 `Linear Damping` 当前都为 **1.0**（原为 1.5），越小滑行越远、停止越慢。要调某个角色，请查看该角色 `UnitActor` 上的 `Data` 引用，直接修改对应资产；同一资产的敌我角色会一起变化。

`Launch Multiplier` 是该角色的发射冲量倍率。相同冲量下，`Mass` 越大初速度越小；质量还影响角色间碰撞，单纯增强发射优先调冲量或倍率。

不要只改角色的 Rigidbody2D Drag：初始化时 `UnitActor` 会从 UnitData 的 `Linear Damping` 写回。建议每次小幅调整一个参数，运行体验后再决定下一步。
