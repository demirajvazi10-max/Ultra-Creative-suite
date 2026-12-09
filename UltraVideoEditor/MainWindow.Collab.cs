using System.IO;
using System.Windows;
using Newtonsoft.Json;

namespace UltraVideoEditor
{
    /// <summary>
    /// v2.1 — File → Shared project. See <see cref="ProjectCollab"/>. Turning sharing on saves
    /// the project with the "shared" mark; from then on opening it takes the lock (or warns that
    /// someone else has it open and offers read-only), every save adds a version to the history,
    /// and every 20 seconds the editor looks whether somebody else saved a newer version, and says so.
    /// </summary>
    public partial class MainWindow
    {
        private bool _projectShared;
        private bool _collabReadOnly;
        private DateTime _collabKnownWrite;
        private DateTime _collabLastBeat;
        private DateTime _collabAnnouncedWrite;
        private System.Windows.Threading.DispatcherTimer _collabTimer;

        private string CollabUser(ProjectCollab.LockInfo l) => LF("collab_who_line", l.User, l.Machine, l.Since.ToLocalTime().ToString("t"));

        // ── Menu ─────────────────────────────────────────────────────────────

        private void ShareProject_Click(object sender, RoutedEventArgs e)
        {
            if (_projectShared)
            {
                _projectShared = false;
                StopCollab();
                if (!string.IsNullOrEmpty(_currentProjectPath)) WriteProjectFile(_currentProjectPath);
                UpdateShareMenu();
                LogMessage(L("collab_unshared"), true);
                return;
            }
            if (string.IsNullOrEmpty(_currentProjectPath) && !SaveAsInteractive()) return;
            _projectShared = true;
            _collabReadOnly = false;
            if (!WriteProjectFile(_currentProjectPath)) { _projectShared = false; return; }
            StartCollab();
            UpdateShareMenu();
            LogMessage(LF("collab_shared", Path.GetFileName(_currentProjectPath)), true);
        }

        private void UpdateShareMenu()
        {
            try { if (mnuShareProject != null) mnuShareProject.IsChecked = _projectShared; }
            catch (Exception ex) { AppLog.Info("Share menu: " + ex.Message); }
        }

        private void WhoHasProject_Click(object sender, RoutedEventArgs e)
        {
            if (!_projectShared || string.IsNullOrEmpty(_currentProjectPath)) { LogMessage(L("collab_not_shared"), true); return; }
            var l = ProjectCollab.ReadLock(_currentProjectPath);
            string last = LastVersionText();
            if (l == null || !ProjectCollab.IsActive(l)) LogMessage(L("collab_nobody") + " " + last, true);
            else if (ProjectCollab.IsMine(l)) LogMessage((_collabReadOnly ? L("collab_you_readonly") : L("collab_only_you")) + " " + last, true);
            else LogMessage(LF("collab_other_has", CollabUser(l)) + " " + last, true);
        }

        private string LastVersionText()
        {
            var v = ProjectCollab.ReadHistory(_currentProjectPath).LastOrDefault();
            return v == null ? "" : LF("collab_last_saved", v.User, v.Time.ToLocalTime().ToString("g"), v.Summary);
        }

        private void VersionHistory_Click(object sender, RoutedEventArgs e)
        {
            if (!_projectShared || string.IsNullOrEmpty(_currentProjectPath)) { LogMessage(L("collab_not_shared"), true); return; }
            var w = new VersionHistoryWindow(this, ProjectCollab.ReadHistory(_currentProjectPath));
            w.ShowDialog();
            if (w.Chosen == null) return;
            _ = OpenVersionAsync(ProjectCollab.VersionPath(_currentProjectPath, w.Chosen),
                                 LF("collab_restored", w.Chosen.User, w.Chosen.Time.ToLocalTime().ToString("g")));
        }

        private void ReloadLatest_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(_currentProjectPath) || !File.Exists(_currentProjectPath)) { LogMessage(L("collab_not_shared"), true); return; }
            _ = OpenVersionAsync(_currentProjectPath, null);
        }

        /// <summary>Loads a version (or the latest file) into the editor, keeping the project's place and lock.</summary>
        private async Task OpenVersionAsync(string file, string doneMessage)
        {
            if (!ConfirmSaveChanges("save_before_open")) return;
            string project = _currentProjectPath;
            bool restoring = !string.Equals(file, project, StringComparison.OrdinalIgnoreCase);
            _collabReloading = true;
            try { await LoadProjectFromFileAsync(file, project, recovered: restoring); }
            finally { _collabReloading = false; }
            _collabKnownWrite = SafeWriteTime(project);
            _collabAnnouncedWrite = _collabKnownWrite;
            if (doneMessage != null) LogMessage(doneMessage, true);
        }

        private bool _collabReloading;

        // ── Hooks called by open, save, new and close ────────────────────────

        /// <summary>Before a project is opened: warns when someone else has it open. False = do not open.</summary>
        private bool CollabBeforeOpen(string projectPath)
        {
            if (_collabReloading) return true;
            bool readOnly = false;
            var other = string.IsNullOrEmpty(projectPath) ? null : ProjectCollab.OtherHolder(projectPath);
            if (other != null)
            {
                var r = System.Windows.MessageBox.Show(LF("collab_open_busy", CollabUser(other)), "Ultra Video Editor",
                                                       MessageBoxButton.YesNoCancel, MessageBoxImage.Warning);
                if (r == MessageBoxResult.Cancel) return false;
                readOnly = r == MessageBoxResult.No;
            }
            ReleaseCollabLock();   // the project that was open until now
            _projectShared = false;
            _collabReadOnly = readOnly;
            return true;
        }

        /// <summary>After a project was opened: starts sharing when the project is marked shared.</summary>
        private void CollabAfterOpen(ProjectData data, string projectPath)
        {
            if (_collabReloading) return;
            _projectShared = data?.Shared == true && !string.IsNullOrEmpty(projectPath);
            UpdateShareMenu();
            if (!_projectShared) { _collabReadOnly = false; return; }
            StartCollab();
            LogMessage(_collabReadOnly ? L("collab_opened_readonly") : (L("collab_opened_shared") + " " + LastVersionText()), true);
        }

        /// <summary>Before writing a shared project: refuses in read-only mode, warns when someone saved in between.</summary>
        private bool CollabBeforeSave(string path, out string previousJson)
        {
            previousJson = null;
            if (!_projectShared) return true;
            bool same = string.Equals(path, _currentProjectPath, StringComparison.OrdinalIgnoreCase);
            if (same && _collabReadOnly) { LogMessage(L("collab_readonly_save"), true); return false; }
            try { if (File.Exists(path)) previousJson = File.ReadAllText(path); } catch { }
            if (same && _collabKnownWrite != default && SafeWriteTime(path) > _collabKnownWrite.AddSeconds(1))
            {
                var v = ProjectCollab.ReadHistory(path).LastOrDefault();
                string who = v != null && v.User != ProjectCollab.Me ? v.User : L("collab_someone");
                var r = System.Windows.MessageBox.Show(LF("collab_save_conflict", who), "Ultra Video Editor", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                if (r != MessageBoxResult.Yes) return false;
            }
            return true;
        }

        /// <summary>After a shared project was written: adds the version to the history and refreshes the lock.</summary>
        private void CollabAfterSave(string path, string previousJson, ProjectData data)
        {
            if (!_projectShared) return;
            ProjectCollab.AddVersion(path, ProjectCollab.Summarize(previousJson, data));
            ProjectCollab.TakeLock(path);
            _collabKnownWrite = SafeWriteTime(path);
            _collabAnnouncedWrite = _collabKnownWrite;
            _collabLastBeat = DateTime.UtcNow;
        }

        private void StartCollab()
        {
            if (string.IsNullOrEmpty(_currentProjectPath)) return;
            if (!_collabReadOnly) ProjectCollab.TakeLock(_currentProjectPath);
            _collabLastBeat = DateTime.UtcNow;
            _collabKnownWrite = SafeWriteTime(_currentProjectPath);
            _collabAnnouncedWrite = _collabKnownWrite;
            if (_collabTimer == null)
            {
                _collabTimer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(20) };
                _collabTimer.Tick += (_, _) => CollabTick();
            }
            _collabTimer.Start();
        }

        private void StopCollab()
        {
            _collabTimer?.Stop();
            ReleaseCollabLock();
        }

        private void ReleaseCollabLock()
        {
            _collabTimer?.Stop();
            if (!string.IsNullOrEmpty(_currentProjectPath) && !_collabReadOnly) ProjectCollab.ReleaseLock(_currentProjectPath);
        }

        /// <summary>Called by New project and on close.</summary>
        private void CollabClose()
        {
            StopCollab();
            _projectShared = false;
            _collabReadOnly = false;
            UpdateShareMenu();
        }

        private void CollabTick()
        {
            try
            {
                if (!_projectShared || string.IsNullOrEmpty(_currentProjectPath)) { _collabTimer?.Stop(); return; }
                if (!_collabReadOnly && DateTime.UtcNow - _collabLastBeat > TimeSpan.FromMinutes(2))
                {
                    ProjectCollab.TakeLock(_currentProjectPath);
                    _collabLastBeat = DateTime.UtcNow;
                }
                var w = SafeWriteTime(_currentProjectPath);
                if (w > _collabAnnouncedWrite.AddSeconds(1))
                {
                    _collabAnnouncedWrite = w;
                    var v = ProjectCollab.ReadHistory(_currentProjectPath).LastOrDefault();
                    LogMessage(v != null
                        ? LF("collab_new_version", v.User, v.Time.ToLocalTime().ToString("t"), v.Summary)
                        : L("collab_new_version_unknown"), true);
                    PlayBeep();
                }
            }
            catch (Exception ex) { AppLog.Info("Shared project check: " + ex.Message); }
        }

        private static DateTime SafeWriteTime(string path)
        {
            try { return File.Exists(path) ? File.GetLastWriteTimeUtc(path) : default; }
            catch { return default; }
        }
    }
}
