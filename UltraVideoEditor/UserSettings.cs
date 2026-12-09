using System.IO;
using Newtonsoft.Json;

namespace UltraVideoEditor
{
    /// <summary>
    /// v2.1 — the program's own settings, kept per user in %LOCALAPPDATA%\UltraVideoEditor\settings.json
    /// (Tools → Settings). Before, the theme and the position announcement were written next to
    /// the program, which fails in Program Files, and the interface language was not remembered
    /// at all. Empty values mean "the default" (for the AI models: what the installer chose).
    /// </summary>
    public class UserSettings
    {
        public string Language { get; set; } = "";
        public string Theme { get; set; } = "";
        /// <summary>Where new projects are saved and opened from.</summary>
        public string ProjectsFolder { get; set; } = "";
        /// <summary>Ollama text model (AI creator, Timeline AI); empty = the installer's choice.</summary>
        public string QueryModel { get; set; } = "";
        /// <summary>Ollama picture model (descriptions of shots); empty = the installer's choice.</summary>
        public string VisionModel { get; set; } = "";
        /// <summary>Minutes between automatic saves (1–30).</summary>
        public int AutosaveMinutes { get; set; } = 2;
        /// <summary>Spoken position while moving through a clip (was position_announce.cfg).</summary>
        public bool? PositionAnnounce { get; set; }
        /// <summary>Check for a new version when the program starts.</summary>
        public bool CheckUpdatesAtStart { get; set; } = true;
        /// <summary>4K clips get a small preview copy on their own, so the timeline plays smoothly.</summary>
        public bool AutoProxyLarge { get; set; } = true;
        /// <summary>v2.1 — exported MP4/MOV videos carry the project, so they can be opened again as a timeline.</summary>
        public bool EmbedProjectInVideo { get; set; } = true;
        /// <summary>v2.1 — feel the montage with a game controller: which layers and how strong.</summary>
        public bool HapticCuts { get; set; } = true;
        public bool HapticBeats { get; set; } = true;
        public bool HapticMarkers { get; set; } = true;
        public bool HapticLoudness { get; set; } = false;
        public int HapticStrength { get; set; } = 70;

        // ── storage ──────────────────────────────────────────────────────────
        private static readonly object _lock = new();
        private static UserSettings _current;
        private static string FilePath => Path.Combine(AppPaths.DataDir, "settings.json");

        /// <summary>The settings in use (read once, then kept in memory).</summary>
        public static UserSettings Current
        {
            get
            {
                lock (_lock)
                {
                    if (_current != null) return _current;
                    try
                    {
                        if (File.Exists(FilePath))
                            _current = JsonConvert.DeserializeObject<UserSettings>(File.ReadAllText(FilePath));
                    }
                    catch (Exception ex) { AppLog.Error("Reading settings.json", ex); }
                    _current ??= new UserSettings();
                    return _current;
                }
            }
        }

        /// <summary>Writes the settings (through a temporary file, so a crash never leaves half a file).</summary>
        public static bool Save()
        {
            lock (_lock)
            {
                try
                {
                    Directory.CreateDirectory(AppPaths.DataDir);
                    string tmp = FilePath + ".tmp";
                    File.WriteAllText(tmp, JsonConvert.SerializeObject(Current, Formatting.Indented));
                    if (File.Exists(FilePath)) File.Replace(tmp, FilePath, null);
                    else File.Move(tmp, FilePath);
                    return true;
                }
                catch (Exception ex)
                {
                    AppLog.Error("Saving settings.json", ex);
                    return false;
                }
            }
        }

        /// <summary>The folder for projects: the chosen one if it exists, otherwise Documents\Ultra Video Editor.</summary>
        public static string ProjectsDir
        {
            get
            {
                string f = Current.ProjectsFolder;
                if (!string.IsNullOrWhiteSpace(f) && Directory.Exists(f)) return f;
                string def = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Ultra Video Editor");
                try { Directory.CreateDirectory(def); } catch (Exception ex) { AppLog.Error("Creating the projects folder", ex); }
                return def;
            }
        }
    }
}
