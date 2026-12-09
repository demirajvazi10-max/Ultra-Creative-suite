using System.IO;
using System.Windows;
using WinForms = System.Windows.Forms;

namespace UltraVideoEditor
{
    /// <summary>
    /// v2.1 — the graphic timeline for sighted editors, finished after the test with a sighted
    /// person: colours that follow the theme, selecting several clips with Ctrl+click and
    /// Shift+click (the same selection as in the clip list), the clip menu on right click,
    /// and volume points shown as a line on the clip.
    /// </summary>
    public partial class MainWindow
    {
        private void InitGraphicTimelineV21()
        {
            HookEasingList();   // v2.1: "Custom curve" opens the curve editor
            GraphicTimeline.SetTheme(_currentTheme);
            graphicTimeline.SelectedSet = SelectedClipsInList;
            graphicTimeline.ClipMultiClicked += GraphicMultiClicked;
            graphicTimeline.ContextRequested += GraphicContextRequested;
            if (nativeListView != null)
                nativeListView.SelectedIndexChanged += (s, e) => graphicTimeline?.InvalidateVisual();
        }

        /// <summary>Called when the theme changes.</summary>
        private void GraphicTimelineThemeChanged()
        {
            GraphicTimeline.SetTheme(_currentTheme);
            graphicTimeline?.InvalidateVisual();
        }

        /// <summary>Every clip selected in the clip list.</summary>
        private IEnumerable<TimelineItem> SelectedClipsInList()
        {
            if (nativeListView == null) return Enumerable.Empty<TimelineItem>();
            return nativeListView.SelectedItems.Cast<WinForms.ListViewItem>().Select(li => li.Tag as TimelineItem).Where(t => t != null).ToList();
        }

        private void GraphicMultiClicked(TimelineItem item, bool range)
        {
            if (nativeListView == null || item == null) return;
            var rows = nativeListView.Items.Cast<WinForms.ListViewItem>().ToList();
            var row = rows.FirstOrDefault(li => ReferenceEquals(li.Tag, item));
            if (row == null) { SelectClipInList(item); row = rows.FirstOrDefault(li => ReferenceEquals(li.Tag, item)); if (row == null) return; }

            if (range && nativeListView.FocusedItem != null)
            {
                int a = nativeListView.FocusedItem.Index, b = row.Index;
                for (int i = Math.Min(a, b); i <= Math.Max(a, b); i++) rows[i].Selected = true;
            }
            else
            {
                row.Selected = !row.Selected;
            }
            row.Focused = true;
            row.EnsureVisible();
            _pendingPlaybackItem = null;
            graphicTimeline.Selected = row.Selected ? item : SelectedClip();
            graphicTimeline.InvalidateVisual();
            int count = nativeListView.SelectedItems.Count;
            if (txtGraphicInfo != null) txtGraphicInfo.Text = LF("gt_selected_count", count);
            LogMessage(LF(row.Selected ? "gt_added_to_selection" : "gt_removed_from_selection", Path.GetFileNameWithoutExtension(item.Name ?? ""), count), true);
        }

        private void GraphicContextRequested(TimelineItem item, double time)
        {
            if (item != null && !SelectedClipsInList().Contains(item)) SelectClipInList(item);
            var menu = nativeListView?.ContextMenuStrip;
            if (menu == null) return;
            menu.Show(WinForms.Cursor.Position);
        }
    }
}
