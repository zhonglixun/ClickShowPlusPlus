# ClickShow++ 隐私说明

[English](#english)

**鼠标和键盘反馈在电脑上计算。** ClickShow++ 不需要登录，没有内置使用统计，也不会把按键、鼠标轨迹、应用列表、设置或诊断日志上传给维护者。程序会联网检查更新。

## 为什么需要处理输入？

- **鼠标特效**：程序在后台接收鼠标按键、滚轮和指针位置，用来绘制特效、判断拖动和识别手势。演示模式会在屏幕上显示操作提示，录屏或共享屏幕时别人也可能看到。
- **侧键与快捷键**：部分鼠标把侧键报告为键盘组合键。Windows 原始输入可能同时送来普通键盘事件，程序按设备来源区分。双击 Ctrl 需要识别左右 Ctrl 和中途是否按了别的键。主动录制快捷键时，会临时监听按键，完成、取消或失焦后结束。保存的是配置的绑定，不是打字或鼠标活动历史。
- **应用和屏幕规则**：按需读取前台进程名、窗口和屏幕范围、指针形状等信息。选择应用时还会在本机列出可选进程。静默主要控制特效显示，不代表所有监听都已停止。要完全停止，请在托盘菜单选择退出。

## 本机保存什么？

| 位置 | 内容 |
| --- | --- |
| `%APPDATA%\ClickShow\` | `setting.json` 及备份，包括外观、按键绑定、应用和屏幕规则；`update-notice.json` 用于避免重复展示更新亮点。旧版可能从「文档」中的 `ClickShow.setting` 迁移。 |
| `%LOCALAPPDATA%\ClickShow\logs\` | 启动、更新检查、特效状态与故障信息。日志超过 2 MiB 后在下次写入时轮换，保留上一份。`session.active` 用于判断上次是否正常退出，意外断电等也可能留下它。 |
| `%TEMP%` | 你选择下载的更新安装程序，安装后可能仍在。 |

开启开机启动会在当前用户的 Windows 启动项中写入程序路径。便携版默认也使用上述用户目录。只想分享配色和动效时，请导出外观方案；完整配置可能包含应用名称和按键绑定。公开提交问题前请检查日志和截图中的个人信息。

## 遇到问题时怎么做？

在 **通用 → 故障诊断** 中选择 **导出诊断报告**，自行保存 ZIP 文件。一般故障不需要开启详细诊断。报告包含系统和软件版本、显示器分辨率、缩放和刷新率、功能状态，以及最近最多 300 条结构化记录。错误仅保留类型、错误码和可识别的程序调用位置，不复制异常原文。旧版原始日志可能含个人路径，不会原样打包。

如果出现卡顿，可先开启 **详细诊断**，复现后停止并导出。即使关掉设置窗口，记录也会继续，最多 5 分钟。期间约每 10 秒和停止时在日志里保存性能汇总，包括程序内的渲染耗时、输入排队时长、屏幕切换次数和资源用量；不是屏幕录制，也不代表显示器实际输出帧率。重新启动不会自动开启。

报告不包含完整配置、应用名单、按键内容、鼠标轨迹、窗口标题、剪贴板或截图。**不会自动上传**，请检查内容后再决定是否分享。导出的文件由你保管，不随本机日志轮换删除。

如需清理，先关闭开机启动并从托盘退出，备份需要的配置后再清理上述 ClickShow 文件。若保留旧版配置，下次启动可能重新迁移。卸载程序不等于删除个人配置。

## 什么时候联网？

普通启动约 10 秒后，或手动检查更新时，程序向 `raw.githubusercontent.com` 请求公开的 [更新清单](latest.json)。版本和完整版 / Lite 的匹配在本机完成。关闭更新通知**不会**关闭检查。选择下载后才会从 GitHub 及其文件分发服务获取安装包；打开项目链接会调用浏览器。Lite 安装程序在缺少运行时时，可按你的选择打开微软下载页。

这些服务可收到 IP 地址、所请求的文件和常规网络请求信息，适用各自的隐私政策：[GitHub](https://docs.github.com/site-policy/privacy-policies/github-general-privacy-statement) · [Microsoft](https://privacy.microsoft.com/privacystatement)。

## English

**Privacy policy.** Mouse and keyboard feedback is processed locally. ClickShow++ requires no account, has no usage analytics and does not send keystrokes, pointer paths, application lists, settings or diagnostic logs to the maintainer. It does check for updates online.

- Mouse buttons, wheel input and pointer positions drive effects and gesture recognition. Presentation labels may be visible to anyone watching a recording or screen share.
- Some mice report remapped buttons as keyboard shortcuts. Windows Raw Input can also deliver regular keyboard events; the app distinguishes input sources. Double-tap detection checks which Ctrl key was used and whether another key interrupted it. The shortcut editor listens temporarily until completion, cancellation or loss of focus. Configured bindings are saved, not a typing or pointer history.
- Application and display rules use foreground process names, window and display bounds and cursor information. The app picker lists processes locally. Muting effects does not necessarily stop input monitoring. Exit from the tray to stop the program.

Both installed and portable builds normally keep `setting.json`, its backup and `update-notice.json` in `%APPDATA%\ClickShow\`. Settings include appearance, key bindings, application rules and display selections. Older settings may be imported from `ClickShow.setting` in Documents. Startup, update, effect status and error logs are in `%LOCALAPPDATA%\ClickShow\logs\`. The log rotates on the next write above 2 MiB, keeping one previous copy. A leftover `session.active` file means a clean exit was not confirmed, not necessarily a crash. Update installers may remain in `%TEMP%`. Launch at sign-in stores the executable path in the current user's Windows startup entries.

**General → Troubleshooting → Export diagnostic report** saves a ZIP file locally. It includes system and app versions, display resolution, scaling and refresh rates, feature status and up to 300 recent structured entries. Errors use types, codes and recognized program frames rather than raw messages. Legacy logs may contain paths and are not copied into the report.

For slowdowns, turn on **Detailed diagnostics**, reproduce the problem, then stop and export. Recording continues if you close settings, stops after 5 minutes at most and never starts automatically on relaunch. Aggregate rendering times, input queue delays, display changes and resource usage are logged roughly every 10 seconds and on stop. These are app measurements, not display output FPS or a screen recording.

Reports exclude full settings, application lists, key contents, pointer paths, window titles, clipboard data and screenshots. Nothing is uploaded automatically. Review the ZIP before sharing it. Exported files are not removed by log rotation.

To share only the look, export a visual profile instead of the full configuration. Review logs and screenshots before posting. To remove local data, disable launch at sign-in, exit from the tray, back up anything you need and remove the relevant ClickShow files. Uninstalling may leave settings behind; a remaining legacy file may be imported again.

About ten seconds after normal startup, or on a manual check, the app requests the public [update manifest](latest.json) from `raw.githubusercontent.com`. It compares versions and editions locally. Disabling notifications does not disable checks. Choosing to download retrieves an installer from GitHub and its asset hosts. Project links open in your browser. If the required runtime is missing, the Lite installer can open Microsoft's download page with your confirmation. These services may receive your IP address, requested file and standard request metadata. See the [GitHub](https://docs.github.com/site-policy/privacy-policies/github-general-privacy-statement) and [Microsoft](https://privacy.microsoft.com/privacystatement) privacy statements.
