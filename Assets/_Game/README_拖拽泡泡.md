# 拖拽透明圆与弹性泡泡

直接运行现有场景，按住我方可行动角色拖拽即可。

- 角色周围的大透明圆表示最大拖拽范围，尺寸读取现有 `PlayerInputController.maxDragDistance`。
- 小泡泡包围选中的角色并朝鼠标方向拉伸，另一端保留在角色后侧。拖拽距离越大，泡泡越长、尖端越收窄；超过最大拖拽距离后形变封顶。
- 轮廓带淡蓝白描边、柔光和上侧高光，内部半透明。角色原图、红蓝阵营圈与属性 UI 保持可见。
- 泡泡朝鼠标方向伸展，发射方向和虚线瞄准仍与鼠标拖拽方向相反。
- 松手、右键/Escape 取消、失去焦点、无法继续选择或禁用输入时隐藏。
- 只更新独立显示网格，不移动角色，不增加碰撞体，不修改发射冲量或瞄准反弹逻辑。

## 调整参数

选择 `_Game/Resources/DragBubbleSettings.asset`：

| 参数 | 用途 |
| --- | --- |
| Enable Effect | 整体开关 |
| Range Radius Scale | 大圆半径相对最大拖拽距离的比例，默认 1.05 |
| Range Fill / Range Rim | 大圆内部和边缘颜色，A 为透明度 |
| Bubble Radius Scale | 初始泡泡半径相对角色碰撞半径的比例，默认 1.35 |
| Tip Narrowing | 拉伸末端收窄程度，默认 0.12；越小越圆润 |
| Rim Width | 世界单位的泡泡边缘半宽，默认 0.018 |
| Bubble Fill / Bubble Rim | 泡泡内部和边缘颜色，A 为透明度 |

`PlayerInputController` 自动创建 `DragAimBubble` 组件，无需手动绑定。几何图形在运行时生成，未使用额外贴图。
预览：`Tests/DragBubblePreview.png`（接近满力）、`Tests/DragBubbleWeakPreview.png`（弱拉）。
