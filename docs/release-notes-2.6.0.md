# ClickShow++ 2.6.0

这次更新加入自定义主题强调色与滚轮提示颜色，并重做了滚轮反馈的跟随渲染，让快速移动鼠标时更顺滑。

<p align="center">
  <img src="https://raw.githubusercontent.com/zhonglixun/ClickShowPlusPlus/v2.6.0/docs/screenshot-settings-light.png" width="49%" alt="浅色主题">
  <img src="https://raw.githubusercontent.com/zhonglixun/ClickShowPlusPlus/v2.6.0/docs/screenshot-settings-dark.png" width="49%" alt="深色主题">
</p>

## 新增功能

- 主题色除 8 种预设外新增自定义颜色，选择后立即应用到整个界面；
- 滚轮反馈颜色可以跟随左键、中键、右键、X1 或 X2 的颜色，也可以单独指定自定义颜色；
- 滚轮反馈在新安装中默认开启，已有配置升级时继续沿用原来的开关状态。

## 改进与修复

- 重做滚轮反馈的窗口跟随方式：提示层固定，箭头在内部按渲染帧移动，避免快速移动鼠标时抖动、甩尾或残留；
- 优化滚轮提示的生命周期，短滚动后能及时自然淡出；
- 新增自定义主题色与滚轮提示颜色的导入导出兼容；
- 同步完善十种语言文案和配置迁移逻辑。

## 下载

| 文件 | 大小 | 运行环境 |
|---|---:|---|
| `ClickShow-Setup-2.6.0.exe` | 约 62.8 MB | 自带 .NET 运行时 |
| `ClickShowPlusPlus-Portable-2.6.0.zip` | 约 63.5 MB | 解压即用 |
| `ClickShow-Setup-2.6.0-lite.exe` | 约 2.2 MB | 需要 .NET 8 桌面运行时（x64） |
| `ClickShowPlusPlus-Portable-2.6.0-lite.zip` | 约 0.26 MB | 同上 |

安装器支持自定义路径、磁盘根目录保护、可选桌面/开始菜单快捷方式、覆盖安装保留配置，并在安装前检测正在运行的 ClickShow。

## 校验值（SHA256）

```text
ClickShow-Setup-2.6.0.exe
38C8A6C81D6F77062A9322C4B8E37E3D73B13FC396A5208A3A9AEC75CE87B388

ClickShowPlusPlus-Portable-2.6.0.zip
3761249BDDB18A175F37CF1954AFDBF68242E4CA40A5236066C7AB13D0531721

ClickShow-Setup-2.6.0-lite.exe
6AC046C9784E8BB085A98CC035CEE6D81B5CE0624E1E6C86F087FF765C0E379D

ClickShowPlusPlus-Portable-2.6.0-lite.zip
3FE1876B7FBBE277B70CC0658A9729D93465AA4411ED30BFC549330B4C6BD0DF
```

---

This release adds a custom accent color and configurable scroll-feedback colors, then reworks scroll-feedback tracking so it stays smooth during fast pointer movement. Scroll feedback is enabled by default for new installations while existing configurations keep their previous state. Configuration import/export compatibility and all ten UI languages were updated as well.
