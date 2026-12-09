using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;

namespace UltraVideoEditor
{
    /// <summary>
    /// v2.1 — File → Export → Check before publishing (Ctrl+Alt+Shift+F).
    /// Goes through the project the way a careful reviewer would before the video goes online:
    ///   • subtitles and titles — too fast to read, too short on screen, too long lines,
    ///     subtitles on top of each other, and titles whose colour is too close to the picture
    ///     behind them (measured on the frame, WCAG contrast);
    ///   • fast flashes that can trigger seizures in people with photosensitive epilepsy
    ///     (more than three flashes in one second, measured on the clips' brightness, the
    ///     WCAG 2.3.1 rule) and very fast runs of cuts;
    ///   • loudness of the whole mix compared with what YouTube and most platforms play
    ///     (−14 LUFS integrated, true peak under −1 dBTP);
    ///   • where the clips and sounds come from and what their licence asks of you.
    /// Nothing is changed — the result is a list of findings, each with the place on the timeline.
    /// </summary>
    public static class PrePublishCheck
    {
        public enum Level { Problem, Warning, Info, Ok }

        public sealed class Finding
        {
            public Level Level;
            public string Area;          // "ppc_area_*" key
            public string Text;
            public double? Time;         // place on the timeline, if any
            public TimelineItem Item;    // the clip, if any
        }

        private static string L(string k) => UiKit.L(k);
        private static string LF(string k, params object[] a) => UiKit.LF(k, a);
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static async Task<List<Finding>> RunAsync(IList<TimelineItem> items, IList<SubtitleItem> subtitles,
                                                         IProgress<string> progress, CancellationToken ct)
        {
            var list = new List<Finding>();
            items = items.Where(i => i != null && !TrackSet.IsHidden(i.TrackIndex)).ToList();

            progress?.Report(L("ppc_step_text"));
            CheckSubtitles(subtitles, list);
            await CheckTitlesAsync(items, list, ct);

            progress?.Report(L("ppc_step_flash"));
            await CheckFlashesAsync(items, list, progress, ct);
            CheckFastCuts(items, list);

            progress?.Report(L("ppc_step_loud"));
            await CheckLoudnessAsync(items, list, ct);

            progress?.Report(L("ppc_step_licence"));
            CheckLicences(items, list);

            return list.OrderBy(f => f.Level).ThenBy(f => f.Time ?? double.MaxValue).ToList();
        }

        private static string T(double t) => TimeSpan.FromSeconds(Math.Max(0, t)).ToString(@"mm\:ss\.f");
        private static string Clip(TimelineItem i) => ClipNames.Display(i.Name);

        // ── Subtitles and titles ────────────────────────────────────────────────

        /// <summary>Reading speed: 17 characters a second is comfortable, over 20 is too fast for most viewers.</summary>
        private static void CheckSubtitles(IList<SubtitleItem> subs, List<Finding> list)
        {
            if (subs == null || subs.Count == 0) return;
            var ordered = subs.Where(s => !string.IsNullOrWhiteSpace(s.Text)).OrderBy(s => s.Start).ToList();
            int problems = 0;
            for (int i = 0; i < ordered.Count; i++)
            {
                var s = ordered[i];
                double dur = s.End - s.Start;
                string text = s.Text.Replace("\r", "").Trim();
                int chars = text.Replace("\n", " ").Length;
                string shortText = text.Length > 40 ? text.Substring(0, 40) + "…" : text;
                if (dur < 1.0)
                {
                    list.Add(new Finding { Level = Level.Warning, Area = "ppc_area_text", Time = s.Start, Text = LF("ppc_sub_short", T(s.Start), shortText, dur.ToString("0.0", Inv)) });
                    problems++;
                }
                double cps = dur > 0 ? chars / dur : 99;
                if (cps > 20)
                {
                    list.Add(new Finding { Level = Level.Problem, Area = "ppc_area_text", Time = s.Start, Text = LF("ppc_sub_fast", T(s.Start), shortText, Math.Round(cps)) });
                    problems++;
                }
                else if (cps > 17)
                {
                    list.Add(new Finding { Level = Level.Warning, Area = "ppc_area_text", Time = s.Start, Text = LF("ppc_sub_fastish", T(s.Start), shortText, Math.Round(cps)) });
                    problems++;
                }
                int longest = text.Split('\n').Max(l => l.Trim().Length);
                if (longest > 42)
                {
                    list.Add(new Finding { Level = Level.Warning, Area = "ppc_area_text", Time = s.Start, Text = LF("ppc_sub_long", T(s.Start), shortText, longest) });
                    problems++;
                }
                if (text.Split('\n').Length > 2)
                    list.Add(new Finding { Level = Level.Warning, Area = "ppc_area_text", Time = s.Start, Text = LF("ppc_sub_lines", T(s.Start), shortText) });
                if (i + 1 < ordered.Count && ordered[i + 1].Start < s.End - 0.05)
                    list.Add(new Finding { Level = Level.Warning, Area = "ppc_area_text", Time = ordered[i + 1].Start, Text = LF("ppc_sub_overlap", T(ordered[i + 1].Start)) });
            }
            if (problems == 0)
                list.Add(new Finding { Level = Level.Ok, Area = "ppc_area_text", Text = LF("ppc_sub_ok", ordered.Count) });
        }

        /// <summary>Titles on clips: reading time and contrast against the picture behind the text.</summary>
        private static async Task CheckTitlesAsync(IList<TimelineItem> items, List<Finding> list, CancellationToken ct)
        {
            foreach (var it in items.OrderBy(i => i.Start))
            {
                ct.ThrowIfCancellationRequested();
                var to = it.TextOverlay;
                if (to == null || !to.Enabled || string.IsNullOrWhiteSpace(to.Text)) continue;
                double shown = to.Length > 0 ? to.Length : Math.Max(0, it.Duration - to.StartIn);
                int chars = (to.Text + " " + to.Subtitle).Trim().Length;
                double at = it.Start + to.StartIn;
                if (shown > 0 && chars / shown > 17)
                    list.Add(new Finding { Level = Level.Warning, Area = "ppc_area_text", Time = at, Item = it, Text = LF("ppc_title_fast", T(at), to.Text, shown.ToString("0.0", Inv)) });
                if (to.Box) continue;   // a dark band behind the text always reads

                double? bg = await BackgroundLuminanceAsync(it, to.StartIn + Math.Min(0.5, shown / 2), to.Position, ct);
                if (bg == null) continue;
                double fg = RelLum(to.Color);
                double ratio = (Math.Max(fg, bg.Value) + 0.05) / (Math.Min(fg, bg.Value) + 0.05);
                if (ratio < 3)
                    list.Add(new Finding { Level = Level.Problem, Area = "ppc_area_text", Time = at, Item = it, Text = LF("ppc_title_contrast", T(at), to.Text, ratio.ToString("0.0", Inv)) });
                else if (ratio < 4.5)
                    list.Add(new Finding { Level = Level.Warning, Area = "ppc_area_text", Time = at, Item = it, Text = LF("ppc_title_contrast_low", T(at), to.Text, ratio.ToString("0.0", Inv)) });
            }
        }

        /// <summary>WCAG relative luminance of a #RRGGBB colour (white when it cannot be read).</summary>
        private static double RelLum(string hex)
        {
            try
            {
                var c = (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(string.IsNullOrWhiteSpace(hex) ? "#FFFFFF" : hex);
                return 0.2126 * Lin(c.R) + 0.7152 * Lin(c.G) + 0.0722 * Lin(c.B);
            }
            catch { return 1.0; }
        }

        private static double Lin(byte v)
        {
            double s = v / 255.0;
            return s <= 0.04045 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
        }

        /// <summary>Average WCAG luminance of the band where the title sits (top, middle or bottom third).</summary>
        private static async Task<double?> BackgroundLuminanceAsync(TimelineItem it, double inClip, string position, CancellationToken ct)
        {
            if (string.IsNullOrEmpty(it.Path) || !File.Exists(it.Path) || it.IsAudio) return null;
            const int W = 32, H = 18;
            bool image = IsImage(it.Path);
            string seek = image ? "" : $"-ss {(it.SourceOffset + inClip).ToString("0.###", Inv)} ";
            byte[] raw = await RunFfmpegBytesAsync($"-v error {seek}-i \"{it.Path}\" -frames:v 1 -vf scale={W}:{H} -f rawvideo -pix_fmt rgb24 -", ct, 20);
            if (raw == null || raw.Length < W * H * 3) return null;
            string p = (position ?? "").ToLowerInvariant();
            int y0, y1;
            if (p.Contains("gor") || p.Contains("top") || p.Contains("oben")) { y0 = 0; y1 = H / 3; }
            else if (p.Contains("dol") || p.Contains("bottom") || p.Contains("unten")) { y0 = H * 2 / 3; y1 = H; }
            else { y0 = H / 3; y1 = H * 2 / 3; }
            double sum = 0; int n = 0;
            for (int y = y0; y < y1; y++)
                for (int x = 0; x < W; x++)
                {
                    int o = (y * W + x) * 3;
                    sum += 0.2126 * Lin(raw[o]) + 0.7152 * Lin(raw[o + 1]) + 0.0722 * Lin(raw[o + 2]);
                    n++;
                }
            return n > 0 ? sum / n : null;
        }

        // ── Flashes (photosensitive epilepsy) ───────────────────────────────────

        /// <summary>
        /// WCAG 2.3.1: a flash is a pair of opposite changes in relative luminance of 10 % or more
        /// where the darker state is under 0.80; more than three flashes in any one second fail.
        /// Each video clip's used part is decoded small (32×18, 25 frames a second) and measured.
        /// </summary>
        private static async Task CheckFlashesAsync(IList<TimelineItem> items, List<Finding> list, IProgress<string> progress, CancellationToken ct)
        {
            var videos = items.Where(i => !i.IsAudio && !string.IsNullOrEmpty(i.Path) && File.Exists(i.Path) && !IsImage(i.Path))
                              .OrderBy(i => i.Start).ToList();
            int found = 0, n = 0;
            foreach (var it in videos)
            {
                ct.ThrowIfCancellationRequested();
                n++;
                progress?.Report(LF("ppc_step_flash_n", n, videos.Count));
                const int W = 32, H = 18, Fps = 25;
                double len = Math.Min(Math.Max(0.1, it.Duration), 1800);
                byte[] raw = await RunFfmpegBytesAsync(
                    $"-v error -ss {it.SourceOffset.ToString("0.###", Inv)} -t {len.ToString("0.###", Inv)} -i \"{it.Path}\" -an -sn " +
                    $"-vf fps={Fps},scale={W}:{H},format=gray -f rawvideo -", ct, 600);
                if (raw == null) continue;
                int frames = raw.Length / (W * H);
                if (frames < 3) continue;
                var lum = new double[frames];
                for (int f = 0; f < frames; f++)
                {
                    double s = 0;
                    for (int p = 0; p < W * H; p++) s += Lin(raw[f * W * H + p]);
                    lum[f] = s / (W * H);
                }
                // transitions: a move of ≥ 0.1 away from the last extreme, in the opposite direction
                var trans = new List<int>();
                double ext = lum[0]; int dir = 0;
                for (int f = 1; f < frames; f++)
                {
                    double v = lum[f];
                    if ((dir > 0 && v > ext) || (dir < 0 && v < ext)) { ext = v; continue; }   // still going the same way
                    if (Math.Abs(v - ext) >= 0.1 && Math.Min(v, ext) < 0.8)
                    {
                        dir = v > ext ? 1 : -1;
                        trans.Add(f);
                        ext = v;
                    }
                }
                // more than three flashes (six transitions) inside one second
                int worst = 0, worstAt = -1;
                for (int a = 0, b = 0; b < trans.Count; b++)
                {
                    while (trans[b] - trans[a] >= Fps) a++;
                    int count = b - a + 1;
                    if (count > worst) { worst = count; worstAt = trans[a]; }
                }
                double flashes = worst / 2.0;
                if (worst >= 7)
                {
                    double at = it.Start + worstAt / (double)Fps;
                    list.Add(new Finding { Level = Level.Problem, Area = "ppc_area_flash", Time = at, Item = it, Text = LF("ppc_flash", T(at), Clip(it), Math.Floor(flashes)) });
                    found++;
                }
                else if (worst >= 5)
                {
                    double at = it.Start + worstAt / (double)Fps;
                    list.Add(new Finding { Level = Level.Warning, Area = "ppc_area_flash", Time = at, Item = it, Text = LF("ppc_flash_near", T(at), Clip(it)) });
                    found++;
                }
            }
            if (found == 0 && videos.Count > 0)
                list.Add(new Finding { Level = Level.Ok, Area = "ppc_area_flash", Text = LF("ppc_flash_ok", videos.Count) });
        }

        /// <summary>Four or more picture clips in a row shorter than a third of a second flicker like a strobe.</summary>
        private static void CheckFastCuts(IList<TimelineItem> items, List<Finding> list)
        {
            var pics = items.Where(i => !i.IsAudio && !TrackSet.IsAudio(i.TrackIndex)).OrderBy(i => i.Start).ToList();
            int run = 0; double runStart = 0;
            for (int i = 0; i <= pics.Count; i++)
            {
                bool shortClip = i < pics.Count && pics[i].Duration < 0.34;
                if (shortClip) { if (run == 0) runStart = pics[i].Start; run++; continue; }
                if (run >= 4)
                    list.Add(new Finding { Level = Level.Warning, Area = "ppc_area_flash", Time = runStart, Text = LF("ppc_fast_cuts", T(runStart), run) });
                run = 0;
            }
        }

        // ── Loudness ─────────────────────────────────────────────────────────────

        private static async Task CheckLoudnessAsync(IList<TimelineItem> items, List<Finding> list, CancellationToken ct)
        {
            var (mix, count) = await TimelineMixPreview.BuildAsync(items, ct);
            if (mix == null || count == 0)
            {
                list.Add(new Finding { Level = Level.Info, Area = "ppc_area_loud", Text = L("ppc_loud_none") });
                return;
            }
            string err = await RunFfmpegTextAsync($"-hide_banner -nostats -i \"{mix}\" -af ebur128=peak=true -f null -", ct, 600);
            if (err == null) { list.Add(new Finding { Level = Level.Info, Area = "ppc_area_loud", Text = L("ppc_loud_failed") }); return; }
            int sum = err.LastIndexOf("Summary:", StringComparison.Ordinal);
            string tail = sum >= 0 ? err.Substring(sum) : err;
            var mi = Regex.Match(tail, @"I:\s*(-?[\d.]+|-inf)\s*LUFS");
            var mp = Regex.Match(tail, @"Peak:\s*(-?[\d.]+|-inf)\s*dBFS");
            if (!mi.Success || mi.Groups[1].Value == "-inf") { list.Add(new Finding { Level = Level.Info, Area = "ppc_area_loud", Text = L("ppc_loud_silent") }); return; }
            double lufs = double.Parse(mi.Groups[1].Value, Inv);
            double? peak = mp.Success && mp.Groups[1].Value != "-inf" ? double.Parse(mp.Groups[1].Value, Inv) : null;
            string ls = lufs.ToString("0.0", Inv);
            if (lufs > -12.5)
                list.Add(new Finding { Level = Level.Warning, Area = "ppc_area_loud", Text = LF("ppc_loud_high", ls) });
            else if (lufs < -18)
                list.Add(new Finding { Level = Level.Warning, Area = "ppc_area_loud", Text = LF("ppc_loud_low", ls) });
            else
                list.Add(new Finding { Level = Level.Ok, Area = "ppc_area_loud", Text = LF("ppc_loud_ok", ls) });
            if (peak is double pk && pk > -1.0)
                list.Add(new Finding { Level = Level.Warning, Area = "ppc_area_loud", Text = LF("ppc_peak_high", pk.ToString("0.0", Inv)) });
        }

        // ── Licences ─────────────────────────────────────────────────────────────

        private static void CheckLicences(IList<TimelineItem> items, List<Finding> list)
        {
            string yt = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), "UltraVideoEditor_Downloads");
            string adobe = AppPaths.DownloadedSoundsDir;
            string bundled = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets");
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int own = 0, stock = 0, ai = 0, adobeCount = 0, bundledCount = 0;
            foreach (var it in items.OrderBy(i => i.Start))
            {
                foreach (string p in new[] { it.Path, it.AmbientSoundPath })
                {
                    if (string.IsNullOrWhiteSpace(p) || !seen.Add(p)) continue;
                    string name = Path.GetFileName(p);
                    if (Under(p, yt) || Regex.IsMatch(name, @"\[[A-Za-z0-9_-]{11}\]"))
                        list.Add(new Finding { Level = Level.Problem, Area = "ppc_area_licence", Time = it.Start, Item = it, Text = LF("ppc_lic_youtube", name) });
                    else if (name.StartsWith("Pixabay_", StringComparison.OrdinalIgnoreCase) || name.StartsWith("VE_", StringComparison.Ordinal) ||
                             name.StartsWith("AI_px_", StringComparison.Ordinal) || Regex.IsMatch(name, @"^AI_[0-9a-f]{8}\.(mp4|webm|mov)$"))
                        stock++;
                    else if (name.StartsWith("Pol_", StringComparison.Ordinal) || Regex.IsMatch(name, @"^AI_[0-9a-f]{8}\.(jpg|png)$"))
                        ai++;
                    else if (!string.IsNullOrEmpty(adobe) && Under(p, adobe)) adobeCount++;
                    else if (Under(p, bundled)) bundledCount++;
                    else own++;
                }
            }
            if (stock > 0) list.Add(new Finding { Level = Level.Info, Area = "ppc_area_licence", Text = LF("ppc_lic_stock", stock) });
            if (ai > 0) list.Add(new Finding { Level = Level.Info, Area = "ppc_area_licence", Text = LF("ppc_lic_ai", ai) });
            if (adobeCount > 0) list.Add(new Finding { Level = Level.Info, Area = "ppc_area_licence", Text = LF("ppc_lic_adobe", adobeCount) });
            if (bundledCount > 0) list.Add(new Finding { Level = Level.Info, Area = "ppc_area_licence", Text = LF("ppc_lic_bundled", bundledCount) });
            if (own > 0) list.Add(new Finding { Level = Level.Ok, Area = "ppc_area_licence", Text = LF("ppc_lic_own", own) });
        }

        private static bool Under(string path, string dir)
        {
            try
            {
                string full = Path.GetFullPath(path), d = Path.GetFullPath(dir).TrimEnd('\\', '/') + Path.DirectorySeparatorChar;
                return full.StartsWith(d, StringComparison.OrdinalIgnoreCase);
            }
            catch { return false; }
        }

        private static bool IsImage(string path) =>
            Path.GetExtension(path).ToLowerInvariant() is ".jpg" or ".jpeg" or ".png" or ".bmp" or ".gif" or ".webp" or ".tif" or ".tiff";

        // ── FFmpeg ──────────────────────────────────────────────────────────────

        private static async Task<byte[]> RunFfmpegBytesAsync(string args, CancellationToken ct, int timeoutSec)
        {
            try
            {
                var psi = new ProcessStartInfo(AppPaths.FFmpeg, args)
                { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
                using var p = Process.Start(psi);
                if (p == null) return null;
                _ = p.StandardError.ReadToEndAsync();
                using var ms = new MemoryStream();
                using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                cts.CancelAfter(TimeSpan.FromSeconds(timeoutSec));
                try { await p.StandardOutput.BaseStream.CopyToAsync(ms, cts.Token); await p.WaitForExitAsync(cts.Token); }
                catch (OperationCanceledException) { try { p.Kill(true); } catch { } ct.ThrowIfCancellationRequested(); return null; }
                return ms.ToArray();
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex) { AppLog.Error("Pre-publish check (ffmpeg)", ex); return null; }
        }

        private static async Task<string> RunFfmpegTextAsync(string args, CancellationToken ct, int timeoutSec)
        {
            try
            {
                var psi = new ProcessStartInfo(AppPaths.FFmpeg, args)
                { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
                using var p = Process.Start(psi);
                if (p == null) return null;
                _ = p.StandardOutput.ReadToEndAsync();
                using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                cts.CancelAfter(TimeSpan.FromSeconds(timeoutSec));
                var errTask = p.StandardError.ReadToEndAsync(cts.Token);
                try { await p.WaitForExitAsync(cts.Token); return await errTask; }
                catch (OperationCanceledException) { try { p.Kill(true); } catch { } ct.ThrowIfCancellationRequested(); return null; }
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex) { AppLog.Error("Pre-publish check (ffmpeg)", ex); return null; }
        }
    }
}
