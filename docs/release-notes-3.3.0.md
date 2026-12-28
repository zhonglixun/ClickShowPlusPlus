# ClickShow++ 3.3.0

找不到指针时，让一圈银白色的光帮你定位。录屏时，可以让观众看清你按了哪个键、滚向哪里。**凝光聚焦、双击回响和演示模式默认关闭**，升级后可以按需开启。

## 凝光聚焦：快速找到鼠标

「凝光聚焦」默认关闭。在「场景」中开启后，轻按两次左 Ctrl 键，光环就会聚拢到指针周围。移动鼠标时光环会一直跟随，停稳 6 秒后才向外散开。找到指针后，点击鼠标就能提前结束聚焦。

如果指针在大屏幕边缘不容易看见，可以再开启「全屏压暗」。光环外的背景会变黑，只影响指针所在的屏幕。这个选项默认关闭。

也可以改用双按右 Ctrl、晃动鼠标或自定义快捷键。使用快捷键时，按住可持续聚焦，松开后光环散开。切到手势或关闭聚焦后，原来的快捷键会让给其他程序，切回来仍保留你的设置。

四种激活方式参考了 [Microsoft PowerToys 的「查找我的鼠标」](https://learn.microsoft.com/zh-cn/windows/powertoys/mouse-utilities#find-my-mouse)。如果同时使用两个工具，建议选择不同的手势，以免两个光环同时出现。

## 双击回响

在「外观 → 点击波纹」里开启「双击回响」，试试「追光合环」「回吸绽放」和「柔弹透镜」。选好样式后，在上方的预览区双击就能比较。单击仍使用原来的波纹。

## 录屏与日常使用

- **演示模式**：默认按 `Ctrl+Alt+2`，指针旁会标出鼠标按键、双击、拖动和滚动方向。再按一次，恢复日常外观。
- **特效总开关**：默认按 `Ctrl+Alt+1` 暂停或恢复全部特效。只想临时安静一会儿，也可以在「场景」里选择静默 10 或 30 分钟，到时自动恢复。
- **切换方式**：主窗口左下角和托盘菜单都有快捷开关。快捷键可以在「场景」里重设；如果组合键已被占用，会提示停用，可以换一组或重新检测。

## 按程序和屏幕选择外观

- 在「场景 → 应用专属外观」中输入程序文件名，保存正在编辑的外观。下次切换到这个程序时自动应用。开启演示模式后，优先使用演示外观。
- 有多块屏幕时，可以只在选中的屏幕上显示特效。已选屏幕全部断开时，特效会暂停，不会突然跑到另一块屏幕上。

## 其他调整

- **自适应浮标**：移动时出现，停下后淡出，点击时给波纹让位。浮标的颜色预览也会跟随它自己的动效风格。
- **轨迹修饰**：可单独修饰拖尾的尾部曲线。喜欢原始轨迹的话，保持关闭即可。
- **设置搜索**：除了 `Ctrl+F`，也可以按 `/` 键。点击搜索框外即可退出输入状态。

## 下载与校验

首次使用推荐完整版安装包。Lite 版需要已安装 .NET 8 桌面运行时（x64）。便携版请解压后运行。

| Windows x64 | 安装版 | 便携版 |
| --- | --- | --- |
| 完整版 | [64.0 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.3.0/ClickShow-Setup-3.3.0.exe) | [63.6 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.3.0/ClickShowPlusPlus-Portable-3.3.0.zip) |
| Lite | [2.4 MB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.3.0/ClickShow-Setup-3.3.0-lite.exe) | [528 KB](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.3.0/ClickShowPlusPlus-Portable-3.3.0-lite.zip) |

<details><summary>SHA-256</summary>

```text
B42A3EB4F4E28DDD16620EB5DFA03BA6322DBFF9F985C95C46E5F243249AD9EB  ClickShow-Setup-3.3.0.exe
7AEB4EBF62D56B341CE98DD1CCBA09C6A46A0EF414E51F47A63A7C423A9AA086  ClickShow-Setup-3.3.0-lite.exe
D68005BC981487EB70EB6AF0615BB4F1B7BB6FEF39C67B6F417ECA7297AFAC80  ClickShowPlusPlus-Portable-3.3.0.zip
A9BC3E613E106BDB6DC501FAAC3AD74EFD8D64DBC2A2266BE3A410DDF75FDA9E  ClickShowPlusPlus-Portable-3.3.0-lite.zip
```

</details>
