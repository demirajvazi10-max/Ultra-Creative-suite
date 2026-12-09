using System.IO;
using System.Windows;

namespace UltraVideoEditor
{
    /// <summary>
    /// v2.1 — editing inside a compound clip without breaking it apart. Ctrl+Alt+Enter on a
    /// compound clip opens it: the timeline shows only the clips inside it, and you edit them
    /// with every tool as usual. Ctrl+Alt+Enter again closes it: the compound clip is made
    /// again from the changed clips and goes back to its place (its new length is spoken).
    /// "Leave without changes" (Timeline menu) goes back and keeps the compound clip as it was.
    /// Compound clips inside compound clips can be opened the same way, one level at a time.
    /// </summary>
    public partial class MainWindow
    {
        private sealed class CompoundLevel
        {
            public TimelineItem Compound;
            public List<TimelineItem> Outer;
            public List<double> OuterMarkers;
        }

        private readonly Stack<CompoundLevel> _compoundLevels = new();

        /// <summary>True while a compound clip is open for editing.</summary>
        private bool InsideCompound => _compoundLevels.Count > 0;

        private void ToggleCompoundEditing()
        {
            if (InsideCompound && !(SelectedClip()?.CompoundItems is { Count: > 0 })) _ = CloseCompoundAsync(save: true);
            else OpenCompound();
        }

        private void OpenCompoundForEditing_Click(object sender, RoutedEventArgs e) => OpenCompound();
        private void CloseCompoundSave_Click(object sender, RoutedEventArgs e) => _ = CloseCompoundAsync(save: true);
        private void CloseCompoundDiscard_Click(object sender, RoutedEventArgs e) => _ = CloseCompoundAsync(save: false);

        private void OpenCompound()
        {
            var item = SelectedClip();
            if (item?.CompoundItems == null || item.CompoundItems.Count == 0) { LogMessage(L("cmp_not_compound"), true); return; }
            if (RefuseLocked(item)) return;
            if (_compoundBusy) return;
            RecalculatePositions();
            SaveState();
            _compoundLevels.Push(new CompoundLevel
            {
                Compound = item,
                Outer = timelineItems.ToList(),
                OuterMarkers = markers?.ToList() ?? new List<double>(),
            });
            timelineItems.Clear();
            markers?.Clear();
            foreach (var p in item.CompoundItems)
            {
                var c = DeepCloneTimelineItem(p);
                c.UseFixedPosition = true;
                c.FixedPosition = p.FixedPosition;
                timelineItems.Add(c);
                TrackSet.Sync(new[] { c });
            }
            UpdateTimelineDisplay();
            if (timelineItems.Count > 0) SelectClipInList(timelineItems.OrderBy(i => i.Start).First());
            LogMessage(LF("cmpe_opened", ClipNames.Display(item.Name), item.CompoundItems.Count, _compoundLevels.Count), true);
            PlayBeep();
        }

        private async Task CloseCompoundAsync(bool save)
        {
            if (!InsideCompound) { LogMessage(L("cmpe_not_inside"), true); return; }
            if (_compoundBusy) return;
            var level = _compoundLevels.Peek();
            RecalculatePositions();

            List<TimelineItem> parts = null;
            string newFile = null;
            double newLength = level.Compound.Duration;
            if (save)
            {
                if (!timelineItems.Any(i => !(i.Type == "Audio" || i.IsAudio))) { LogMessage(L("cmp_need_picture"), true); return; }
                double s = timelineItems.Min(i => i.Start), en = timelineItems.Max(i => i.Start + i.Duration);
                parts = timelineItems.Select(i =>
                {
                    var c = DeepCloneTimelineItem(i);
                    c.Start = i.Start - s; c.End = c.Start + c.Duration;
                    c.UseFixedPosition = true; c.FixedPosition = c.Start;
                    return c;
                }).OrderBy(i => i.Start).ToList();
                newLength = en - s;

                // a new file next to the old one (the old one may still be open in the player)
                string old = level.Compound.Path;
                string folder = Path.GetDirectoryName(old) ?? Path.GetTempPath();
                string stem = Path.GetFileNameWithoutExtension(old);
                int v = 2;
                do newFile = Path.Combine(folder, $"{stem} ({v++}).mp4"); while (File.Exists(newFile));

                _compoundBusy = true;
                LogMessage(LF("cmpe_making", parts.Count, FormatTimeDetailed(newLength)), true);
                int lastSaid = -25;
                var progress = new Progress<int>(p => { if (p >= lastSaid + 25) { lastSaid = p - p % 25; LogMessage(LF("cmp_progress", lastSaid), true); } });
                try
                {
                    var settings = new ExportSettingsData
                    {
                        Format = "MP4", VideoCodec = "H264", Quality = "High",
                        FrameRate = currentExportSettings?.FrameRate ?? "Auto", FadeInOut = false, WarmLook = false
                    };
                    await _renderEngine.RenderSimpleAsync(parts, newFile, "mp4", progress, new List<SubtitleItem>(), settings,
                                                          CancellationToken.None, useGPUAcceleration, _selectedResolution ?? "1920x1080",
                                                          false, false, null);
                }
                catch (Exception ex) { AppLog.Error("Remaking a compound clip", ex); }
                finally { _compoundBusy = false; }
                if (!File.Exists(newFile)) { LogMessage(L("cmpe_failed_stay"), true); return; }   // stay inside, nothing is lost
            }

            _compoundLevels.Pop();
            timelineItems.Clear();
            foreach (var i in level.Outer) timelineItems.Add(i);
            markers?.Clear();
            foreach (var m in level.OuterMarkers) markers?.Add(m);
            var compound = level.Compound;
            if (save && parts != null)
            {
                compound.Path = newFile;
                compound.Duration = newLength;
                compound.End = compound.Start + newLength;
                compound.CompoundItems = parts;
            }
            UpdateTimelineDisplay();
            SelectClipInList(compound);
            LogMessage(save ? LF("cmpe_closed_saved", ClipNames.Display(compound.Name), FormatTimeDetailed(newLength))
                            : LF("cmpe_closed_discarded", ClipNames.Display(compound.Name)), true);
            PlayBeep();
        }
    }
}
