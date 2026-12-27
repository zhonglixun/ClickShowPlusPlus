using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace ClickShow.Utility
{
    // Phase hint only. Never block on DwmFlush or replace the shared frame clock.
    internal readonly record struct TrailFramePacer(double VBlank, double Period)
    {
        // dwmapi.h: DWM_TIMING_INFO is packed at 1 byte on both x86 and x64.
        // Reserve all counters, but only marshal the two QPC timestamps we use.
        [StructLayout(LayoutKind.Explicit, Size = 292)]
        private struct TimingInfo
        {
            [FieldOffset(0)] public uint Size;
            [FieldOffset(12)] public long RefreshPeriod;
            [FieldOffset(28)] public long VBlank;
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmGetCompositionTimingInfo(IntPtr hwnd, ref TimingInfo timing);

        internal static TrailFramePacer Read()
        {
            try
            {
                // Equal refresh rates do not imply equal phases on two screens.
                if (System.Windows.Forms.SystemInformation.MonitorCount != 1) return default;
                var timing = new TimingInfo { Size = (uint)Marshal.SizeOf<TimingInfo>() };
                if (DwmGetCompositionTimingInfo(IntPtr.Zero, ref timing) == 0)
                    return new(timing.VBlank / (double)Stopwatch.Frequency,
                        timing.RefreshPeriod / (double)Stopwatch.Frequency);
            }
            catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException) { }
            return default;
        }

        internal double Align(double due, double now, double period)
        {
            // DWM reports a desktop-wide phase, not a per-monitor one. Ignore
            // mismatched refresh rates, a stale reading or an unavailable hint.
            if (VBlank <= 0 || Period <= 0 || Math.Abs(Period - period) > period * .015
                || now - VBlank > .65 || VBlank - now > 2 * period) return due;

            double lead = Math.Min(.002, Period / 3);
            double error = Math.IEEERemainder(VBlank - lead - due, Period);
            // Approach over several frames rather than skipping or doubling a
            // frame on the first swipe, or after a phase change.
            double aligned = due + Math.Clamp(error, -.10 * period, .10 * period);
            return aligned > now + .0006 ? aligned : due;
        }
    }
}
