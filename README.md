# MyPaceWB · 自动白平衡

**简体中文** · [English](README.en.md)　｜　Windows x64 · 0.0.2 测试版

为《放松时光：与你共享 Lo-Fi 故事》的房间画面自动校正偏色。默认仅在[「自己的节奏」](https://store.steampowered.com/app/3718890/)生效，也可以在「白平衡 → 作用范围」选择「所有模式」。色温、色调和曝光均可手动调节。

| 原画 | 自动强度 70% · 曝光 −0.35 EV |
| :---: | :---: |
| [![原画，聪音在床边读书](assets/before-preview.png)](assets/before.png) | [![校正后，脸部偏青减轻，白衣亮度降低](assets/after-preview.png)](assets/after.png) |

## 安装

| 你的情况 | 选哪个包 |
| --- | --- |
| 未安装 BepInEx | `Full` 完整包，包含 BepInEx 5 |
| 已安装 BepInEx 5 或更新模组 | `Plugin` 仅插件包，保留现有加载器 |

1. 退出游戏。在 Steam 库右键游戏，选择 **管理 → 浏览本地文件**。
2. 如果装过旧版，把旧的 `MyPaceWB*.dll` 移到 `BepInEx/plugins` 以外。
3. 把压缩包里的内容解压到 `Chill With You.exe` 旁边，合并同名文件夹。

## 使用

- **F8**　打开设置 → 图形 → 白平衡
- **F9**　切换原画与校正画面

---

这是一个使用 OpenAI Codex 开发的非官方模组。欢迎在 [GitHub Issues](https://github.com/niujiao1121/MyPaceWB/issues) 反馈问题或提出建议。
