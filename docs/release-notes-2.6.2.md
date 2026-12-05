# ClickShow++ 2.6.2

这是一次关键修复版本，请使用 **2.6.2** 替换有白屏问题的 2.6.1。

## 修复

- 修复 2.6.1 启动后设置界面全白、只有控件区域可点击的问题；
- 托盘实现从混合的 WinForms `NotifyIcon` + WPF 菜单，替换为专用 WPF `TaskbarIcon`；
- 保留原有 Fluent 托盘菜单，并修复静默启动后首次右键无响应的问题；
- Tooltip、气泡通知和资源管理器重启后的托盘图标恢复统一由 WPF 托盘组件管理。

## 下载

| 文件 | 大小 | 运行环境 |
|---|---:|---|
| `ClickShow-Setup-2.6.2.exe` | 约 62.9 MB | 自带 .NET 运行时 |
| `ClickShowPlusPlus-Portable-2.6.2.zip` | 约 63.6 MB | 解压即用 |
| `ClickShow-Setup-2.6.2-lite.exe` | 约 2.3 MB | 需要 .NET 8 桌面运行时（x64） |
| `ClickShowPlusPlus-Portable-2.6.2-lite.zip` | 约 0.35 MB | 同上 |

## 校验值（SHA256）

```text
ClickShow-Setup-2.6.2.exe
FA2DDD5088D23F6C07E62FB97312700FFA50857949F30F4B671F229D32B8524B

ClickShowPlusPlus-Portable-2.6.2.zip
74EA5053C4D4B0FA2B4427CED8DDCEF5ECC3722EEEDA7AB455EED007ADD752A2

ClickShow-Setup-2.6.2-lite.exe
2B669085D11A3F16B20BCEFDF99C3A38C006992905DEEC6B3D07D9038F078237

ClickShowPlusPlus-Portable-2.6.2-lite.zip
6CA1282F616C35FC9AC3F913D538F71C9D1C8B1AE8FEBD8504A88F110B21B998
```

---

This is a critical replacement for 2.6.1. It fixes the all-white settings window and replaces the mixed WinForms/WPF tray implementation with a dedicated WPF TaskbarIcon while preserving the Fluent tray menu. First right-click, tooltips, balloon notifications, and taskbar-restart recovery are now handled by the WPF tray component.
