# ClickShow++ 2.2.0

完整重做的 Windows 11 Fluent Design / Mica 设置界面，并修复多语言、缩放、键盘操作和托盘交互中的一批细节问题。

<p align="center">
  <img src="https://raw.githubusercontent.com/zhonglixun/ClickShowPlusPlus/v2.2.0/docs/screenshot-settings-light.png" width="49%" alt="浅色主题">
  <img src="https://raw.githubusercontent.com/zhonglixun/ClickShowPlusPlus/v2.2.0/docs/screenshot-settings-dark.png" width="49%" alt="深色主题">
</p>

## 界面重构

- 顶栏、侧栏和内容区统一为连续 Mica 材质，只保留一条低对比纵向分隔线；
- 重新设计导航、分段选择、开关、滑条、颜色行、主题预设、更新卡片和托盘菜单；
- 移除分段控件原有的下划线方案，改为与整体强调色系统一致的软强调选中块；
- 窗口最小尺寸调整为 `960×640`，内容最大宽度为 `1040`，宽屏下自动居中；
- 完善键盘焦点、禁用态、空状态、抓取状态、HEX 校验错误和加载状态。

## 调色器

- 重做 Fluent 调色器布局，统一窗口、预览区、字段组和按钮圆角；
- 饱和度/明度区域、色相条和透明度条支持键盘方向键调整；
- `Esc` 可取消，预设色块显示明确选中环并提供无障碍名称；
- 透明度棋盘格完成深色适配，预览文字会根据背景亮度自动选择深浅色。

## 多语言与显示

- 全量校对 10 种界面语言，补齐缺失键并修复长文案裁切；
- 修复德语、意大利语、韩语和俄语中的术语与语义问题；
- 文件选择器筛选文案不再硬编码中文，切换语言后即时刷新；
- 启用 Per-Monitor V2 DPI 感知，统一字体回退和 ClearType 渲染；
- 修复单文件发布下低级鼠标钩子的模块句柄警告，Release 构建现为 0 warning / 0 error。

## 下载

| 文件 | 大小 | 运行环境 |
|---|---:|---|
| `ClickShow-Setup-2.2.0.exe` | 65,860,022 字节 | 自带 .NET 运行时 |
| `ClickShowPlusPlus-Portable-2.2.0.zip` | 66,458,655 字节 | 解压即用 |
| `ClickShow-Setup-2.2.0-lite.exe` | 2,262,377 字节 | 需要 .NET 8 桌面运行时（x64） |
| `ClickShowPlusPlus-Portable-2.2.0-lite.zip` | 174,109 字节 | 同上 |

安装器支持自定义路径、磁盘根目录保护、可选桌面/开始菜单快捷方式、覆盖安装保留配置，并在安装前检测正在运行的 ClickShow。

## 校验值（SHA256）

```text
ClickShow-Setup-2.2.0.exe
065D497D153A7E0CC2C5313BA3465B4EFBA4CBA08FB9791FF859B95ED88F49A9

ClickShowPlusPlus-Portable-2.2.0.zip
996B39F9CFD4AB33CFE96286A6E0F96F20BB2D47E35A6A2086C0885ECD51F678

ClickShow-Setup-2.2.0-lite.exe
6DFC1BD84DAA19D09AD0F74D80AFEEBDD12DE30388235EE06A8893B91B61BB42

ClickShowPlusPlus-Portable-2.2.0-lite.zip
B0D3CE6604F0F49C6D08E46F2196DE26BEE92D1682D883937D400D1104CA595D
```

---

A complete Windows 11 Fluent Design / Mica redesign with a unified shell, rebuilt color picker, responsive layouts, full localization review, clearer interaction states, and Per-Monitor V2 DPI awareness.
