# 场景音乐与随机选图

在 Project 中选中 `Assets/_Game/Resources/GameMusicSettings.asset`，直接在 Inspector 拖音乐：

| Inspector 位置 | 对应场景 |
| --- | --- |
| Start Menu → Clip | SC_Start 开始界面 |
| Battles → Element 0 → Clip | SC_Battle |
| Battles → Element 1 → Clip | SC_Battle 2 |
| Battles → Element 2 → Clip | SC_Battle 3 |

四个 Clip 默认留空，等你拖入自己的 AudioClip。音乐文件可以放在任意 Assets 文件夹，不必放进 Resources。建议退出 Play 模式后配置，这样修改会保存。

- **Master Volume**：所有背景音乐的音量，默认 0.5。原有 `GameAudioSettings` 继续独立控制操作音效。
- **Volume**：单个场景音乐的音量，最终音量是它乘以 Master Volume。
- **Crossfade Seconds**：切换曲目的交叉淡入淡出时间，默认 1 秒；设为 0 即立即切换。
- **Mute**：仅静音背景音乐。

音乐自动循环。开始界面进战斗、战斗返回开始界面、直接运行任意战斗场景，都根据当前场景选择 BGM。多个场景配置同一首曲目时保持播放进度。未配置音乐的场景会淡出到安静。时停、死亡特写、比分与结算暂停不会停止 BGM，也不影响渐变计时。

点击「开始游戏」后，从 Battles 中三个可加载场景等概率选一个。每次从开始界面点击都会重新随机，可能连续抽到同一张图；重复点击在加载完成前被锁定。

胜利或失败后点击「再来一局」，会排除刚结束的地图，从另外两张地图中等概率选一张并完整加载，保证相邻两局地图不同。新局比分、角色血量、出生位置、行动次数和地图机关随新场景重新初始化，我方先手；结算暂停也会解除。音乐自动交叉淡入淡出到新场景对应的 BGM，仍使用本配置中已拖入的音乐。若配置中没有另一张可加载地图，会保留结算界面并在 Console 提示原因，不会悄悄重开同一张图。

当前 SC_Start 场景里，你已隐藏两个按钮并添加「点击任意键进入」提示。因此也支持任意键或鼠标点击进入随机战斗。重新显示 StartGameButton 后，自动恢复按钮操作；该兼容入口可在 StartMenuUI 的 Any Key When Start Button Hidden 中关闭。

`GameMusic` 在运行时自动创建并跨场景保留，无需给场景手动挂音源。`PF_StartMenu` 的 `StartMenuUI → Music Settings` 已指向此配置；不要另建同名 Resources 配置。

Build Settings 中启用了 `SC_Start` 和三个战斗场景，开始界面排在第一位。以后新增场景，需要同时加入 Build Settings 并添加到 Battles；Scene Path 填写包含 `.unity` 的完整项目路径。
