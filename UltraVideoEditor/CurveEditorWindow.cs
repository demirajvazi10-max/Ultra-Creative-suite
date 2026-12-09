using System.Windows;
using System.Windows.Media;
using WControls = System.Windows.Controls;
using WShapes = System.Windows.Shapes;

namespace UltraVideoEditor
{
    /// <summary>
    /// v2.1 — the free-form curve editor for the way from one keyframe to the next
    /// (Ctrl+Alt+Shift+K, or "Custom curve" in the keyframe list). Two handles, each with a
    /// time and an amount slider, ready-made curves to start from, and a spoken description of
    /// the movement (starts slowly, overshoots by 20 percent, …). The curve is also drawn, for
    /// sighted editors.
    /// </summary>
    public class CurveEditorWindow : Window
    {
        private static string L(string k) => UiKit.L(k);
        private static string LF(string k, params object[] a) => UiKit.LF(k, a);

        private readonly WControls.ComboBox _preset;
        private readonly WControls.Slider _x1, _y1, _x2, _y2;
        private readonly WControls.TextBlock _status;
        private readonly WShapes.Polyline _line = new WShapes.Polyline { StrokeThickness = 2 };
        private readonly System.Windows.Threading.DispatcherTimer _sayTimer;
        private bool _loading;

        /// <summary>The curve after OK ("x1 y1 x2 y2").</summary>
        public string Curve { get; private set; }

        public CurveEditorWindow(Window owner, string curve)
        {
            Owner = owner;
            Title = L("bez_title");
            Width = 560;
            SizeToContent = SizeToContent.Height;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            ShowInTaskbar = false;
            SetResourceReference(BackgroundProperty, "ControlBg");
            BezierEasing.TryParse(string.IsNullOrWhiteSpace(curve) ? "0.42 0 0.58 1" : curve, out double x1, out double y1, out double x2, out double y2);

            var panel = new WControls.StackPanel { Margin = new Thickness(18) };
            panel.Children.Add(UiKit.Text(L("bez_intro")));

            _preset = UiKit.Combo(new[] { (L("bez_preset_own"), (object)"") }
                .Concat(BezierEasing.Presets.Select(p => (L("bez_preset_" + p.Key), (object)p.Key))).ToArray());
            panel.Children.Add(UiKit.Labelled(L("bez_lbl_preset"), _preset));
            _preset.SelectionChanged += (_, _) => UsePreset();

            _x1 = Slider(panel, "bez_lbl_x1", 0, 100, x1 * 100);
            _y1 = Slider(panel, "bez_lbl_y1", -100, 200, y1 * 100);
            _x2 = Slider(panel, "bez_lbl_x2", 0, 100, x2 * 100);
            _y2 = Slider(panel, "bez_lbl_y2", -100, 200, y2 * 100);

            // the drawn curve (for sighted editors; the description says the same in words)
            var canvas = new WControls.Canvas { Width = 220, Height = 220, Margin = new Thickness(0, 12, 0, 0), HorizontalAlignment = System.Windows.HorizontalAlignment.Left, ClipToBounds = true };
            canvas.SetResourceReference(WControls.Panel.BackgroundProperty, "PanelBg");
            var frame = new WShapes.Rectangle { Width = 160, Height = 160, StrokeThickness = 1, StrokeDashArray = new DoubleCollection { 3, 3 } };
            frame.SetResourceReference(WShapes.Shape.StrokeProperty, "TextPrimary");
            WControls.Canvas.SetLeft(frame, 30); WControls.Canvas.SetTop(frame, 30);
            canvas.Children.Add(frame);
            _line.SetResourceReference(WShapes.Shape.StrokeProperty, "TextPrimary");
            canvas.Children.Add(_line);
            System.Windows.Automation.AutomationProperties.SetName(canvas, L("bez_drawing"));
            panel.Children.Add(canvas);

            _status = UiKit.Status();
            panel.Children.Add(_status);

            var buttons = new WControls.StackPanel { Orientation = WControls.Orientation.Horizontal, Margin = new Thickness(0, 14, 0, 0) };
            var say = UiKit.Btn(L("bez_btn_describe"));
            say.Click += (_, _) => UiKit.Announce(_status, BezierEasing.Describe(Current()));
            var ok = UiKit.Btn(L("set_btn_ok"));
            ok.IsDefault = true;
            ok.Click += (_, _) => { Curve = Current(); DialogResult = true; Close(); };
            var cancel = UiKit.Btn(L("set_btn_cancel"));
            cancel.IsCancel = true;
            buttons.Children.Add(say); buttons.Children.Add(ok); buttons.Children.Add(cancel);
            panel.Children.Add(buttons);

            Content = new WControls.ScrollViewer { Content = panel, VerticalScrollBarVisibility = WControls.ScrollBarVisibility.Auto, MaxHeight = 860 };

            // the description is spoken after the slider stops moving for a moment
            _sayTimer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(700) };
            _sayTimer.Tick += (_, _) => { _sayTimer.Stop(); UiKit.Announce(_status, BezierEasing.Describe(Current())); };
            Redraw();
            Loaded += (_, _) => { _preset.Focus(); UiKit.Announce(_status, BezierEasing.Describe(Current())); };
        }

        private WControls.Slider Slider(WControls.Panel panel, string key, double min, double max, double value)
        {
            var s = UiKit.Slider(min, max, Math.Clamp(Math.Round(value), min, max), 1);
            s.ValueChanged += (_, _) =>
            {
                if (_loading) return;
                _loading = true; _preset.SelectedIndex = 0; _loading = false;   // own curve now
                Redraw();
                _sayTimer.Stop(); _sayTimer.Start();
            };
            panel.Children.Add(UiKit.Labelled(L(key), s));
            return s;
        }

        private string Current() => BezierEasing.Format(_x1.Value / 100, _y1.Value / 100, _x2.Value / 100, _y2.Value / 100);

        private void UsePreset()
        {
            if (_loading || UiKit.Tag(_preset) is not string key || key.Length == 0) return;
            var p = BezierEasing.Presets.First(x => x.Key == key);
            _loading = true;
            _x1.Value = p.X1 * 100; _y1.Value = p.Y1 * 100; _x2.Value = p.X2 * 100; _y2.Value = p.Y2 * 100;
            _loading = false;
            Redraw();
            UiKit.Announce(_status, BezierEasing.Describe(Current()));
        }

        private void Redraw()
        {
            BezierEasing.TryParse(Current(), out double x1, out double y1, out double x2, out double y2);
            var pts = new PointCollection();
            for (int i = 0; i <= 40; i++)
            {
                double u = i / 40.0, v = BezierEasing.Value(x1, y1, x2, y2, u);
                pts.Add(new System.Windows.Point(30 + u * 160, 190 - v * 160));
            }
            _line.Points = pts;
        }
    }
}
