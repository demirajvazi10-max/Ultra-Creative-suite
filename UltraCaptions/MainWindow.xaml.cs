using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
using UltraCaptions.Models;
using UltraCaptions.ViewModels;

namespace UltraCaptions
{
    public partial class MainWindow : Window
    {
        private readonly MainViewModel _vm = new();
        private readonly DispatcherTimer _positionTimer;
        private bool _isDraggingSlider;

        public MainWindow()
        {
            InitializeComponent();
            DataContext = _vm;
            CaptionsListView.ItemsSource = _vm.Captions;

            _positionTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
            _positionTimer.Tick += PositionTimer_Tick;
            _positionTimer.Start();

            L.UpdateLanguageButton(LanguageButton);
            // Speech language: Serbian when the program is in Serbian, otherwise detect it.
            TranscribeLanguageBox.SelectedIndex = L.Serbian ? 1 : 0;
            TranscribeEngineBox.SelectedIndex = 0;   // local by default

            _vm.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(MainViewModel.StatusMessage))
                    SetStatus(_vm.StatusMessage);
            };
        }

        // ── Toolbar ──────────────────────────────────────────────────────

        // The theme picker comes from UltraAccessibleKit; its "Theme:" label used a text colour
        // that was almost invisible on the dark background. Give its labels the theme's main text colour.
        private void ThemePicker_Loaded(object sender, RoutedEventArgs e)
        {
            void Walk(DependencyObject o)
            {
                if (o is ComboBox) return;   // the list itself keeps the system colours
                if (o is TextBlock tb) tb.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimary");
                else if (o is Label lb) lb.SetResourceReference(Control.ForegroundProperty, "TextPrimary");
                for (int i = 0; i < VisualTreeHelper.GetChildrenCount(o); i++) Walk(VisualTreeHelper.GetChild(o, i));
            }
            if (sender is DependencyObject root) Walk(root);

            // Its list: dark text on the light Windows box, and show the theme that is in use.
            foreach (var cb in FindAll<ComboBox>(ThemePicker))
            {
                cb.Foreground = SystemColors.ControlTextBrush;
                if (cb.SelectedIndex < 0)
                    for (int i = 0; i < cb.Items.Count; i++)
                    {
                        string text = (cb.Items[i] as ContentControl)?.Content?.ToString() ?? cb.Items[i]?.ToString() ?? "";
                        if (text.Contains("Dark") || text.Contains("Tamna")) { cb.SelectedIndex = i; break; }   // the app starts in Dark
                    }
            }
        }

        private static System.Collections.Generic.IEnumerable<T> FindAll<T>(DependencyObject root) where T : DependencyObject
        {
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
            {
                var child = VisualTreeHelper.GetChild(root, i);
                if (child is T t) yield return t;
                foreach (var deeper in FindAll<T>(child)) yield return deeper;
            }
        }

        // The Text column takes all the width the Start and End columns leave, so lines are not cut off.
        private void CaptionsListView_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            double rest = CaptionsListView.ActualWidth - 90 - 90 - 32;   // two time columns + scroll bar
            if (rest > 150) TextColumn.Width = rest;
        }

        private void OpenMediaButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Filter = L.T("Media files (*.mp4;*.mkv;*.mov;*.mp3;*.wav;*.m4a)|*.mp4;*.mkv;*.mov;*.mp3;*.wav;*.m4a|All files (*.*)|*.*")
            };

            if (dialog.ShowDialog() == true)
            {
                _vm.MediaPath = dialog.FileName;
                Player.Source = new Uri(dialog.FileName);
                Player.Play();
                Player.Pause(); // load the media without starting playback
                SetStatus(L.F("Loaded: {0}", System.IO.Path.GetFileName(dialog.FileName)));
            }
        }

        private void TranscribeButton_Click(object sender, RoutedEventArgs e)
        {
            // Never silent: say why nothing starts.
            if (string.IsNullOrEmpty(_vm.MediaPath)) { SetStatus(L.T("Open a media file first (Open Media...).")); return; }
            if (_vm.IsBusy) { SetStatus(L.T("Transcription is already running.")); return; }
            _vm.TranscribeLanguage = (TranscribeLanguageBox.SelectedItem as ComboBoxItem)?.Tag as string ?? "auto";
            _vm.TranscribeEngine = (TranscribeEngineBox.SelectedItem as ComboBoxItem)?.Tag as string ?? "local";
            if (_vm.TranscribeEngine == "groq" && !UltraCaptions.Services.GroqTranscription.HasKey && !AskGroqKey()) return;
            if (_vm.TranscribeCommand.CanExecute(null))
                _vm.TranscribeCommand.Execute(null);
        }

        private void ImportSrtButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Filter = L.T("Subtitles and text (*.srt;*.txt)|*.srt;*.txt|SubRip subtitle (*.srt)|*.srt|Text file (*.txt)|*.txt")
            };
            if (dialog.ShowDialog() == true)
            {
                try { _vm.ImportFile(dialog.FileName); }
                catch (Exception ex) { SetStatus(L.F("Import failed: {0}", ex.Message)); }
            }
        }

        private void GroqKeyButton_Click(object sender, RoutedEventArgs e) => AskGroqKey();

        /// <summary>
        /// A small, fully keyboard-accessible window for the Groq key. Returns true when a key is saved.
        /// </summary>
        private bool AskGroqKey()
        {
            var win = new Window
            {
                Title = L.T("Groq key"), Owner = this, Width = 520, SizeToContent = SizeToContent.Height,
                WindowStartupLocation = WindowStartupLocation.CenterOwner, ResizeMode = ResizeMode.NoResize,
                Background = (Brush)FindResource("MainWindowBg")
            };
            var panel = new StackPanel { Margin = new Thickness(14) };
            var info = new TextBlock
            {
                TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 10),
                Text = L.T("Groq transcribes with the most accurate Whisper model in seconds. It is free: sign in at console.groq.com, open API Keys and create a key. Only the sound of the media is sent to Groq. The key is stored on this computer, encrypted for your Windows account.")
            };
            info.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimary");
            var label = new Label { Content = L.T("_Groq key:"), Padding = new Thickness(0, 0, 0, 4) };
            label.SetResourceReference(Control.ForegroundProperty, "TextPrimary");
            var box = new PasswordBox { Password = UltraCaptions.Services.GroqTranscription.LoadKey() ?? "", Padding = new Thickness(4) };
            label.Target = box;
            System.Windows.Automation.AutomationProperties.SetName(box, L.T("Groq key"));
            var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) };
            var ok = new Button { Content = L.T("Save"), IsDefault = true, Padding = new Thickness(12, 4, 12, 4), Margin = new Thickness(0, 0, 6, 0) };
            var cancel = new Button { Content = L.T("Cancel"), IsCancel = true, Padding = new Thickness(12, 4, 12, 4) };
            bool saved = false;
            ok.Click += (_, _) =>
            {
                UltraCaptions.Services.GroqTranscription.SaveKey(box.Password);
                saved = !string.IsNullOrWhiteSpace(box.Password);
                win.Close();
            };
            buttons.Children.Add(ok); buttons.Children.Add(cancel);
            panel.Children.Add(info); panel.Children.Add(label); panel.Children.Add(box); panel.Children.Add(buttons);
            win.Content = panel;
            win.Loaded += (_, _) => box.Focus();
            win.ShowDialog();
            if (saved) SetStatus(L.T("Groq key saved."));
            return saved;
        }

        /// <summary>
        /// Shows a status message and has the screen reader read it (status bar is a live region),
        /// so the results of long work such as transcription are heard without moving the focus.
        /// </summary>
        private void SetStatus(string message)
        {
            StatusText.Text = message;
            var peer = System.Windows.Automation.Peers.UIElementAutomationPeer.FromElement(StatusText)
                       ?? System.Windows.Automation.Peers.UIElementAutomationPeer.CreatePeerForElement(StatusText);
            peer?.RaiseAutomationEvent(System.Windows.Automation.Peers.AutomationEvents.LiveRegionChanged);
        }

        private void ExportSrtButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new SaveFileDialog { Filter = L.T("SubRip subtitle (*.srt)|*.srt"), FileName = "captions.srt" };
            if (dialog.ShowDialog() == true)
                _vm.ExportSrt(dialog.FileName);
        }

        private void NewLineButton_Click(object sender, RoutedEventArgs e) => AddNewLineAtCurrentPosition();

        private void DeleteLineButton_Click(object sender, RoutedEventArgs e)
        {
            if (_vm.DeleteCaptionCommand.CanExecute(null))
                _vm.DeleteCaptionCommand.Execute(null);
        }

        private void LanguageButton_Click(object sender, RoutedEventArgs e) => L.Toggle(LanguageButton);

        private void AboutButton_Click(object sender, RoutedEventArgs e)
        {
            var about = new AboutWindow { Owner = this };
            about.ShowDialog();
        }

        // ── Caption list / detail panel ─────────────────────────────────

        private void CaptionsListView_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            _vm.SelectedCaption = CaptionsListView.SelectedItem as CaptionEntry;
            RefreshDetailPanel();
        }

        private void RefreshDetailPanel()
        {
            var c = _vm.SelectedCaption;
            LineTextBox.Text = c?.Text ?? "";
            StartValueText.Text = c != null ? Format(c.Start) : "--:--.--";
            EndValueText.Text = c != null ? Format(c.End) : "--:--.--";
        }

        private void LineTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_vm.SelectedCaption != null)
                _vm.SelectedCaption.Text = LineTextBox.Text;
        }

        // ── Manual timing ────────────────────────────────────────────────

        private void MarkStartButton_Click(object sender, RoutedEventArgs e) => MarkStart();
        private void MarkEndButton_Click(object sender, RoutedEventArgs e) => MarkEnd();

        private void MarkStart()
        {
            var target = _vm.SelectedCaption ?? CreateAndSelectNewLine();
            target.Start = Player.Position;
            RefreshDetailPanel();
            SetStatus(L.F("Start marked at {0}.", Format(Player.Position)));
        }

        private void MarkEnd()
        {
            var target = _vm.SelectedCaption ?? CreateAndSelectNewLine();
            target.End = Player.Position;
            RefreshDetailPanel();
            SetStatus(L.F("End marked at {0}.", Format(Player.Position)));
        }

        private CaptionEntry CreateAndSelectNewLine()
        {
            _vm.AddNewCaption();
            CaptionsListView.SelectedItem = _vm.SelectedCaption;
            return _vm.SelectedCaption!;
        }

        private void AddNewLineAtCurrentPosition()
        {
            _vm.AddNewCaption(Player.Position, Player.Position);
            CaptionsListView.SelectedItem = _vm.SelectedCaption;
            RefreshDetailPanel();
        }

        // ── Playback ─────────────────────────────────────────────────────

        private void Player_MediaOpened(object sender, RoutedEventArgs e)
        {
            if (Player.NaturalDuration.HasTimeSpan)
                PositionSlider.Maximum = Player.NaturalDuration.TimeSpan.TotalSeconds;
        }

        private void PlayPauseButton_Click(object sender, RoutedEventArgs e) => TogglePlayPause();

        private void TogglePlayPause()
        {
            if (Player.Source == null) return;

            // MediaElement doesn't expose an "is playing" flag directly, so we
            // track it indirectly via the button toggle instead of querying it.
            if (_isPlaying)
            {
                Player.Pause();
                _isPlaying = false;
            }
            else
            {
                Player.Play();
                _isPlaying = true;
            }
        }

        private bool _isPlaying;

        private void PositionTimer_Tick(object? sender, EventArgs e)
        {
            if (Player.Source == null || _isDraggingSlider) return;

            if (Player.NaturalDuration.HasTimeSpan)
            {
                PositionSlider.Value = Player.Position.TotalSeconds;
                PositionText.Text = $"{Format(Player.Position)} / {Format(Player.NaturalDuration.TimeSpan)}";
            }
        }

        private void PositionSlider_PreviewMouseUp(object sender, MouseButtonEventArgs e)
        {
            Player.Position = TimeSpan.FromSeconds(PositionSlider.Value);
            _isDraggingSlider = false;
        }

        // ── Keyboard shortcuts ───────────────────────────────────────────
        // Space = play/pause, [ = mark start, ] = mark end, Ctrl+N = new line,
        // Delete = delete selected line. All disabled while typing in a text
        // box, so they never interfere with editing caption text.

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            bool typingInTextBox = Keyboard.FocusedElement is TextBox;

            if (typingInTextBox)
            {
                if (e.Key == Key.Escape)
                    Keyboard.ClearFocus();
                return;
            }

            switch (e.Key)
            {
                case Key.Space:
                    TogglePlayPause();
                    e.Handled = true;
                    break;
                case Key.OemOpenBrackets:
                    MarkStart();
                    e.Handled = true;
                    break;
                case Key.OemCloseBrackets:
                    MarkEnd();
                    e.Handled = true;
                    break;
                case Key.N when Keyboard.Modifiers == ModifierKeys.Control:
                    AddNewLineAtCurrentPosition();
                    e.Handled = true;
                    break;
                case Key.Delete when _vm.SelectedCaption != null && !(Keyboard.FocusedElement is TextBox):
                    if (_vm.DeleteCaptionCommand.CanExecute(null))
                        _vm.DeleteCaptionCommand.Execute(null);
                    e.Handled = true;
                    break;
            }
        }

        private static string Format(TimeSpan t) => t.ToString(@"mm\:ss\.ff");
    }
}
