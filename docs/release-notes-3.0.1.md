# ClickShow++ 3.0.1

这是一次针对全屏游戏兼容性的修复版本，重点解决无边框全屏识别和游戏内特效触发时的黑屏闪动。

## 修复与改进

- **新增「无边框全屏隐藏」开关**：位于「静默」页面，默认开启。使用 DWM 实际可见边界判断覆盖整块显示器（包括任务栏区域）的无边框窗口，不再只要求 `GetWindowRect` 与显示器矩形严格相等。
- **避免普通最大化窗口误判**：任务栏自动隐藏时，普通带标题栏与可调整边框的最大化窗口也会覆盖整块显示器；现已将这类窗口排除，避免静默误伤普通桌面程序。
- **修复无边框全屏游戏中的黑屏闪动**：分层覆盖窗口不再在每次特效出现和结束时调用 `ShowWindow` 显示/隐藏，而是保持透明顶层表面常驻，特效结束只把整体透明度清零；点击、滚轮、浮标和拖尾窗口均预热保留，避免每次触发都切换 DWM 呈现路径。
- **修复透明覆盖层的命中测试**：`WindowFromPoint` 会返回可见但全透明的分层窗口。现已统一跳过 ClickShow 自己的透明层，确保预览区点击、任务栏排除、前台程序抓取、滚轮定位与拖尾遮挡判断取得真实的下层窗口。

## 实机验证

- 在《杀戮尖塔 2》（Vulkan / 无边框全屏）中验证了点击、长按、特效结束后的窗口状态以及无边框全屏识别；
- 临时开启 Windows 任务栏自动隐藏，确认普通最大化窗口会覆盖整块显示器，并验证新判定不会再把它当成无边框全屏；测试后已恢复任务栏设置；
- Debug / Release 构建：0 warning / 0 error；
- 自动化测试：368/368 通过。

## 下载

| 文件 | 大小 | 运行环境 |
|---|---:|---|
| `ClickShow-Setup-3.0.1.exe` | 约 63.9 MB | 自带 .NET 运行时 |
| `ClickShowPlusPlus-Portable-3.0.1.zip` | 约 63.4 MB | 解压即用 |
| `ClickShow-Setup-3.0.1-lite.exe` | 约 2.3 MB | 需要 .NET 8 桌面运行时（x64） |
| `ClickShowPlusPlus-Portable-3.0.1-lite.zip` | 约 369 KB | 同上 |

## 校验值（SHA256）

```text
ClickShow-Setup-3.0.1.exe
8A8994982CA8723ADADFE49EAE33ABFC0588E74694894D030FEB2977360EB8C4

ClickShowPlusPlus-Portable-3.0.1.zip
5A22F177C1D24B6AB0E49107A451771708EFBCE6BB83C3B89413B9EAD260B083

ClickShow-Setup-3.0.1-lite.exe
190C112DB6854B5D550697DB0F51FD7E6BC38158ABE263AD746794DDA0C2548E

ClickShowPlusPlus-Portable-3.0.1-lite.zip
2DA518465F9A8891517C07255A2ACCE115CE43E3C3284995F055EC263C950FAB
```

---

安装器继续支持自定义安装路径、桌面与开始菜单快捷方式，以及覆盖升级并保留 `%APPDATA%\ClickShow` 中的个人设置。旧配置缺少新字段时会自动启用「无边框全屏隐藏」。
