# 地图与碰撞边界

- 战斗场景：`Assets/Scenes/SC_Battle.unity`、`SC_Battle 2.unity`、`SC_Battle 3.unity`。三张图共用相同地图底图和外围碰撞边界，机关布局各自保留。
- 地图对象：`Arena/Background`，Sprite 使用 `Assets/_Game/Resources/UI/地图.png`，颜色为纯白。当前以 SC_Battle 的预设为准：位置约 (-0.51, 0)，XY 缩放 1.3251662。摄像机位置约 (-0.61, 0.2, -10)，Orthographic Size 为 4.6，视野高度为 9.2；底图高度约 12.47，因此外围草地被镜头裁掉，保留用户设定的战斗区构图。
- 碰撞边界：`Arena/Background/MapBoundary` 的 `Edge Collider 2D`，沿栅栏与灌木的内侧闭合，中间草地可以自由移动。边界跟随 Background 一起移动、缩放。
- 旧的四面 `TemporaryWall_*` 和 `CenterLine` 已停用；上下两个尖刺已移到新边界内侧。

## 编辑器与构建中的地图差异

从开始界面进入会随机选择三张图；编辑器直接 Play 当前战斗场景只运行当前图。此前只修改了 SC_Battle 的背景和边界变换，另外两张图仍使用旧的 0.9776833 背景缩放，导致构建随机到另外两张时露出外围草地，碰撞边界也与新底图的围栏错开。现已把另外两张的 Background 和 MapBoundary 变换同步为 SC_Battle 的配置；三张相机参数原本相同。

以后调整共同的地图底图时，请同步三张图的 Background 及其 MapBoundary 子物体变换，并保存场景。MapBoundary 当前带有用户手工调整的约 0.7546223 局部缩放和位置偏移，不要直接重置为 1。编辑器 Game 视图可选 16:9 与常用 Windows 1920×1080 比较；只修改分辨率不会修正不同场景中保存的地图缩放。修改项目后需要重新 Build，旧的 exe 不会自动更新。

## 微调边界

选中 `MapBoundary`，在 Inspector 的 `Edge Collider 2D` 中点击 **Edit Collider**，在 Scene 视图拖动顶点。`Edge Radius` 控制边缘厚度，当前换算到世界空间约为 0.04。

首尾两个顶点必须重合才能封闭边界；如果修改闭合位置附近的顶点，还要让 `Adjacent Start Point` 对应倒数第二个顶点、`Adjacent End Point` 对应第二个顶点，保持接缝的碰撞法线连续。

边界是实际物理碰撞体，现有瞄准反弹和复活位置检查会自动使用它。不要给整块草地添加实心 Polygon Collider，否则草地内部也会阻挡角色。
