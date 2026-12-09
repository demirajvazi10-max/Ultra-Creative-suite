using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json;

namespace UltraVideoEditor
{
    public enum TransitionApplyMode
    {
        SpecificCut,
        SelectedClips,
        AllCuts
    }

    /// <summary>
    /// v2.1 — metadata for one FFmpeg xfade transition in the transition library.
    /// </summary>
    public sealed class TransitionInfo
    {
        public string Name { get; set; } = "fade";
        public string CategoryKey { get; set; } = "trl_cat_fades";
        public string DisplayNameKey { get; set; } = "trl_name_fade";
        public string DescriptionKey { get; set; } = "trl_desc_fade";
        public bool RequiresFfmpeg7 { get; set; }
        public TransitionType? LegacyType { get; set; }

        public string DisplayName => LanguageManager.T(DisplayNameKey);
        public string CategoryName => LanguageManager.T(CategoryKey);
        public string Description => LanguageManager.T(DescriptionKey);
        public bool IsFavorite => TransitionLibrary.IsFavorite(Name);

        public override string ToString()
        {
            string fav = IsFavorite ? LanguageManager.T("trl_fav_badge") : "";
            return string.Format(LanguageManager.T("trl_item_fmt"), fav, DisplayName, CategoryName);
        }
    }

    /// <summary>
    /// v2.1 — full FFmpeg xfade transition library, runtime capability detection, categories,
    /// plain-language descriptions, favourites, duration parsing, and timeline application.
    /// </summary>
    public static class TransitionLibrary
    {
        public const string CategoryAll = "__all__";
        public const string CategoryFavorites = "__fav__";

        public static readonly string[] CategoryKeys =
        {
            "trl_cat_fades",
            "trl_cat_wipes",
            "trl_cat_slides",
            "trl_cat_cover",
            "trl_cat_shapes",
            "trl_cat_blurs",
            "trl_cat_zooms"
        };

        private static readonly List<TransitionInfo> _all = BuildCatalog();
        private static readonly object _probeLock = new object();
        private static HashSet<string> _probedSupported;
        private static readonly object _favLock = new object();
        private static HashSet<string> _favorites;

        public static IReadOnlyList<TransitionInfo> AllDefinitions => _all;

        private static string FavoritesPath => Path.Combine(AppPaths.DataDir, "transition_favorites.json");

        private static List<TransitionInfo> BuildCatalog()
        {
            TransitionInfo T(string name, string cat, bool ff7 = false, TransitionType? legacy = null) => new TransitionInfo
            {
                Name = name,
                CategoryKey = cat,
                DisplayNameKey = "trl_name_" + name,
                DescriptionKey = "trl_desc_" + name,
                RequiresFfmpeg7 = ff7,
                LegacyType = legacy
            };

            return new List<TransitionInfo>
            {
                // Fades and dissolves
                T("fade", "trl_cat_fades", false, TransitionType.Crossfade),
                T("fadeblack", "trl_cat_fades", false, TransitionType.Fade),
                T("fadewhite", "trl_cat_fades"),
                T("fadegrays", "trl_cat_fades"),
                T("dissolve", "trl_cat_fades"),
                T("fadefast", "trl_cat_fades", ff7: true),
                T("fadeslow", "trl_cat_fades", ff7: true),

                // Wipes
                T("wipeleft", "trl_cat_wipes", false, TransitionType.WipeLeft),
                T("wiperight", "trl_cat_wipes", false, TransitionType.WipeRight),
                T("wipeup", "trl_cat_wipes", false, TransitionType.WipeUp),
                T("wipedown", "trl_cat_wipes", false, TransitionType.WipeDown),
                T("wipetl", "trl_cat_wipes"),
                T("wipetr", "trl_cat_wipes"),
                T("wipebl", "trl_cat_wipes"),
                T("wipebr", "trl_cat_wipes"),
                T("hlwind", "trl_cat_wipes", ff7: true),
                T("hrwind", "trl_cat_wipes", ff7: true),
                T("vuwind", "trl_cat_wipes", ff7: true),
                T("vdwind", "trl_cat_wipes", ff7: true),

                // Slides
                T("slideleft", "trl_cat_slides", false, TransitionType.SlideLeft),
                T("slideright", "trl_cat_slides", false, TransitionType.SlideRight),
                T("slideup", "trl_cat_slides", false, TransitionType.SlideUp),
                T("slidedown", "trl_cat_slides", false, TransitionType.SlideDown),
                T("smoothleft", "trl_cat_slides"),
                T("smoothright", "trl_cat_slides"),
                T("smoothup", "trl_cat_slides"),
                T("smoothdown", "trl_cat_slides"),

                // Push, cover & reveal (FFmpeg 7+)
                T("coverleft", "trl_cat_cover", ff7: true),
                T("coverright", "trl_cat_cover", ff7: true),
                T("coverup", "trl_cat_cover", ff7: true),
                T("coverdown", "trl_cat_cover", ff7: true),
                T("revealleft", "trl_cat_cover", ff7: true),
                T("revealright", "trl_cat_cover", ff7: true),
                T("revealup", "trl_cat_cover", ff7: true),
                T("revealdown", "trl_cat_cover", ff7: true),

                // Shapes and slices
                T("circleopen", "trl_cat_shapes"),
                T("circleclose", "trl_cat_shapes", false, TransitionType.ZoomOut),
                T("circlecrop", "trl_cat_shapes"),
                T("rectcrop", "trl_cat_shapes"),
                T("vertopen", "trl_cat_shapes"),
                T("vertclose", "trl_cat_shapes"),
                T("horzopen", "trl_cat_shapes"),
                T("horzclose", "trl_cat_shapes"),
                T("diagtl", "trl_cat_shapes"),
                T("diagtr", "trl_cat_shapes"),
                T("diagbl", "trl_cat_shapes"),
                T("diagbr", "trl_cat_shapes"),
                T("radial", "trl_cat_shapes"),
                T("hlslice", "trl_cat_shapes"),
                T("hrslice", "trl_cat_shapes"),
                T("vuslice", "trl_cat_shapes"),
                T("vdslice", "trl_cat_shapes"),

                // Blurs, pixelation & distance
                T("hblur", "trl_cat_blurs"),
                T("pixelize", "trl_cat_blurs"),
                T("distance", "trl_cat_blurs"),

                // Zooms & squeezes
                T("zoomin", "trl_cat_zooms", false, TransitionType.ZoomIn),
                T("squeezeh", "trl_cat_zooms"),
                T("squeezev", "trl_cat_zooms")
            };
        }

        /// <summary>
        /// Probes the installed FFmpeg once (`ffmpeg -hide_banner -h filter=xfade`) and returns
        /// the set of transition names supported by both FFmpeg and RenderEngine.IsValidXfade.
        /// </summary>
        public static HashSet<string> GetSupportedXfadeNames()
        {
            lock (_probeLock)
            {
                if (_probedSupported != null) return new HashSet<string>(_probedSupported, StringComparer.Ordinal);
                HashSet<string> detected = null;
                if (AppPaths.FFmpegAvailable)
                {
                    try
                    {
                        var psi = new ProcessStartInfo
                        {
                            FileName = AppPaths.FFmpeg,
                            Arguments = "-hide_banner -h filter=xfade",
                            UseShellExecute = false,
                            RedirectStandardOutput = true,
                            RedirectStandardError = true,
                            CreateNoWindow = true
                        };
                        using var proc = Process.Start(psi);
                        if (proc != null)
                        {
                            string stdout = proc.StandardOutput.ReadToEnd();
                            string stderr = proc.StandardError.ReadToEnd();
                            proc.WaitForExit(4000);
                            var parsed = ParseSupportedXfades(stdout + "\n" + stderr);
                            if (parsed.Count > 0) detected = parsed;
                        }
                    }
                    catch (Exception ex)
                    {
                        AppLog.Error("Probing FFmpeg xfade transitions", ex);
                    }
                }

                // Fallback if FFmpeg was not found or gave no output: pre-FFmpeg-7 safe baseline
                if (detected == null || detected.Count == 0)
                {
                    detected = new HashSet<string>(
                        _all.Where(t => !t.RequiresFfmpeg7 && RenderEngine.IsValidXfade(t.Name)).Select(t => t.Name),
                        StringComparer.Ordinal);
                }
                else
                {
                    detected.IntersectWith(_all.Select(t => t.Name));
                    detected.RemoveWhere(n => !RenderEngine.IsValidXfade(n));
                }

                _probedSupported = detected;
                return new HashSet<string>(_probedSupported, StringComparer.Ordinal);
            }
        }

        /// <summary>Parses `ffmpeg -hide_banner -h filter=xfade` output into xfade transition names.</summary>
        public static HashSet<string> ParseSupportedXfades(string ffmpegHelpOutput)
        {
            var set = new HashSet<string>(StringComparer.Ordinal);
            if (string.IsNullOrWhiteSpace(ffmpegHelpOutput)) return set;

            bool inTransition = false;
            var rxOption = new Regex(@"^\s{4,}([a-z][a-z0-9]*)\s+(-?\d+)\s+", RegexOptions.Compiled);
            foreach (string rawLine in ffmpegHelpOutput.Replace("\r\n", "\n").Split('\n'))
            {
                string trimmed = rawLine.TrimStart();
                if (trimmed.StartsWith("transition", StringComparison.OrdinalIgnoreCase) && rawLine.Contains("<int>"))
                {
                    inTransition = true;
                    continue;
                }
                if (inTransition)
                {
                    var m = rxOption.Match(rawLine);
                    if (m.Success)
                    {
                        string name = m.Groups[1].Value;
                        if (name != "custom" && RenderEngine.IsValidXfade(name))
                            set.Add(name);
                        continue;
                    }
                    // End of `transition` enum list when another option starts at shallow indent
                    if (!string.IsNullOrWhiteSpace(rawLine) && !rawLine.StartsWith("     "))
                        inTransition = false;
                }
            }
            return set;
        }

        /// <summary>Filters the catalog to transitions supported by FFmpeg and RenderEngine.</summary>
        public static List<TransitionInfo> GetAvailable(ISet<string> supportedOverride = null)
        {
            var sup = supportedOverride ?? GetSupportedXfadeNames();
            return _all.Where(t => sup.Contains(t.Name) && RenderEngine.IsValidXfade(t.Name)).ToList();
        }

        public static List<TransitionInfo> Filter(
            string categoryKey,
            string searchText,
            ISet<string> supportedOverride = null,
            ISet<string> favoritesOverride = null)
        {
            var avail = GetAvailable(supportedOverride);
            var favs = favoritesOverride ?? GetFavoritesSet();

            IEnumerable<TransitionInfo> q = avail;
            if (categoryKey == CategoryFavorites)
                q = q.Where(t => favs.Contains(t.Name));
            else if (!string.IsNullOrEmpty(categoryKey) && categoryKey != CategoryAll)
                q = q.Where(t => t.CategoryKey == categoryKey);

            if (!string.IsNullOrWhiteSpace(searchText))
            {
                string needle = searchText.Trim();
                q = q.Where(t =>
                    t.Name.Contains(needle, StringComparison.OrdinalIgnoreCase) ||
                    t.DisplayName.Contains(needle, StringComparison.OrdinalIgnoreCase) ||
                    t.Description.Contains(needle, StringComparison.OrdinalIgnoreCase) ||
                    t.CategoryName.Contains(needle, StringComparison.OrdinalIgnoreCase));
            }
            return q.ToList();
        }

        public static TransitionInfo FindByName(string xfadeName) =>
            string.IsNullOrWhiteSpace(xfadeName)
                ? null
                : _all.FirstOrDefault(t => string.Equals(t.Name, xfadeName.Trim(), StringComparison.OrdinalIgnoreCase));

        // ── Favourites ─────────────────────────────────────────────────────────

        public static bool IsFavorite(string xfadeName)
        {
            if (string.IsNullOrWhiteSpace(xfadeName)) return false;
            return GetFavoritesSet().Contains(xfadeName);
        }

        public static bool ToggleFavorite(string xfadeName)
        {
            if (string.IsNullOrWhiteSpace(xfadeName)) return false;
            lock (_favLock)
            {
                var set = EnsureFavoritesLoaded();
                bool added;
                if (set.Contains(xfadeName)) { set.Remove(xfadeName); added = false; }
                else { set.Add(xfadeName); added = true; }
                SaveFavorites(set);
                return added;
            }
        }

        private static HashSet<string> GetFavoritesSet()
        {
            lock (_favLock) return new HashSet<string>(EnsureFavoritesLoaded(), StringComparer.OrdinalIgnoreCase);
        }

        private static HashSet<string> EnsureFavoritesLoaded()
        {
            if (_favorites != null) return _favorites;
            _favorites = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                if (File.Exists(FavoritesPath))
                {
                    var list = JsonConvert.DeserializeObject<List<string>>(File.ReadAllText(FavoritesPath));
                    if (list != null)
                        foreach (string s in list.Where(x => !string.IsNullOrWhiteSpace(x)))
                            _favorites.Add(s.Trim());
                }
            }
            catch (Exception ex)
            {
                AppLog.Error("Loading favourite transitions", ex);
            }
            return _favorites;
        }

        private static void SaveFavorites(HashSet<string> set)
        {
            try
            {
                File.WriteAllText(FavoritesPath, JsonConvert.SerializeObject(set.OrderBy(s => s).ToList(), Formatting.Indented));
            }
            catch (Exception ex)
            {
                AppLog.Error("Saving favourite transitions", ex);
            }
        }

        // ── Parsing & Timeline Application ─────────────────────────────────────

        public static bool TryParseDuration(string text, out double seconds)
        {
            seconds = 0;
            if (string.IsNullOrWhiteSpace(text)) return false;
            string norm = text.Trim().Replace(',', '.');
            if (!double.TryParse(norm, NumberStyles.Float, CultureInfo.InvariantCulture, out double v))
                return false;
            if (double.IsNaN(v) || double.IsInfinity(v) || v < 0.1 || v > 30.0)
                return false;
            seconds = Math.Round(v, 3);
            return true;
        }

        public static void ApplyToCut(TimelineItem outgoing, string xfadeName, double duration)
        {
            if (outgoing == null || string.IsNullOrWhiteSpace(xfadeName)) return;
            if (!RenderEngine.IsValidXfade(xfadeName)) return;
            outgoing.TransitionOut = xfadeName;
            outgoing.TransitionOutDuration = Math.Clamp(duration, 0.1, 30.0);
        }

        /// <summary>
        /// Applies the transition to cuts involving the selected clips (for each selected clip
        /// that has a preceding clip on the same track, updates that preceding clip's outgoing cut;
        /// if only the first clip on a track is selected and has a following clip, updates its outgoing cut).
        /// Returns the number of cuts updated.
        /// </summary>
        public static int ApplyToSelected(IList<TimelineItem> allClips, IList<TimelineItem> selectedClips, string xfadeName, double duration)
        {
            if (allClips == null || selectedClips == null || selectedClips.Count == 0) return 0;
            if (!RenderEngine.IsValidXfade(xfadeName)) return 0;

            var touched = new HashSet<TimelineItem>();
            foreach (var sel in selectedClips.Where(c => c != null && (c.IsVideo || c.IsImage)))
            {
                var trackClips = allClips.Where(c => c != null && c.TrackIndex == sel.TrackIndex && (c.IsVideo || c.IsImage))
                                         .OrderBy(c => c.Start)
                                         .ToList();
                int idx = trackClips.IndexOf(sel);
                if (idx > 0)
                {
                    var prev = trackClips[idx - 1];
                    if (touched.Add(prev)) ApplyToCut(prev, xfadeName, duration);
                }
                else if (idx == 0 && trackClips.Count > 1 && selectedClips.Count == 1)
                {
                    if (touched.Add(sel)) ApplyToCut(sel, xfadeName, duration);
                }
            }
            return touched.Count;
        }

        /// <summary>Applies the transition to every cut between adjacent picture clips on each video track.</summary>
        public static int ApplyToAllCuts(IList<TimelineItem> allClips, string xfadeName, double duration)
        {
            if (allClips == null || allClips.Count < 2) return 0;
            if (!RenderEngine.IsValidXfade(xfadeName)) return 0;

            int count = 0;
            foreach (var group in allClips.Where(c => c != null && (c.IsVideo || c.IsImage)).GroupBy(c => c.TrackIndex))
            {
                var ordered = group.OrderBy(c => c.Start).ToList();
                for (int i = 0; i < ordered.Count - 1; i++)
                {
                    ApplyToCut(ordered[i], xfadeName, duration);
                    count++;
                }
            }
            return count;
        }
    }
}
