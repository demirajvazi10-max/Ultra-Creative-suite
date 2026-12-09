using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using WpfSaveFileDialog = Microsoft.Win32.SaveFileDialog;

namespace UltraVideoEditor
{
    /// <summary>
    /// v2.1 — File → Export timeline as Final Cut Pro X (FCPXML) and as AAF.
    /// </summary>
    public partial class MainWindow
    {
        private async void ExportFcpxml_Click(object sender, RoutedEventArgs e)
        {
            if (timelineItems.Count == 0) { LogMessage(L("msg_no_clips_to_render"), true); return; }
            string name = string.IsNullOrEmpty(_currentProjectPath)
                ? "Ultra project"
                : Path.GetFileNameWithoutExtension(_currentProjectPath);
            var dlg = new WpfSaveFileDialog
            {
                Filter = L("xch2_fcpxml_filter"),
                DefaultExt = "fcpxml",
                FileName = name + ".fcpxml"
            };
            if (dlg.ShowDialog() != true) return;
            try
            {
                double fps = await ExchangeFpsAsync();
                var clips = ClipsForExchange();
                // Populate per-clip effective volume (clip volume * track mixer gain) for FCPXML adjust-volume
                foreach (var c in clips)
                {
                    var src = timelineItems.FirstOrDefault(i =>
                        i.TrackIndex == c.Track &&
                        Math.Abs(i.Start - c.Start) < 0.01 &&
                        string.Equals(i.Path, c.Path, StringComparison.OrdinalIgnoreCase));
                    double clipVol = src != null ? src.Volume : 100.0;
                    double trackGain = TrackMixer.Gain(c.Track);
                    c.Volume = Math.Clamp(clipVol * trackGain, 0, 200);
                }

                int w = 1920, h = 1080;
                try
                {
                    var p = (_selectedResolution ?? "1920x1080").Split('x');
                    if (p.Length == 2) { w = int.Parse(p[0]); h = int.Parse(p[1]); }
                }
                catch { /* fallback 1920x1080 */ }

                string text = TimelineExporter.ToFcpxml(name, clips, fps, w, h);
                File.WriteAllText(dlg.FileName, text, new UTF8Encoding(false));
                LogMessage(LF("xch2_fcpxml_done", Path.GetFileName(dlg.FileName), clips.Count), true);
                PlayBeep();
            }
            catch (Exception ex)
            {
                AppLog.Error("Exporting FCPXML timeline", ex);
                LogMessage(LF("xch_failed", ex.Message), true);
            }
        }

        private void ExportAaf_Click(object sender, RoutedEventArgs e)
        {
            LogMessage(L("xch2_aaf_unavailable"), true);
            PlayBeep();
        }
    }
}
