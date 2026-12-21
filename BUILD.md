# 本地编译与离线测试 · Build and test locally

[简体中文](README.md) · [English](README.en.md)

## 准备环境 · Prerequisites

本版用 Windows x64、Steam 构建 `27492737`、Unity `2022.3.62f2` 和 BepInEx `5.4.23.6` 编译。请从自己的游戏安装目录引用程序集。仓库不包含游戏文件。

This test build targets Windows x64, Steam build `27492737`, Unity `2022.3.62f2`, and BepInEx `5.4.23.6`. Use the managed assemblies from your own installation. The repository contains no game binaries.

## 编译 · Compile

在仓库根目录打开 PowerShell，把第一行改为本机游戏目录。脚本只在仓库的 `build/` 下生成文件，不会安装插件或启动游戏。

Open PowerShell in the repository root and edit the first line to point to the game folder. The commands write to `build/` in this repository. They leave the game installation untouched and do not launch the game.

```powershell
$game = 'C:\Path\To\Chill with You Lo-Fi Story'
$managed = Join-Path $game 'Chill With You_Data\Managed'
$core = Join-Path $game 'BepInEx\core'
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$names = @(
    'mscorlib', 'System', 'System.Core', 'netstandard', 'UnityEngine',
    'UnityEngine.CoreModule', 'UnityEngine.IMGUIModule', 'UnityEngine.TextRenderingModule',
    'UnityEngine.InputLegacyModule', 'Unity.RenderPipelines.Core.Runtime',
    'Unity.RenderPipelines.Universal.Runtime', 'Assembly-CSharp', 'VContainer',
    'UnityEngine.UI', 'UnityEngine.UIModule', 'Unity.TextMeshPro', 'R3', 'R3.Unity'
)
$refs = $names | ForEach-Object { "/reference:$managed\$_.dll" }
$src = Get-ChildItem -LiteralPath Source -File -Filter '*.cs' | ForEach-Object FullName
$dir = New-Item -ItemType Directory -Path build -Force
$dll = Join-Path $dir.FullName 'MyPaceWB-0.0.1.dll'
& $csc /nologo /noconfig /nostdlib+ /codepage:65001 /optimize+ /target:library "/out:$dll" "/reference:$core\BepInEx.dll" $refs $src
if ($LASTEXITCODE) { throw 'Plugin build failed' }
```

## 离线测试 · Offline tests

在同一个 PowerShell 窗口继续运行。测试覆盖七种语言、语言切换、数字格式和模组的两个渲染通道。测试不会执行实际 GPU 渲染。

Continue in the same PowerShell session. The tests check seven languages, language changes, number formatting, and both mod rendering passes. They do not exercise the GPU.

```powershell
$check = Join-Path $dir.FullName 'Check.exe'
& $csc /nologo /codepage:65001 "/out:$check" Tests\Check.cs
if ($LASTEXITCODE) { throw 'Test build failed' }
& $check $managed $core $dll
if ($LASTEXITCODE) { throw 'Offline checks failed' }
```

编译产物为 `build/MyPaceWB-0.0.1.dll`。测试通过后，仍需在游戏中确认画面、字体、渲染日志和性能。

The compiled plugin is `build/MyPaceWB-0.0.1.dll`. In-game testing is still needed for image quality, fonts, rendering logs, and performance.
