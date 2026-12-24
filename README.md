<h1 align="center">ClickShow++ — Windows 鼠标视觉反馈</h1>
<p align="center"><strong>精致的 Windows 鼠标反馈：五键点击波纹、长按光环、滚轮提示、鼠标浮标与可选彗星拖尾。</strong></p>
<p align="center"><img src="docs/demo/motion.gif" width="100%" alt="ClickShow++ Windows 鼠标波纹、长按环、滚轮提示与鼠标浮标动图演示"></p>

**简体中文** | [English](README.en-US.md) | [日本語](README.ja-JP.md) | [한국어](README.ko-KR.md) | [Español](README.es-ES.md) | [Français](README.fr-FR.md) | [Deutsch](README.de-DE.md) | [Português (Brasil)](README.pt-BR.md) | [Русский](README.ru-RU.md) | [Italiano](README.it-IT.md)

**ClickShow++** 给 Windows 鼠标加一点动感。轻点泛起波纹，按住时光环跟手，滚动时箭头指向滚动方向。原来的光标照常用。

[下载 Windows x64 版](https://github.com/zhonglixun/ClickShowPlusPlus/releases/latest) · [更新记录](https://github.com/zhonglixun/ClickShowPlusPlus/releases) · [反馈问题](https://github.com/zhonglixun/ClickShowPlusPlus/issues)


## 动效一览

> 动图由 3.0.1 原生效果渲染按真实速度截取，为便于观看等比放大；背景与光标为演示示意。高速拖尾默认关闭，仅在拖尾演示中开启。

<table>
<tr>
<td width="50%" valign="top"><img src="docs/demo/clicks.gif" alt="左键、中键、右键和两颗侧键先后泛起不同颜色的波纹" width="100%"><br><strong>五键五色，一键切换风格</strong>　左、中、右与两颗侧键分别配色；凝光 / 经典可整体切换，也可从八套预设开始。</td>
<td width="50%" valign="top"><img src="docs/demo/hold.gif" alt="长按拖动时光环跟随指针，松手后扩散消失" width="100%"><br><strong>按住，再松手</strong>　光环跟手并轻轻呼吸，松手按当前扩散样式散开。可关闭呼吸，也可在文字选择时隐藏。</td>
</tr>
<tr>
<td width="50%" valign="top"><img src="docs/demo/scroll.gif" alt="上下滚动时分别在光标上方和下方出现方向提示" width="100%"><br><strong>滚动有方向</strong>　提供「轻推收束」和「双弧」两种样式；上、下滚动分别显示在光标上方与下方，颜色、起点和共同行程都能调。</td>
<td width="50%" valign="top"><img src="docs/demo/hover.gif" alt="彩色浮标跟随光标移动" width="100%"><br><strong>随时找到光标</strong>　实心 / 空心轮廓与光效可独立选择，配色和大小随你调整；全屏或指定应用中自动静默。</td>
</tr>
<tr>
<td colspan="2" valign="top"><img src="docs/demo/trail.gif" alt="高速移动时鼠标指针被拉成一条流光，停下后恢复为原来的箭头光标" width="100%"><br><strong>高速拖尾与光标变形（可选，默认关闭）</strong>　快速移动时光标化作一束流光，停下后恢复你原本的 Windows 光标。可在设置中开启并调整；算法参考 lyfiiu 的 <a href="https://github.com/lyfiiu/FluidCursor">FluidCursor</a>，感谢作者开源。<a href="ClickShow/THIRD-PARTY-NOTICES.txt">MIT 许可与版权声明</a></td>
</tr>
</table>

## 调成你喜欢的样子

浅色、深色各存一套，随系统切换，也可以固定使用其中一套。挑好配色和扩散样式，直接在预览区点一点、拖一拖。关掉设置窗口，特效照常运行；要完全退出，右键单击托盘图标。

<picture><source media="(prefers-color-scheme: dark)" srcset="docs/demo/settings-dark.png"><img src="docs/demo/settings-light.png" width="100%" alt="ClickShow++ 外观设置，含动效风格切换与明暗预览区"></picture>

## 下载与安装

支持 Windows 10 1809 及以上版本、Windows 11（x64）。**第一次用，推荐完整安装版。** 便携版解压即用，两种方式共用 `%APPDATA%\ClickShow\setting.json`。

| 公开版 3.0.1 | 安装版 | 便携版 |
| --- | --- | --- |
| 完整版 · 自带 .NET | [63.9 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.0.1/ClickShow-Setup-3.0.1.exe) | [63.4 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.0.1/ClickShowPlusPlus-Portable-3.0.1.zip) |
| 精简版 · 需 [.NET 8 桌面运行时 x64](https://dotnet.microsoft.com/download/dotnet/8.0) | [2.3 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.0.1/ClickShow-Setup-3.0.1-lite.exe) | [369 KB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.0.1/ClickShowPlusPlus-Portable-3.0.1-lite.zip) |

<details>
<summary>从源码构建</summary>

Windows · .NET 8 SDK · [Inno Setup 6](https://jrsoftware.org/isinfo.php)

```powershell
dotnet test ClickShow.sln -c Release
dotnet publish ClickShow/ClickShow.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish
```

用 Inno Setup 编译 `installer/ClickShow.iss` 即可生成安装包。

</details>

感谢 [cuiliang/ClickShow](https://github.com/cuiliang/ClickShow) 的原作。ClickShow++ 在原版基础上加入长按与滚轮反馈、分应用静默、明暗双套配置、可切换的经典 / 凝光动效与可选拖尾。沿用 [MIT 许可](LICENSE)。
