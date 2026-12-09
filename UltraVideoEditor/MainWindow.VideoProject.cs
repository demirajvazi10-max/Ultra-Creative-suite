using System.IO;
using System.Windows;
using Newtonsoft.Json;

namespace UltraVideoEditor
{
    /// <summary>v2.1 — the project inside the exported video, and opening a video again as a project. See <see cref="ProjectInVideo"/>.</summary>
    public partial class MainWindow
    {
        /// <summary>Called after a successful export of the whole timeline.</summary>
        private void EmbedProjectAfterExport(string videoPath)
        {
            if (!UserSettings.Current.EmbedProjectInVideo || !ProjectInVideo.Supports(videoPath) || InsideCompound) return;
            try
            {
                // a copy, so the open project (and its "unsaved" state) is not touched
                var data = new ProjectData
                {
                    TimelineItems = JsonConvert.DeserializeObject<List<TimelineItem>>(JsonConvert.SerializeObject(timelineItems)),
                    Subtitles = subtitles,
                    Markers = markers,
                    Transitions = transitions,
                    Tracks = TrackMixer.Current,
                    TrackLayout = TrackSet.Save(),
                    Multicams = _multicams,
                    CurrentTrackFilter = currentTrackFilter,
                    ZoomLevel = zoomLevel,
                    ProjectVersion = "5.1",
                };
                string videoDir = Path.GetDirectoryName(Path.GetFullPath(videoPath)) ?? "";
                foreach (var item in data.TimelineItems)
                {
                    if (string.IsNullOrEmpty(item.Path)) continue;
                    try
                    {
                        string rel = Path.GetRelativePath(videoDir, item.Path);
                        item.RelativePath = Path.IsPathRooted(rel) ? "" : rel;   // relative to the video
                    }
                    catch { item.RelativePath = ""; }
                }
                var env = new ProjectInVideo.Envelope
                {
                    ExportedUtc = DateTime.UtcNow,
                    ProjectPath = _currentProjectPath,
                    ProjectName = string.IsNullOrEmpty(_currentProjectPath) ? Path.GetFileNameWithoutExtension(videoPath) : Path.GetFileNameWithoutExtension(_currentProjectPath),
                    Project = data,
                };
                if (ProjectInVideo.Embed(videoPath, env)) LogMessage(L("piv_embedded"), true);
            }
            catch (Exception ex) { AppLog.Error("Embedding the project in the video", ex); }
        }

        private async void OpenProjectFromVideo_Click(object sender, RoutedEventArgs e)
        {
            var d = new Microsoft.Win32.OpenFileDialog
            {
                Filter = L("piv_filter") + "|*.mp4;*.m4v;*.mov",
                InitialDirectory = Directory.Exists(Path.GetDirectoryName(_lastRenderPath ?? "") ?? "")
                    ? Path.GetDirectoryName(_lastRenderPath) : Environment.GetFolderPath(Environment.SpecialFolder.MyVideos),
            };
            if (d.ShowDialog() != true) return;
            await OpenProjectFromVideoAsync(d.FileName);
        }

        /// <summary>Opens the project a video carries. Returns false when the video carries none.</summary>
        private async Task<bool> OpenProjectFromVideoAsync(string videoPath, bool confirm = true)
        {
            var env = ProjectInVideo.Read(videoPath);
            if (env?.Project == null) { LogMessage(LF("piv_none", Path.GetFileName(videoPath)), true); return false; }
            if (confirm && !ConfirmSaveChanges("save_before_open")) return true;

            CollabClose();
            string tmp = Path.Combine(Path.GetTempPath(), $"uve_from_video_{Guid.NewGuid():N}.ultra");
            try
            {
                File.WriteAllText(tmp, JsonConvert.SerializeObject(env.Project));
                await LoadProjectFromFileAsync(tmp, null, recovered: true);
            }
            finally { try { File.Delete(tmp); } catch { } }

            // media: first next to the video (paths were stored relative to it), then the usual search
            string videoDir = Path.GetDirectoryName(Path.GetFullPath(videoPath)) ?? "";
            FindMovedMedia(videoDir);

            string when = env.ExportedUtc.ToLocalTime().ToString("g");
            bool originalThere = !string.IsNullOrEmpty(env.ProjectPath) && File.Exists(env.ProjectPath);
            LogMessage(LF("piv_opened", env.ProjectName ?? Path.GetFileName(videoPath), when, timelineItems.Count) + " " +
                       (originalThere ? LF("piv_original_exists", env.ProjectPath) : L("piv_save_hint")), true);
            return true;
        }
    }
}
