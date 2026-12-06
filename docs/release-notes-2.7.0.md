# ClickShow++ 2.7.0

这是一次偏底层与稳定性的版本更新，重点是让 ClickShow++ 在长期托盘运行时更轻、更快，同时把特效渲染和配置/更新链路做得更可靠。

## 主要变化

- 后台运行时与设置窗口解耦：静默启动不再创建完整设置窗口，托盘常驻更轻量；
- 点击波纹、按住环、鼠标浮标和滚轮提示迁移到原生 Win32 覆盖层，高刷新率屏幕上的跟手性更好；
- 设置窗口改为按需创建、关闭销毁，再次打开由托盘或第二个实例唤醒；
- 配置改为临时文件 + 写穿 + 原子替换，并保留 `.bak` 备份，损坏时可自动恢复；
- 更新检查增加 15 秒超时、取消、完整版/精简版发行包匹配和 SHA-256 校验；
- 增加诊断日志、全局异常兜底、前台程序缓存和自动化测试。

## 实测提升

同一台 Windows 11 测试机、同一个 Release single-file 构建：

- 直接启动到设置窗口可见：约 **4.16 秒 → 2.02 秒**；
- 关闭设置窗口到托盘：约 **1.30 秒 → 0.42 秒**；
- 仅托盘静默启动 Private：约 **113.5 MB → 98.7 MB**；
- 仅托盘静默启动 Working Set：约 **221.5 MB → 197.6 MB**；
- 仅托盘静默启动 Handles：约 **414 → 397**。

设置窗口打开后的峰值内存会因 Fluent 可视树更丰富而略高，关闭后与旧版基本持平；连续开关后内存会进入平台期，不再出现随次数线性增长的托管窗口泄漏。

## 验证

- Debug / Release 构建：0 warning / 0 error；
- 16 项自动化测试全部通过，覆盖配置、迁移、滚动模型、缓动、原生句柄、更新清单、10 种语言 key 和版本一致性；
- 已验证浅色/深色、英文/俄文、960×640、最大化、调色器、关闭到托盘、单实例唤出；
- 已验证完整版/精简版便携包启动，均显示 `2.7.0`；
- 安装器已成功编译；自动化安装测试未在无交互会话中执行，因为安装器按设计需要管理员权限。

## 下载

| 文件 | 大小 | 运行环境 |
|---|---:|---|
| `ClickShow-Setup-2.7.0.exe` | 约 62.9 MB | 自带 .NET 运行时 |
| `ClickShowPlusPlus-Portable-2.7.0.zip` | 约 63.5 MB | 解压即用 |
| `ClickShow-Setup-2.7.0-lite.exe` | 约 2.3 MB | 需要 .NET 8 桌面运行时（x64） |
| `ClickShowPlusPlus-Portable-2.7.0-lite.zip` | 约 0.29 MB | 同上 |

## 校验值（SHA256）

```text
ClickShow-Setup-2.7.0.exe
BE02BD013D1CF9C452B60AAE825F1A5E909C5B15B813B9CBD2D3249344221E0C

ClickShowPlusPlus-Portable-2.7.0.zip
D56F9F4007B8C4A1F58F9F4401F91B4FF53A47DFE73E55DF4C94D383DB86D37B

ClickShow-Setup-2.7.0-lite.exe
9986156FDF07CA1F4F2BC3BE5A1307895CD50F5980BF26E06101F3AF240FEFAB

ClickShowPlusPlus-Portable-2.7.0-lite.zip
10F9FB24FB9AE7F3A4938BB675A3AE7AE016452AC76D5129562B6B7592AAFD2B
```

---

This release focuses on long-running tray efficiency, native high-refresh-rate effects, atomic settings storage, safer update handling, and automated regression coverage. The UI remains the familiar Fluent/Mica ClickShow++ experience.
