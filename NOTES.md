# MyPaceWB 0.0.2

[简体中文](README.md) · [English](README.en.md) · [编译与测试 / Build and test](BUILD.md)

## 测试记录

- 默认仅在「自己的节奏」生效。在图形设置的「作用范围」中可选择「所有模式」，仅处理房间相机。选择保存在 Balance 节的 AllRoomModes，恢复默认值会回到仅自己的节奏。
- F9 切换时同步淡入淡出曝光和颜色，目标时长 0.24 秒。模式进出使用 0.50 秒的过渡。低帧率时限制单帧变化，过渡会略长。没有改动垂直同步。
- 进入作用范围即开始测光，首次读数最多等待 0.18 秒，之后即使没有读数也会应用手动调节。短时间切回时可复用同一相机最近 2 秒的估计。
- 离线测试覆盖 10、24、30、60、120、144 FPS、F9 快速反向切换、离开作用范围、切换相机和旧取样回调。仍需实机确认视觉效果和按钮文字。

- 本版调整了调色和取样通道的渲染方式。图形设置跟随游戏语言，支持简体中文、繁体中文、英语、日语、韩语、巴西葡萄牙语和俄语。
- 使用 Steam 构建 `27492737` 的程序集完成编译和离线测试。尚未在游戏内确认渲染警告、文字布局、帧率或功耗。
- 首页截图来自早期版本，拍摄相隔约 3 秒。校正图使用自动强度 70%、曝光 −0.35 EV，色温与色调为 0。
- 更新前请移走旧 DLL，尤其是早期编号为 `1.x` 的版本。加载器可能优先选择旧版。配置保存在 `BepInEx/config/local.chill.mypacewb.cfg`。

## 已知问题

模组每隔约 0.85 秒在内存中分析一张 96 × 54 的房间画面，不保存或上传图片。遇到极暗、过亮或色彩单一的场景，可能沿用上次估计的偏色。此时可切到「手动」。拖动滑块会频繁写入配置，极端色温与色调组合可能触及颜色通道上限。

反馈问题时请附游戏版本、界面语言和复现步骤。分享日志前请隐去用户名和本地路径。

## Test notes

- The scope defaults to Side by Side only. All modes applies to the room camera. The setting is saved as AllRoomModes in the Balance section. Reset restores the default scope.
- Color and exposure fade together over a nominal 0.24 seconds for F9 and 0.50 seconds for mode changes. Frame steps are capped at low frame rates. VSync is unchanged.
- Metering begins on entry. If no reading arrives within 0.18 seconds, manual adjustments may proceed. Re-enabling can reuse a same-camera estimate for up to two seconds.
- Offline checks cover 10, 24, 30, 60, 120 and 144 FPS, rapid toggles, scope changes, camera changes and stale readbacks. Visual behavior and button text still need in-game verification.

- This build changes how the color correction and sampling passes render. The settings panel follows the game language in Simplified Chinese, Traditional Chinese, English, Japanese, Korean, Brazilian Portuguese, and Russian.
- Compilation and offline tests passed using assemblies from Steam build `27492737`. Rendering warnings, text layout, performance, and power use still need in-game testing.
- The screenshots were taken about three seconds apart in an earlier build. The corrected image uses 70% auto strength, −0.35 EV exposure, and zero temperature and tint offsets.
- Remove old DLLs before updating. The loader may prefer an earlier build numbered `1.x`. Settings live in `BepInEx/config/local.chill.mypacewb.cfg`.

## Known issues

The mod analyzes a 96 × 54 room image in memory about every 0.85 seconds. It never saves or uploads these images. When very dark, bright, or strongly colored scenes have too few neutral pixels, the last estimate may persist. Try Manual mode in those scenes. Dragging sliders writes settings frequently. Extreme temperature and tint combinations can reach the channel limits.

Include your game build, language, and steps to reproduce when reporting a bug. Redact usernames and local paths from logs.

游戏与截图素材归各自权利人所有。 / The game and its artwork belong to their respective owners.
