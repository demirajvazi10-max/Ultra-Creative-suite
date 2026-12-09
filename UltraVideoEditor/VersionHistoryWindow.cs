using System.Windows;
using System.Windows.Input;
using WControls = System.Windows.Controls;

namespace UltraVideoEditor
{
    /// <summary>
    /// v2.1 — File → Shared project → Version history: every save of a shared project, newest
    /// first, as "time — who (computer): what changed". Enter or "Open this version" brings the
    /// chosen version back into the editor (as unsaved changes, so nothing is lost until you save).
    /// </summary>
    public class VersionHistoryWindow : Window
    {
        private static string L(string k) => UiKit.L(k);
        private static string LF(string k, params object[] a) => UiKit.LF(k, a);

        private readonly WControls.ListBox _list;
        private readonly WControls.TextBlock _status;

        public ProjectCollab.Version Chosen { get; private set; }

        public VersionHistoryWindow(Window owner, List<ProjectCollab.Version> versions)
        {
            Owner = owner;
            Title = L("collab_hist_title");
            Width = 760; Height = 520;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            ShowInTaskbar = false;
            SetResourceReference(BackgroundProperty, "ControlBg");

            var root = new WControls.DockPanel { Margin = new Thickness(18) };
            var top = new WControls.StackPanel();
            top.Children.Add(UiKit.Text(L("collab_hist_intro")));
            _status = UiKit.Status();
            top.Children.Add(_status);
            WControls.DockPanel.SetDock(top, WControls.Dock.Top);
            root.Children.Add(top);

            var buttons = new WControls.WrapPanel();
            var open = UiKit.Btn(L("collab_hist_open"));
            var close = UiKit.Btn(L("ppc_btn_close"));
            close.IsCancel = true;
            buttons.Children.Add(open);
            buttons.Children.Add(close);
            WControls.DockPanel.SetDock(buttons, WControls.Dock.Bottom);
            root.Children.Add(buttons);

            _list = new WControls.ListBox { Margin = new Thickness(0, 10, 0, 0) };
            _list.SetResourceReference(WControls.Control.BackgroundProperty, "PanelBg");
            _list.SetResourceReference(WControls.Control.ForegroundProperty, "TextPrimary");
            var lbl = new WControls.Label { Content = L("collab_hist_list"), Target = _list, Padding = new Thickness(0, 8, 0, 0) };
            lbl.SetResourceReference(WControls.Control.ForegroundProperty, "TextPrimary");
            System.Windows.Automation.AutomationProperties.SetName(_list, L("collab_hist_list").Replace("_", ""));
            WControls.DockPanel.SetDock(lbl, WControls.Dock.Top);
            root.Children.Add(lbl);
            root.Children.Add(_list);
            Content = root;

            foreach (var v in versions.OrderByDescending(v => v.Time))
                _list.Items.Add(new WControls.ListBoxItem
                {
                    Tag = v,
                    Content = LF("collab_hist_line", v.Time.ToLocalTime().ToString("g"), v.User, v.Machine, v.Summary),
                });

            open.Click += (_, _) => Choose();
            close.Click += (_, _) => Close();
            _list.MouseDoubleClick += (_, _) => Choose();
            _list.KeyDown += (_, e) => { if (e.Key == Key.Enter) { e.Handled = true; Choose(); } };
            Loaded += (_, _) =>
            {
                UiKit.Announce(_status, LF("collab_hist_count", versions.Count));
                if (_list.Items.Count > 0)
                {
                    _list.SelectedIndex = 0;
                    _list.UpdateLayout();
                    (_list.ItemContainerGenerator.ContainerFromIndex(0) as UIElement ?? _list).Focus();
                }
                else open.IsEnabled = false;
            };
        }

        private void Choose()
        {
            if ((_list.SelectedItem as WControls.ListBoxItem)?.Tag is not ProjectCollab.Version v) return;
            Chosen = v;
            Close();
        }
    }
}
