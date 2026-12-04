using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace ClickShow.Entities
{
    /// <summary>
    /// 鼠标按键状态
    /// </summary>
    class MouseButtonState
    {
        /// <summary>
        /// 按下时间
        /// </summary>
        public long? DownTimeTicks { get; set; }

        /// <summary>
        /// 按下位置
        /// </summary>
        public Point DownPosition { get; set; }

        /// <summary>
        /// 该次按下被静默（抬起时也应静默，避免用旧状态误触发）
        /// </summary>
        public bool Suppressed { get; set; }

        /// <summary>
        /// 当前按键是否仍处于按下状态。
        /// </summary>
        public bool IsDown { get; set; }

        /// <summary>
        /// 最近一次鼠标位置（屏幕坐标）。
        /// </summary>
        public Point LastPosition { get; set; }

        /// <summary>
        /// 是否已请求显示按住提示环。
        /// </summary>
        public bool HoldRequested { get; set; }

        /// <summary>
        /// 按住提示环是否已经显示。
        /// </summary>
        public bool HoldVisible { get; set; }

        /// <summary>
        /// 按住提示环开始显示的时间；0 表示当前没有可见的按住环。
        /// </summary>
        public int HoldVisibleSinceTicks { get; set; }

        /// <summary>
        /// 本次按住环是否由拖动阈值触发，而不是由按住时间触发。
        /// </summary>
        public bool HoldTriggeredByMove { get; set; }

        /// <summary>
        /// 本次按下已被识别为文字选择拖动，后续不再显示按住环。
        /// </summary>
        public bool SuppressHoldForTextSelection { get; set; }

        /// <summary>
        /// 用于取消按住延迟的任务。
        /// </summary>
        public CancellationTokenSource HoldDelayCancellation { get; set; }

    }
}
