using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows;
using WControls = System.Windows.Controls;
using WInput = System.Windows.Input;

namespace UltraVideoEditor
{
    /// <summary>
    /// v2.0 / v2.1 — mixer automation: a track's volume, pan, echo/reverb, compressor on/off,
    /// and EQ band gains over time.
    /// Shortcuts (Ctrl+Alt+Shift+...):
    ///   V = Volume point at playhead
    ///   P = Pan point at playhead
    ///   R = Echo / Reverb point at playhead
    ///   T = Toggle Compressor On/Off point at playhead
    ///   Q = EQ band gain point at playhead
    ///   A = Open full Track Automation window for current track
    /// </summary>
    public partial class MainWindow
    {
        private static readonly ConditionalWeakTable<List<TimelineItem>, List<TrackMix>> _mixOf =
            new ConditionalWeakTable<List<TimelineItem>, List<TrackMix>>();

        /// <summary>Keeps the mixer as it is now together with an undo snapshot of the clips.</summary>
        private static void RememberMix(List<TimelineItem> snapshot)
        {
            if (snapshot == null) return;
            _mixOf.AddOrUpdate(snapshot, TrackMixer.Snapshot());
        }

        /// <summary>Brings back the mixer that belongs to an undo snapshot (if one was kept).</summary>
        private static void RestoreMix(List<TimelineItem> snapshot)
        {
            if (snapshot != null && _mixOf.TryGetValue(snapshot, out var mix))
                TrackMixer.Current = mix.Select(m => m.Clone()).ToList();
        }

        private double PlayheadTimeline => _mixPreviewActive ? currentPlaybackPosition : TimelinePosition;

        private void TrackVolumePoint_Click(object sender, RoutedEventArgs e)
        {
            int track = CurrentTrack;
            double t = Math.Max(0, PlayheadTimeline);
            var dlg = new VolumeControl(Math.Round(TrackMixer.VolumeAt(track, t))) { Owner = this };
            if (dlg.ShowDialog() != true) { LogMessage(L("mixa_cancelled"), true); return; }
            SaveState();
            int n = TrackMixer.SetPoint(track, t, dlg.Volume);
            LogMessage(LF("mixa_point_set", TrackSet.Name(track), FormatTimeDetailed(t), Math.Round(dlg.Volume), n), true);
            PlayBeep();
        }

        private void ReadTrackVolume_Click(object sender, RoutedEventArgs e)
        {
            int track = CurrentTrack;
            var pts = TrackMixer.PointsOf(track);
            if (pts.Count == 0) { LogMessage(LF("mixa_none", TrackSet.Name(track), Math.Round(TrackMixer.VolumeAt(track, 0))), true); return; }
            string list = string.Join(", ", pts.Take(30).Select(p => LF("mixa_point", FormatTimeDetailed(p.Time), Math.Round(p.Volume))));
            LogMessage(LF("mixa_list", TrackSet.Name(track), pts.Count, list), true);
        }

        private void RemoveTrackVolumePoint_Click(object sender, RoutedEventArgs e)
        {
            int track = CurrentTrack;
            double t = PlayheadTimeline;
            SaveState();
            if (!TrackMixer.RemovePointNear(track, t)) { DiscardLastUndo(); LogMessage(LF("mixa_no_point_here", TrackSet.Name(track)), true); PlayBeep(); return; }
            LogMessage(LF("mixa_point_removed", TrackSet.Name(track), TrackMixer.PointsOf(track).Count), true);
            PlayBeep();
        }

        private void ClearTrackVolume_Click(object sender, RoutedEventArgs e)
        {
            int track = CurrentTrack;
            if (TrackMixer.PointsOf(track).Count == 0) { LogMessage(LF("mixa_none", TrackSet.Name(track), Math.Round(TrackMixer.VolumeAt(track, 0))), true); return; }
            SaveState();
            TrackMixer.ClearPoints(track);
            LogMessage(LF("mixa_cleared", TrackSet.Name(track)), true);
            PlayBeep();
        }

        private void TrackPanPoint_Click(object sender, RoutedEventArgs e)
        {
            int track = CurrentTrack;
            double t = Math.Max(0, PlayheadTimeline);
            string trackName = TrackSet.Name(track);
            if (!PromptAutomationValue(trackName, L("mxe_lane_pan"), TrackMixer.PanAt(track, t), -100, 100, out double val))
            {
                LogMessage(L("mixa_cancelled"), true);
                return;
            }
            SaveState();
            int n = TrackMixer.SetPanPoint(track, t, val);
            LogMessage(LF("mxe_auto_set_msg", trackName, L("mxe_lane_pan"), FormatTimeDetailed(t), val.ToString("0.#", CultureInfo.InvariantCulture), n), true);
            PlayBeep();
        }

        private void TrackReverbPoint_Click(object sender, RoutedEventArgs e)
        {
            int track = CurrentTrack;
            double t = Math.Max(0, PlayheadTimeline);
            string trackName = TrackSet.Name(track);
            if (!PromptAutomationValue(trackName, L("mxe_lane_reverb"), TrackMixer.ReverbAt(track, t), 0, 100, out double val))
            {
                LogMessage(L("mixa_cancelled"), true);
                return;
            }
            SaveState();
            int n = TrackMixer.SetReverbPoint(track, t, val);
            LogMessage(LF("mxe_auto_set_msg", trackName, L("mxe_lane_reverb"), FormatTimeDetailed(t), val.ToString("0.#", CultureInfo.InvariantCulture), n), true);
            PlayBeep();
        }

        private void TrackCompressorPoint_Click(object sender, RoutedEventArgs e)
        {
            int track = CurrentTrack;
            double t = Math.Max(0, PlayheadTimeline);
            string trackName = TrackSet.Name(track);
            bool next = !TrackMixer.CompressorAt(track, t);
            SaveState();
            int n = TrackMixer.SetCompressorPoint(track, t, next);
            LogMessage(LF("mxe_auto_set_msg", trackName, L("mxe_lane_comp"), FormatTimeDetailed(t), next ? L("mxe_auto_on") : L("mxe_auto_off"), n), true);
            PlayBeep();
        }

        private void TrackEqPoint_Click(object sender, RoutedEventArgs e)
        {
            int track = CurrentTrack;
            double t = Math.Max(0, PlayheadTimeline);
            string trackName = TrackSet.Name(track);
            var bands = TrackMixer.EqBandsOf(track);
            var gainBands = bands.Select((b, i) => (Band: b, Index: i)).Where(x => x.Band.SupportsGain).ToList();
            if (gainBands.Count == 0)
            {
                LogMessage(LF("mxe_no_eq_bands", trackName), true);
                PlayBeep();
                return;
            }
            if (!PromptEqBandValue(trackName, gainBands, track, t, out int bandIdx, out double val))
            {
                LogMessage(L("mixa_cancelled"), true);
                return;
            }
            SaveState();
            int n = TrackMixer.SetEqGainPoint(track, bandIdx, t, val);
            string lane = LF("mxe_lane_eq", bandIdx + 1, ParametricEq.TypeName(bands[bandIdx].Type), Math.Round(bands[bandIdx].Frequency));
            LogMessage(LF("mxe_auto_set_msg", trackName, lane, FormatTimeDetailed(t), val.ToString("0.#", CultureInfo.InvariantCulture), n), true);
            PlayBeep();
        }

        private void OpenTrackAutomation_Click(object sender, RoutedEventArgs e)
        {
            int track = CurrentTrack;
            double t = Math.Max(0, PlayheadTimeline);
            var existing = TrackMixer.Current.FirstOrDefault(x => x.Track == track);
            var working = existing != null ? existing.Clone() : new TrackMix { Track = track };
            working.EqBands = working.EffectiveEqBands();
            working.Low = 0; working.Mid = 0; working.High = 0;

            var dlg = new TrackAutomationWindow(this, working, t);
            if (dlg.ShowDialog() != true || !dlg.Changed) return;

            SaveState();
            var list = TrackMixer.Current.Where(m => m.Track != track).ToList();
            if (working.EqBands != null && working.EqBands.Count == 0) working.EqBands = null;
            if (!working.IsDefault) list.Add(working);
            TrackMixer.Current = list;
            LogMessage(LF("mix_saved") + " " + TimelineExporter.TrackName(track) + ": " + TrackMixer.Describe(track), true);
            PlayBeep();
        }

        private bool PromptAutomationValue(string trackName, string paramLabel, double current, double min, double max, out double value)
        {
            value = current;
            var win = new Window
            {
                Owner = this,
                Title = LF("mxe_prompt_title", trackName, paramLabel),
                Width = 440,
                SizeToContent = SizeToContent.Height,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                ShowInTaskbar = false
            };
            win.SetResourceReference(BackgroundProperty, "ControlBg");
            UiScaling.Register(win);

            var panel = new WControls.StackPanel { Margin = new Thickness(18) };
            var box = new WControls.TextBox
            {
                Text = current.ToString("0.##", CultureInfo.InvariantCulture),
                MinWidth = 220,
                Padding = new Thickness(6, 4, 6, 4),
                HorizontalAlignment = System.Windows.HorizontalAlignment.Left
            };
            box.SetResourceReference(WControls.Control.BackgroundProperty, "PanelBg");
            box.SetResourceReference(WControls.Control.ForegroundProperty, "TextPrimary");
            panel.Children.Add(UiKit.Labelled(paramLabel, box));

            var status = UiKit.Status();
            panel.Children.Add(status);

            double result = current;
            var btns = new WControls.StackPanel { Orientation = WControls.Orientation.Horizontal, Margin = new Thickness(0, 12, 0, 0) };
            var ok = UiKit.Btn(L("mxe_prompt_ok"));
            ok.IsDefault = true;
            ok.Click += (s, e) =>
            {
                if (!double.TryParse(box.Text?.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double v) ||
                    double.IsNaN(v) || double.IsInfinity(v) || v < min || v > max)
                {
                    UiKit.Announce(status, LF("mxe_auto_invalid_val", paramLabel, min, max));
                    box.Focus();
                    return;
                }
                result = v;
                win.DialogResult = true;
                win.Close();
            };
            var cancel = UiKit.Btn(L("mxe_prompt_cancel"));
            cancel.IsCancel = true;
            btns.Children.Add(ok);
            btns.Children.Add(cancel);
            panel.Children.Add(btns);
            win.Content = panel;
            win.Loaded += (s, e) => { box.Focus(); box.SelectAll(); };

            if (win.ShowDialog() != true) return false;
            value = result;
            return true;
        }

        private bool PromptEqBandValue(string trackName, List<(EqBand Band, int Index)> gainBands, int track, double t, out int bandIndex, out double value)
        {
            bandIndex = gainBands[0].Index;
            value = TrackMixer.EqGainAt(track, bandIndex, t);
            var win = new Window
            {
                Owner = this,
                Title = LF("mxe_prompt_title", trackName, L("mxe_pick_band_lbl").Replace("_", "")),
                Width = 480,
                SizeToContent = SizeToContent.Height,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                ShowInTaskbar = false
            };
            win.SetResourceReference(BackgroundProperty, "ControlBg");
            UiScaling.Register(win);

            var panel = new WControls.StackPanel { Margin = new Thickness(18) };
            var combo = UiKit.Combo(gainBands.Select(x => (LF("mxe_lane_eq", x.Index + 1, ParametricEq.TypeName(x.Band.Type), Math.Round(x.Band.Frequency)), (object)x.Index)).ToArray());
            panel.Children.Add(UiKit.Labelled(L("mxe_pick_band_lbl"), combo));

            var box = new WControls.TextBox
            {
                Text = TrackMixer.EqGainAt(track, bandIndex, t).ToString("0.##", CultureInfo.InvariantCulture),
                MinWidth = 220,
                Padding = new Thickness(6, 4, 6, 4),
                HorizontalAlignment = System.Windows.HorizontalAlignment.Left
            };
            box.SetResourceReference(WControls.Control.BackgroundProperty, "PanelBg");
            box.SetResourceReference(WControls.Control.ForegroundProperty, "TextPrimary");
            panel.Children.Add(UiKit.Labelled(L("mxe_lbl_band_gain"), box));

            combo.SelectionChanged += (s, e) =>
            {
                if (UiKit.Tag(combo) is int bi)
                    box.Text = TrackMixer.EqGainAt(track, bi, t).ToString("0.##", CultureInfo.InvariantCulture);
            };

            var status = UiKit.Status();
            panel.Children.Add(status);

            int chosenIdx = bandIndex;
            double chosenVal = value;
            var btns = new WControls.StackPanel { Orientation = WControls.Orientation.Horizontal, Margin = new Thickness(0, 12, 0, 0) };
            var ok = UiKit.Btn(L("mxe_prompt_ok"));
            ok.IsDefault = true;
            ok.Click += (s, e) =>
            {
                if (!double.TryParse(box.Text?.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double v) ||
                    double.IsNaN(v) || double.IsInfinity(v) || v < -24 || v > 24)
                {
                    UiKit.Announce(status, LF("mxe_auto_invalid_val", L("mxe_lbl_band_gain").Replace("_", ""), -24, 24));
                    box.Focus();
                    return;
                }
                chosenIdx = UiKit.Tag(combo) is int bi ? bi : gainBands[0].Index;
                chosenVal = v;
                win.DialogResult = true;
                win.Close();
            };
            var cancel = UiKit.Btn(L("mxe_prompt_cancel"));
            cancel.IsCancel = true;
            btns.Children.Add(ok);
            btns.Children.Add(cancel);
            panel.Children.Add(btns);
            win.Content = panel;
            win.Loaded += (s, e) => combo.Focus();

            if (win.ShowDialog() != true) return false;
            bandIndex = chosenIdx;
            value = chosenVal;
            return true;
        }

        private static bool IsMixerKey(WInput.Key key, WInput.ModifierKeys mods) =>
            mods == (WInput.ModifierKeys.Control | WInput.ModifierKeys.Alt | WInput.ModifierKeys.Shift) &&
            (key == WInput.Key.V || key == WInput.Key.P || key == WInput.Key.R ||
             key == WInput.Key.T || key == WInput.Key.Q || key == WInput.Key.A);

        private bool HandleMixerKey(WInput.Key key, WInput.ModifierKeys mods)
        {
            if (!IsMixerKey(key, mods)) return false;
            switch (key)
            {
                case WInput.Key.V: TrackVolumePoint_Click(null, null); return true;
                case WInput.Key.P: TrackPanPoint_Click(null, null); return true;
                case WInput.Key.R: TrackReverbPoint_Click(null, null); return true;
                case WInput.Key.T: TrackCompressorPoint_Click(null, null); return true;
                case WInput.Key.Q: TrackEqPoint_Click(null, null); return true;
                case WInput.Key.A: OpenTrackAutomation_Click(null, null); return true;
            }
            return false;
        }
    }
}
