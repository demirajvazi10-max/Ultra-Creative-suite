using System.Windows;

namespace UltraVideoEditor
{
    /// <summary>v2.1 — File → Export → Check before publishing (Ctrl+Alt+Shift+F). See <see cref="PrePublishCheck"/>.</summary>
    public partial class MainWindow
    {
        private void PrePublishCheck_Click(object sender, RoutedEventArgs e)
        {
            if (timelineItems.Count == 0) { LogMessage(L("ppc_empty"), true); return; }
            var items = timelineItems.ToList();
            var subs = subtitles.ToList();
            var w = new PrePublishWindow(this, (progress, ct) => PrePublishCheck.RunAsync(items, subs, progress, ct));
            w.ShowDialog();
            var f = w.GoTo;
            if (f == null) return;
            if (f.Item != null && timelineItems.Contains(f.Item)) SelectClipInList(f.Item);
            if (f.Time is double t) SeekToTimeline(t);
            LogMessage(LF("ppc_went", FormatTimeDetailed(f.Time ?? f.Item?.Start ?? 0)), true);
        }
    }
}
