<h1 align="center">ClickShow++ — Windows 鼠标点击特效与光标高亮</h1>
<p align="center"><strong>录屏、演示或共享屏幕时，用波纹标出点击，用光环跟踪拖动，用箭头指明滚动方向。</strong></p>
<p align="center"><img src="docs/demo/motion.gif" width="100%" alt="ClickShow++：按住拖动时蓝色光环跟随指针，松开后扩散"></p>

**简体中文** | [English](README.en-US.md) | [日本語](README.ja-JP.md) | [한국어](README.ko-KR.md) | [Español](README.es-ES.md) | [Français](README.fr-FR.md) | [Deutsch](README.de-DE.md) | [Português (Brasil)](README.pt-BR.md) | [Русский](README.ru-RU.md) | [Italiano](README.it-IT.md)

[下载 Windows x64 版](https://github.com/zhonglixun/ClickShowPlusPlus/releases/latest) · [更新记录](https://github.com/zhonglixun/ClickShowPlusPlus/releases) · [反馈问题](https://github.com/zhonglixun/ClickShowPlusPlus/issues)

## 下载与安装

支持 Windows 10 1809 及以上版本和 Windows 11（x64）。**初次使用，选完整版安装包**，无需另装 .NET。便携版解压后运行 `ClickShow.exe`。两种方式共用 `%APPDATA%\ClickShow\setting.json`。

| 公开版 3.2.0 | 安装版 | 便携版 |
| --- | --- | --- |
| 完整版 · 自带 .NET | [64.0 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.2.0/ClickShow-Setup-3.2.0.exe) | [63.5 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.2.0/ClickShowPlusPlus-Portable-3.2.0.zip) |
| 精简版 · 需 [.NET 8 桌面运行时 x64](https://dotnet.microsoft.com/download/dotnet/8.0) | [2.4 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.2.0/ClickShow-Setup-3.2.0-lite.exe) | [462 KB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.2.0/ClickShowPlusPlus-Portable-3.2.0-lite.zip) |

## 第一次使用

1. **第一次打开设置。** 新用户可通过四步引导选择「经典」或「凝光」、界面主题与强调色、波纹大小与节奏、附加效果。也可跳过，先用推荐设置。升级后想体验引导？打开「通用 → 配置文件 → 重新运行新手引导」。
2. **先试再选。** 在「外观」里，把鼠标移到八套预设中的任意一套上，就能预览五键波纹，点击才应用。还可以在上方预览区试试点击、拖动和滚轮。
3. **关掉窗口，保留特效。** 右键单击系统托盘里的 ClickShow++ 图标，可重新打开设置或退出程序。

## 鼠标动效一览

<table>
<tr>
<td width="50%" valign="top"><img src="docs/demo/clicks.gif" alt="左键、中键、右键和两颗侧键先后泛起不同颜色的波纹" width="100%"><br><strong>五键波纹</strong><br>左键、中键、右键和两颗侧键（X1、X2）各有自己的颜色，观众一眼就能分清。</td>
<td width="50%" valign="top"><img src="docs/demo/hold.gif" alt="长按拖动时光环跟随指针，松手后扩散消失" width="100%"><br><strong>长按与拖动</strong><br>按住标题栏快速拖动窗口，光环跟得更紧，松手时从落点散开。可关闭「移动惯性」，也可在选择文字时隐藏光环。</td>
</tr>
<tr>
<td width="50%" valign="top"><img src="docs/demo/scroll.gif" alt="上下滚动时分别在光标上方和下方出现方向提示" width="100%"><br><strong>滚轮方向</strong><br>「轻推」或「双弧」出现在指针上方或下方。上下方向的起点可分别调整，移动距离相同。</td>
<td width="50%" valign="top"><img src="docs/demo/hover.gif" alt="彩色浮标跟随光标移动" width="100%"><br><strong>鼠标浮标</strong><br>用实心圆或空心环突出指针。大小、颜色和光效都能调，浅色页面上也容易找到。</td>
</tr>
<tr>
<td colspan="2" valign="top"><img src="docs/demo/trail.gif" alt="高速移动时鼠标指针被拉成一条流光，停下后恢复为原来的箭头光标" width="100%"><br><strong>高速拖尾</strong><br>快速移动时留下一道光迹。开启光标变形后，指针会融入拖尾，停下时恢复原来的样子。</td>
</tr>
</table>

> 六张动图均由 ClickShow++ 3.2.0 原生渲染器按脚本轨迹生成，背景仅作示意。想试试五键波纹的节奏？把大小设为 **150**，时长设为 **550 毫秒**，扩散选「减速（自然）」。**高速拖尾默认关闭。**

## 常用设置

在设置窗口按 <kbd>Ctrl+F</kbd>，试着搜「滚轮」。用 ↑ ↓ 选择结果，按 <kbd>Enter</kbd> 跳到对应选项，页面会短暂高亮它。

<picture><source media="(prefers-color-scheme: dark)" srcset="docs/demo/settings-dark.png"><img src="docs/demo/settings-light.png" width="100%" alt="ClickShow++ 外观设置，含动效风格切换与明暗预览区"></picture>

> 图中是窗口未激活时的纯色背景。在支持 Mica 的 Windows 11 设备上开启透明效果，激活窗口后，背景会映出桌面壁纸的色彩。

- **分开配色。** 在「配置方案 → 跟随系统」下，切换「浅色配置」和「深色配置」分别编辑按键颜色，不用切换 Windows 主题。「经典 / 凝光」全局共用；引导中改过的波纹参数和附加效果开关会同步到两套配置。
- **预览颜色。** 色块会预览所选风格，取色器的「最近使用」保留本次运行中确认过的颜色。滚轮和拖尾的颜色菜单带有色样，选「跟随左键」即可同步配色。
- **只恢复改过的地方。** 点滑块的默认值标记可恢复单项。想重置一组设置，点「恢复本卡片默认」。导入配置或全部重置后，10 秒内可点「撤销」。
- **识别侧键。** 图示上键是 X2，下键是 X1。若按出的波纹颜色反了，点击「交换 X1 / X2」。驱动改过键位时，可录制实际按键或组合键，按应用保存规则。
- **设置静默例外。** 可在全屏、无边框全屏或指定应用中隐藏特效。把演示软件加入白名单，即使全屏也能保留特效。
- **控制桌面通知。** 在「通用」里可统一开启或关闭新版本、未绑定侧键和异常提醒。全屏或 Windows 限制通知时不弹窗，设置窗口内的提示照常显示。

<details>
<summary>从源码构建</summary>

Windows · .NET 8 SDK · [Inno Setup 6](https://jrsoftware.org/isinfo.php)

```powershell
dotnet test ClickShow.sln -c Release
dotnet publish ClickShow/ClickShow.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish
```

用 Inno Setup 编译 `installer/ClickShow.iss` 即可生成安装包。

</details>

---

基于 [cuiliang/ClickShow](https://github.com/cuiliang/ClickShow)，沿用 [MIT 许可](LICENSE)。彗星拖尾的运动与距离场渲染参考了 [lyfiiu/FluidCursor](https://github.com/lyfiiu/FluidCursor)。[第三方 MIT 许可与版权声明](ClickShow/THIRD-PARTY-NOTICES.txt)
