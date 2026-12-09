using System.Windows;
using WInput = System.Windows.Input;

namespace UltraVideoEditor
{
    /// <summary>
    /// v2.1 — the main window's part for the 2.1 features: Settings, the saved language and
    /// theme, and one table of keyboard shortcuts that every 2.1 feature adds itself to.
    /// </summary>
    public partial class MainWindow
    {
        // ── keyboard: one table for all v2.1 shortcuts ───────────────────────
        private Dictionary<(WInput.Key, WInput.ModifierKeys), Action> _v21Keys;

        private Dictionary<(WInput.Key, WInput.ModifierKeys), Action> V21Keys
        {
            get
            {
                if (_v21Keys != null) return _v21Keys;
                var C = WInput.ModifierKeys.Control; var A = WInput.ModifierKeys.Alt; var S = WInput.ModifierKeys.Shift;
                _v21Keys = new Dictionary<(WInput.Key, WInput.ModifierKeys), Action>
                {
                    [(WInput.Key.OemComma, C)] = OpenSettings,
                    [(WInput.Key.K, C | A | S)] = EditKeyframeCurve,   // free-form keyframe curve
                    [(WInput.Key.C, C | A | S)] = OpenNodeGrading,      // node grading of the selected clip
                    [(WInput.Key.Enter, C | A)] = ToggleCompoundEditing,  // open / close a compound clip
                    [(WInput.Key.L, C | A | S)] = () => AddTransitionBetweenSpecific_Click(null, null),   // transition library
                };
                RegisterV21Keys(_v21Keys);
                return _v21Keys;
            }
        }

        /// <summary>Other 2.1 parts add their shortcuts here (see MainWindow.V21b.cs).</summary>
        partial void RegisterV21Keys(Dictionary<(WInput.Key, WInput.ModifierKeys), Action> keys);

        private bool IsV21Key(WInput.Key key, WInput.ModifierKeys mods) => V21Keys.ContainsKey((key, mods));

        private void HandleV21Key(WInput.Key key, WInput.ModifierKeys mods)
        {
            if (V21Keys.TryGetValue((key, mods), out var action))
            {
                try { action(); }
                catch (Exception ex)
                {
                    AppLog.Error("Shortcut " + mods + "+" + key, ex);
                    LogMessage(string.Format(L("generic_error"), ex.Message), true);
                }
            }
        }

        // ── Settings ──────────────────────────────────────────────────────────

        /// <summary>Language and position setting saved in Settings, before the window is translated.</summary>
        private void ApplySavedSettingsAtStart()
        {
            var s = UserSettings.Current;
            if (s.Language is "sr" or "en" or "de") _currentLanguage = s.Language;
        }

        private void OpenSettings()
        {
            var w = new SettingsWindow(this, _currentLanguage, _currentTheme, _positionAnnounceOn);
            if (w.ShowDialog() != true) return;

            if (!string.IsNullOrEmpty(w.NewTheme) && w.NewTheme != _currentTheme) { _currentTheme = w.NewTheme; ApplyTheme(); }
            if (w.NewPositionAnnounce is bool pos && pos != _positionAnnounceOn) SetPositionAnnounce(pos, speak: false);
            if (_autosaveTimer != null) _autosaveTimer.Interval = TimeSpan.FromMinutes(Math.Clamp(UserSettings.Current.AutosaveMinutes, 1, 30));
            if (!string.IsNullOrEmpty(w.NewLanguage)) { _currentLanguage = w.NewLanguage; ApplyLanguage(); }
            LogMessage(w.Summary ?? L("set_saved_nothing"), true);
            if (w.OpenExportOptions) ShowExportOptions_Click(null, null);
        }

        /// <summary>Remembers the interface language (menu View → Language and Settings).</summary>
        private void RememberLanguage()
        {
            UserSettings.Current.Language = _currentLanguage;
            UserSettings.Save();
        }

        /// <summary>v2.1: at start, a short spoken note when a newer version exists (no window, nothing downloaded).</summary>
        private async Task CheckUpdatesAtStartAsync()
        {
            if (!UserSettings.Current.CheckUpdatesAtStart) return;
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(8));   // after the start-up messages
                var current = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
                var update = await UpdateChecker.CheckForUpdateAsync(current);
                if (update == null) return;
                string v = $"v{update.Version.Major}.{update.Version.Minor}.{Math.Max(update.Version.Build, 0)}";
                LogMessage(LF("set_update_found", v), true);
            }
            catch (Exception ex) { AppLog.Info("Update check at start: " + ex.Message); }
        }

        // ── keyframe curves ───────────────────────────────────────────────────
        /// <summary>The free-form curve of the keyframe being made or edited ("x1 y1 x2 y2").</summary>
        private string _keyCurve = "";
        private bool _easingHooked;

        /// <summary>Choosing "Custom curve" in the keyframe list opens the curve editor.</summary>
        private void HookEasingList()
        {
            if (_easingHooked || cmbKeyEasing == null) return;
            _easingHooked = true;
            cmbKeyEasing.SelectionChanged += (s, e) =>
            {
                if (cmbKeyEasing.IsKeyboardFocusWithin || cmbKeyEasing.IsMouseOver)
                    if (ChosenEasing == "Custom" && string.IsNullOrEmpty(_keyCurve)) Dispatcher.BeginInvoke(new Action(EditKeyframeCurve));
            };
        }

        private void KeyframeCurve_Click(object sender, RoutedEventArgs e) => EditKeyframeCurve();
        private void NodeGrading_Click(object sender, RoutedEventArgs e) => OpenNodeGrading();

        private void EditKeyframeCurve()
        {
            var w = new CurveEditorWindow(this, _keyCurve);
            if (w.ShowDialog() != true) { LogMessage(L("bez_cancelled"), true); return; }
            _keyCurve = w.Curve;
            SelectEasing("Custom");
            if (currentEditingKeyframe != null) { currentEditingKeyframe.Easing = "Custom"; currentEditingKeyframe.Curve = _keyCurve; }
            LogMessage(LF("bez_set", BezierEasing.Describe(_keyCurve)), true);
        }

        // ── node grading ──────────────────────────────────────────────────────
        private void OpenNodeGrading()
        {
            var item = SelectedClip();
            if (item == null) { LogMessage(L("msg_select_a_clip_first"), true); return; }
            if (item.Type == "Audio" || item.IsAudio) { LogMessage(L("node_picture_only"), true); return; }
            if (RefuseLocked(item)) return;
            SaveState();
            var v = item.VideoEffect ??= new VideoEffectData();
            var w = new NodeGradeWindow(this, item, v.Nodes);
            if (w.ShowDialog() != true) { DiscardLastUndo(); LogMessage(L("node_cancelled"), true); return; }
            v.Nodes = w.Nodes.Count > 0 ? w.Nodes : null;
            UpdateTimelineDisplay();
            LogMessage(LF("node_saved", w.Nodes.Count, ClipNames.Display(item.Name)), true);
        }
    }
}
