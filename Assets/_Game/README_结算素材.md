# 结算界面素材

预制体：`Assets/_Game/Resources/UI/PF_BattleResultUI.prefab`。

图片目录：`Assets/_Game/Resources/UI/ResultArt`。使用内置 imagegen 根据提供的参考图提取并补全透明图片，提示词记录在该目录的 `制作提示词.md`。

| 图片 | 用途 |
| --- | --- |
| ResultPanel.png | 樱花、栅栏、草丛和比分内框组成的底板 |
| ResultHeaderBlue.png | 蓝紫色菱格“对局结束”顶栏，包含星章 |
| ResultHeaderRed.png | 红色菱格“对局结束”顶栏，包含星章 |
| ResultVictory.png | 蓝色“胜利！”字样 |
| ResultDefeat.png | 红色“失败！”字样 |
| ResultRestart.png | 蓝色爪印“再来一局”按钮 |

胜负共用底板和按钮。`BattleResultUI.Show` 会同时切换顶栏与胜负字样，说明文字也随胜负更新；我方/敌方比分由真实对局数据填入，不固定为参考图中的 6 比 4。

## 更换与编辑

双击预制体进入 Prefab Mode，主要内容位于 `ResultOverlay/ResultCard`：

- `Card`：底板图片。
- `Accent`：顶栏图片；胜负切换所用图片在根节点 `BattleResultUI` 的 `Victory Header / Defeat Header` 中配置。
- `OutcomeArtwork`：胜负字样；替换根节点的 `Victory Title / Defeat Title`。
- `Subtitle`：说明文字。
- `PlayerLabel / EnemyLabel`：阵营标签。
- `PlayerScore / EnemyScore / Dash`：实时比分文字，可调整字体、字号、颜色和 Outline 描边。
- `RestartButton`：按钮图片与 Button 组件；仍由代码绑定原来的重新开始功能。

旧的程序绘制装饰节点已停用；旧 `Title` Text 保留为无图片时的备用显示，不与图片标题叠加。Image 颜色保持白色，以显示素材原色。

底板尺寸为 760 × 660（Canvas 参考分辨率 1280 × 720），动画沿用原来的暂停中弹出效果。音效仍使用已绑定的获胜、失败、按键反馈。

`Tools/Tuanzi/Apply Result Artwork` 可重新应用这套布局和素材，会覆盖结算预制体对应节点的布局。平时直接编辑预制体即可；无需反复运行此菜单。
