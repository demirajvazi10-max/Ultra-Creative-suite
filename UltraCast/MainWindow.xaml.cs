using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using UltraCast.Services;
using UltraCast.ViewModels;

namespace UltraCast
{
    public partial class MainWindow : Window
    {
        private readonly MainViewModel _vm = new();
        private readonly GlobalHotkeyService _hotkeys = new();

        public MainWindow()
        {
            InitializeComponent();
            DataContext = _vm;

            L.UpdateLanguageButton(LanguageButton);
            L.Changed += UpdateOutputFolderText;
            UpdateOutputFolderText();   // the default folder is shown from the start

            _vm.PropertyChanged += (_, e) =>
            {
                switch (e.PropertyName)
                {
                    case nameof(MainViewModel.StatusMessage):
                        StatusText.Text = _vm.StatusMessage;
                        break;
                    case nameof(MainViewModel.OutputFolder):
                        UpdateOutputFolderText();
                        break;
                    case nameof(MainViewModel.IsPaused):
                        PauseButton.Content = _vm.IsPaused ? L.T("Resume") : L.T("Pause");
                        break;
                }
            };

            Loaded += (_, __) => _hotkeys.Register(this);
            _hotkeys.ToggleRequested += () => Dispatcher.Invoke(_vm.HandleToggleHotkey);
            _hotkeys.PauseToggleRequested += () => Dispatcher.Invoke(_vm.HandlePauseHotkey);

            // AppLogger can be written to from any thread (capture loops,
            // NAudio callbacks, the global exception handlers in App.xaml.cs) -
            // always hop to the UI thread before touching LogTextBox.
            AppLogger.LineLogged += line => Dispatcher.Invoke(() =>
            {
                LogTextBox.AppendText(line + Environment.NewLine);
                LogTextBox.ScrollToEnd();
            });
        }

        // The theme picker comes from UltraAccessibleKit: its "Theme:" label was almost invisible on the
        // dark background and its list showed nothing. Theme text colour for the label, dark text in the
        // (light) list, and show the theme in use.
        private void ThemePicker_Loaded(object sender, RoutedEventArgs e)
        {
            foreach (var tb in FindAll<TextBlock>(ThemePicker))
                if (FindParent<ComboBox>(tb) == null) tb.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimary");
            foreach (var lb in FindAll<Label>(ThemePicker))
                lb.SetResourceReference(Control.ForegroundProperty, "TextPrimary");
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

        private static T? FindParent<T>(DependencyObject o) where T : DependencyObject
        {
            for (var p = VisualTreeHelper.GetParent(o); p != null; p = VisualTreeHelper.GetParent(p))
                if (p is T t) return t;
            return null;
        }

        private void UpdateOutputFolderText() =>
            OutputFolderText.Text = string.IsNullOrWhiteSpace(_vm.OutputFolder)
                ? L.T("No output folder chosen")
                : L.F("Output: {0}", _vm.OutputFolder);

        private void ChooseFolderButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new Ookii.Dialogs.Wpf.VistaFolderBrowserDialog();
            if (dialog.ShowDialog(this) == true)
                _vm.OutputFolder = dialog.SelectedPath;
        }

        private void AudioOption_Changed(object sender, RoutedEventArgs e)
        {
            // IsChecked="True" in XAML fires this Checked event immediately
            // during InitializeComponent(), while later-declared named
            // elements (like MicrophoneCheckBox, which sits below
            // SystemAudioCheckBox in the XAML tree) haven't been connected
            // to their fields yet - so guard against that first, spurious
            // call instead of crashing on a null reference.
            if (SystemAudioCheckBox == null || MicrophoneCheckBox == null)
                return;

            _vm.CaptureSystemAudio = SystemAudioCheckBox.IsChecked == true;
            _vm.CaptureMicrophone = MicrophoneCheckBox.IsChecked == true;
        }

        private void StartButton_Click(object sender, RoutedEventArgs e)
        {
            if (_vm.StartCommand.CanExecute(null))
                _vm.StartCommand.Execute(null);
            else if (string.IsNullOrWhiteSpace(_vm.OutputFolder))
                StatusText.Text = L.T("Choose an output folder before starting.");
        }

        private void StopButton_Click(object sender, RoutedEventArgs e)
        {
            if (_vm.StopCommand.CanExecute(null))
                _vm.StopCommand.Execute(null);
        }

        private void PauseButton_Click(object sender, RoutedEventArgs e)
        {
            if (_vm.PauseCommand.CanExecute(null))
                _vm.PauseCommand.Execute(null);
        }

        private void LanguageButton_Click(object sender, RoutedEventArgs e) => L.Toggle(LanguageButton);

        private void AboutButton_Click(object sender, RoutedEventArgs e)
        {
            var about = new AboutWindow { Owner = this };
            about.ShowDialog();
        }

        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            // Unregister the global hotkeys HERE, while the window's handle
            // (HwndSource) is still fully alive - not in OnClosed. By the
            // time OnClosed fires, WPF has already begun tearing down the
            // HwndSource, and calling RemoveHook on it at that point throws
            // an InvalidOperationException (visible as a first-chance
            // exception in the debugger right at exit). Wrapped in a
            // try/catch as well, since this is teardown code where the
            // safest failure mode is "log it and keep closing", not crash
            // the app on the way out.
            try
            {
                _hotkeys.Dispose();
            }
            catch (Exception ex)
            {
                AppLogger.Log("MainWindow: hotkey cleanup during close - " + ex.Message);
            }

            base.OnClosing(e);
        }

        protected override void OnClosed(EventArgs e)
        {
            if (_vm.IsRecording && _vm.StopCommand.CanExecute(null))
                _vm.StopCommand.Execute(null);
            base.OnClosed(e);
        }
    }
}
