# ClickShow++ 2.6.1

这是一次稳定性修复版本，主要解决滚轮反馈与任务栏通知区域之间的冲突，以及静默启动后的托盘首次右键问题。

## 修复

- 滚轮提示层现在只覆盖显示器工作区，不再覆盖任务栏；
- 指针位于任务栏、二级任务栏或通知溢出区域时，不触发滚轮反馈；
- 修复在任务栏图标上滚动时，最右侧通知图标反复刷新、出现又消失的问题；
- 静默启动时提前创建隐藏主窗口句柄，修复首次右键托盘图标可能没有反应的问题。

## 下载

| 文件 | 大小 | 运行环境 |
|---|---:|---|
| `ClickShow-Setup-2.6.1.exe` | 约 62.8 MB | 自带 .NET 运行时 |
| `ClickShowPlusPlus-Portable-2.6.1.zip` | 约 63.5 MB | 解压即用 |
| `ClickShow-Setup-2.6.1-lite.exe` | 约 2.2 MB | 需要 .NET 8 桌面运行时（x64） |
| `ClickShowPlusPlus-Portable-2.6.1-lite.zip` | 约 0.26 MB | 同上 |

## 校验值（SHA256）

```text
ClickShow-Setup-2.6.1.exe
C08DC38C13267554F794E3C79FEEA93F75B124CB37448A1751DAF2F911DB9148

ClickShowPlusPlus-Portable-2.6.1.zip
E0AF88BA2366726C0D3A67590ED39F0DAEFC8146BD7EC8E7C122AC7BAF19DFBD

ClickShow-Setup-2.6.1-lite.exe
103AE1376C6BFCC95ED65C3FC2097A104BD00FE78DA865E5F520D668E93B0900

ClickShowPlusPlus-Portable-2.6.1-lite.zip
F81DB510F0B0797856819047ABF91CF3E926DD870A855A2ABC409F8C70CFE34C
```

---

This is a stability release. It prevents scroll-feedback overlays from overlapping the taskbar or notification area, fixes notification-icon flicker while scrolling over taskbar items, and makes the first tray-icon right-click reliable after a silent startup.
