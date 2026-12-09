using System.IO;
using Newtonsoft.Json;

namespace UltraVideoEditor
{
    /// <summary>
    /// v2.1 — shared projects. A project put in a folder that several people reach (OneDrive,
    /// Dropbox, Google Drive, a network share) and marked "shared" gets:
    ///   • a lock file next to it ("name.ultra.lock") that says who has it open, on which
    ///     computer and since when — refreshed every two minutes, so a lock left behind by a
    ///     crash counts as stale after ten;
    ///   • a history: every save also goes to "name_history" with who saved it, when, and a short
    ///     summary of what changed (clips added, removed, changed; subtitles; markers) —
    ///     any earlier version can be opened again; the last 50 are kept.
    /// No server and no account: only files, so it works with whatever sharing people already use.
    /// </summary>
    public static class ProjectCollab
    {
        public sealed class LockInfo
        {
            public string User { get; set; }
            public string Machine { get; set; }
            public int ProcessId { get; set; }
            public DateTime Since { get; set; }
            public DateTime Beat { get; set; }
        }

        public sealed class Version
        {
            public string File { get; set; }
            public string User { get; set; }
            public string Machine { get; set; }
            public DateTime Time { get; set; }
            public string Summary { get; set; }
        }

        public const int KeepVersions = 50;
        public static readonly TimeSpan StaleAfter = TimeSpan.FromMinutes(10);

        public static string Me => Environment.UserName;
        public static string LockPath(string project) => project + ".lock";
        public static string HistoryDir(string project) =>
            Path.Combine(Path.GetDirectoryName(project) ?? "", Path.GetFileNameWithoutExtension(project) + "_history");
        private static string HistoryIndex(string project) => Path.Combine(HistoryDir(project), "history.json");

        // ── Lock ─────────────────────────────────────────────────────────────

        public static LockInfo ReadLock(string project)
        {
            try
            {
                string p = LockPath(project);
                return File.Exists(p) ? JsonConvert.DeserializeObject<LockInfo>(File.ReadAllText(p)) : null;
            }
            catch (Exception ex) { AppLog.Info("Shared project: reading the lock: " + ex.Message); return null; }
        }

        public static bool IsMine(LockInfo l) =>
            l != null && string.Equals(l.Machine, Environment.MachineName, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(l.User, Me, StringComparison.OrdinalIgnoreCase) && l.ProcessId == Environment.ProcessId;

        public static bool IsActive(LockInfo l) => l != null && DateTime.UtcNow - l.Beat < StaleAfter;

        /// <summary>Somebody else (another person, computer or window) has the project open right now.</summary>
        public static LockInfo OtherHolder(string project)
        {
            var l = ReadLock(project);
            return IsActive(l) && !IsMine(l) ? l : null;
        }

        public static void TakeLock(string project, DateTime? since = null)
        {
            try
            {
                var old = ReadLock(project);
                var l = new LockInfo
                {
                    User = Me, Machine = Environment.MachineName, ProcessId = Environment.ProcessId,
                    Since = IsMine(old) ? old.Since : since ?? DateTime.UtcNow, Beat = DateTime.UtcNow,
                };
                File.WriteAllText(LockPath(project), JsonConvert.SerializeObject(l, Formatting.Indented));
            }
            catch (Exception ex) { AppLog.Info("Shared project: writing the lock: " + ex.Message); }
        }

        public static void ReleaseLock(string project)
        {
            try { if (IsMine(ReadLock(project))) File.Delete(LockPath(project)); }
            catch (Exception ex) { AppLog.Info("Shared project: removing the lock: " + ex.Message); }
        }

        // ── History ──────────────────────────────────────────────────────────

        public static List<Version> ReadHistory(string project)
        {
            try
            {
                string p = HistoryIndex(project);
                return File.Exists(p) ? JsonConvert.DeserializeObject<List<Version>>(File.ReadAllText(p)) ?? new() : new();
            }
            catch (Exception ex) { AppLog.Info("Shared project: reading the history: " + ex.Message); return new(); }
        }

        /// <summary>Copies the just-saved project into the history with who, when and what changed.</summary>
        public static void AddVersion(string project, string summary)
        {
            try
            {
                string dir = HistoryDir(project);
                Directory.CreateDirectory(dir);
                var now = DateTime.UtcNow;
                string safeUser = string.Concat(Me.Where(c => char.IsLetterOrDigit(c) || c is '-' or '_'));
                string name = $"{now.ToLocalTime():yyyyMMdd-HHmmss} {safeUser}{Path.GetExtension(project)}";
                File.Copy(project, Path.Combine(dir, name), true);
                var list = ReadHistory(project);
                list.Add(new Version { File = name, User = Me, Machine = Environment.MachineName, Time = now, Summary = summary });
                while (list.Count > KeepVersions)
                {
                    try { File.Delete(Path.Combine(dir, list[0].File)); } catch { }
                    list.RemoveAt(0);
                }
                string tmp = HistoryIndex(project) + ".tmp";
                File.WriteAllText(tmp, JsonConvert.SerializeObject(list, Formatting.Indented));
                File.Move(tmp, HistoryIndex(project), true);
            }
            catch (Exception ex) { AppLog.Error("Shared project: saving the version", ex); }
        }

        public static string VersionPath(string project, Version v) => Path.Combine(HistoryDir(project), v.File);

        // ── What changed ─────────────────────────────────────────────────────

        /// <summary>A short summary of the difference between two saved projects (JSON text of each).</summary>
        public static string Summarize(string oldJson, ProjectData now)
        {
            ProjectData before = null;
            try { if (!string.IsNullOrEmpty(oldJson)) before = JsonConvert.DeserializeObject<ProjectData>(oldJson); } catch { }
            if (before == null) return UiKit.LF("collab_sum_first", now.TimelineItems?.Count ?? 0);

            var oldItems = before.TimelineItems ?? new();
            var newItems = now.TimelineItems ?? new();
            string Key(TimelineItem i) => (i.Path ?? "") + "|" + (i.Name ?? "");
            var oldLeft = oldItems.GroupBy(Key).ToDictionary(g => g.Key, g => g.ToList());
            var added = new List<string>();
            int changed = 0;
            foreach (var it in newItems)
            {
                if (oldLeft.TryGetValue(Key(it), out var same) && same.Count > 0)
                {
                    var o = same[0]; same.RemoveAt(0);
                    if (JsonConvert.SerializeObject(o) != JsonConvert.SerializeObject(it)) changed++;
                }
                else added.Add(ClipNames.Display(it.Name));
            }
            var removed = oldLeft.Values.SelectMany(v => v).Select(i => ClipNames.Display(i.Name)).ToList();

            var parts = new List<string>();
            if (added.Count > 0) parts.Add(UiKit.LF("collab_sum_added", added.Count, Names(added)));
            if (removed.Count > 0) parts.Add(UiKit.LF("collab_sum_removed", removed.Count, Names(removed)));
            if (changed > 0) parts.Add(UiKit.LF("collab_sum_changed", changed));
            int so = before.Subtitles?.Count ?? 0, sn = now.Subtitles?.Count ?? 0;
            if (so != sn) parts.Add(UiKit.LF("collab_sum_subs", so, sn));
            else if (JsonConvert.SerializeObject(before.Subtitles) != JsonConvert.SerializeObject(now.Subtitles)) parts.Add(UiKit.L("collab_sum_subs_edited"));
            int mo = before.Markers?.Count ?? 0, mn = now.Markers?.Count ?? 0;
            if (mo != mn) parts.Add(UiKit.LF("collab_sum_markers", mo, mn));
            if (JsonConvert.SerializeObject(before.Tracks) != JsonConvert.SerializeObject(now.Tracks)) parts.Add(UiKit.L("collab_sum_mixer"));
            return parts.Count == 0 ? UiKit.L("collab_sum_none") : string.Join("; ", parts);
        }

        private static string Names(List<string> names) =>
            string.Join(", ", names.Take(3)) + (names.Count > 3 ? " …" : "");
    }
}
