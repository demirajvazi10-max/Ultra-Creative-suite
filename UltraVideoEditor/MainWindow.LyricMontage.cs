using System.Windows;
using Newtonsoft.Json.Linq;

namespace UltraVideoEditor
{
    /// <summary>
    /// v2.1 — montage by lyric line. The song's lyrics (the subtitles, or the lines synced in the
    /// Lyrics tab) become the places of the montage: every line gets its own shot, chosen from the
    /// clips on the timeline by hand, by voice ("na stih idem kroz grad stavi kadar ulice") or by
    /// the local AI, which reads each line and each clip's description and picks the shot that fits
    /// the words. The shots go on a track of their own above the picture ("Lyric shots"), from the
    /// start of their line to the start of the next one, silent (the song is the sound), so nothing
    /// under them is changed and a shot is removed again with one key.
    /// </summary>
    public partial class MainWindow
    {
        /// <summary>One lyric line with its time.</summary>
        internal sealed class LyricLine
        {
            public int Number;
            public string Text;
            public double Start, End;   // End = where the next line starts (or the line's own end)
        }

        internal List<LyricLine> LyricLines()
        {
            var raw = subtitles.Count > 0
                ? subtitles.Where(s => !string.IsNullOrWhiteSpace(s.Text)).Select(s => (s.Text, s.Start, s.End))
                : syncedSubtitles.Where(s => !string.IsNullOrWhiteSpace(s.Text)).Select(s => (s.Text, s.Start, s.End));
            var list = raw.OrderBy(x => x.Start).ToList();
            var lines = new List<LyricLine>();
            for (int i = 0; i < list.Count; i++)
            {
                double end = i + 1 < list.Count ? Math.Max(list[i].Start + 0.3, list[i + 1].Start) : Math.Max(list[i].End, list[i].Start + 0.5);
                lines.Add(new LyricLine { Number = i + 1, Text = list[i].Text.Replace("\r", " ").Replace("\n", " ").Trim(), Start = list[i].Start, End = end });
            }
            return lines;
        }

        /// <summary>The clips a shot can come from: every picture clip on the timeline (not the lyric shots themselves), once.</summary>
        internal List<TimelineItem> LyricCandidates() =>
            timelineItems.Where(i => !i.LyricShot && !i.IsAudio && !TrackSet.IsAudio(i.TrackIndex) && (i.IsVideo || i.IsImage))
                         .GroupBy(i => (i.Path ?? "") + "|" + Math.Round(i.SourceOffset, 2))
                         .Select(g => g.First())
                         .OrderBy(i => i.Start).ToList();

        /// <summary>What a clip shows, in words, for lists and for the AI.</summary>
        internal static string ShotWords(TimelineItem i)
        {
            string desc = i.FrameDescriptions?.Count > 0
                ? string.Join(" ", i.FrameDescriptions.Take(2).Select(f => f.Text))
                : i.AccessibilityDescription ?? "";
            desc = desc.Trim();
            if (desc.Length > 160) desc = desc.Substring(0, 160) + "…";
            return desc;
        }

        private int LyricTrack(bool create)
        {
            var existing = timelineItems.FirstOrDefault(i => i.LyricShot);
            if (existing != null) return existing.TrackIndex;
            if (!create) return -1;
            int t = TrackSet.Add(audio: false);
            TrackSet.Rename(t, L("lyr_track_name"));
            return t;
        }

        /// <summary>The lyric shot on a line, if there is one.</summary>
        internal TimelineItem LyricShotOn(LyricLine line) =>
            timelineItems.FirstOrDefault(i => i.LyricShot && Math.Abs(i.Start - line.Start) < 0.05);

        /// <summary>What is seen during a line: its own shot, else the picture on the main tracks at its start.</summary>
        internal string SeenOn(LyricLine line)
        {
            var own = LyricShotOn(line);
            if (own != null) return LF("lyr_seen_own", ClipNames.Display(own.Name));
            var under = timelineItems.Where(i => !i.LyricShot && !i.IsAudio && !TrackSet.IsAudio(i.TrackIndex) && !TrackSet.IsHidden(i.TrackIndex)
                                                 && line.Start >= i.Start - 0.001 && line.Start < i.End - 0.001)
                                     .OrderByDescending(i => TrackSet.SortKey(i.TrackIndex)).FirstOrDefault();
            return under == null ? L("lyr_seen_nothing") : LF("lyr_seen_under", ClipNames.Display(under.Name));
        }

        /// <summary>Puts <paramref name="source"/> on the line (replacing the line's earlier shot). No undo point; the caller saves one.</summary>
        internal void PlaceLyricShot(LyricLine line, TimelineItem source)
        {
            int track = LyricTrack(create: true);
            timelineItems.RemoveAll(i => i.LyricShot && i.Start < line.End - 0.01 && i.End > line.Start + 0.01);
            var shot = DeepCloneTimelineItem(source);
            shot.TrackIndex = track;
            shot.UseFixedPosition = true;
            shot.FixedPosition = line.Start;
            double len = line.End - line.Start;
            shot.Duration = source.IsImage ? len : Math.Min(len, Math.Max(0.3, source.Duration));
            shot.Volume = 0;                      // the song is the sound
            if (shot.TextOverlay != null) shot.TextOverlay.Enabled = false;
            shot.LyricShot = true;
            timelineItems.Add(shot);
        }

        internal void RemoveLyricShot(LyricLine line) =>
            timelineItems.RemoveAll(i => i.LyricShot && Math.Abs(i.Start - line.Start) < 0.05);

        internal void AfterLyricChange()
        {
            RecalculatePositions();
            UpdateTimelineDisplay();
        }

        private void LyricMontage_Click(object sender, RoutedEventArgs e)
        {
            if (InsideCompound) { LogMessage(L("cmpe_save_inside"), true); return; }
            if (LyricLines().Count == 0) { LogMessage(L("lyr_no_lyrics"), true); return; }
            if (LyricCandidates().Count == 0) { LogMessage(L("lyr_no_clips"), true); return; }
            new LyricMontageWindow(this).ShowDialog();
        }

        // ── matching words (voice) ───────────────────────────────────────────

        /// <summary>The lyric line that best matches spoken words ("stih 3" works too).</summary>
        internal LyricLine FindLyricLine(string words, List<LyricLine> lines)
        {
            string t = VoiceCommands.Normalize(words);
            int n = VoiceCommands.FirstNumber(t);
            if (n > 0 && n <= lines.Count && t.Split(' ').Length <= 2) return lines[n - 1];
            var w = t.Split(' ').Where(x => x.Length > 2).ToArray();
            if (w.Length == 0) return null;
            LyricLine best = null; double bestScore = 0;
            foreach (var l in lines)
            {
                string lt = VoiceCommands.Normalize(l.Text);
                double score = w.Count(x => lt.Contains(x)) / (double)w.Length;
                if (score > bestScore) { bestScore = score; best = l; }
            }
            return bestScore >= 0.5 ? best : null;
        }

        /// <summary>The clip that best matches spoken words: "klip 4", its name, or words of its description.</summary>
        internal TimelineItem FindShot(string words, List<TimelineItem> candidates)
        {
            var byName = VoiceCommands.FindTarget(words, candidates);
            if (byName != null) return byName;
            string t = VoiceCommands.Normalize(words);
            var w = t.Split(' ').Where(x => x.Length > 2 && x is not "kadar" and not "kadra" and not "shot" and not "clip" and not "klip" and not "sliku").ToArray();
            if (w.Length == 0) return null;
            TimelineItem best = null; int bestHits = 0;
            foreach (var c in candidates)
            {
                string d = VoiceCommands.Normalize(ClipNames.Display(c.Name) + " " + ShotWords(c));
                int hits = w.Count(x => d.Contains(x));
                if (hits > bestHits) { bestHits = hits; best = c; }
            }
            return bestHits > 0 ? best : null;
        }

        /// <summary>Voice: "na stih X stavi Y".</summary>
        private void VoiceLyricShot(VoiceCommands.Command c)
        {
            var lines = LyricLines();
            if (lines.Count == 0) { LogMessage(L("lyr_no_lyrics"), true); return; }
            var line = FindLyricLine(c.Target, lines);
            if (line == null) { LogMessage(LF("lyr_line_not_found", c.Target), true); return; }
            var shot = FindShot(c.Shot, LyricCandidates());
            if (shot == null) { LogMessage(LF("lyr_shot_not_found", c.Shot), true); return; }
            SaveState();
            PlaceLyricShot(line, shot);
            AfterLyricChange();
            LogMessage(LF("lyr_placed", line.Number, line.Text, ClipNames.Display(shot.Name)), true);
        }

        // ── the local AI picks shots by meaning ──────────────────────────────

        /// <summary>
        /// Asks the local AI which clip fits each line. Returns line number → candidate index.
        /// Lines are sent in groups of 15, each group with the choices of the line before it, so
        /// neighbouring lines do not all get the same shot.
        /// </summary>
        internal async Task<Dictionary<int, int>> AiChooseShotsAsync(List<LyricLine> lines, List<TimelineItem> candidates,
                                                                     IProgress<string> progress, CancellationToken ct)
        {
            var result = new Dictionary<int, int>();
            var ai = new OllamaClient();
            if (!await ai.IsOllamaRunning()) throw new InvalidOperationException(L("lyr_ai_not_running"));
            var sbClips = new System.Text.StringBuilder();
            for (int i = 0; i < candidates.Count; i++)
            {
                string words = ShotWords(candidates[i]);
                sbClips.Append(i + 1).Append(". ").Append(ClipNames.Display(candidates[i].Name));
                if (words.Length > 0) sbClips.Append(" — ").Append(words);
                sbClips.Append('\n');
            }
            int previous = -1;
            for (int g = 0; g < lines.Count; g += 15)
            {
                ct.ThrowIfCancellationRequested();
                var group = lines.Skip(g).Take(15).ToList();
                progress?.Report(LF("lyr_ai_progress", g + 1, Math.Min(g + 15, lines.Count), lines.Count));
                var sbLines = new System.Text.StringBuilder();
                foreach (var l in group) sbLines.Append(l.Number).Append(". ").Append(l.Text).Append('\n');
                string prompt =
                    "You are the editor of a music video. Pick, for every lyric line, the clip whose picture fits the words best " +
                    "(their meaning, mood and images). The lyrics may be in Serbian, English or German.\n" +
                    "Use a variety of clips: the same clip should not follow itself on neighbouring lines unless nothing else fits.\n" +
                    (previous >= 0 ? $"The line before these got clip {previous + 1}.\n" : "") +
                    "Clips:\n" + sbClips +
                    "Lines:\n" + sbLines +
                    "Answer with JSON only: {\"choices\":[{\"line\":<line number>,\"clip\":<clip number>}, …]} with one entry per line.";
                using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                cts.CancelAfter(TimeSpan.FromSeconds(180));
                string answer = await ai.GenerateAsync(prompt, OllamaClient.QueryModel, cts.Token);
                int a = answer?.IndexOf('{') ?? -1, b = answer?.LastIndexOf('}') ?? -1;
                if (a < 0 || b <= a) continue;
                try
                {
                    var arr = JObject.Parse(answer.Substring(a, b - a + 1))["choices"] as JArray;
                    if (arr == null) continue;
                    foreach (var item in arr)
                    {
                        int line = item["line"]?.Value<int>() ?? 0, clip = item["clip"]?.Value<int>() ?? 0;
                        if (clip >= 1 && clip <= candidates.Count && group.Any(l => l.Number == line))
                        {
                            result[line] = clip - 1;
                            previous = clip - 1;
                        }
                    }
                }
                catch (Exception ex) { AppLog.Info("Lyric montage AI answer: " + ex.Message); }
            }
            return result;
        }

        /// <summary>Voice: "napravi montažu po stihovima" — the AI fills every line that has no shot yet.</summary>
        private async void VoiceLyricAuto()
        {
            var lines = LyricLines();
            var cands = LyricCandidates();
            if (lines.Count == 0) { LogMessage(L("lyr_no_lyrics"), true); return; }
            if (cands.Count == 0) { LogMessage(L("lyr_no_clips"), true); return; }
            var todo = lines.Where(l => LyricShotOn(l) == null).ToList();
            if (todo.Count == 0) { LogMessage(L("lyr_all_have_shots"), true); return; }
            LogMessage(LF("lyr_ai_start", todo.Count), true);
            try
            {
                var picks = await AiChooseShotsAsync(todo, cands, new Progress<string>(s => LogMessage(s, true)), CancellationToken.None);
                if (picks.Count == 0) { LogMessage(L("lyr_ai_nothing"), true); return; }
                SaveState();
                foreach (var l in todo) if (picks.TryGetValue(l.Number, out int ci)) PlaceLyricShot(l, cands[ci]);
                AfterLyricChange();
                LogMessage(LF("lyr_ai_done", picks.Count, todo.Count), true);
            }
            catch (Exception ex) { LogMessage(LF("lyr_ai_failed", ex.Message), true); }
        }
    }
}
