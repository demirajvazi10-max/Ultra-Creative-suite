using System.Windows;
using WControls = System.Windows.Controls;

namespace UltraVideoEditor
{
    /// <summary>
    /// v2.1 — node grading for one clip, as a list you can read and change from the keyboard.
    /// The clip's own colour settings are node 1; here come the next nodes, applied one after
    /// the other (a serial node tree). Each node is a full colour correction — with its own
    /// window, curves and one-colour change — that can be named ("Sky", "Skin"), switched off
    /// to compare, mixed in partly, and moved up or down.
    /// </summary>
    public class NodeGradeWindow : Window
    {
        private static string L(string k) => UiKit.L(k);
        private static string LF(string k, params object[] a) => UiKit.LF(k, a);

        private readonly TimelineItem _item;
        private readonly WControls.ListBox _list;
        private readonly WControls.TextBox _name;
        private readonly WControls.Slider _mix;
        private readonly WControls.CheckBox _off;
        private readonly WControls.TextBlock _status;
        private bool _loading;

        /// <summary>The nodes after OK.</summary>
        public List<VideoEffectData> Nodes { get; private set; }

        public NodeGradeWindow(Window owner, TimelineItem item, List<VideoEffectData> nodes)
        {
            Owner = owner;
            _item = item;
            Nodes = (nodes ?? new List<VideoEffectData>()).Select(n => n.Clone()).ToList();
            Title = LF("node_title", item?.Name ?? "");
            Width = 620;
            SizeToContent = SizeToContent.Height;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            ShowInTaskbar = false;
            SetResourceReference(BackgroundProperty, "ControlBg");

            var panel = new WControls.StackPanel { Margin = new Thickness(18) };
            panel.Children.Add(UiKit.Text(L("node_intro")));

            _list = new WControls.ListBox { Height = 180, MinWidth = 520, HorizontalAlignment = System.Windows.HorizontalAlignment.Left };
            _list.SetResourceReference(WControls.Control.BackgroundProperty, "PanelBg");
            _list.SetResourceReference(WControls.Control.ForegroundProperty, "TextPrimary");
            var lbl = new WControls.Label { Content = L("node_lbl_list"), Target = _list, Padding = new Thickness(0, 8, 0, 3) };
            lbl.SetResourceReference(WControls.Control.ForegroundProperty, "TextPrimary");
            System.Windows.Automation.AutomationProperties.SetName(_list, L("node_lbl_list").Replace("_", ""));
            panel.Children.Add(lbl);
            panel.Children.Add(_list);
            _list.SelectionChanged += (_, _) => LoadSelected();
            _list.KeyDown += (_, e) =>
            {
                if (e.Key == System.Windows.Input.Key.Enter) { EditSelected(); e.Handled = true; }
                else if (e.Key == System.Windows.Input.Key.Delete) { DeleteSelected(); e.Handled = true; }
            };

            _name = new WControls.TextBox { MinWidth = 320, HorizontalAlignment = System.Windows.HorizontalAlignment.Left };
            _name.LostFocus += (_, _) => { if (Sel is { } n && !_loading) { n.NodeName = _name.Text.Trim(); Refresh(keep: true); } };
            panel.Children.Add(UiKit.Labelled(L("node_lbl_name"), _name));
            _mix = UiKit.Slider(0, 100, 100, 5);
            _mix.ValueChanged += (_, _) => { if (Sel is { } n && !_loading) { n.NodeMix = _mix.Value; Refresh(keep: true); } };
            panel.Children.Add(UiKit.Labelled(L("node_lbl_mix"), _mix));
            _off = UiKit.Check(L("node_chk_off"), false);
            _off.Click += (_, _) =>
            {
                if (Sel is not { } n) return;
                n.NodeOff = _off.IsChecked == true;
                Refresh(keep: true);
                UiKit.Announce(_status, n.NodeOff ? L("node_say_off") : L("node_say_on"));
            };
            panel.Children.Add(_off);

            var row = new WControls.WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
            var add = UiKit.Btn(L("node_btn_add"));
            add.Click += (_, _) => AddNode();
            var edit = UiKit.Btn(L("node_btn_edit"));
            edit.Click += (_, _) => EditSelected();
            var up = UiKit.Btn(L("node_btn_up"));
            up.Click += (_, _) => Move(-1);
            var down = UiKit.Btn(L("node_btn_down"));
            down.Click += (_, _) => Move(1);
            var copy = UiKit.Btn(L("node_btn_copy"));
            copy.Click += (_, _) => CopySelected();
            var del = UiKit.Btn(L("node_btn_delete"));
            del.Click += (_, _) => DeleteSelected();
            foreach (var b in new[] { add, edit, up, down, copy, del }) row.Children.Add(b);
            panel.Children.Add(row);

            _status = UiKit.Status();
            panel.Children.Add(_status);

            var buttons = new WControls.StackPanel { Orientation = WControls.Orientation.Horizontal, Margin = new Thickness(0, 14, 0, 0) };
            var ok = UiKit.Btn(L("set_btn_ok"));
            ok.IsDefault = true;
            ok.Click += (_, _) => { if (_name.IsKeyboardFocusWithin && Sel is { } n) n.NodeName = _name.Text.Trim(); DialogResult = true; Close(); };
            var cancel = UiKit.Btn(L("set_btn_cancel"));
            cancel.IsCancel = true;
            buttons.Children.Add(ok);
            buttons.Children.Add(cancel);
            panel.Children.Add(buttons);

            Content = new WControls.ScrollViewer { Content = panel, VerticalScrollBarVisibility = WControls.ScrollBarVisibility.Auto, MaxHeight = 860 };
            Refresh(keep: false);
            Loaded += (_, _) =>
            {
                if (Nodes.Count == 0) { add.Focus(); UiKit.Announce(_status, L("node_none_yet")); }
                else { _list.Focus(); }
            };
        }

        private VideoEffectData Sel => _list.SelectedIndex >= 0 && _list.SelectedIndex < Nodes.Count ? Nodes[_list.SelectedIndex] : null;

        /// <summary>What the screen reader says for a node in the list.</summary>
        private static string ItemText(VideoEffectData n, int index)
        {
            string name = string.IsNullOrWhiteSpace(n.NodeName) ? LF("node_default_name", index + 2) : n.NodeName;
            string what = VideoEffects.Describe(n);
            if (n.Brightness != 0 || n.Contrast != 0) what = (what.Length > 0 ? what + ", " : "") + L("node_desc_light");
            if (string.IsNullOrEmpty(what)) what = L("node_desc_empty");
            return LF("node_item", index + 2, name, n.NodeOff ? L("node_state_off") : L("node_state_on"), Math.Round(n.NodeMix), what);
        }

        private void Refresh(bool keep)
        {
            int at = _list.SelectedIndex;
            _loading = true;
            _list.Items.Clear();
            for (int i = 0; i < Nodes.Count; i++)
            {
                var li = new WControls.ListBoxItem { Content = ItemText(Nodes[i], i) };
                System.Windows.Automation.AutomationProperties.SetName(li, ItemText(Nodes[i], i));
                _list.Items.Add(li);
            }
            _loading = false;
            if (Nodes.Count > 0) _list.SelectedIndex = keep && at >= 0 ? Math.Min(at, Nodes.Count - 1) : 0;
            LoadSelected();
        }

        private void LoadSelected()
        {
            var n = Sel;
            _loading = true;
            _name.IsEnabled = _mix.IsEnabled = _off.IsEnabled = n != null;
            _name.Text = n?.NodeName ?? "";
            _mix.Value = n?.NodeMix ?? 100;
            _off.IsChecked = n?.NodeOff ?? false;
            _loading = false;
        }

        private void AddNode()
        {
            var n = new VideoEffectData { NodeName = "" };
            Nodes.Add(n);
            Refresh(keep: false);
            _list.SelectedIndex = Nodes.Count - 1;
            UiKit.Announce(_status, LF("node_added", Nodes.Count + 1));
            EditSelected();
        }

        /// <summary>Opens the full colour settings for the selected node (the same window as for a clip).</summary>
        private void EditSelected()
        {
            if (Sel is not { } n) { UiKit.Announce(_status, L("node_select_first")); return; }
            var temp = new TimelineItem
            {
                Name = string.IsNullOrWhiteSpace(n.NodeName) ? LF("node_default_name", _list.SelectedIndex + 2) : n.NodeName,
                Path = _item.Path, Type = _item.Type,
                SourceOffset = _item.SourceOffset, Duration = _item.Duration, Start = _item.Start, TrackIndex = _item.TrackIndex,
                Tracking = _item.Tracking, VideoEffect = n.Clone(),
            };
            ClipEffectsWindow.EditingNode = true;
            try
            {
                var w = new ClipEffectsWindow(this, temp);
                if (w.ShowDialog() == true)
                {
                    var r = temp.VideoEffect;
                    r.NodeName = n.NodeName; r.NodeOff = n.NodeOff; r.NodeMix = n.NodeMix;
                    r.Nodes = null; r.Speed = 1; r.SpeedPoints = null; r.Stabilize = false;
                    Nodes[_list.SelectedIndex] = r;
                    Refresh(keep: true);
                    UiKit.Announce(_status, ItemText(r, _list.SelectedIndex));
                }
            }
            finally { ClipEffectsWindow.EditingNode = false; }
        }

        private void Move(int dir)
        {
            int i = _list.SelectedIndex, j = i + dir;
            if (i < 0 || j < 0 || j >= Nodes.Count) { UiKit.Announce(_status, L("node_cannot_move")); return; }
            (Nodes[i], Nodes[j]) = (Nodes[j], Nodes[i]);
            Refresh(keep: false);
            _list.SelectedIndex = j;
            UiKit.Announce(_status, LF("node_moved", j + 2));
        }

        private void CopySelected()
        {
            if (Sel is not { } n) { UiKit.Announce(_status, L("node_select_first")); return; }
            var c = n.Clone();
            c.NodeName = string.IsNullOrWhiteSpace(n.NodeName) ? "" : LF("node_copy_name", n.NodeName);
            Nodes.Insert(_list.SelectedIndex + 1, c);
            int at = _list.SelectedIndex + 1;
            Refresh(keep: false);
            _list.SelectedIndex = at;
            UiKit.Announce(_status, LF("node_added", at + 2));
        }

        private void DeleteSelected()
        {
            if (Sel is null) { UiKit.Announce(_status, L("node_select_first")); return; }
            int i = _list.SelectedIndex;
            Nodes.RemoveAt(i);
            Refresh(keep: false);
            if (Nodes.Count > 0) _list.SelectedIndex = Math.Min(i, Nodes.Count - 1);
            UiKit.Announce(_status, LF("node_deleted", Nodes.Count));
        }
    }
}
