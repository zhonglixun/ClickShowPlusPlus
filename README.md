<h1 align="center">ClickShow++ — Windows 鼠标点击特效</h1>
<p align="center"><img src="docs/demo/motion.gif" width="100%" alt="按住拖动时，蓝色光环跟随指针，松开后扩散"></p>

**简体中文** | [English](README.en-US.md) | [日本語](README.ja-JP.md) | [한국어](README.ko-KR.md) | [Español](README.es-ES.md) | [Français](README.fr-FR.md) | [Deutsch](README.de-DE.md) | [Português (Brasil)](README.pt-BR.md) | [Русский](README.ru-RU.md) | [Italiano](README.it-IT.md)

[下载 Windows x64 版](https://github.com/zhonglixun/ClickShowPlusPlus/releases/latest) · [更新记录](https://github.com/zhonglixun/ClickShowPlusPlus/releases) · [反馈问题](https://github.com/zhonglixun/ClickShowPlusPlus/issues)

## 下载与安装

**不知道下哪个？选完整版安装包，装好就能用。** 如果电脑上已经装了 [.NET 8 桌面运行时（x64）](https://dotnet.microsoft.com/download/dotnet/8.0)，选 Lite 可以省点空间。两版功能一样。

| 3.4.0 · Windows x64 | 安装包（.exe） | 便携包（.zip） |
| --- | :---: | :---: |
| 完整版 · 自带 .NET | **[64.1 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.4.0/ClickShow-Setup-3.4.0.exe)** | [63.6 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.4.0/ClickShowPlusPlus-Portable-3.4.0.zip) |
| Lite 精简版 · 不含 .NET | [2.5 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.4.0/ClickShow-Setup-3.4.0-lite.exe) | [555 KB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.4.0/ClickShowPlusPlus-Portable-3.4.0-lite.zip) |

- **Lite 安装包**会先检查运行时。没检测到时，点「是」打开下载页，装好运行时后再运行一次安装包。
- **便携包**解压后运行 `ClickShow.exe`。安装版和便携版共用 `%APPDATA%\ClickShow\setting.json`。

支持 Windows 10（1809 及以上）和 Windows 11，均为 x64。

## 第一次使用

1. **跟着引导选效果。** 第一次打开设置时，分四步选好「经典」或「凝光」、界面配色、波纹大小与节奏，以及想开的附加效果。老用户想重新配一遍？打开「通用 → 配置文件 → 重新运行新手引导」。
2. **先试再选。** 「外观」里有八套主题预设。鼠标移上去就能预览五个按键的波纹，点击才会应用。上方的预览区还可以试试点击、拖动和滚轮。
3. **关掉窗口，特效还在。** 想重新打开设置或退出程序，右键点击系统托盘里的 ClickShow++ 图标。

> [!TIP]
> 虽然可以点「跳过并使用推荐设置」，我还是建议把引导走一遍。比如波纹大小，默认值 **150** 是从原版 ClickShow 沿用下来的，不一定适合你。先挑个看着舒服的大小和速度，其他细节以后再调。

## 鼠标动效一览

<table>
<tr>
<td width="50%" valign="top"><img src="docs/demo/clicks.gif" alt="五个鼠标按键依次泛起不同颜色的波纹" width="100%"><br><strong>五键波纹</strong><br>左键、中键、右键和两颗侧键（X1、X2）都可以单独配色。</td>
<td width="50%" valign="top"><img src="docs/demo/hold.gif" alt="长按拖动时光环跟随指针，松手后扩散消失" width="100%"><br><strong>长按与拖动</strong><br>按住时光环轻轻呼吸，拖动时跟着指针走，松手后散开。可以关闭「移动惯性」，也可以在选择文字时隐藏光环。</td>
</tr>
<tr>
<td width="50%" valign="top"><img src="docs/demo/scroll.gif" alt="轻推和双弧分别演示向上和向下滚动" width="100%"><br><strong>滚轮方向</strong><br>向上滚，提示出现在指针上方；向下滚则在下方。有「轻推」和「双弧」两种样式。</td>
<td width="50%" valign="top"><img src="docs/demo/hover.gif" alt="彩色浮标跟随指针移动" width="100%"><br><strong>鼠标浮标</strong><br>给指针加一个实心圆或空心环，大小、颜色和光效都能调。</td>
</tr>
<tr>
<td width="50%" valign="top"><img src="docs/demo/focus.gif" alt="银白光环向指针聚拢，随指针移动，最后向外散开" width="100%"><br><strong>凝光聚焦（默认关闭）</strong><br>在「场景」里开启后，轻按两次左 Ctrl。银白光环会聚拢到指针周围，跟着指针走。停稳 6 秒或点击鼠标，光环就会散开。</td>
<td width="50%" valign="top"><img src="docs/demo/double-click.gif" alt="从左到右依次双击，展示追光合环、回吸绽放和柔弹透镜" width="100%"><br><strong>双击回响（默认关闭）</strong><br>在「外观 → 点击波纹」里给第二次点击选个动效。图中从左到右依次是「追光合环」「回吸绽放」「柔弹透镜」。</td>
</tr>
<tr>
<td colspan="2" valign="top"><img src="docs/demo/trail.gif" alt="指针在快速移动时融入拖尾，停下后恢复原样" width="100%"><br><strong>高速拖尾（默认关闭）</strong><br>快速移动时留下一道流光。开启「光标变形」后，指针会融入拖尾，停下时恢复原来的样子。</td>
</tr>
</table>

> 想试试动图里的点击节奏？选「凝光」，把波纹大小设为 **150**，动画时长设为 **550 毫秒**，扩散选「减速（自然）」。
>
> 动图由 ClickShow++ 原生渲染器按脚本生成，鼠标轨迹和背景仅作演示。

在大屏幕上找不到指针时，可以打开「全屏压暗」（默认关闭）。只有指针所在的屏幕会变暗，光环内保持清晰。

「凝光聚焦」也可以改用双按右 Ctrl、晃动鼠标或自定义快捷键。四种激活方式参考了 [Microsoft PowerToys 的「查找我的鼠标」](https://learn.microsoft.com/zh-cn/windows/powertoys/mouse-utilities#find-my-mouse)。

> [!WARNING]
> 如果 PowerToys 也用同一个手势定位鼠标，两个光环可能会一起出现。给它们选不同的手势，或只开启其中一个的鼠标定位功能即可。

## 常用设置

在设置窗口按 <kbd>Ctrl+F</kbd> 或 <kbd>/</kbd> 搜索，选中结果后会跳到对应设置并短暂高亮。

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/demo/settings-dark.png">
  <img src="docs/demo/settings-light.png" width="100%" alt="ClickShow++ 外观设置，含动效风格切换与明暗预览区">
</picture>

> 图中是窗口未激活时的纯色背景。在支持 Mica 的 Windows 11 设备上开启透明效果，激活窗口后，背景会映出桌面壁纸的色彩。

- **录屏演示。** 默认按 <kbd>Ctrl+Alt+2</kbd> 开启「演示模式」，指针旁会标出按键、双击、拖动和滚动方向。再按一次，恢复日常外观。
- **只让自己看到鼠标特效。** 在「场景」中关闭「截图和录屏中显示特效」，自己仍能看到特效，支持此功能的工具则不会录进去。需要 Windows 10 版本 2004 或更高版本。
- **暂停特效。** 默认按 <kbd>Ctrl+Alt+1</kbd> 切换特效总开关。只想暂停一会儿，也可以在「场景 → 临时静默」里选 10 或 30 分钟，到时自动恢复。
- **按屏幕或程序设置。** 多屏时，可以在「场景 → 特效显示范围」里只勾选演示屏。不同程序也可以用不同的外观。
- **不想让浮标一直挡着内容？** 开启「自适应浮标」，移动时显示，停下后淡出，点击时给波纹让位。
- **分开配色。** 在「配置方案 → 跟随系统」下，切换「浅色配置」和「深色配置」分别编辑按键颜色，不用切换 Windows 主题。「经典 / 凝光」全局共用；引导中改过的波纹参数和附加效果开关会同步到两套配置。
- **预览颜色。** 色块会预览所选风格，取色器的「最近使用」保留本次运行中确认过的颜色。滚轮和拖尾的颜色菜单带有色样，选「跟随左键」即可同步配色。
- **只恢复改过的地方。** 点滑块的默认值标记可恢复单项。想重置一组设置，点「恢复本卡片默认」。导入配置或全部重置后，10 秒内可点「撤销」。
- **识别侧键。** 图示上键是 X2，下键是 X1。若按出的波纹颜色反了，点击「交换 X1 / X2」。驱动改过键位时，可录制实际按键或组合键，按应用保存规则。
- **设置静默例外。** 可在全屏、无边框全屏或指定应用中隐藏特效。把演示软件加入白名单，即使全屏也能保留特效。
- **控制桌面通知。** 在「通用」里可统一开启或关闭新版本、未绑定侧键和异常提醒。全屏或 Windows 限制通知时不弹窗，设置窗口内的提示照常显示。
- **遇到卡顿时导出报告。** 在「通用 → 故障诊断」中开启「详细诊断」，复现问题后导出报告。最多记录 5 分钟，报告只保存在本机，不会自动上传。

<details>
<summary>从源码构建</summary>

Windows · PowerShell 7.4+ · .NET 8 SDK · [Inno Setup 6](https://jrsoftware.org/isinfo.php)

```powershell
pwsh -NoProfile -File ./tools/build-windows.ps1
```

测试通过后，完整版和 Lite 的安装包、便携包及校验值会放在 `release-assets/windows-*/packages/`。此命令不签名、不发布。

</details>

---

[隐私说明](docs/privacy.md)

基于 [cuiliang/ClickShow](https://github.com/cuiliang/ClickShow)，沿用 [MIT 许可](LICENSE)。彗星拖尾的运动与距离场渲染参考了 [lyfiiu/FluidCursor](https://github.com/lyfiiu/FluidCursor)。[第三方 MIT 许可与版权声明](ClickShow/THIRD-PARTY-NOTICES.txt)
