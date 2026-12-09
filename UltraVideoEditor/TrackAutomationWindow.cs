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
    /// v2.1 — keyboard-accessible automation editor for one track: Volume, Pan, Echo/Reverb,
    /// Compressor on/off, and any gain-capable parametric EQ band.
    /// </summary>
    public class TrackAutomationWindow : Window
    {
        private static string L(string k) => UiKit.L(k);
        private static string LF(string k, params object[] a) => UiKit.LF(k, a);

        private sealed class Lane
        {
            public string Label;
            public double Min, Max;
            public bool IsStepBool;
            public Func<List<AutomationPoint>> GetPoints;
            public Action<List<AutomationPoint>> SetPoints;
            public Func<double> DefaultValue;
        }

        private sealed class PointEntry
        {
            public AutomationPoint Point;
            public string Display;
            public override string ToString() => Display;
        }

        private readonly TrackMix _mix;
        private readonly string _trackName;
        private readonly List<Lane> _lanes = new List<Lane>();
        private readonly WControls.ComboBox _laneCombo;
        private readonly WControls.Label _pointsLabel;
        private readonly WControls.ListBox _pointsList;
        private readonly WControls.TextBox _timeBox;
        private readonly WControls.TextBox _valueBox;
        private readonly WControls.TextBlock _status;

        public bool Changed { get; private set; }

        public TrackAutomationWindow(Window owner, TrackMix mix, double initialTimeSeconds = 0)
        {
            Owner = owner;
            _mix = mix ?? throw new ArgumentNullException(nameof(mix));
            _trackName = TimelineExporter.TrackName(_mix.Track);

            Title = LF("mxe_auto_title", _trackName);
            Width = 600;
            SizeToContent = SizeToContent.Height;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            ShowInTaskbar = false;
            SetResourceReference(BackgroundProperty, "ControlBg");
            UiScaling.Register(this);

            BuildLanes();

            var panel = new WControls.StackPanel { Margin = new Thickness(18) };
            panel.Children.Add(UiKit.Text(L("mxe_auto_intro")));

            _laneCombo = UiKit.Combo(_lanes.Select((l, i) => (l.Label, (object)i)).ToArray());
            _laneCombo.MinWidth = 420;
            _laneCombo.SelectionChanged += (s, e) => RefreshPoints(announce: true);
            panel.Children.Add(UiKit.Labelled(L("mxe_auto_lbl_lane"), _laneCombo));

            _pointsLabel = new WControls.Label { Padding = new Thickness(0, 8, 0, 3) };
            _pointsLabel.SetResourceReference(WControls.Control.ForegroundProperty, "TextPrimary");
            panel.Children.Add(_pointsLabel);

            _pointsList = new WControls.ListBox { Height = 150, MinWidth = 420 };
            _pointsList.SetResourceReference(WControls.Control.BackgroundProperty, "PanelBg");
            _pointsList.SetResourceReference(WControls.Control.ForegroundProperty, "TextPrimary");
            _pointsLabel.Target = _pointsList;
            _pointsList.SelectionChanged += (s, e) =>
            {
                if (_pointsList.SelectedItem is PointEntry pe)
                {
                    _timeBox.Text = pe.Point.Time.ToString("0.###", CultureInfo.InvariantCulture);
                    _valueBox.Text = pe.Point.Value.ToString("0.##", CultureInfo.InvariantCulture);
                }
            };
            panel.Children.Add(_pointsList);

            var inputs = new WControls.StackPanel { Orientation = WControls.Orientation.Horizontal, Margin = new Thickness(0, 6, 0, 0) };
            _timeBox = new WControls.TextBox
            {
                Text = Math.Max(0, initialTimeSeconds).ToString("0.##", CultureInfo.InvariantCulture),
                Width = 140,
                Padding = new Thickness(6, 4, 6, 4)
            };
            _timeBox.SetResourceReference(WControls.Control.BackgroundProperty, "PanelBg");
            _timeBox.SetResourceReference(WControls.Control.ForegroundProperty, "TextPrimary");
            var timePanel = UiKit.Labelled(L("mxe_auto_lbl_time"), _timeBox);
            timePanel.Margin = new Thickness(0, 0, 16, 0);
            inputs.Children.Add(timePanel);

            _valueBox = new WControls.TextBox { Width = 140, Padding = new Thickness(6, 4, 6, 4) };
            _valueBox.SetResourceReference(WControls.Control.BackgroundProperty, "PanelBg");
            _valueBox.SetResourceReference(WControls.Control.ForegroundProperty, "TextPrimary");
            inputs.Children.Add(UiKit.Labelled(L("mxe_auto_lbl_value"), _valueBox));
            panel.Children.Add(inputs);

            var actions = new WControls.WrapPanel { Orientation = WControls.Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) };
            var addBtn = UiKit.Btn(L("mxe_auto_btn_add"));
            addBtn.IsDefault = true;
            addBtn.Click += (s, e) => AddOrUpdatePoint();

            var remBtn = UiKit.Btn(L("mxe_auto_btn_rem"));
            remBtn.Click += (s, e) => RemoveSelectedPoint();

            var clrBtn = UiKit.Btn(L("mxe_auto_btn_clear"));
            clrBtn.Click += (s, e) => ClearLane();

            var closeBtn = UiKit.Btn(L("mxe_auto_btn_close"));
            closeBtn.IsCancel = true;
            closeBtn.Click += (s, e) => { DialogResult = true; Close(); };

            actions.Children.Add(addBtn);
            actions.Children.Add(remBtn);
            actions.Children.Add(clrBtn);
            actions.Children.Add(closeBtn);
            panel.Children.Add(actions);

            _status = UiKit.Status();
            panel.Children.Add(_status);

            Content = new WControls.ScrollViewer { Content = panel, VerticalScrollBarVisibility = WControls.ScrollBarVisibility.Auto, MaxHeight = 820 };
            RefreshPoints(announce: false);
            Loaded += (s, e) => _laneCombo.Focus();
        }

        private void BuildLanes()
        {
            _lanes.Add(new Lane
            {
                Label = L("mxe_lane_volume"),
                Min = 0,
                Max = 200,
                DefaultValue = () => _mix.Volume,
                GetPoints = () => _mix.Points?.Select(p => new AutomationPoint { Time = p.Time, Value = p.Volume }).ToList() ?? new List<AutomationPoint>(),
                SetPoints = pts => _mix.Points = pts.Count == 0 ? null : pts.Select(p => new VolumePoint { Time = p.Time, Volume = p.Value }).ToList()
            });
            _lanes.Add(new Lane
            {
                Label = L("mxe_lane_pan"),
                Min = -100,
                Max = 100,
                DefaultValue = () => _mix.Pan,
                GetPoints = () => _mix.PanPoints?.ToList() ?? new List<AutomationPoint>(),
                SetPoints = pts => _mix.PanPoints = pts.Count == 0 ? null : pts
            });
            _lanes.Add(new Lane
            {
                Label = L("mxe_lane_reverb"),
                Min = 0,
                Max = 100,
                DefaultValue = () => _mix.Reverb,
                GetPoints = () => _mix.ReverbPoints?.ToList() ?? new List<AutomationPoint>(),
                SetPoints = pts => _mix.ReverbPoints = pts.Count == 0 ? null : pts
            });
            _lanes.Add(new Lane
            {
                Label = L("mxe_lane_comp"),
                Min = 0,
                Max = 1,
                IsStepBool = true,
                DefaultValue = () => _mix.Compressor ? 1 : 0,
                GetPoints = () => _mix.CompressorPoints?.ToList() ?? new List<AutomationPoint>(),
                SetPoints = pts => _mix.CompressorPoints = pts.Count == 0 ? null : pts
            });

            if (_mix.EqBands != null)
            {
                for (int i = 0; i < _mix.EqBands.Count; i++)
                {
                    var band = _mix.EqBands[i];
                    if (band == null || !band.SupportsGain) continue;
                    int idx = i;
                    _lanes.Add(new Lane
                    {
                        Label = LF("mxe_lane_eq", idx + 1, ParametricEq.TypeName(band.Type), Math.Round(band.Frequency)),
                        Min = -24,
                        Max = 24,
                        DefaultValue = () => _mix.EqBands[idx].Gain,
                        GetPoints = () => _mix.EqBands[idx].GainPoints?.ToList() ?? new List<AutomationPoint>(),
                        SetPoints = pts => _mix.EqBands[idx].GainPoints = pts.Count == 0 ? null : pts
                    });
                }
            }
        }

        private Lane CurrentLane()
        {
            int idx = UiKit.Tag(_laneCombo) is int i ? i : 0;
            return _lanes[Math.Clamp(idx, 0, _lanes.Count - 1)];
        }

        private string FormatVal(Lane lane, double val) =>
            lane.IsStepBool
                ? (val >= 0.5 ? L("mxe_auto_on") : L("mxe_auto_off"))
                : val.ToString("0.##", CultureInfo.InvariantCulture);

        private void RefreshPoints(bool announce)
        {
            var lane = CurrentLane();
            var pts = lane.GetPoints().OrderBy(p => p.Time).ToList();
            _pointsList.Items.Clear();
            foreach (var p in pts)
            {
                _pointsList.Items.Add(new PointEntry
                {
                    Point = p,
                    Display = LF("mxe_auto_pt_fmt", p.Time.ToString("0.##", CultureInfo.InvariantCulture), FormatVal(lane, p.Value))
                });
            }
            string hdr = LF("mxe_auto_lbl_points", pts.Count);
            _pointsLabel.Content = hdr;
            AutomationProperties.SetName(_pointsList, hdr.Replace("_", ""));

            if (pts.Count > 0) _pointsList.SelectedIndex = 0;
            else _valueBox.Text = lane.DefaultValue().ToString("0.##", CultureInfo.InvariantCulture);

            if (announce)
                UiKit.Announce(_status, LF("mxe_auto_info", _trackName, $"{lane.Label}: {pts.Count}"));
        }

        private static bool TryParseNum(string s, out double v)
        {
            v = 0;
            if (string.IsNullOrWhiteSpace(s)) return false;
            return double.TryParse(s.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out v) &&
                   !double.IsNaN(v) && !double.IsInfinity(v);
        }

        private void AddOrUpdatePoint()
        {
            var lane = CurrentLane();
            if (!TryParseNum(_timeBox.Text, out double t) || t < 0)
            {
                UiKit.Announce(_status, L("mxe_auto_invalid_time"));
                _timeBox.Focus();
                return;
            }
            if (!TryParseNum(_valueBox.Text, out double val) || val < lane.Min || val > lane.Max)
            {
                UiKit.Announce(_status, LF("mxe_auto_invalid_val", lane.Label, lane.Min, lane.Max));
                _valueBox.Focus();
                return;
            }
            if (lane.IsStepBool) val = val >= 0.5 ? 1.0 : 0.0;

            var pts = lane.GetPoints();
            int count = AudioAutomation.SetPoint(ref pts, t, val);
            lane.SetPoints(pts);
            Changed = true;
            RefreshPoints(announce: false);
            UiKit.Announce(_status, LF("mxe_auto_set_msg", _trackName, lane.Label, t.ToString("0.##", CultureInfo.InvariantCulture), FormatVal(lane, val), count));
        }

        private void RemoveSelectedPoint()
        {
            if (_pointsList.SelectedItem is not PointEntry pe)
            {
                UiKit.Announce(_status, L("mxe_auto_none_sel"));
                return;
            }
            var lane = CurrentLane();
            var pts = lane.GetPoints();
            pts.RemoveAll(p => Math.Abs(p.Time - pe.Point.Time) < 0.001);
            lane.SetPoints(pts);
            Changed = true;
            RefreshPoints(announce: false);
            UiKit.Announce(_status, LF("mxe_auto_rem_msg", _trackName, lane.Label, pe.Point.Time.ToString("0.##", CultureInfo.InvariantCulture), pts.Count));
        }

        private void ClearLane()
        {
            var lane = CurrentLane();
            lane.SetPoints(new List<AutomationPoint>());
            Changed = true;
            RefreshPoints(announce: false);
            UiKit.Announce(_status, LF("mxe_auto_cleared_msg", _trackName, lane.Label));
        }
    }
}
