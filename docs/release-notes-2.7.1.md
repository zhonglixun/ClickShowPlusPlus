# ClickShow++ 2.7.1

这是一次针对 2.7.0 原生特效层的修复版本，重点修正长按呼吸、预览与桌面效果的视觉一致性，以及不同 DPI 显示器下的尺寸刷新。

## 修复

- 修复长按呼吸只播放一轮后停止的问题，呼吸现在会持续循环；
- 长按环默认初始直径恢复为普通点击波纹的 **55%**；
- 普通点击环保持清晰的 `3.0 DIP` 描边，长按环使用略粗的 `3.4 DIP`；
- 呼吸过程中增加轻微线宽变化，并统一预览与真实效果的透明度范围；
- 预览框点击动画不再缩放描边，修复预览中波纹异常纤细的问题；
- 预览区域不再同时叠加全局原生效果，避免内外两层环互相覆盖、尺寸来回跳变；
- 修复跨不同缩放比例显示器时，长按环没有更新缓冲区尺寸的问题；
- 新增呼吸周期、描边比例和 DPI 尺寸回归测试。

## 验证

- Debug / Release 构建：0 warning / 0 error；
- 自动化测试：22/22 通过；
- 完整版、精简版便携包均已解压启动验证，显示 `2.7.1`；
- 安装器已成功编译。

## 下载

| 文件 | 大小 | 运行环境 |
|---|---:|---|
| `ClickShow-Setup-2.7.1.exe` | 约 62.9 MB | 自带 .NET 运行时 |
| `ClickShowPlusPlus-Portable-2.7.1.zip` | 约 63.5 MB | 解压即用 |
| `ClickShow-Setup-2.7.1-lite.exe` | 约 2.3 MB | 需要 .NET 8 桌面运行时（x64） |
| `ClickShowPlusPlus-Portable-2.7.1-lite.zip` | 约 0.30 MB | 同上 |

## 校验值（SHA256）

```text
ClickShow-Setup-2.7.1.exe
E816C2416E06AE1135C14650F1963B53B96AAA9F5F22E62C27B15008E6CA3DB2

ClickShowPlusPlus-Portable-2.7.1.zip
84F3991DF99E8DB0C3F547DBB08868FB83534E016130FE3F64D7EABD5C85D088

ClickShow-Setup-2.7.1-lite.exe
D5436ACDA0FDCCA2EF1DA499E15F64D42E36C222A510978A804083197241CA14

ClickShowPlusPlus-Portable-2.7.1-lite.zip
6FFF72CDC4D342734B5908709FAC846D9E66D1D0A74DD7F15757CE809C17FF0D
```

---

This patch fixes continuous hold breathing, restores the 55% hold-ring scale, aligns preview and desktop stroke/opacity behavior, and makes hold overlays resize correctly across mixed-DPI monitors.
