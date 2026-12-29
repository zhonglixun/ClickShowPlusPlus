# ClickShow++ 3.4.0

## 自己看得到，截图和录屏可以不带特效

在「场景」里关闭 **截图和录屏中显示特效**，你仍然能看到波纹、浮标、拖尾等鼠标特效，支持此功能的截图和录屏工具则不会把它们录进去。这个开关默认开启，升级后沿用原来的显示方式。

需要 Windows 10 版本 2004 或更高版本。不同工具的捕获方式不同，正式录制前建议先试录一小段。

## 遇到问题时，导出本机诊断报告

打开「通用 → 故障诊断」，点击 **导出诊断报告**，就能将系统版本、特效状态和近期故障信息保存为 ZIP 文件。

如果遇到卡顿，可以先开启 **详细诊断**，复现问题后停止并导出。详细诊断默认关闭，最长运行 5 分钟。关闭设置窗口不影响记录。

报告不包含按键内容、鼠标轨迹或屏幕截图，也不会自动上传。分享前请先检查内容。[了解报告包含哪些信息](https://github.com/zhonglixun/ClickShowPlusPlus/blob/v3.4.0/docs/privacy.md)

## 其他调整

- 按功能需要启用输入监听，提前过滤无关的键盘事件。
- 优化拖尾与凝光聚焦的部分绘制过程，保留原有效果。

## 下载与校验

首次使用推荐完整版安装包。Lite 版需要已安装 .NET 8 桌面运行时（x64）。便携版请解压后运行。

| Windows x64 | 安装版 | 便携版 |
| --- | --- | --- |
| 完整版 | [64.1 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.4.0/ClickShow-Setup-3.4.0.exe) | [63.6 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.4.0/ClickShowPlusPlus-Portable-3.4.0.zip) |
| Lite | [2.5 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.4.0/ClickShow-Setup-3.4.0-lite.exe) | [555 KB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.4.0/ClickShowPlusPlus-Portable-3.4.0-lite.zip) |

<details><summary>SHA-256</summary>

```text
1FB3684B8C2249D2668D767DA85250190AAE14F30F9917B875D6774887BD4967  ClickShow-Setup-3.4.0.exe
09296A06F5CA0B8434037E42E7F80031EE5054C32B5FF155A365BE0F76E06C0D  ClickShow-Setup-3.4.0-lite.exe
A1BCC4C5404E090D6673541FFEAC755A83D553E761DEC0F6B70D00FA711D7098  ClickShowPlusPlus-Portable-3.4.0.zip
B11430C635159CF7068894908C6A88BBD55774E9C30AFB7438292D74712E1236  ClickShowPlusPlus-Portable-3.4.0-lite.zip
```

</details>
