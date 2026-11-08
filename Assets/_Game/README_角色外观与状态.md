# 角色外观与状态切换

运行现有 `Scenes/SC_Battle.unity` 即可。使用你已配置在每个 `UnitActor` 上的三张图片，不需要重新绑定或重建角色。

| 字段 | 显示时机 |
| --- | --- |
| Head Sprite | 普通状态、停稳、取消拖拽、复活或重开 |
| Drag Sprite | 鼠标按住选中角色、拖拽瞄准期间 |
| Dizzy Sprite | 实际运动时，包括主动发射、被撞动、加速地块和接力推力 |

拖拽优先于运动状态。发射时立即解除拖拽并切换运动图。
运动状态根据刚体速度判断，敌我双方一致；时停期间速度仍然保留，因此运动角色保持眩晕图。
死亡之后不再更新外观和缩放，让旋转飞出动画独立完成；复活后恢复普通外观。

## 大小与颜色

`UnitActor` Inspector 新增以下参数：

- **Visual Size Ratio**：默认 `1.15`，图片最长边为碰撞体直径的 1.15 倍。想让角色更大可以适当调高。
- **Dizzy Enter Speed**：默认 `0.2`，超过此速度进入眩晕状态。
- **Dizzy Exit Speed**：默认 `0.1`，减速至此值或以下时回到普通状态，避免低速抖动反复切图。

只调整 `Visual` 子物体的尺寸、位置和 Sprite，不缩放角色根节点，不修改 CircleCollider2D 的半径、偏移或物理材质，也不改刚体质量。
按每张 Sprite 的实际尺寸等比适配并居中，不要求图片具有相同的分辨率或 Pixels Per Unit。
新素材使用白色渲染色，保留图片原色；旧占位小球的 `Eye_Left`、`Eye_Right` 渲染器自动隐藏。

接力 UI 继续读取 `HeadSprite` 作为头像，不会随场上眩晕/拖拽状态改变头像。
没有设置某张状态图时回退到普通图；没有设置 `HeadSprite` 时才使用 `UnitData.sprite` 的旧外观。

## 半透明阵营圆环

每名角色自动显示一圈柔边、带圆润高光的泡泡圆环：我方蓝色、敌方红色。圆环在角色图片后方，不改变图片原色，不参与碰撞。
它与外侧绿色粗旋转行动箭头独立，角色用过行动后仍保留阵营颜色；接力隐藏 UI 时也保留阵营识别。
死亡时圆环隐藏，复活后自动恢复，不会在死亡位置留下空圈。

`UnitActor` Inspector 的“半透明阵营圆环”可调整：

- **Show Team Ring**：开关。
- **Team Ring Size Ratio**：外径相对角色图片最长边的比例，默认 `1.25`。
- **Player Ring Color / Enemy Ring Color**：双方颜色，颜色选择器的 **A** 控制透明度，默认 `0.55`。

运行时自动创建 `UnitTeamRing` 组件及 `TeamColorRing` 视觉子物体。只创建显示网格，不添加碰撞体、不缩放角色根节点。
当前阵营圆环效果预览：`Tests/TeamRingsPreview.png`。

运行中可读取 `unit.VisualState`，或在代码修改素材字段后调用 `unit.RefreshAppearance()` 立即刷新。平常会自动每帧检查，无需其它控制脚本手动切图。

运行截图：`Tests/CharacterNormalPreview.png`、`Tests/CharacterStatesPreview.png`。
验证入口：`TuanziArena.Editor.CharacterAppearanceChecks.RunBatch`，仅供隔离 Unity 工程的批处理使用，结束后会退出编辑器。
