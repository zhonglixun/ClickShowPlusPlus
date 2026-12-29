# TrailLab · 真实鼠标轨迹对照

Windows / .NET 8 桌面 SDK。在本目录打开 PowerShell，不需要启动或安装 ClickShow。项目只链接仓库内的渲染源码，不引用产品项目、不依赖 NuGet 包；本机需要已有 SDK 和桌面目标包。

```powershell
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE = '1'
dotnet run --project .\TrailLab.csproj -c Release
```

1. 点 **开始采集**，再移入深色区，不按键快速画 S、急转或折返。点击起最多 **8 秒 / 32,768 点**。移出、失焦、窗口移动或变形、按 Esc 均停止；回来不会续录。
2. 点 **回放**。四格同步，默认 ¼ 速；暂停后可切换原速、逐帧或回到开头。勾选 **跟随头部 2×** 看转角。十字只标示无拖尾时的最新位置；一直只有十字请加快移动。窗口失焦会暂停。
3. **清空** 后才能重新采集。只在采集期订阅测试区的 WPF `MouseMove`，记录区内相对像素及 `Stopwatch` 到达时间（首点为零），不是硬件原始报告。没有全局钩子、轮询、鼠标捕获、日志、导出或网络。清空或关闭会清零样本数组并释放回放引用。

| 组 | Shaping | GlintMode | 对比目的 |
|---|---|---|---|
| A | false | 0 | 当前源码原版 |
| B | false | 1 | 只关方向偏移，保留发光 |
| C | true | 0 | 只改曲线 |
| D | true | 2 | 在 C 上改用稳定高光 |

四组共用采样批次和固定的 120 Hz 仿真时钟，使用 `TrailMotion.Push/Sample`、`TrailGlow.Acceleration`、`TrailSurface.Draw`，速度阈值 1000 DIP/s、长度 160 DIP、淡出 180 ms、蓝色发光宽 16 DIP。不做光标变形、系统指针替换或桌面合成。慢放只改播放速度，不改输入时间。

**读数**：

- 每步是全部仿真步的平均耗时，光栅只算有拖尾时的平均 `Draw` 耗时。分配为同一计时段内 UI 线程的累计托管字节，含缓冲扩容，不含位图上传、对照和界面。首轮可能含 JIT，建议重播对照。
- 头误差是曲线首点到该步最新输入的最大距离，不是输入延迟。「异于」统计拖尾有无、包围框或有效像素不同的步数（B、C 对 A，D 对 C），不代表优劣。
- WPF 更新仅为本段回放推进画面的回调次数/秒；**没测屏幕 FPS，不能用耗时倒推**。

**独立自检**（可选，不开窗口、不采集）：`dotnet run --project .\TrailLab.csproj -c Release -- --self-check`，查看 `$LASTEXITCODE`。构建成功后，`0` 为合成折线的像素、三组差异、朝向路径、头部亮度和淡出检查通过，`1` 为检查失败。

### 产品渲染基准（Windows，可选）

真实手势用上面的 TrailLab；要重复测量同一批输入，用 [RenderBenchmarks](../../ClickShow.Tests/RenderBenchmarks.cs)。它调用产品的绘制和原生分层窗口提交代码，窗口放在虚拟桌面外。不读鼠标、不替换光标、不切换显示器。以下命令在**仓库根目录**的新 PowerShell 中运行，运行完关闭该终端即可：

```powershell
$env:CLICKSHOW_DATA_DIR = "$PWD\.ui\render-bench\profile"
$env:CLICKSHOW_BENCH = '1'
$env:DOTNET_TieredCompilation = '0'
dotnet test .\ClickShow.Tests\ClickShow.Tests.csproj -c Release `
  --filter 'FullyQualifiedName~RenderBenchmarks' --logger 'console;verbosity=detailed' |
  Tee-Object -FilePath .\render-bench.log
```

普通测试默认跳过这四组耗时测试。单测方向可把筛选条件改为 `FullyQualifiedName~RenderBenchmarks.TrailDirections`。保持同一供电和编译设置，避免同时编译或录屏；比较版本时交替跑多轮，不把一次温度或系统负载变化当作优化收益。去掉 `DOTNET_TieredCompilation` 可另测默认 JIT。

| 组 | 固定条件 |
|---|---|
| `TrailDirections` | 160 / 336 DIP 等长直线，横、斜、纵轮换，宽 16 DIP，分别计绘制、提交、合计。336 是长度 240 伸展到 1.4 倍。 |
| `TrailReplay` | 固定 8 字路径，每步两个输入样本，比较原始曲线、开启塑形、塑形叠加浮标和滚轮。使用合成光标。 |
| `PointerFeedback` | 滚轮、浮标、点击、长按拖动逐项计时。 |
| `FocusPhases` | 普通和全屏压暗分别计开场、移动、散开；屏幕矩形为 1920×1080 / 100% 和 3840×2160 / 200%。 |

取 `bench,` 开头的行。每个方向、回放或反馈先热身 120 次，再测 480 次；聚焦热身一轮，再测四轮。耗时为毫秒，`p50` 是中位数，`p95` / `p99` 用来看较慢的帧。`bytes` 是有效像素矩形大小，不是总内存流量；`alloc_B_per_frame` 是测试线程每步平均托管分配，不含原生显存等，空栏表示未单独测量。

`over_240` 是耗时超过 4.17 ms 的样本数。240 Hz 只用于生成动画时间和对照预算，循环不等待显示刷新。测试不含全局输入、调度等待、桌面实际合成和显示器扫描，不能读作实屏 FPS、掉帧数或端到端延迟。

### 修饰前后快照（仅合成数据）

在本目录用 PowerShell 7 直接载入计算源码，不启动窗口，也不读鼠标。下表取自 PowerShell 7.7 / .NET 11 的内存分析，不是产品 .NET 8 的帧率或输入延迟测试。

```powershell
$ui = 'TrailMotion','TrailCurve','TrailFairing','TrailSurface','GlowMaterial','CometMotion','CursorField' |
    ForEach-Object { "../../ClickShow/UI/$_.cs" }
Add-Type -Path ($ui + 'CursorTypes.cs' + 'Replay.cs' + 'Snapshot.cs') -CompilerOptions '/optimize+'
1,1.5,2 | ForEach-Object { [TrailLab.Snapshot]::Measure($_) }
```

以 A 为参照，比较修复前的 D → 只修尾段的 D。81 个输入点、间隔 4 ms，折线上叠加 ±2 DIP 波动。取热点周围 16×16 DIP 内预乘 RGB 亮度的最大绝对差；另外用 `CometMotion.Advance` 计算朝向，不画替换指针。

| 缩放 | 可见帧 | 朝向路径不同帧 | 朝向最大差 | 头部亮度不同帧 | 亮度最大差 /255 | 尾段 RMS（DIP） |
|---|---:|---:|---:|---:|---:|---:|
| 100% | 58 | 53 → 0 | 0.270° → 0 | 56 → 0 | 12.55 → 0 | 0.464 → 0.483 |
| 150% | 58 | 54 → 0 | 0.275° → 0 | 57 → 0 | 12.44 → 0 | 0.465 → 0.487 |
| 200% | 59 | 53 → 0 | 0.270° → 0 | 56 → 0 | 13.62 → 0 | 0.464 → 0.483 |

三档热点位置误差均为 0，A 的尾段 RMS 均为 0.713 DIP。RMS 按 A 的 45%–90% 路段选同序号结点，排除距折角不足 4 个输入间隔的区域，计算到无抖直线的垂距。不是所有轨迹的质量评分。

每帧工作量示例：160 DIP 等距直线、41 个结点时，二次修饰的法向采样对由 330 减至 46；方向高光计算的前后割线对由 167 减至 39，与 A 相同。只计这两处，不包括原版拟合和逐像素光栅化。

**可选安装包**：Release 构建后用 Inno Setup 6 的 `ISCC.exe .\TrailLab.iss` 生成 `bin\setup\TrailLab-Setup.exe`。目标机需 .NET 8 桌面运行时。可选安装目录和两种快捷方式；覆盖升级仅处理工具文件，安装器会提示关闭占用程序。无需安装即可调试。
