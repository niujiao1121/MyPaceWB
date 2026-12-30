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
$src = Get-ChildItem -LiteralPath Source -File -Filter '*.cs' | Sort-Object Name | ForEach-Object FullName
$dir = New-Item -ItemType Directory -Path build -Force
$dll = Join-Path $dir.FullName 'MyPaceWB-0.0.2.dll'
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

编译产物为 `build/MyPaceWB-0.0.2.dll`。测试通过后，仍需在游戏中确认画面、字体、渲染日志和性能。

The compiled plugin is `build/MyPaceWB-0.0.2.dll`. In-game testing is still needed for image quality, fonts, rendering logs, and performance.

## 自动构建 · GitHub Actions

`BuildTools/Build.ps1` 在 Windows 上用 PowerShell 7.2+ 运行。它校验所有外部下载的 SHA-256，使用公开依赖和仅供编译的接口声明编译源码，测试测光与布局，再打包 Full 和 Plugin。仅插件包中只有模组 DLL。两个包均不含游戏程序集或编译用的替代程序集。

On Windows with PowerShell 7.2+, run `./BuildTools/Build.ps1` to reproduce the CI build. It verifies SHA-256 hashes of downloaded dependencies, compiles the source with public references and compile-only declarations, tests metering and layout, and checks each ZIP. Neither ZIP contains game assemblies or compile-only references.

## 本机核验与预发布 · Verification and pre-release

先按上面的说明用真实游戏程序集编译并测试，然后用 PowerShell 7 运行下方命令。核对输出后，将对应版本的指纹记录在 `BuildTools/Verified/<版本>.sha256`。该指纹仅忽略编译时间戳和模块 GUID，不会改写插件。实机验证仍需单独完成。

Build and test against the installed game first. Run the following in PowerShell 7 and record the verified fingerprint in `BuildTools/Verified/<version>.sha256`. Only the compiler timestamp and module GUID are ignored. The DLL is never modified. In-game checks are separate.

```powershell
./BuildTools/Get-PluginFingerprint.ps1 -Path ./build/MyPaceWB-0.0.2.dll
```

普通提交和拉取请求只构建。推送 `vX.Y.Z` 标签，或在 main 上提交整条消息恰为 `Release vX.Y.Z` 的发布提交，会在版本、指纹和测试全部通过后，使用 `Releases/vX.Y.Z.md` 创建预发行版。两种触发方法任选其一。

Ordinary commits and pull requests only build. To publish, either push a `vX.Y.Z` tag or push a commit to main whose entire message is `Release vX.Y.Z`. Choose one. The version, local fingerprint and tests must match before GitHub Actions can create the pre-release with notes from `Releases/vX.Y.Z.md`.
