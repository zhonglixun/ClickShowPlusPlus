# ClickShow++ 2.3.0

这次更新把点击反馈从“单次波纹”扩展成完整的输入状态反馈，并补上了多显示器性能适配和一批长期稳定性问题。

<p align="center">
  <img src="https://raw.githubusercontent.com/zhonglixun/ClickShowPlusPlus/v2.3.0/docs/screenshot-settings-light.png" width="49%" alt="浅色主题">
  <img src="https://raw.githubusercontent.com/zhonglixun/ClickShowPlusPlus/v2.3.0/docs/screenshot-settings-dark.png" width="49%" alt="深色主题">
</p>

## 新增功能

- 新增长按/拖动反馈：光标处显示提示环，松开后按当前扩散样式展开；
- 按住环呼吸动画可单独关闭；
- 新增“文字选择时隐藏”：在标准文本控件中拖动选择文字时，不显示按住环，也不会吞掉普通点击；
- 新增自动 / 30 / 60 / 90 / 120 fps 帧率设置；
- 自动帧率会跟随当前显示器，多屏拖动时动态适配；
- 预览动画迁移到独立合成层，降低 Mica 主窗口对预览流畅度的影响。

## 改进与修复

- 修复托盘“退出”后进程和单实例锁残留，导致新版本无法启动的问题；
- 修复导入配置/恢复默认后旧设置对象未解绑、事件订阅累积的问题；
- 修复不同语言切换时帧率下拉框选项丢失的问题；
- 更新 10 种语言的 README，补充与原版的关键差异说明；
- 更新浅色/深色设置界面截图。

## 下载

| 文件 | 大小 | 运行环境 |
|---|---:|---|
| `ClickShow-Setup-2.3.0.exe` | 约 65.9 MB | 自带 .NET 运行时 |
| `ClickShowPlusPlus-Portable-2.3.0.zip` | 约 66.5 MB | 解压即用 |
| `ClickShow-Setup-2.3.0-lite.exe` | 约 2.3 MB | 需要 .NET 8 桌面运行时（x64） |
| `ClickShowPlusPlus-Portable-2.3.0-lite.zip` | 约 0.24 MB | 同上 |

安装器支持自定义路径、磁盘根目录保护、可选桌面/开始菜单快捷方式、覆盖安装保留配置，并在安装前检测正在运行的 ClickShow。

## 校验值（SHA256）

```text
ClickShow-Setup-2.3.0.exe
BA88ADEA25FAAF9D76E1A6FA5FF2A82B0E5ED2690EDF507E913BA9A5A6F86AE8

ClickShowPlusPlus-Portable-2.3.0.zip
51ECAC140A824E2E3928C46839E4C90282C78687FD23D27174E7AB99CF435C8E

ClickShow-Setup-2.3.0-lite.exe
AD491D8193551FCF738FCE428EA458D80B7BE9AED6275B2663CC5AF639E9812D

ClickShowPlusPlus-Portable-2.3.0-lite.zip
1CBF496B3480B3AF4E6F8268623DDFF0E84E1D2889E0F103B6D87AF65AE1F5AC
```

---

This release adds hold/drag feedback with optional breathing and text-selection suppression, adaptive 30–120 fps rendering across monitors, isolated preview rendering, and lifecycle fixes for tray exit, single-instance reopening, and settings subscriptions.
