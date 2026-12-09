using System.IO;
using System.Net.Http;
using System.Windows;
using Newtonsoft.Json.Linq;
using WControls = System.Windows.Controls;

namespace UltraVideoEditor
{
    /// <summary>
    /// v2.1 — Tools → Settings (Ctrl+comma): everything that used to be spread over menus and
    /// files in one window — language, theme, folder for projects, the AI models (Ollama),
    /// the keys for online services, automatic saving, update check, and a button to the
    /// export settings. Every field has its label as its screen-reader name; OK says what changed.
    /// </summary>
    public class SettingsWindow : Window
    {
        private static string L(string k) => UiKit.L(k);
        private static string LF(string k, params object[] a) => UiKit.LF(k, a);

        private readonly WControls.ComboBox _language, _theme, _autosave;
        private readonly WControls.TextBox _folder;
        private readonly WControls.ComboBox _queryModel, _visionModel;
        private readonly WControls.PasswordBox _gemini, _googleTts, _pixabay, _pexels, _coverr;
        private readonly WControls.CheckBox _updates, _position, _autoProxy, _embedProject;
        private readonly WControls.TextBlock _status;

        /// <summary>What the main window has to apply after OK (null = unchanged).</summary>
        public string NewLanguage { get; private set; }
        public string NewTheme { get; private set; }
        public bool? NewPositionAnnounce { get; private set; }
        public bool OpenExportOptions { get; private set; }

        public SettingsWindow(Window owner, string currentLanguage, string currentTheme, bool positionAnnounce)
        {
            Owner = owner;
            Title = L("set_title");
            Width = 640;
            SizeToContent = SizeToContent.Height;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            ShowInTaskbar = false;
            SetResourceReference(BackgroundProperty, "ControlBg");
            var s = UserSettings.Current;

            var panel = new WControls.StackPanel { Margin = new Thickness(18) };
            panel.Children.Add(UiKit.Text(L("set_intro")));

            // ── Look and language ──
            panel.Children.Add(Heading(L("set_h_general")));
            _language = UiKit.Combo(("Srpski", "sr"), ("English", "en"), ("Deutsch", "de"));
            UiKit.Select(_language, currentLanguage ?? "en");
            panel.Children.Add(UiKit.Labelled(L("set_lbl_language"), _language));
            _theme = UiKit.Combo((L("set_theme_dark"), "dark"), (L("set_theme_light"), "light"), (L("set_theme_contrast"), "contrast"));
            UiKit.Select(_theme, string.IsNullOrEmpty(currentTheme) ? "dark" : currentTheme);
            panel.Children.Add(UiKit.Labelled(L("set_lbl_theme"), _theme));

            // ── Projects ──
            panel.Children.Add(Heading(L("set_h_projects")));
            _folder = new WControls.TextBox { Text = UserSettings.ProjectsDir, MinWidth = 440, HorizontalAlignment = System.Windows.HorizontalAlignment.Left };
            panel.Children.Add(UiKit.Labelled(L("set_lbl_folder"), _folder));
            var browse = UiKit.Btn(L("set_btn_browse"));
            browse.Click += (_, _) => BrowseFolder();
            panel.Children.Add(browse);
            _autosave = UiKit.Combo((L("set_auto_1"), 1), (L("set_auto_2"), 2), (L("set_auto_5"), 5), (L("set_auto_10"), 10));
            UiKit.Select(_autosave, s.AutosaveMinutes is 1 or 2 or 5 or 10 ? s.AutosaveMinutes : 2);
            panel.Children.Add(UiKit.Labelled(L("set_lbl_autosave"), _autosave));
            _position = UiKit.Check(L("set_chk_position"), positionAnnounce);
            panel.Children.Add(_position);
            _updates = UiKit.Check(L("set_chk_updates"), s.CheckUpdatesAtStart);
            panel.Children.Add(_updates);
            _autoProxy = UiKit.Check(L("set_chk_autoproxy"), s.AutoProxyLarge);
            panel.Children.Add(_autoProxy);
            _embedProject = UiKit.Check(L("set_chk_embed_project"), s.EmbedProjectInVideo);   // v2.1
            panel.Children.Add(_embedProject);

            // ── AI models ──
            panel.Children.Add(Heading(L("set_h_ai")));
            panel.Children.Add(UiKit.Text(L("set_ai_intro"), 4));
            _queryModel = ModelCombo(s.QueryModel);
            panel.Children.Add(UiKit.Labelled(L("set_lbl_query_model"), _queryModel));
            _visionModel = ModelCombo(s.VisionModel);
            panel.Children.Add(UiKit.Labelled(L("set_lbl_vision_model"), _visionModel));

            // ── Keys ──
            panel.Children.Add(Heading(L("set_h_keys")));
            panel.Children.Add(UiKit.Text(L("set_keys_intro"), 4));
            _gemini = KeyBox(panel, "Gemini", KeyStore.Load(GeminiClient.KeyName));
            _googleTts = KeyBox(panel, "Google Text-to-Speech", KeyStore.Load(NeuralTts.GoogleKeyName));
            _pixabay = KeyBox(panel, "Pixabay", MediaProviderSettings.LoadKey("Pixabay"));
            _pexels = KeyBox(panel, "Pexels", MediaProviderSettings.LoadKey("Pexels"));
            _coverr = KeyBox(panel, "Coverr", MediaProviderSettings.LoadKey("Coverr"));

            // ── Export ──
            panel.Children.Add(Heading(L("set_h_export")));
            var export = UiKit.Btn(L("set_btn_export"));
            export.Click += (_, _) => { if (Save()) { OpenExportOptions = true; DialogResult = true; Close(); } };
            panel.Children.Add(export);

            _status = UiKit.Status();
            panel.Children.Add(_status);

            var buttons = new WControls.StackPanel { Orientation = WControls.Orientation.Horizontal, Margin = new Thickness(0, 14, 0, 0) };
            var ok = UiKit.Btn(L("set_btn_ok"));
            ok.IsDefault = true;
            ok.Click += (_, _) => { if (Save()) { DialogResult = true; Close(); } };
            var cancel = UiKit.Btn(L("set_btn_cancel"));
            cancel.IsCancel = true;
            buttons.Children.Add(ok);
            buttons.Children.Add(cancel);
            panel.Children.Add(buttons);

            Content = new WControls.ScrollViewer { Content = panel, VerticalScrollBarVisibility = WControls.ScrollBarVisibility.Auto, MaxHeight = 860 };
            Loaded += async (_, _) => { _language.Focus(); await FillInstalledModelsAsync(); };
        }

        private static WControls.TextBlock Heading(string text)
        {
            var t = UiKit.Text(text, 16);
            t.FontWeight = FontWeights.Bold;
            t.FontSize = 15;
            System.Windows.Automation.AutomationProperties.SetHeadingLevel(t, System.Windows.Automation.AutomationHeadingLevel.Level2);
            return t;
        }

        private static WControls.ComboBox ModelCombo(string current)
        {
            var c = new WControls.ComboBox { IsEditable = true, MinWidth = 320, HorizontalAlignment = System.Windows.HorizontalAlignment.Left };
            c.Items.Add(new WControls.ComboBoxItem { Content = L("set_model_default"), Tag = "" });
            if (!string.IsNullOrWhiteSpace(current)) c.Text = current;
            else c.SelectedIndex = 0;
            return c;
        }

        /// <summary>A key field: empty means "keep the saved key"; the label says whether one is saved.</summary>
        private static WControls.PasswordBox KeyBox(WControls.Panel panel, string service, string saved)
        {
            var box = new WControls.PasswordBox { MinWidth = 440, HorizontalAlignment = System.Windows.HorizontalAlignment.Left };
            var sp = new WControls.StackPanel { Margin = new Thickness(0, 8, 0, 0) };
            string label = LF(string.IsNullOrEmpty(saved) ? "set_key_none" : "set_key_saved", service);
            var lbl = new WControls.Label { Content = label, Target = box, Padding = new Thickness(0, 0, 0, 3) };
            lbl.SetResourceReference(WControls.Control.ForegroundProperty, "TextPrimary");
            System.Windows.Automation.AutomationProperties.SetName(box, label);
            sp.Children.Add(lbl);
            sp.Children.Add(box);
            panel.Children.Add(sp);
            return box;
        }

        private void BrowseFolder()
        {
            var dlg = new Microsoft.Win32.OpenFolderDialog { Title = L("set_lbl_folder"), InitialDirectory = _folder.Text };
            if (dlg.ShowDialog(this) == true)
            {
                _folder.Text = dlg.FolderName;
                UiKit.Announce(_status, LF("set_folder_chosen", dlg.FolderName));
            }
        }

        /// <summary>Fills the model lists with what Ollama has installed (quietly does nothing when Ollama is off).</summary>
        private async Task FillInstalledModelsAsync()
        {
            try
            {
                using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(4) };
                string json = await http.GetStringAsync("http://localhost:11434/api/tags");
                var names = (JObject.Parse(json)["models"] as JArray ?? new JArray())
                    .Select(m => m?["name"]?.Value<string>()).Where(n => !string.IsNullOrEmpty(n)).OrderBy(n => n).ToList();
                foreach (var combo in new[] { _queryModel, _visionModel })
                {
                    string keep = combo.Text;
                    foreach (var n in names) combo.Items.Add(new WControls.ComboBoxItem { Content = n, Tag = n });
                    combo.Text = keep;
                }
                if (names.Count > 0) UiKit.Announce(_status, LF("set_models_found", names.Count));
            }
            catch (Exception ex) { AppLog.Info("Settings: Ollama models not listed (" + ex.Message + ")"); }
        }

        private static string ModelValue(WControls.ComboBox c)
        {
            if (c.SelectedItem is WControls.ComboBoxItem it && it.Tag is string tag) return tag;
            string t = (c.Text ?? "").Trim();
            return t == L("set_model_default") ? "" : t;
        }

        private bool Save()
        {
            var s = UserSettings.Current;
            string folder = (_folder.Text ?? "").Trim();
            if (folder.Length > 0 && !Directory.Exists(folder))
            {
                try { Directory.CreateDirectory(folder); }
                catch (Exception ex)
                {
                    AppLog.Error("Creating the projects folder", ex);
                    UiKit.Announce(_status, LF("set_folder_bad", folder));
                    _folder.Focus();
                    return false;
                }
            }

            var changed = new List<string>();
            string lang = UiKit.Tag(_language) as string ?? "en";
            string theme = UiKit.Tag(_theme) as string ?? "dark";
            if (lang != LanguageManager.CurrentLanguage) { NewLanguage = lang; changed.Add(L("set_lbl_language")); }
            NewTheme = theme;
            if (!string.Equals(s.ProjectsFolder ?? "", folder, StringComparison.OrdinalIgnoreCase)) changed.Add(L("set_lbl_folder"));
            s.Language = lang;
            s.Theme = theme;
            s.ProjectsFolder = folder;
            int auto = UiKit.Tag(_autosave) is int m ? m : 2;
            if (auto != s.AutosaveMinutes) changed.Add(L("set_lbl_autosave"));
            s.AutosaveMinutes = auto;
            s.CheckUpdatesAtStart = _updates.IsChecked == true;
            s.AutoProxyLarge = _autoProxy.IsChecked == true;
            s.EmbedProjectInVideo = _embedProject.IsChecked == true;
            NewPositionAnnounce = _position.IsChecked == true;
            s.PositionAnnounce = NewPositionAnnounce;

            string q = ModelValue(_queryModel), v = ModelValue(_visionModel);
            if (q != (s.QueryModel ?? "") || v != (s.VisionModel ?? "")) changed.Add(L("set_h_ai"));
            s.QueryModel = q;
            s.VisionModel = v;

            if (_gemini.Password.Trim().Length > 0) { KeyStore.Save(GeminiClient.KeyName, _gemini.Password); changed.Add("Gemini"); }
            if (_googleTts.Password.Trim().Length > 0) { KeyStore.Save(NeuralTts.GoogleKeyName, _googleTts.Password); changed.Add("Google Text-to-Speech"); }
            if (_pixabay.Password.Trim().Length > 0) { MediaProviderSettings.SaveKey("Pixabay", _pixabay.Password.Trim()); changed.Add("Pixabay"); }
            if (_pexels.Password.Trim().Length > 0) { MediaProviderSettings.SaveKey("Pexels", _pexels.Password.Trim()); changed.Add("Pexels"); }
            if (_coverr.Password.Trim().Length > 0) { MediaProviderSettings.SaveKey("Coverr", _coverr.Password.Trim()); changed.Add("Coverr"); }

            if (!UserSettings.Save()) { UiKit.Announce(_status, L("set_save_failed")); return false; }
            OllamaClient.ResetConfigCache();
            FrameDescriber.ResetModel();
            Summary = changed.Count == 0 ? L("set_saved_nothing") : LF("set_saved", string.Join(", ", changed));
            return true;
        }

        /// <summary>What was changed, for the main window to say.</summary>
        public string Summary { get; private set; }
    }
}
