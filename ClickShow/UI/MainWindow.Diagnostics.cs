using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using ClickShow.Utility;
using Microsoft.Win32;

namespace ClickShow
{
    public partial class MainWindow
    {
        private DiagnosticMonitor _diagnostics;

        private void RefreshDiagnostics()
        {
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.InvokeAsync(RefreshDiagnostics);
                return;
            }
            if (_closed) return;
            bool active = _diagnostics?.Active != null;
            DiagnosticsSwitch.IsEnabled = _diagnostics != null;
            DiagnosticsSwitch.IsChecked = active;
            DiagnosticsHint.SetResourceReference(TextBlock.TextProperty, active ? "diagnosisActive" : "diagnosisHint");
        }

        private void DiagnosticsSwitch_Click(object sender, RoutedEventArgs e)
        {
            if (DiagnosticsSwitch.IsChecked == true) _diagnostics?.Start();
            else _diagnostics?.Stop();
        }

        private async void ExportDiagnostics_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new SaveFileDialog
            {
                Title = L("diagnosisExport"), Filter = "ZIP (*.zip)|*.zip", DefaultExt = ".zip",
                FileName = $"ClickShow-Diagnostics-{DateTime.Now:yyyyMMdd-HHmmss}.zip"
            };
            if (dialog.ShowDialog(this) != true || _closed) return;
            ExportDiagnosticsButton.IsEnabled = false;
            try
            {
                var report = new DiagnosticReport(_runtime, L);
                var destination = dialog.FileName;
                await AppLog.FlushAsync();
                await Task.Run(() => report.Save(destination, AppLog.Folder));
                if (!_closed) ShowInlineNotice(NoticeSeverity.Success, L("diagnosisSaved"));
            }
            catch (Exception ex)
            {
                AppLog.Warn(LogEvent.ReportExport, ex);
                if (!_closed) ShowInlineNotice(NoticeSeverity.Error, L("diagnosisFailed"));
            }
            finally { if (!_closed) ExportDiagnosticsButton.IsEnabled = true; }
        }

        private void OpenLogs_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var folder = Directory.CreateDirectory(AppLog.Folder);
                Process.Start(new ProcessStartInfo(folder.FullName) { UseShellExecute = true })?.Dispose();
            }
            catch (Exception) { ShowInlineNotice(NoticeSeverity.Error, L("diagnosisOpenFailed")); }
        }
    }
}
