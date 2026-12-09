using System.Windows;
using System.Windows.Input;
using WControls = System.Windows.Controls;

namespace UltraVideoEditor
{
    /// <summary>
    /// v2.1 — Timeline → Montage by lyric line (Ctrl+Alt+Shift+Y). The song's lines as a list:
    /// "3. 0:42 — idem kroz grad — shot: Street 2". Enter picks a shot for the line, A lets the
    /// local AI pick one by the meaning of the words, Delete takes the line's shot away, P plays
    /// from the line. "AI: every line without a shot" fills the whole song at once.
    /// Every change can be undone with Ctrl+Z after the window closes.
    /// </summary>
    public class LyricMontageWindow : Window
    {
        private static string L(string k) => UiKit.L(k);
        private static string LF(string k, params object[] a) => UiKit.LF(k, a);

        private readonly MainWindow _main;
        private readonly WControls.ListBox _list;
        private readonly WControls.TextBlock _status;
        private readonly WControls.Button _aiAll;
        private List<MainWindow.LyricLine> _lines = new();
        private bool _undoSaved;
        private CancellationTokenSource _cts;

        public LyricMontageWindow(MainWindow owner)
        {
            _main = owner;
            Owner = owner;
            Title = L("lyr_title");
            Width = 820; Height = 600;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            ShowInTaskbar = false;
            SetResourceReference(BackgroundProperty, "ControlBg");

            var root = new WControls.DockPanel { Margin = new Thickness(18) };
            var top = new WControls.StackPanel();
            top.Children.Add(UiKit.Text(L("lyr_intro")));
            _status = UiKit.Status();
            top.Children.Add(_status);
            WControls.DockPanel.SetDock(top, WControls.Dock.Top);
            root.Children.Add(top);

            var buttons = new WControls.WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
            var choose = UiKit.Btn(L("lyr_btn_choose"));
            var aiOne = UiKit.Btn(L("lyr_btn_ai_one"));
            _aiAll = UiKit.Btn(L("lyr_btn_ai_all"));
            var remove = UiKit.Btn(L("lyr_btn_remove"));
            var play = UiKit.Btn(L("lyr_btn_play"));
            var close = UiKit.Btn(L("ppc_btn_close"));
            close.IsCancel = true;
            foreach (var b in new[] { choose, aiOne, _aiAll, remove, play, close }) buttons.Children.Add(b);
            WControls.DockPanel.SetDock(buttons, WControls.Dock.Bottom);
            root.Children.Add(buttons);

            _list = new WControls.ListBox { Margin = new Thickness(0, 10, 0, 0) };
            _list.SetResourceReference(WControls.Control.BackgroundProperty, "PanelBg");
            _list.SetResourceReference(WControls.Control.ForegroundProperty, "TextPrimary");
            System.Windows.Automation.AutomationProperties.SetName(_list, L("lyr_list").Replace("_", ""));
            var lbl = new WControls.Label { Content = L("lyr_list"), Target = _list, Padding = new Thickness(0, 8, 0, 0) };
            lbl.SetResourceReference(WControls.Control.ForegroundProperty, "TextPrimary");
            WControls.DockPanel.SetDock(lbl, WControls.Dock.Top);
            root.Children.Add(lbl);
            root.Children.Add(_list);
            Content = root;

            choose.Click += (_, _) => ChooseShot();
            aiOne.Click += async (_, _) => await AiPick(onlySelected: true);
            _aiAll.Click += async (_, _) => await AiPick(onlySelected: false);
            remove.Click += (_, _) => RemoveShot();
            play.Click += (_, _) => PlayLine();
            close.Click += (_, _) => Close();
            _list.MouseDoubleClick += (_, _) => ChooseShot();
            _list.KeyDown += (_, e) =>
            {
                if (Keyboard.Modifiers != ModifierKeys.None) return;
                switch (e.Key)
                {
                    case Key.Enter: e.Handled = true; ChooseShot(); break;
                    case Key.Delete: e.Handled = true; RemoveShot(); break;
                    case Key.A: e.Handled = true; _ = AiPick(onlySelected: true); break;
                    case Key.P: e.Handled = true; PlayLine(); break;
                }
            };
            Closing += (_, _) => _cts?.Cancel();
            Loaded += (_, _) =>
            {
                Refill(0);
                int without = _lines.Count(l => _main.LyricShotOn(l) == null);
                UiKit.Announce(_status, LF("lyr_summary", _lines.Count, without, _main.LyricCandidates().Count));
            };
        }

        private void Refill(int select)
        {
            _lines = _main.LyricLines();
            _list.Items.Clear();
            foreach (var l in _lines)
                _list.Items.Add(new WControls.ListBoxItem
                {
                    Tag = l,
                    Content = LF("lyr_line", l.Number, TimeSpan.FromSeconds(l.Start).ToString(@"m\:ss"), l.Text, _main.SeenOn(l)),
                });
            if (_list.Items.Count == 0) return;
            _list.SelectedIndex = Math.Clamp(select, 0, _list.Items.Count - 1);
            _list.UpdateLayout();
            (_list.ItemContainerGenerator.ContainerFromIndex(_list.SelectedIndex) as UIElement ?? _list).Focus();
        }

        private MainWindow.LyricLine Selected => (_list.SelectedItem as WControls.ListBoxItem)?.Tag as MainWindow.LyricLine;

        /// <summary>One undo point for everything done while the window is open.</summary>
        private void UndoPoint()
        {
            if (_undoSaved) return;
            _main.SaveState();
            _undoSaved = true;
        }

        private void ChooseShot()
        {
            var line = Selected;
            if (line == null) return;
            var cands = _main.LyricCandidates();
            var picker = new ShotPickerWindow(this, LF("lyr_pick_title", line.Number, line.Text), cands);
            if (picker.ShowDialog() != true || picker.Chosen == null) { _list.Focus(); return; }
            UndoPoint();
            _main.PlaceLyricShot(line, picker.Chosen);
            _main.AfterLyricChange();
            int at = _list.SelectedIndex;
            Refill(at);
            UiKit.Announce(_status, LF("lyr_placed", line.Number, line.Text, ClipNames.Display(picker.Chosen.Name)));
        }

        private void RemoveShot()
        {
            var line = Selected;
            if (line == null) return;
            if (_main.LyricShotOn(line) == null) { UiKit.Announce(_status, L("lyr_no_own_shot")); return; }
            UndoPoint();
            _main.RemoveLyricShot(line);
            _main.AfterLyricChange();
            Refill(_list.SelectedIndex);
            UiKit.Announce(_status, LF("lyr_removed", line.Number));
        }

        private void PlayLine()
        {
            var line = Selected;
            if (line == null) return;
            _main.PlayFromLyricLine(line);
        }

        private async Task AiPick(bool onlySelected)
        {
            var cands = _main.LyricCandidates();
            var todo = onlySelected
                ? (Selected == null ? new List<MainWindow.LyricLine>() : new List<MainWindow.LyricLine> { Selected })
                : _lines.Where(l => _main.LyricShotOn(l) == null).ToList();
            if (todo.Count == 0) { UiKit.Announce(_status, L("lyr_all_have_shots")); return; }
            _cts?.Cancel();
            _cts = new CancellationTokenSource();
            int at = _list.SelectedIndex;
            _aiAll.IsEnabled = false;
            UiKit.Announce(_status, LF("lyr_ai_start", todo.Count));
            try
            {
                var picks = await _main.AiChooseShotsAsync(todo, cands, new Progress<string>(s => UiKit.Announce(_status, s)), _cts.Token);
                if (picks.Count == 0) { UiKit.Announce(_status, L("lyr_ai_nothing")); return; }
                UndoPoint();
                foreach (var l in todo) if (picks.TryGetValue(l.Number, out int ci)) _main.PlaceLyricShot(l, cands[ci]);
                _main.AfterLyricChange();
                Refill(at);
                UiKit.Announce(_status, onlySelected && picks.Count == 1
                    ? LF("lyr_placed", todo[0].Number, todo[0].Text, ClipNames.Display(cands[picks.Values.First()].Name))
                    : LF("lyr_ai_done", picks.Count, todo.Count));
            }
            catch (OperationCanceledException) { }
            catch (Exception ex) { UiKit.Announce(_status, LF("lyr_ai_failed", ex.Message)); }
            finally { _aiAll.IsEnabled = true; }
        }
    }

    /// <summary>The list of clips to choose a shot from: "4. Street 2 — a man walks along a wet street at night".</summary>
    public class ShotPickerWindow : Window
    {
        public TimelineItem Chosen { get; private set; }

        public ShotPickerWindow(Window owner, string title, List<TimelineItem> candidates)
        {
            Owner = owner;
            Title = title;
            Width = 720; Height = 480;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            ShowInTaskbar = false;
            SetResourceReference(BackgroundProperty, "ControlBg");

            var root = new WControls.DockPanel { Margin = new Thickness(18) };
            var buttons = new WControls.WrapPanel();
            var ok = UiKit.Btn(UiKit.L("lyr_btn_use"));
            var cancel = UiKit.Btn(UiKit.L("ppc_btn_cancel"));
            ok.IsDefault = true; cancel.IsCancel = true;
            buttons.Children.Add(ok); buttons.Children.Add(cancel);
            WControls.DockPanel.SetDock(buttons, WControls.Dock.Bottom);
            root.Children.Add(buttons);

            var list = new WControls.ListBox();
            list.SetResourceReference(WControls.Control.BackgroundProperty, "PanelBg");
            list.SetResourceReference(WControls.Control.ForegroundProperty, "TextPrimary");
            var lbl = new WControls.Label { Content = UiKit.L("lyr_pick_list"), Target = list, Padding = new Thickness(0, 0, 0, 4) };
            lbl.SetResourceReference(WControls.Control.ForegroundProperty, "TextPrimary");
            System.Windows.Automation.AutomationProperties.SetName(list, UiKit.L("lyr_pick_list").Replace("_", ""));
            WControls.DockPanel.SetDock(lbl, WControls.Dock.Top);
            root.Children.Add(lbl);
            root.Children.Add(list);
            Content = root;

            for (int i = 0; i < candidates.Count; i++)
            {
                string words = MainWindow.ShotWords(candidates[i]);
                list.Items.Add(new WControls.ListBoxItem
                {
                    Tag = candidates[i],
                    Content = $"{i + 1}. {ClipNames.Display(candidates[i].Name)}" + (words.Length > 0 ? " — " + words : ""),
                });
            }

            void Take()
            {
                Chosen = (list.SelectedItem as WControls.ListBoxItem)?.Tag as TimelineItem;
                if (Chosen != null) DialogResult = true;
            }
            ok.Click += (_, _) => Take();
            list.MouseDoubleClick += (_, _) => Take();
            Loaded += (_, _) =>
            {
                if (list.Items.Count == 0) return;
                list.SelectedIndex = 0;
                list.UpdateLayout();
                (list.ItemContainerGenerator.ContainerFromIndex(0) as UIElement ?? list).Focus();
            };
        }
    }
}
