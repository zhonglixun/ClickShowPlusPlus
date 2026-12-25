# 更新亮点（可选）

发布新版本时，可以在 `docs/latest.json` 里增加可选字段 `whatsNew`。应用运行到对应版本并检查更新后，会在用户打开设置窗口时显示一次“更新亮点”通知框。

## 内容规则

- 只放对用户有信息价值的内容：新功能、用户能感知的行为变化、值得升级的重要修复。内部重构、文案微调、维护性改动等没有用户价值的内容不要写进 `whatsNew`。
- 如果某个版本没有值得弹出提示的内容，直接省略 `whatsNew`；应用不会显示空弹窗。
- 每个带 `whatsNew` 的版本都必须为全部 10 种界面语言提供完整内容，并逐语言检查术语与表达，不能只依赖运行时回退。
- 建议每次 1–4 条，最多 6 条；完整更新日志仍放在 GitHub Release 页面，通知框里的“查看完整更新说明”会打开该页面。
- 只有视觉变化才添加 `demo`；非视觉变化不要添加，避免出现无意义的动态展示入口。

## 格式

```json
{
  "version": "3.1.0",
  "page": "https://github.com/zhonglixun/ClickShowPlusPlus/releases/tag/v3.1.0",
  "assets": [],
  "whatsNew": {
    "zh-CN": {
      "title": "这次更新值得关注的变化",
      "summary": "一句话可选的补充说明。",
      "highlights": [
        {
          "title": "亮点标题",
          "description": "一两句话说明它为什么值得关注。",
          "demo": "ripple"
        }
      ]
    },
    "en-US": {
      "title": "Highlights in this update",
      "summary": "Optional one-line context.",
      "highlights": [
        {
          "title": "Highlight title",
          "description": "One or two sentences on why it matters.",
          "demo": "ripple"
        }
      ]
    }
  }
}
```

## 规则

- `whatsNew` 必须为每个支持的语言提供一份内容；代码仍保留回退到 `en-US`、`zh-CN` 和第一份有效内容的防御逻辑。
- 每个语言最多显示 6 条 `highlights`，只显示标题和简短说明；没有有效 `highlights` 的语言会被忽略。
- 如果某条亮点本身是视觉变化，可以增加可选 `demo`：`ripple`（点击波纹）、`hold`（长按反馈）、`scroll`（滚轮提示）、`hover`（鼠标浮标）或 `trail`（高速拖尾）。带 `demo` 的条目会显示“查看动态效果”，展开后播放内置动态演示。
- 不涉及视觉变化的条目不要写 `demo`，这样不会出现动态展示入口。未知的 `demo` 会被忽略。
- 仅接受纯文本，`title` 最多 80 个字符，`summary` 最多 220 个字符，`description` 最多 260 个字符。
- 通知按版本最多显示一次；用户在看到并关闭通知后才会把该版本标记为已展示，因此未打开设置或拉取失败时不会丢失提示。
- 拉取失败不会标记已展示，后续检查成功时仍会提示。
