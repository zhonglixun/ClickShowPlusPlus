# ClickShow++ 技术债、性能与架构审计

日期：2026-12-06
审计基线：`c6d6002` + 当前未提交的 Win32 Layered Window 改动
范围：本地代码、构建、运行态测量；不包含任何提交、推送或发布操作

## 1. 结论

这个项目不属于“必须推倒重写”的状态。核心业务规模并不大，主要风险来自长期迭代后把输入、特效、设置、托盘、更新和设置界面都堆进了同一个 WPF 窗口对象。

建议采用渐进式收口，而不是重写整个软件：

1. 先把后台能力从 `MainWindow` 中拆出来，让设置界面变成可创建、可销毁的前台壳。
2. 把全局鼠标钩子和特效调度移出 WPF UI 线程。
3. 把点击波纹、按住环、鼠标浮标、滚轮提示统一到一个原生覆盖层体系。
4. 再拆分设置页和 ViewModel，最后补测试、日志和发布硬化。

这样每一步都可以独立构建、实机验证和回退，不需要一次性承担大爆炸式重构风险。

## 2. 本次 Win32 Layered Window 落地

### 已实现

- 新增 `UI/NativeLayeredWindow.cs`：32 位 ARGB DIB + `UpdateLayeredWindow`，窗口具备透明命中、无激活、工具窗口和置顶属性。
- 新增 `UI/HoverDotOverlay.cs`：鼠标浮标缓存位图，鼠标移动时只更新目标坐标。
- 新增 `UI/ScrollFeedbackOverlay.cs`：保留原滚轮运动模型，使用独立渲染计时器和高精度计时；不再依赖透明 WPF 窗口的合成帧率。
- 删除 `HoverDot.xaml(.cs)` 与 `ScrollDirectionIndicator.xaml(.cs)`，避免两套实现并存。
- 滚轮箭头使用抗锯齿 alpha mask 缓存，按显示器 DPI 和缩放档位复用；淡出通过 `UpdateLayeredWindow` 的常量 alpha 完成。
- 滚轮反馈尊重“渲染帧率”设置；自动模式按显示器刷新率取值，并限制在 30–120 fps。

### 已实机验证

- Debug/Release 构建：0 warning / 0 error。
- 本机显示：1920×1080，180 Hz，单显示器，100% 缩放。
- 鼠标浮标的原生窗口始终为屏幕光标坐标减半尺寸，300 次合成移动采样中位置误差为 0 px。
- 滚轮提示窗口会跟随当前系统光标，不依赖鼠标移动事件延长生命周期。
- 最后一次滚轮脉冲后，即使持续移动鼠标，提示也会在约 900 ms 内消失，不会残留。
- 在任务栏/通知区域滚动时，不创建可见滚轮提示窗口。
- 快速交替上下滚轮与鼠标移动压力测试后进程仍响应，覆盖层可正常隐藏。
- 浅色/深色设置页均未受覆盖层迁移影响。

### 当前限制

- 本机只有一台 100% 缩放显示器，无法实机覆盖 125%/150%/200% 以及混合 DPI 多屏。
- 原生滚轮提示在高频持续滚动压力下仍有进一步优化空间；当前属于短时活动开销，空闲时为零。
- 点击波纹和按住环仍使用 `AllowsTransparency=True` 的 WPF 窗口，尚未迁移。

## 3. 主要问题

### P0：设置写入不是原子操作

`Utility/SettingsStore.cs` 目前直接 `File.WriteAllText(NewPath, ...)`。进程在写入过程中退出、断电或磁盘异常时，可能留下不完整 JSON，下一次启动直接回退默认配置。

建议：

- 写入同目录临时文件，`FileStream.Flush(true)` 后再用 `File.Replace`/`File.Move` 原子替换。
- 保留一个 `.bak` 最近成功版本。
- 配置增加 `SchemaVersion`，升级迁移按版本执行。
- 启动时只读取一次配置快照，不要分别重复解析语言、主题、强调色。

### P0：全局鼠标钩子运行在 WPF UI 线程

`App.OnStartup` 创建 `MainWindow` 后，由 `MainWindow.StartBackend()` 在 UI 线程安装 `WH_MOUSE_LL`。设置页布局、动画、模态对话框或异常卡顿都会延迟钩子回调；Windows 对低级别钩子有超时保护，严重时可能直接摘除钩子。

建议：

- 用独立消息循环线程承载全局钩子。
- 将输入事件压缩后投递给特效协调器，WPF 只接收“设置页需要刷新”这种低频消息。
- 为钩子安装/失败/移除建立明确状态和自动恢复。

### P1：`MainWindow` 已成为 God Object

现状：

- `UI/MainWindow.xaml.cs` 约 3593 行、129.6 KB。
- `UI/MainWindow.xaml` 约 2359 行、174.2 KB。
- 同一个类同时负责窗口生命周期、颜色编辑、进程列表、托盘、自动更新、自动启动、鼠标钩子、特效调度、预览和配置迁移。

这不是单纯的“文件太长”，而是任何新功能都同时触碰 UI、运行时状态和系统副作用，回归面会持续扩大。

建议先拆成同项目的部分类，降低单次修改范围：

- `MainWindow.Settings.cs`
- `MainWindow.Tray.cs`
- `MainWindow.Update.cs`
- `MainWindow.Effects.cs`
- `MainWindow.Preview.cs`

随后再提取服务，而不是把部分类当作最终架构。

### P1：设置窗口生命周期与后台服务强耦合

当前即使 `--silent` 启动，也会构造 `MainWindow` 和完整 XAML；用户打开一次设置后，关闭只是 `Hide()`，WPF 可视树和渲染资源继续常驻。

实测（Release，本机）：

- 仅托盘启动、不显示窗口：Working Set 约 101 MB，Private 约 40 MB。
- 打开设置再关闭到托盘并稳定后：Working Set 约 196 MB，Private 约 110 MB。
- 稳定空闲 CPU 可降到 0。

这说明“看过一次设置后不再打开”的用户会长期承担接近两倍的私有内存。

建议：

- 新建 `ClickShowRuntime`/`AppHost` 持有后台服务和托盘。
- 设置窗口在第一次打开时按需创建。
- 关闭到托盘时销毁设置窗口，保留轻量 `SettingsViewModel` 或设置快照；托盘再次点击时重建窗口。
- 对托盘常驻场景设定目标：不看设置时 Private ≤ 60 MB，看过并关闭后尽量回落到同一量级。

### P1：点击波纹和按住环仍是透明 WPF 窗口

`UI/ClickIndicator.xaml.cs` 仍依赖 `AllowsTransparency=True` 和 WPF `Storyboard`。之前已经确认这类窗口在部分高刷环境无法贴近显示器刷新率。

建议：

- 复用本次的 `NativeLayeredWindow` 思路，抽出统一 `IEffectSurface`。
- 点击波纹、按住呼吸环、鼠标浮标、滚轮箭头共用一个按显示器刷新率驱动的渲染调度器。
- 只有设置页预览继续使用 WPF；真实桌面特效使用原生覆盖层。
- 不再为每次点击维护一个 WPF `Window`，改为固定数量的原生 surface 池。

### P1：静默判断处于高频热路径

每次按下或滚轮事件都会调用 `SilenceChecker.ShouldSuppress`，其中可能执行：

- `GetForegroundWindow`、`GetWindowRect`、`GetMonitorInfo`；
- `Process.GetProcessById(...).ProcessName`；
- LINQ 字符串归一化；
- 异常捕获。

这会造成不必要的分配、句柄查询和偶发异常，并且全部发生在输入响应路径上。

建议：

- 通过 `SetWinEventHook(EVENT_SYSTEM_FOREGROUND)` 维护当前前台窗口缓存。
- 缓存 `hwnd -> pid/exe/class/fullscreen`，只在窗口切换、移动、分辨率变化时失效。
- 进程名优先用 `QueryFullProcessImageName`，避免频繁构造 `Process` 对象。
- 对静默列表建立 `HashSet<string>`，事件路径不再做 LINQ 扫描。

### P1：空异常捕获过多，问题会被静默吞掉

源码中检测到 24 处 `catch { }` 或等价空处理，分布在主窗口、设置、图标解析、主题监听和平台辅助类中。

建议：

- 引入轻量日志服务，写入 `%LOCALAPPDATA%\ClickShow\logs`，按大小滚动。
- 只对“明确可降级”的平台探测保留捕获，并在 Debug 输出或日志中记录异常类型和上下文。
- 增加 `DispatcherUnhandledException`、`AppDomain.UnhandledException`、`TaskScheduler.UnobservedTaskException` 兜底。

### P2：更新链路缺少取消、超时与发布签名

当前更新已经校验清单中的 SHA-256，这是正确的，但仍有以下缺口：

- 下载没有 `CancellationToken` 和明确的网络超时。
- 临时文件名直接来自远端清单，缺少本地随机化和旧文件清理。
- SHA-256 与下载地址来自同一远端清单；如果仓库或清单被控制，完整性校验不能替代发布者身份验证。
- 当前 Release 安装器未做 Authenticode 签名。

建议：

- 抽出 `UpdateService`，所有网络操作可取消，并在窗口关闭时安全终止。
- 下载到随机临时目录，安装成功后清理。
- 检测可用的 Authenticode 签名；无签名或签名者不匹配时阻止静默安装。
- 发布流程增加签名步骤和签名验证步骤。

### P2：缺少自动化测试和静态分析

当前没有测试项目，也没有 CI 校验：

- 10 个语言文件当前均为 150 个 key，但以后可能漂移；
- 配置迁移和导入导出缺少回归测试；
- 特效坐标/生命周期依赖人工观察；
- 版本号分散在多个文件中。

建议增加：

- xUnit 测试项目：设置迁移、导入导出、颜色解析、滚动运动模型、更新清单解析、语言 key 对齐。
- 分析器：`EnableNETAnalyzers`、`AnalysisLevel=latest`，逐步启用 nullable。
- GitHub Actions：`dotnet build -c Release`、测试、检查语言 key、检查版本号一致性。

### P3：设置页 XAML 资源体量较大

`MainWindow.xaml` 174 KB、`FluentStyles.xaml` 72 KB。当前可维护性尚可，但每次启动/创建窗口都要解析完整可视树。

建议：

- 按页面拆成 `Views/AppearancePage`、`SilencePage`、`GeneralPage`。
- 样式拆成基础控件、特效设置、更新/托盘三组 ResourceDictionary。
- 页面控件按需加载，避免所有高级设置和帮助信息一次性实例化。

## 4. 建议目标架构

```text
ClickShow.AppHost
├─ SettingsService
│  ├─ SettingsSnapshot / SchemaVersion
│  ├─ AtomicStore + Backup + Migration
│  └─ Import/Export
├─ InputService（独立消息循环线程）
│  ├─ MouseHook
│  └─ ForegroundWindowCache
├─ EffectCoordinator
│  ├─ ClickEffect
│  ├─ HoldEffect
│  ├─ HoverDotEffect
│  ├─ ScrollEffect
│  └─ IEffectSurface / OverlaySurfacePool
├─ TrayService
├─ UpdateService
└─ SettingsWindowHost
   └─ 按需创建 / 关闭销毁 / 仅保留 ViewModel
```

职责边界：

- `AppHost` 不引用具体页面控件。
- `InputService` 不知道 WPF 页面是否存在。
- `EffectCoordinator` 只消费标准化输入事件和设置快照。
- `SettingsWindow` 只负责展示和编辑，不直接安装全局钩子或启动下载。
- `UpdateService` 不直接操作界面，只发状态事件。

## 5. 分阶段实施顺序

### 阶段 A：低风险止血

1. 原子化设置保存并保留备份。
2. 增加滚动日志和全局异常兜底。
3. 前台窗口/静默判断加缓存。
4. 建测试项目，先覆盖设置迁移、语言 key、滚动模型。
5. 所有覆盖层在销毁时检查 HWND、DIB、计时器和事件解绑。

验收：

- 连续保存/导入/重置 1000 次不产生损坏配置。
- 空闲 CPU 接近 0。
- 输入热路径不再按事件查询进程。
- 构建 0 warning。

### 阶段 B：拆出后台运行时

1. 把设置、钩子、托盘、更新、覆盖层状态迁到 `AppHost`/services。
2. `MainWindow` 改为按需创建的设置窗口。
3. 关闭到托盘时销毁设置窗口，托盘图标和后台服务保持。
4. 先把代码按部分类拆分，再做服务提取，降低单次变更风险。

验收：

- `--silent` 启动不创建完整设置窗口。
- 打开设置再关闭后，Private 回落到接近托盘基线。
- 第二个实例唤醒设置窗口行为不变。
- 托盘、自动更新、开机自启行为不变。

### 阶段 C：统一原生特效

1. 抽 `IEffectSurface` 和 `OverlayRenderScheduler`。
2. 迁移点击波纹与按住环到原生覆盖层。
3. 将浮标、滚轮、波纹共用一个按显示器刷新率驱动的调度器。
4. 保留设置页预览的 WPF 实现，但使用同一运动模型。

验收：

- 180 Hz 屏幕上不出现透明 WPF 合成上限。
- 覆盖层数量固定，不随点击次数增长。
- 多屏切换、DPI 切换、任务栏区域和全屏静默均通过测试。
- 覆盖层隐藏时不遗留窗口、计时器或 CPU 唤醒。

### 阶段 D：设置页模块化

1. 拆分三页为独立视图。
2. 用页面 ViewModel 承载可测试状态；不强制全项目引入 MVVM 框架。
3. 资源字典按页面/控件拆分。

验收：

- `MainWindow.xaml` 与其代码后置不再承担业务服务。
- 单页修改不触碰其他页控件树。
- 所有 10 种语言在 960×640 和默认尺寸下无裁切。

### 阶段 E：发布与供应链硬化

1. Authenticode 签名 exe 和安装器。
2. 更新服务校验签名与哈希。
3. CI 自动构建、测试、版本一致性检查和发布产物哈希。
4. 安装、覆盖升级、卸载和保留配置做自动/半自动验证。

## 6. 目标指标

| 指标 | 目标 |
| --- | --- |
| 托盘静默启动 Private | ≤ 60 MB |
| 设置关闭后 Private | 尽量回落到托盘基线 |
| 稳定空闲 CPU | 0–0.1% 单核 |
| 浮标/滚轮跟手误差 | ≤ 1 px |
| 60 Hz 下输入到可见反馈 | ≤ 16.7 ms |
| 120 Hz 下输入到可见反馈 | ≤ 8.3 ms |
| 连续 1000 次点击/滚动 | HWND、计时器、事件订阅不增长 |
| 配置保存/导入/重置 | 1000 次无损坏 |
| 语言 key | 10 个文件完全一致 |
| 构建 | 0 warning / 0 error |

## 7. 不建议做的事

- 不建议一次性重写全部 XAML 或应用框架。
- 不建议为了“架构整洁”引入大型 MVVM/DI 框架，现有项目规模用轻量服务组合更合适。
- 不建议继续在每个新功能上新增一个透明 WPF 窗口。
- 不建议用更多 `DispatcherTimer` 或 `CompositionTarget.Rendering` 修补原生合成问题。
- 不建议在没有自动化回归前同时迁移输入线程、特效层和设置页三层。

## 8. 本次收口结果（2026-12-06）

### 已落地

- 后台运行时 `ClickShowRuntime` 与设置窗口解耦；`--silent` 不再构造完整设置窗口。
- 设置窗口关闭后销毁，托盘、鼠标钩子、特效和更新检查继续由运行时持有。
- 点击波纹、按住环、鼠标浮标、滚轮反馈均迁移到 Win32 layered window。
- 设置保存改为临时文件 + 写穿 + 原子替换 + `.bak` 恢复，并支持损坏配置回退。
- 前台窗口/静默判断加入短时缓存；应用日志与全局异常兜底已接入。
- 更新清单解析从 `MainWindow` 抽到 `UpdateManifest`，增加版本/发行包校验、15 秒检查超时、下载取消和随机临时文件名。
- 手动检查、下载进度、校验失败状态统一由运行时提供，窗口只负责显示。
- 设置代码后置拆分出 `MainWindow.Update.cs` 与 `MainWindow.Processes.cs`，避免继续扩大单个文件职责。
- 新增 `ClickShow.Tests`，覆盖配置原子读写/备份恢复、迁移、深拷贝、滚动模型、缓动采样、原生窗口句柄回收、更新清单、10 种语言 key 和版本一致性。

### 自动化验证

- `dotnet build ClickShow.sln -c Debug`：0 warning / 0 error。
- `dotnet build ClickShow.sln -c Release`：0 warning / 0 error。
- `dotnet test ClickShow.Tests/ClickShow.Tests.csproj -c Debug`：16/16 通过。
- `dotnet test ClickShow.Tests/ClickShow.Tests.csproj -c Release`：16/16 通过。
- 原生 layered window 50 次创建、渲染、销毁后 USER/GDI 句柄增量均在 8 个以内。
- 关闭设置窗口后等待托管 GC，gcdump 中不再有可达的 `ClickShow.MainWindow` 实例；运行时继续存活。

### 同版本性能对比

测试环境：Windows 11，单显示器 1920×1080 @180 Hz，100% DPI；基线为同一 `2.6.2` 提交的 Release single-file 构建。

| 指标 | 重构前 | 本次 | 变化 |
| --- | ---: | ---: | ---: |
| 直接启动到设置窗口可见（5 次平均） | 4162 ms | 2021 ms | 约 51% 更快 |
| 关闭设置窗口到托盘（5 次平均） | 1302 ms | 420 ms | 约 68% 更快 |
| 仅托盘静默启动 Private | 113.47 MB | 98.72 MB | 约 13% 更低 |
| 仅托盘静默启动 Working Set | 221.49 MB | 197.57 MB | 约 11% 更低 |
| 仅托盘静默启动 Handles | 414 | 397 | 约 4% 更低 |
| 设置窗口打开后 Private | 220.88 MB | 233.96 MB | 约 6% 更高 |
| 设置窗口关闭后 Private | 217.71 MB | 218.62 MB | 基本持平 |
| 设置窗口关闭后 Handles | 972 | 934 | 约 4% 更低 |
| 稳定空闲 CPU | 约 0.5% 全核样本 | 约 0.9% 全核样本 | 均为极低，差异受后台检查时机影响 |

需要说明：设置窗口打开后，新的 Fluent 可视树比旧版约重 6%；关闭后第一轮与旧版基本持平。
连续打开/关闭 10 次后 Private 稳定在约 242 MB，Working Set 约 400 MB，线程数约 47；
内存会在前 4–5 次后进入平台期，托管堆检查确认没有可达的 `MainWindow` 实例。
因此“托盘静默开销、启动和关闭延迟”有明确改善，但“设置窗口打开后的峰值内存”并未比旧 UI 更低，这是当前剩余取舍。

### 仍受限或未覆盖

- 本机只有 100% DPI 单显示器，无法硬件验证 125%/150%/200% 与混合 DPI 多屏组合；代码路径已使用 Per-Monitor V2 和逐点显示器查询，但这不等于实机覆盖。
- 更新资产和安装器仍未做 Authenticode 签名；需要正式代码签名证书后才能完成供应链签名闭环。
- 设置页 XAML 仍集中在单一窗口资源中，代码后置已按更新/进程等职责拆分；把三页完全变成独立 UserControl 仍可在后续版本继续推进，当前未为架构目标冒险重写已稳定的视觉树。
