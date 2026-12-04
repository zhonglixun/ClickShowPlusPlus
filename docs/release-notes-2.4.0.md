# ClickShow++ 2.4.0

这次更新主要围绕“更容易发现更新”和“界面细节统一”展开，并补齐了主题色、字体和菜单质感。

<p align="center">
  <img src="https://raw.githubusercontent.com/zhonglixun/ClickShowPlusPlus/v2.4.0/docs/screenshot-settings-light.png" width="49%" alt="浅色主题">
  <img src="https://raw.githubusercontent.com/zhonglixun/ClickShowPlusPlus/v2.4.0/docs/screenshot-settings-dark.png" width="49%" alt="深色主题">
</p>

## 新增功能

- 主动更新提示：发现新版本后显示“通用”导航圆点、托盘菜单入口和一次性托盘通知；
- 新增 8 套主题强调色；
- 新增跟随系统 / 浅色 / 深色界面主题；
- 配置导出文件名自动带上日期和时间，避免重复导出覆盖。

## 改进与修复

- 统一全界面系统 UI 字体，移除编程字体；
- 重做卡片阴影、圆角和表面层次，使内容区更有卡片质感；
- 统一分段选择器、开关、色卡、菜单和 Tooltip 的状态与视觉反馈；
- 仅对无文字控件保留 Tooltip，并统一居中到控件下方；
- 优化长按环生命周期，修复目标控件消失后按住环残留；
- 完善深浅色、菜单、调色器和多语言界面的细节适配。

## 下载

| 文件 | 大小 | 运行环境 |
|---|---:|---|
| `ClickShow-Setup-2.4.0.exe` | 约 62.8 MB | 自带 .NET 运行时 |
| `ClickShowPlusPlus-Portable-2.4.0.zip` | 约 63.4 MB | 解压即用 |
| `ClickShow-Setup-2.4.0-lite.exe` | 约 2.2 MB | 需要 .NET 8 桌面运行时（x64） |
| `ClickShowPlusPlus-Portable-2.4.0-lite.zip` | 约 0.24 MB | 同上 |

安装器支持自定义路径、磁盘根目录保护、可选桌面/开始菜单快捷方式、覆盖安装保留配置，并在安装前检测正在运行的 ClickShow。

## 校验值（SHA256）

```text
ClickShow-Setup-2.4.0.exe
9C12AF1E5F3F9E2A36F471886EC0B4555101A55E658EC361971B63924841F686

ClickShowPlusPlus-Portable-2.4.0.zip
C76B71D0FC3D4B550C84F9854BE06C4BCB721DAA549570A93B7FA42DCBED999D

ClickShow-Setup-2.4.0-lite.exe
66D7091ECD7660DBFE98560CF3E0978CF8BEF323B6C77BC85A0F4D3890E58A4F

ClickShowPlusPlus-Portable-2.4.0-lite.zip
D1309B192078ED23EDAB21A77C6B1D903A102F7BDB4A53BFB2E94D2D74D1EEDE
```

---

This release focuses on proactive update discovery and a more consistent Fluent interface: tray update notifications, a General navigation badge, eight accent palettes, System/Light/Dark theme modes, unified system UI typography, refined card/menu/tooltip elevation, timestamped config exports, and hold-ring lifecycle fixes.
