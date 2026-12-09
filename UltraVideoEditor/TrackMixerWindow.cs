using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using WControls = System.Windows.Controls;

namespace UltraVideoEditor
{
    /// <summary>
    /// v2.0 / v2.1 — the track mixer (Ctrl+Alt+M): for every track that holds sound, its volume,
    /// mute, solo, unlimited-band parametric equaliser (with presets and automation), compressor,
    /// pan, low cut, noise reduction, de-esser, echo/reverb, limiter, and per-parameter automation.
    /// </summary>
    public class TrackMixerWindow : Window
    {
        private static string L(string k) => UiKit.L(k);
        private static string LF(string k, params object[] a) => UiKit.LF(k, a);

        private sealed class Row
        {
            public int Track;
            public string TrackName;
            public TrackMix Mix;
            public WControls.Slider Volume, Pan, Reverb, BandGain;
            public WControls.CheckBox Mute, Solo, Comp, LowCut, Noise, DeEss, Limiter, BandEnabled, ClearPoints;
            public WControls.ComboBox EqPreset, BandType;
            public WControls.Label BandsLabel;
            public WControls.ListBox BandsList;
            public WControls.TextBox BandFreq, BandQ;
            public bool UpdatingBandUi;
        }

        private readonly List<Row> _rows = new List<Row>();
        private readonly WControls.TextBlock _status;

        public TrackMixerWindow(Window owner, IEnumerable<int> tracks)
        {
            Owner = owner;
            Title = L("mix_title");
            Width = 660;
            SizeToContent = SizeToContent.Height;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            ShowInTaskbar = false;
            SetResourceReference(BackgroundProperty, "ControlBg");
            UiScaling.Register(this);

            var panel = new WControls.StackPanel { Margin = new Thickness(18) };
            panel.Children.Add(UiKit.Text(L("mix_intro")));

            _status = UiKit.Status();

            foreach (int track in tracks.Distinct().OrderBy(TrackSet.SortKey))
            {
                var src = TrackMixer.Current.FirstOrDefault(x => x.Track == track) ?? new TrackMix { Track = track };
                var m = src.Clone();
                m.EqBands = m.EffectiveEqBands();
                m.Low = 0; m.Mid = 0; m.High = 0;

                string name = TimelineExporter.TrackName(track);
                var head = UiKit.Text(name, 16);
                head.FontWeight = FontWeights.Bold;
                head.FontSize = 15;
                AutomationProperties.SetHeadingLevel(head, System.Windows.Automation.AutomationHeadingLevel.Level2);
                panel.Children.Add(head);

                var r = new Row { Track = track, TrackName = name, Mix = m };
                r.Volume = UiKit.Slider(0, 200, Math.Clamp(m.Volume, 0, 200), 5);
                panel.Children.Add(UiKit.Labelled(LF("mix_lbl_volume", name), r.Volume));
                r.Mute = UiKit.Check(LF("mix_chk_mute", name), m.Mute);
                panel.Children.Add(r.Mute);
                r.Solo = UiKit.Check(LF("mix_chk_solo", name), m.Solo);
                panel.Children.Add(r.Solo);

                // Parametric EQ section
                var presetItems = new List<(string Text, object Tag)> { (L("mxe_preset_custom"), "") };
                foreach (var p in ParametricEq.Presets) presetItems.Add((p.Name, p.Id));
                r.EqPreset = UiKit.Combo(presetItems.ToArray());
                panel.Children.Add(UiKit.Labelled(LF("mxe_lbl_eq_preset", name), r.EqPreset));

                r.BandsLabel = new WControls.Label { Padding = new Thickness(0, 8, 0, 3) };
                r.BandsLabel.SetResourceReference(WControls.Control.ForegroundProperty, "TextPrimary");
                panel.Children.Add(r.BandsLabel);

                r.BandsList = new WControls.ListBox { Height = 105, MinWidth = 440, HorizontalAlignment = System.Windows.HorizontalAlignment.Left };
                r.BandsList.SetResourceReference(WControls.Control.BackgroundProperty, "PanelBg");
                r.BandsList.SetResourceReference(WControls.Control.ForegroundProperty, "TextPrimary");
                r.BandsLabel.Target = r.BandsList;
                panel.Children.Add(r.BandsList);

                r.BandType = UiKit.Combo(
                    (ParametricEq.TypeName(EqBandType.LowShelf), EqBandType.LowShelf),
                    (ParametricEq.TypeName(EqBandType.Peak), EqBandType.Peak),
                    (ParametricEq.TypeName(EqBandType.HighShelf), EqBandType.HighShelf),
                    (ParametricEq.TypeName(EqBandType.LowCut), EqBandType.LowCut),
                    (ParametricEq.TypeName(EqBandType.HighCut), EqBandType.HighCut),
                    (ParametricEq.TypeName(EqBandType.Notch), EqBandType.Notch));
                panel.Children.Add(UiKit.Labelled(L("mxe_lbl_band_type"), r.BandType));

                var freqQRow = new WControls.StackPanel { Orientation = WControls.Orientation.Horizontal };
                r.BandFreq = new WControls.TextBox { Width = 140, Padding = new Thickness(6, 4, 6, 4) };
                r.BandFreq.SetResourceReference(WControls.Control.BackgroundProperty, "PanelBg");
                r.BandFreq.SetResourceReference(WControls.Control.ForegroundProperty, "TextPrimary");
                var freqPanel = UiKit.Labelled(L("mxe_lbl_band_freq"), r.BandFreq);
                freqPanel.Margin = new Thickness(0, 8, 16, 0);
                freqQRow.Children.Add(freqPanel);

                r.BandQ = new WControls.TextBox { Width = 110, Padding = new Thickness(6, 4, 6, 4) };
                r.BandQ.SetResourceReference(WControls.Control.BackgroundProperty, "PanelBg");
                r.BandQ.SetResourceReference(WControls.Control.ForegroundProperty, "TextPrimary");
                freqQRow.Children.Add(UiKit.Labelled(L("mxe_lbl_band_q"), r.BandQ));
                panel.Children.Add(freqQRow);

                r.BandGain = UiKit.Slider(-24, 24, 0, 0.5);
                panel.Children.Add(UiKit.Labelled(L("mxe_lbl_band_gain"), r.BandGain));

                r.BandEnabled = UiKit.Check(L("mxe_chk_band_on"), true);
                panel.Children.Add(r.BandEnabled);

                var bandBtns = new WControls.WrapPanel { Orientation = WControls.Orientation.Horizontal, Margin = new Thickness(0, 6, 0, 4) };
                var addBandBtn = UiKit.Btn(L("mxe_btn_add_band"));
                var remBandBtn = UiKit.Btn(L("mxe_btn_rem_band"));
                var upBandBtn = UiKit.Btn(L("mxe_btn_up_band"));
                var dnBandBtn = UiKit.Btn(L("mxe_btn_down_band"));
                bandBtns.Children.Add(addBandBtn);
                bandBtns.Children.Add(remBandBtn);
                bandBtns.Children.Add(upBandBtn);
                bandBtns.Children.Add(dnBandBtn);
                panel.Children.Add(bandBtns);

                WireEqEvents(r, addBandBtn, remBandBtn, upBandBtn, dnBandBtn);
                RefreshEqList(r, selectIndex: m.EqBands.Count > 0 ? 0 : -1);

                r.Comp = UiKit.Check(LF("mix_chk_comp", name), m.Compressor);
                panel.Children.Add(r.Comp);
                r.Pan = UiKit.Slider(-100, 100, Math.Clamp(m.Pan, -100, 100), 5);
                panel.Children.Add(UiKit.Labelled(LF("mix_lbl_pan", name), r.Pan));
                r.LowCut = UiKit.Check(LF("mix_chk_lowcut", name), m.LowCut);
                panel.Children.Add(r.LowCut);
                r.Noise = UiKit.Check(LF("mix_chk_noise", name), m.NoiseReduction);
                panel.Children.Add(r.Noise);
                r.DeEss = UiKit.Check(LF("mix_chk_deess", name), m.DeEsser);
                panel.Children.Add(r.DeEss);
                r.Reverb = UiKit.Slider(0, 100, Math.Clamp(m.Reverb, 0, 100), 5);
                panel.Children.Add(UiKit.Labelled(LF("mix_lbl_reverb", name), r.Reverb));
                r.Limiter = UiKit.Check(LF("mix_chk_limiter", name), m.Limiter);
                panel.Children.Add(r.Limiter);

                var autoBtn = UiKit.Btn(L("mxe_btn_automation"));
                autoBtn.Click += (s, e) => OpenRowAutomation(r);
                panel.Children.Add(autoBtn);

                if (m.HasPoints)
                {
                    panel.Children.Add(UiKit.Text(LF("mix_points_info", name, m.Points.Count), 4));
                    r.ClearPoints = UiKit.Check(LF("mix_chk_clear_points", name), false);
                    panel.Children.Add(r.ClearPoints);
                }
                else panel.Children.Add(UiKit.Text(LF("mix_points_none", name), 4));

                _rows.Add(r);
            }

            panel.Children.Add(_status);

            var buttons = new WControls.StackPanel { Orientation = WControls.Orientation.Horizontal, Margin = new Thickness(0, 14, 0, 0) };
            var ok = UiKit.Btn(L("mix_btn_ok"));
            ok.IsDefault = true;
            ok.Click += (s, e) => { Apply(); DialogResult = true; Close(); };
            var reset = UiKit.Btn(L("mix_btn_reset"));
            reset.Click += (s, e) =>
            {
                foreach (var r in _rows)
                {
                    r.Volume.Value = 100;
                    r.Mute.IsChecked = false; r.Solo.IsChecked = false; r.Comp.IsChecked = false;
                    r.Pan.Value = 0; r.Reverb.Value = 0; r.LowCut.IsChecked = false; r.Noise.IsChecked = false;
                    r.DeEss.IsChecked = false; r.Limiter.IsChecked = false;
                    r.Mix.EqBands.Clear();
                    r.Mix.PanPoints = null;
                    r.Mix.ReverbPoints = null;
                    r.Mix.CompressorPoints = null;
                    r.Mix.Points = null;
                    r.EqPreset.SelectedIndex = 0;
                    RefreshEqList(r, -1);
                    if (r.ClearPoints != null) r.ClearPoints.IsChecked = true;
                }
                UiKit.Announce(_status, L("mix_reset_done"));
            };
            var cancel = UiKit.Btn(L("mix_btn_cancel"));
            cancel.IsCancel = true;
            buttons.Children.Add(ok);
            buttons.Children.Add(reset);
            buttons.Children.Add(cancel);
            panel.Children.Add(buttons);

            Content = new WControls.ScrollViewer { Content = panel, VerticalScrollBarVisibility = WControls.ScrollBarVisibility.Auto, MaxHeight = 860 };
            Loaded += (s, e) => { if (_rows.Count > 0) _rows[0].Volume.Focus(); };
        }

        private void WireEqEvents(Row r, WControls.Button addBtn, WControls.Button remBtn, WControls.Button upBtn, WControls.Button dnBtn)
        {
            r.EqPreset.SelectionChanged += (s, e) =>
            {
                if (r.UpdatingBandUi) return;
                var preset = ParametricEq.FindPreset(UiKit.Tag(r.EqPreset) as string);
                if (preset == null) return;
                r.Mix.EqBands = preset.CreateBands();
                RefreshEqList(r, r.Mix.EqBands.Count > 0 ? 0 : -1);
                UiKit.Announce(_status, LF("mxe_preset_applied", r.TrackName, preset.Name, r.Mix.EqBands.Count));
            };

            r.BandsList.SelectionChanged += (s, e) => LoadSelectedBand(r);

            r.BandType.SelectionChanged += (s, e) =>
            {
                if (r.UpdatingBandUi || r.BandsList.SelectedIndex < 0) return;
                var band = r.Mix.EqBands[r.BandsList.SelectedIndex];
                band.Type = (EqBandType)UiKit.Tag(r.BandType);
                r.BandGain.IsEnabled = band.SupportsGain;
                RefreshEqList(r, r.BandsList.SelectedIndex);
            };

            r.BandFreq.LostFocus += (s, e) =>
            {
                if (r.UpdatingBandUi || r.BandsList.SelectedIndex < 0) return;
                if (TryParseNum(r.BandFreq.Text, out double f) && f >= 20 && f <= 20000)
                {
                    r.Mix.EqBands[r.BandsList.SelectedIndex].Frequency = f;
                    RefreshEqList(r, r.BandsList.SelectedIndex);
                }
                else UiKit.Announce(_status, L("mxe_invalid_freq"));
            };

            r.BandQ.LostFocus += (s, e) =>
            {
                if (r.UpdatingBandUi || r.BandsList.SelectedIndex < 0) return;
                if (TryParseNum(r.BandQ.Text, out double q) && q >= 0.1 && q <= 18.0)
                {
                    r.Mix.EqBands[r.BandsList.SelectedIndex].Q = q;
                    RefreshEqList(r, r.BandsList.SelectedIndex);
                }
                else UiKit.Announce(_status, L("mxe_invalid_q"));
            };

            r.BandGain.ValueChanged += (s, e) =>
            {
                if (r.UpdatingBandUi || r.BandsList.SelectedIndex < 0) return;
                r.Mix.EqBands[r.BandsList.SelectedIndex].Gain = r.BandGain.Value;
                RefreshEqList(r, r.BandsList.SelectedIndex);
            };

            r.BandEnabled.Checked += (s, e) => ToggleBandEnabled(r, true);
            r.BandEnabled.Unchecked += (s, e) => ToggleBandEnabled(r, false);

            addBtn.Click += (s, e) =>
            {
                var band = new EqBand { Type = EqBandType.Peak, Frequency = 1000, Gain = 0, Q = 1.0, Enabled = true };
                r.Mix.EqBands.Add(band);
                int idx = r.Mix.EqBands.Count - 1;
                RefreshEqList(r, idx);
                UiKit.Announce(_status, LF("mxe_band_added", r.TrackName, band.ToString()));
            };

            remBtn.Click += (s, e) =>
            {
                int idx = r.BandsList.SelectedIndex;
                if (idx < 0 || idx >= r.Mix.EqBands.Count) return;
                r.Mix.EqBands.RemoveAt(idx);
                RefreshEqList(r, Math.Min(idx, r.Mix.EqBands.Count - 1));
                UiKit.Announce(_status, LF("mxe_band_removed", r.TrackName, r.Mix.EqBands.Count));
            };

            upBtn.Click += (s, e) => MoveBand(r, -1);
            dnBtn.Click += (s, e) => MoveBand(r, +1);
        }

        private void ToggleBandEnabled(Row r, bool on)
        {
            if (r.UpdatingBandUi || r.BandsList.SelectedIndex < 0) return;
            r.Mix.EqBands[r.BandsList.SelectedIndex].Enabled = on;
            RefreshEqList(r, r.BandsList.SelectedIndex);
        }

        private void MoveBand(Row r, int delta)
        {
            int idx = r.BandsList.SelectedIndex;
            int next = idx + delta;
            if (idx < 0 || next < 0 || next >= r.Mix.EqBands.Count) return;
            var tmp = r.Mix.EqBands[idx];
            r.Mix.EqBands[idx] = r.Mix.EqBands[next];
            r.Mix.EqBands[next] = tmp;
            RefreshEqList(r, next);
            UiKit.Announce(_status, LF("mxe_band_moved", r.TrackName, next + 1));
        }

        private void RefreshEqList(Row r, int selectIndex)
        {
            r.UpdatingBandUi = true;
            try
            {
                r.BandsList.Items.Clear();
                foreach (var b in r.Mix.EqBands)
                    r.BandsList.Items.Add(b);

                string hdr = LF("mxe_lbl_eq_bands", r.TrackName, r.Mix.EqBands.Count);
                r.BandsLabel.Content = hdr;
                AutomationProperties.SetName(r.BandsList, hdr.Replace("_", ""));

                if (selectIndex >= 0 && selectIndex < r.Mix.EqBands.Count)
                    r.BandsList.SelectedIndex = selectIndex;
            }
            finally { r.UpdatingBandUi = false; }
            LoadSelectedBand(r);
        }

        private void LoadSelectedBand(Row r)
        {
            if (r.UpdatingBandUi) return;
            r.UpdatingBandUi = true;
            try
            {
                int idx = r.BandsList.SelectedIndex;
                bool has = idx >= 0 && idx < r.Mix.EqBands.Count;
                r.BandType.IsEnabled = has;
                r.BandFreq.IsEnabled = has;
                r.BandQ.IsEnabled = has;
                r.BandEnabled.IsEnabled = has;
                if (!has)
                {
                    r.BandGain.IsEnabled = false;
                    r.BandFreq.Text = "";
                    r.BandQ.Text = "";
                    return;
                }
                var b = r.Mix.EqBands[idx];
                UiKit.Select(r.BandType, b.Type);
                r.BandFreq.Text = b.Frequency.ToString("0.##", CultureInfo.InvariantCulture);
                r.BandQ.Text = b.Q.ToString("0.###", CultureInfo.InvariantCulture);
                r.BandGain.Value = Math.Clamp(b.Gain, -24, 24);
                r.BandGain.IsEnabled = b.SupportsGain;
                r.BandEnabled.IsChecked = b.Enabled;
            }
            finally { r.UpdatingBandUi = false; }
        }

        private void OpenRowAutomation(Row r)
        {
            SyncRowFieldsToMix(r);
            var w = new TrackAutomationWindow(this, r.Mix);
            w.ShowDialog();
            RefreshEqList(r, r.BandsList.SelectedIndex);
        }

        private static bool TryParseNum(string s, out double v)
        {
            v = 0;
            if (string.IsNullOrWhiteSpace(s)) return false;
            return double.TryParse(s.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out v) &&
                   !double.IsNaN(v) && !double.IsInfinity(v);
        }

        private void SyncRowFieldsToMix(Row r)
        {
            r.Mix.Volume = r.Volume.Value;
            r.Mix.Mute = r.Mute.IsChecked == true;
            r.Mix.Solo = r.Solo.IsChecked == true;
            r.Mix.Compressor = r.Comp.IsChecked == true;
            r.Mix.Pan = r.Pan.Value;
            r.Mix.LowCut = r.LowCut.IsChecked == true;
            r.Mix.NoiseReduction = r.Noise.IsChecked == true;
            r.Mix.DeEsser = r.DeEss.IsChecked == true;
            r.Mix.Reverb = r.Reverb.Value;
            r.Mix.Limiter = r.Limiter.IsChecked == true;
            if (r.ClearPoints?.IsChecked == true) r.Mix.Points = null;
            if (r.BandsList.SelectedIndex >= 0 && r.BandsList.SelectedIndex < r.Mix.EqBands.Count)
            {
                var b = r.Mix.EqBands[r.BandsList.SelectedIndex];
                if (TryParseNum(r.BandFreq.Text, out double f) && f >= 20 && f <= 20000) b.Frequency = f;
                if (TryParseNum(r.BandQ.Text, out double q) && q >= 0.1 && q <= 18.0) b.Q = q;
            }
        }

        private void Apply()
        {
            var list = TrackMixer.Current.Where(m => _rows.All(r => r.Track != m.Track)).ToList();
            foreach (var r in _rows)
            {
                SyncRowFieldsToMix(r);
                if (r.Mix.EqBands != null && r.Mix.EqBands.Count == 0) r.Mix.EqBands = null;
                if (!r.Mix.IsDefault) list.Add(r.Mix);
            }
            TrackMixer.Current = list;
        }
    }
}
