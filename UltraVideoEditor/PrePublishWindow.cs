using System.Windows;
using System.Windows.Input;
using WControls = System.Windows.Controls;

namespace UltraVideoEditor
{
    /// <summary>
    /// v2.1 — the report of File → Export → Check before publishing. The check starts when the
    /// window opens; the status line says (and the screen reader speaks) what is being checked.
    /// Findings are a plain list, problems first: arrow through them, Enter (or "Go to the place")
    /// jumps to the clip or time on the timeline and closes the window. "Copy the report" puts
    /// the whole list on the clipboard as text.
    /// </summary>
    public class PrePublishWindow : Window
    {
        private static string L(string k) => UiKit.L(k);
        private static string LF(string k, params object[] a) => UiKit.LF(k, a);

        private readonly WControls.ListBox _list;
        private readonly WControls.TextBlock _status;
        private readonly WControls.Button _go, _copy, _again, _close;
        private readonly Func<IProgress<string>, CancellationToken, Task<List<PrePublishCheck.Finding>>> _run;
        private CancellationTokenSource _cts;
        private List<PrePublishCheck.Finding> _findings = new();

        /// <summary>The finding the user chose to go to (null = just closed).</summary>
        public PrePublishCheck.Finding GoTo { get; private set; }

        public PrePublishWindow(Window owner, Func<IProgress<string>, CancellationToken, Task<List<PrePublishCheck.Finding>>> run)
        {
            Owner = owner;
            _run = run;
            Title = L("ppc_title");
            Width = 760; Height = 560;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            ShowInTaskbar = false;
            SetResourceReference(BackgroundProperty, "ControlBg");

            var root = new WControls.DockPanel { Margin = new Thickness(18) };
            var top = new WControls.StackPanel();
            top.Children.Add(UiKit.Text(L("ppc_intro")));
            _status = UiKit.Status();
            top.Children.Add(_status);
            WControls.DockPanel.SetDock(top, WControls.Dock.Top);
            root.Children.Add(top);

            var buttons = new WControls.WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
            _go = UiKit.Btn(L("ppc_btn_go"));
            _copy = UiKit.Btn(L("ppc_btn_copy"));
            _again = UiKit.Btn(L("ppc_btn_again"));
            _close = UiKit.Btn(L("ppc_btn_close"));
            _close.IsCancel = true;
            foreach (var b in new[] { _go, _copy, _again, _close }) buttons.Children.Add(b);
            WControls.DockPanel.SetDock(buttons, WControls.Dock.Bottom);
            root.Children.Add(buttons);

            _list = new WControls.ListBox { Margin = new Thickness(0, 10, 0, 0) };
            _list.SetResourceReference(WControls.Control.BackgroundProperty, "PanelBg");
            _list.SetResourceReference(WControls.Control.ForegroundProperty, "TextPrimary");
            System.Windows.Automation.AutomationProperties.SetName(_list, L("ppc_list_name"));
            var lbl = new WControls.Label { Content = L("ppc_list_label"), Target = _list, Padding = new Thickness(0, 8, 0, 0) };
            lbl.SetResourceReference(WControls.Control.ForegroundProperty, "TextPrimary");
            WControls.DockPanel.SetDock(lbl, WControls.Dock.Top);
            root.Children.Add(lbl);
            root.Children.Add(_list);
            Content = root;

            _go.Click += (_, _) => GoToSelected();
            _list.MouseDoubleClick += (_, _) => GoToSelected();
            _list.KeyDown += (_, e) => { if (e.Key == Key.Enter) { e.Handled = true; GoToSelected(); } };
            _copy.Click += (_, _) => CopyReport();
            _again.Click += async (_, _) => await RunCheckAsync();
            _close.Click += (_, _) => Close();
            Closing += (_, _) => _cts?.Cancel();
            Loaded += async (_, _) => await RunCheckAsync();
        }

        private async Task RunCheckAsync()
        {
            _cts?.Cancel();
            _cts = new CancellationTokenSource();
            _list.Items.Clear();
            _findings.Clear();
            _go.IsEnabled = _copy.IsEnabled = _again.IsEnabled = false;
            _close.Content = L("ppc_btn_cancel");
            System.Windows.Automation.AutomationProperties.SetName(_close, L("ppc_btn_cancel"));
            _close.Focus();
            UiKit.Announce(_status, L("ppc_running"));
            var progress = new Progress<string>(s => UiKit.Announce(_status, s));
            try
            {
                _findings = await _run(progress, _cts.Token);
            }
            catch (OperationCanceledException) { return; }
            catch (Exception ex)
            {
                AppLog.Error("Pre-publish check", ex);
                UiKit.Announce(_status, LF("ppc_failed", ex.Message));
                _again.IsEnabled = true;
                return;
            }
            finally
            {
                _close.Content = L("ppc_btn_close");
                System.Windows.Automation.AutomationProperties.SetName(_close, L("ppc_btn_close"));
            }

            foreach (var f in _findings)
                _list.Items.Add(new WControls.ListBoxItem { Content = Line(f), Tag = f });
            _go.IsEnabled = _copy.IsEnabled = _again.IsEnabled = true;
            int problems = _findings.Count(f => f.Level == PrePublishCheck.Level.Problem);
            int warnings = _findings.Count(f => f.Level == PrePublishCheck.Level.Warning);
            string summary = problems == 0 && warnings == 0 ? L("ppc_summary_clean") : LF("ppc_summary", problems, warnings);
            UiKit.Announce(_status, summary);
            if (_list.Items.Count > 0)
            {
                _list.SelectedIndex = 0;
                (_list.ItemContainerGenerator.ContainerFromIndex(0) as UIElement ?? _list).Focus();
            }
        }

        private static string Line(PrePublishCheck.Finding f)
        {
            string level = L(f.Level switch
            {
                PrePublishCheck.Level.Problem => "ppc_lvl_problem",
                PrePublishCheck.Level.Warning => "ppc_lvl_warning",
                PrePublishCheck.Level.Ok => "ppc_lvl_ok",
                _ => "ppc_lvl_info",
            });
            return $"{level} — {L(f.Area)}: {f.Text}";
        }

        private void GoToSelected()
        {
            if ((_list.SelectedItem as WControls.ListBoxItem)?.Tag is not PrePublishCheck.Finding f) return;
            if (f.Time == null && f.Item == null) { UiKit.Announce(_status, L("ppc_no_place")); return; }
            GoTo = f;
            Close();
        }

        private void CopyReport()
        {
            try
            {
                var sb = new System.Text.StringBuilder();
                sb.AppendLine(L("ppc_title"));
                foreach (var f in _findings) sb.AppendLine(Line(f));
                System.Windows.Clipboard.SetText(sb.ToString());
                UiKit.Announce(_status, L("ppc_copied"));
            }
            catch (Exception ex) { AppLog.Error("Pre-publish check: copy", ex); }
        }
    }
}
