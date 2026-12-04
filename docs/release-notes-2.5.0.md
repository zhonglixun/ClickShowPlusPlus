# ClickShow++ 2.5.0

这次更新加入了滚轮方向反馈，并继续完善静默程序、滑条和界面适配。

<p align="center">
  <img src="https://raw.githubusercontent.com/zhonglixun/ClickShowPlusPlus/v2.5.0/docs/screenshot-settings-light.png" width="49%" alt="浅色主题">
  <img src="https://raw.githubusercontent.com/zhonglixun/ClickShowPlusPlus/v2.5.0/docs/screenshot-settings-dark.png" width="49%" alt="深色主题">
</p>

## 新增功能

- 滚轮方向反馈：滚动鼠标滚轮时在光标旁显示方向提示；
- 向上起点、向下起点和共同行程均可独立调整，以适应不同鼠标光标；
- 内置真实动画预览，使用较慢速度播放，便于对照调参；
- 静默程序列表现在显示程序图标，识别更直观。

## 改进与修复

- 所有滑条增加默认值刻度，悬停可查看说明，点击刻度即可恢复该滑条默认值；
- 降低静态滚动条存在感，保持更克制的界面层次；
- 修复长程序名占位文字在部分语言下被截断的问题；
- 完善高缩放、小工作区和窄窗口下的窗口尺寸与滚动兜底；
- 补齐调色器红、绿、蓝和十六进制输入的无障碍翻译；
- 完善十种语言的 README 和界面文案适配。

## 下载

| 文件 | 大小 | 运行环境 |
|---|---:|---|
| `ClickShow-Setup-2.5.0.exe` | 约 62.8 MB | 自带 .NET 运行时 |
| `ClickShowPlusPlus-Portable-2.5.0.zip` | 约 63.5 MB | 解压即用 |
| `ClickShow-Setup-2.5.0-lite.exe` | 约 2.2 MB | 需要 .NET 8 桌面运行时（x64） |
| `ClickShowPlusPlus-Portable-2.5.0-lite.zip` | 约 0.26 MB | 同上 |

安装器支持自定义路径、磁盘根目录保护、可选桌面/开始菜单快捷方式、覆盖安装保留配置，并在安装前检测正在运行的 ClickShow。

## 校验值（SHA256）

```text
ClickShow-Setup-2.5.0.exe
131DAD8BDF2D68138F27318D5F64116BAA4AB6E6A0E2FB223B6EB31E759B79A8

ClickShowPlusPlus-Portable-2.5.0.zip
243D36952FBEDF58315BCFC9D168385AFB924B31831AFD1234480DE780C420DE

ClickShow-Setup-2.5.0-lite.exe
AF3687606693DD0B4648D2C3BF5D85F147EE5CA514BDA5C77AB9CCA4DFB0B502

ClickShowPlusPlus-Portable-2.5.0-lite.zip
3FE4E581EC74EE688DD1F66028FC1F779DF8950E28EF4DCF144D38B096B70409
```

---

This release adds mouse-wheel direction feedback with adjustable up/down starts, a shared travel setting, and a real-animation preview. It also brings app icons to the silence list, default-value markers on sliders, a quieter static scrollbar, and more robust narrow-window and localization layouts.
