# 开始界面

入口场景：`Assets/Scenes/SC_Start.unity`。打开后点击 Play 即可查看。

独立 UI 预制体：`Assets/_Game/Resources/UI/PF_StartMenu.prefab`。所有图片、按钮的位置和大小都可以在 Prefab Mode 中修改。

## 素材与按钮

- `Background`：`Start.png`，保持图片比例并铺满窗口；窗口比例变化时裁切溢出的边缘。
- `Title`：`团子碰碰物语.png`。
- `StartGameButton`：`开始游戏.png`，点击后锁定按钮、淡出菜单，然后从 `SC_Battle`、`SC_Battle 2`、`SC_Battle 3` 中随机选择一张，开始我方先行动的战斗。
- `EndAdventureButton`：`结束冒险.png`，点击后退出游戏；Unity 编辑器中停止 Play 模式。

按钮的 On Click 已持久绑定到预制体根节点的 `StartMenuUI.StartGame` 和 `StartMenuUI.EndAdventure`，不需要手动连接。

## 调整位置与动效

- 选中预制体内对应 Image，修改 RectTransform 的位置和大小；图片已开启 Preserve Aspect，按钮和标题不会被拉伸。
- 根节点 `Canvas Scaler` 参考分辨率为 1920 × 1080，随窗口尺寸缩放。
- `StartMenuUI → Fade Seconds`：开始游戏时的淡出时长，默认 0.25 秒。
- 按钮上的 `MenuButtonFeedback → Hover Scale / Pressed Scale / Response Speed`：悬停缩放、按压缩放、响应速度。
- `StartMenuUI → Music Settings`：随机场景及 BGM 配置，已绑定 `Resources/GameMusicSettings.asset`。四个场景的音乐在该资产的 Clip 栏拖入，详见 `README_场景音乐与随机选图.md`。

## 场景入口

Build Settings 中 `SC_Start` 放在第 0 位，三个战斗场景排在后面，原有其他场景保留。打包后先进入开始界面。

编辑器的 Play 会运行当前打开的场景；想从菜单开始，请打开 `SC_Start`。直接打开 `SC_Battle` 仍可快速测试战斗。

退出功能面向桌面程序。浏览器版本受浏览器限制，不能通过 Application.Quit 关闭网页。
