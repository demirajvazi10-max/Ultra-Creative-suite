using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Input;

namespace UltraVideoEditor
{
    /// <summary>
    /// v2.0 — exporting only part of the project:
    ///   File → Export selected clip (Ctrl+Alt+Shift+E): just the clip selected in the list.
    ///   File → Export between markers (Ctrl+Alt+Shift+B): the stretch of the timeline between
    ///   two markers (Ctrl+M), on every track, without cutting any clip in the project.
    /// Both build a temporary copy of the clips involved, trimmed to the part and moved to the
    /// start of the timeline, and hand it to the normal export (same settings, resolution,
    /// effects and colour). The project itself is never changed.
    /// </summary>
    public partial class MainWindow
    {
        // Picked up (and cleared) at the start of FinalRender_Click.
        private List<TimelineItem> _renderItemsOverride;
        private List<SubtitleItem> _renderSubtitlesOverride;
        private string _renderDefaultName;

        private static bool IsExportPartKey(Key key, ModifierKeys mods) =>
            mods == (ModifierKeys.Control | ModifierKeys.Alt | ModifierKeys.Shift) &&
            (key == Key.E || key == Key.B);

        private bool HandleExportPartKey(Key key, ModifierKeys mods)
        {
            if (!IsExportPartKey(key, mods)) return false;
            if (key == Key.E) ExportSelectedClip_Click(null, null);
            else ExportBetweenMarkers_Click(null, null);
            return true;
        }

        private void ExportSelectedClip_Click(object sender, RoutedEventArgs e)
        {
            if (nativeListView?.SelectedItems.Count == 0 || !(nativeListView.SelectedItems[0].Tag is TimelineItem item))
            {
                LogMessage(L("msg_select_a_clip_first"), true);
                return;
            }
            RecalculatePositions();
            string name = SafeFileName(Path.GetFileNameWithoutExtension(item.Name ?? "clip"));
            ExportPart(item.Start, item.End, new List<TimelineItem> { item }, name);
        }

        private void ExportBetweenMarkers_Click(object sender, RoutedEventArgs e)
        {
            var sorted = markers.Distinct().OrderBy(m => m).ToList();
            if (sorted.Count < 2)
            {
                LogMessage(L("exp_need_two_markers"), true);
                PlayBeep();
                return;
            }
            RecalculatePositions();

            // The two markers around the playhead; if the playhead is not between two markers,
            // the first two markers of the timeline.
            double pos = TimelinePosition;
            double a = sorted.LastOrDefault(m => m <= pos + 0.001, double.NaN);
            double b = sorted.FirstOrDefault(m => m > pos + 0.001, double.NaN);
            if (double.IsNaN(a) || double.IsNaN(b)) { a = sorted[0]; b = sorted[1]; }

            var inRange = timelineItems.Where(i => i.End > a + 0.01 && i.Start < b - 0.01).ToList();
            if (inRange.Count == 0)
            {
                LogMessage(L("msg_no_clips_to_render"), true);
                return;
            }
            string name = $"video_{FormatTime(a).Replace(':', '-')}_to_{FormatTime(b).Replace(':', '-')}";
            ExportPart(a, b, inRange, name);
        }

        /// <summary>
        /// Copies <paramref name="source"/> trimmed to [rangeStart, rangeEnd], moved so the range
        /// starts at 0, and starts the normal export with that copy.
        /// </summary>
        private void ExportPart(double rangeStart, double rangeEnd, List<TimelineItem> source, string fileName)
        {
            var parts = new List<TimelineItem>();
            foreach (var item in source)
            {
                var clip = DeepCloneTimelineItem(item);
                double head = Math.Max(0, rangeStart - item.Start);   // cut off at the start
                double tail = Math.Max(0, item.End - rangeEnd);       // cut off at the end

                if (head > 0)
                {
                    if (!clip.IsImage) clip.SourceOffset += head * ClipSpeed(item);
                    clip.Duration -= head;
                    foreach (var kf in clip.Keyframes) kf.Time -= head;
                    clip.Keyframes.RemoveAll(k => k.Time < 0);
                }
                if (tail > 0)
                {
                    clip.Duration -= tail;
                    clip.Keyframes.RemoveAll(k => k.Time > clip.Duration);
                    clip.TransitionOut = null;
                    clip.TransitionOutDuration = 0;
                }
                if (clip.Duration < 0.04) continue;
                ShiftClipContent(clip, head);   // volume points and descriptions stay on the same picture/sound

                clip.Start = Math.Max(item.Start, rangeStart) - rangeStart;
                clip.End = clip.Start + clip.Duration;
                clip.UseFixedPosition = true;    // keep exactly this place on the timeline
                clip.FixedPosition = clip.Start;
                parts.Add(clip);
            }
            if (parts.Count == 0)
            {
                LogMessage(L("msg_no_clips_to_render"), true);
                return;
            }

            // Subtitles that fall in the range, moved with it.
            var subs = subtitles
                .Where(s => s.End > rangeStart && s.Start < rangeEnd)
                .Select(s => new SubtitleItem
                {
                    Text = s.Text,
                    Start = Math.Max(0, s.Start - rangeStart),
                    End = Math.Min(rangeEnd, s.End) - rangeStart,
                    Words = s.Start >= rangeStart ? s.Words : null   // karaoke timing only when the line is whole
                })
                .ToList();

            LogMessage(LF("exp_part_range", FormatTime(rangeStart), FormatTime(rangeEnd),
                          FormatTime(rangeEnd - rangeStart)), true);

            _renderItemsOverride = parts;
            _renderSubtitlesOverride = subs;
            _renderDefaultName = fileName;
            FinalRender_Click(null, null);
        }

        private static string SafeFileName(string name)
        {
            foreach (char c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
            name = name.Trim();
            return string.IsNullOrEmpty(name) ? "clip" : name;
        }
    }
}
