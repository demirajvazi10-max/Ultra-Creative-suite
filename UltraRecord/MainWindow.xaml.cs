using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using UltraRecord.ViewModels;

namespace UltraRecord
{
    public partial class MainWindow : Window
    {
        private readonly MainViewModel _vm = new();

        public MainWindow()
        {
            InitializeComponent();
            DataContext = _vm;
            TracksListBox.ItemsSource = _vm.Tracks;

            L.UpdateLanguageButton(LanguageButton);
            UpdateOutputFolderText();   // the default folder is shown from the start
            L.Changed += () =>
            {
                UpdateOutputFolderText();
                // Track rows: default names ("Track 1" / "Traka 1") and status words follow the language;
                // a name the user typed is left alone.
                foreach (var t in _vm.Tracks)
                {
                    var m = System.Text.RegularExpressions.Regex.Match(t.Name ?? "", @"^(Track|Traka)\s+(\d+)$");
                    if (m.Success) t.Name = L.F("Track {0}", m.Groups[2].Value);
                    t.StatusText = L.Retranslate(t.StatusText);
                }
                TracksListBox.Items.Refresh();   // re-creates the track rows ...
                // ... whose texts come from the template, so translate them once they exist
                Dispatcher.BeginInvoke(new Action(() => L.Apply(TracksListBox)),
                                       System.Windows.Threading.DispatcherPriority.Loaded);
            };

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
                }
            };
        }

        private void UpdateOutputFolderText() =>
            OutputFolderText.Text = string.IsNullOrWhiteSpace(_vm.OutputFolder)
                ? L.T("No output folder chosen")
                : L.F("Output: {0}", _vm.OutputFolder);

        private void AddTrackButton_Click(object sender, RoutedEventArgs e)
        {
            if (_vm.AddTrackCommand.CanExecute(null))
                _vm.AddTrackCommand.Execute(null);
        }

        private void RemoveTrackButton_Click(object sender, RoutedEventArgs e)
        {
            if (_vm.RemoveTrackCommand.CanExecute(null))
                _vm.RemoveTrackCommand.Execute(null);
        }

        private void ChooseFolderButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new Ookii.Dialogs.Wpf.VistaFolderBrowserDialog();
            if (dialog.ShowDialog(this) == true)
                _vm.OutputFolder = dialog.SelectedPath;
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

        private void TracksListBox_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            _vm.SelectedTrack = TracksListBox.SelectedItem as Models.RecordingTrack;
        }

        private void LanguageButton_Click(object sender, RoutedEventArgs e) => L.Toggle(LanguageButton);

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

        private void AboutButton_Click(object sender, RoutedEventArgs e)
        {
            var about = new AboutWindow { Owner = this };
            about.ShowDialog();
        }

        protected override void OnClosed(EventArgs e)
        {
            if (_vm.IsRecording && _vm.StopCommand.CanExecute(null))
                _vm.StopCommand.Execute(null);
            base.OnClosed(e);
        }
    }
}
