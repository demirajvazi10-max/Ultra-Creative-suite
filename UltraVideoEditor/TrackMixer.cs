using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace UltraVideoEditor
{
    /// <summary>v2.0 / v2.1 — the mixer settings of one track (saved with the project).</summary>
    public class TrackMix
    {
        public int Track { get; set; }
        /// <summary>Percent, 0 … 200.</summary>
        public double Volume { get; set; } = 100;
        public bool Mute { get; set; }
        public bool Solo { get; set; }
        /// <summary>Legacy three-band equaliser in dB, -12 … 12 (migrated into EqBands when edited).</summary>
        public double Low { get; set; }
        public double Mid { get; set; }
        public double High { get; set; }
        public bool Compressor { get; set; }

        // v2.0 — more sound per track
        /// <summary>Left / right, -100 (left) … 100 (right).</summary>
        public double Pan { get; set; }
        /// <summary>Cuts rumble and wind below 80 Hz.</summary>
        public bool LowCut { get; set; }
        /// <summary>Softens sharp "s" sounds of a voice.</summary>
        public bool DeEsser { get; set; }
        /// <summary>Takes away steady background noise (hiss, hum, fans).</summary>
        public bool NoiseReduction { get; set; }
        /// <summary>Room echo, 0 … 100.</summary>
        public double Reverb { get; set; }
        /// <summary>Keeps the track from ever getting too loud (no clipping).</summary>
        public bool Limiter { get; set; }

        /// <summary>
        /// v2.0 — mixer automation: the track's volume over time (seconds on the timeline,
        /// percent). Between points it changes smoothly; null / empty = the steady volume.
        /// </summary>
        public List<VolumePoint> Points { get; set; }

        /// <summary>v2.1 — parametric EQ with any number of bands (null = use legacy Low/Mid/High if non-zero).</summary>
        public List<EqBand> EqBands { get; set; }

        /// <summary>v2.1 — pan automation over time (-100 left to +100 right).</summary>
        public List<AutomationPoint> PanPoints { get; set; }

        /// <summary>v2.1 — echo / reverb automation over time (0 to 100 %).</summary>
        public List<AutomationPoint> ReverbPoints { get; set; }

        /// <summary>v2.1 — compressor on/off automation over time (0 = off, 1 = on).</summary>
        public List<AutomationPoint> CompressorPoints { get; set; }

        public bool HasPoints => Points != null && Points.Count > 0;
        public bool HasEqBands => EqBands != null && EqBands.Count > 0;
        public bool HasPanPoints => PanPoints != null && PanPoints.Count > 0;
        public bool HasReverbPoints => ReverbPoints != null && ReverbPoints.Count > 0;
        public bool HasCompressorPoints => CompressorPoints != null && CompressorPoints.Count > 0;
        public bool HasAnyEqAutomation => EqBands != null && EqBands.Any(b => b.Enabled && b.SupportsGain && b.HasGainPoints);

        public List<EqBand> EffectiveEqBands() =>
            EqBands != null
                ? EqBands.Select(b => b.Clone()).ToList()
                : ParametricEq.MigrateLegacyThreeBand(Low, Mid, High);

        public bool IsDefault =>
            Math.Abs(Volume - 100) < 0.01 && !Mute && !Solo &&
            Low == 0 && Mid == 0 && High == 0 && !HasEqBands &&
            !Compressor && Pan == 0 && !LowCut && !DeEsser && !NoiseReduction && Reverb == 0 && !Limiter &&
            !HasPoints && !HasPanPoints && !HasReverbPoints && !HasCompressorPoints;

        public TrackMix Clone()
        {
            var c = (TrackMix)MemberwiseClone();
            c.Points = Points?.Select(p => new VolumePoint { Time = p.Time, Volume = p.Volume }).ToList();
            c.EqBands = EqBands?.Select(b => b.Clone()).ToList();
            c.PanPoints = PanPoints?.Select(p => new AutomationPoint { Time = p.Time, Value = p.Value }).ToList();
            c.ReverbPoints = ReverbPoints?.Select(p => new AutomationPoint { Time = p.Time, Value = p.Value }).ToList();
            c.CompressorPoints = CompressorPoints?.Select(p => new AutomationPoint { Time = p.Time, Value = p.Value }).ToList();
            return c;
        }
    }

    /// <summary>
    /// v2.0 / v2.1 — the track mixer: volume, mute, solo, parametric equaliser, compressor,
    /// pan, reverb/echo, and time-based automation per track. Used by export, whole-video
    /// preview, sound-only montage mix, and layer tracks.
    /// </summary>
    public static class TrackMixer
    {
        /// <summary>The settings of the open project (empty = every track as it is).</summary>
        public static List<TrackMix> Current { get; set; } = new List<TrackMix>();

        private static TrackMix Get(int track) => Current?.FirstOrDefault(m => m.Track == track);

        private static TrackMix GetOrAdd(int track)
        {
            Current ??= new List<TrackMix>();
            var m = Get(track);
            if (m == null) { m = new TrackMix { Track = track }; Current.Add(m); }
            return m;
        }

        /// <summary>The track's volume as a factor (0 when it is muted, or when another track is soloed).</summary>
        public static double Gain(int track)
        {
            if (Current == null || Current.Count == 0) return 1.0;
            if (Current.Any(m => m.Solo) && !(Get(track)?.Solo ?? false)) return 0.0;
            var m = Get(track);
            if (m == null) return 1.0;
            if (m.Mute) return 0.0;
            return Math.Clamp(m.Volume / 100.0, 0, 2);
        }

        /// <summary>
        /// The linear FFmpeg filter chain to add after a clip's own chain for its track ("" = none).
        /// Kept single-chain (no pad labels) so RenderEngine and LayerCompositor can append it directly.
        /// </summary>
        public static string Filter(int track) => Filter(track, null);

        /// <summary>
        /// Full track filter chain. When <paramref name="reverbBranchTag"/> is non-null and reverb is
        /// automated over time, emits a wet/dry split with frame-accurate reverb automation.
        /// </summary>
        public static string Filter(int track, string reverbBranchTag)
        {
            var m = Get(track);
            var pre = new List<string>();
            var post = new List<string>();
            var preCmds = new List<string>();
            var postCmds = new List<string>();
            string N(double v) => v.ToString("0.###", CultureInfo.InvariantCulture);

            if (m != null)
            {
                if (m.LowCut) pre.Add("highpass=f=80");
                if (m.NoiseReduction) pre.Add("afftdn=nf=-25");

                if (m.EqBands == null)
                {
                    // Legacy 3-band EQ: keep exact filter output for unmigrated old projects
                    if (m.Low != 0) pre.Add($"equalizer=frequency=120:width_type=o:width=2:gain={N(Math.Clamp(m.Low, -12, 12))}");
                    if (m.Mid != 0) pre.Add($"equalizer=frequency=1000:width_type=o:width=2:gain={N(Math.Clamp(m.Mid, -12, 12))}");
                    if (m.High != 0) pre.Add($"equalizer=frequency=8000:width_type=o:width=2:gain={N(Math.Clamp(m.High, -12, 12))}");
                }
                else
                {
                    for (int i = 0; i < m.EqBands.Count; i++)
                    {
                        var band = m.EqBands[i];
                        bool automated = band != null && band.Enabled && band.SupportsGain && band.HasGainPoints;
                        string id = automated ? $"eq{track}_{i}" : null;
                        string flt = ParametricEq.BuildBandFilter(band, id);
                        if (string.IsNullOrEmpty(flt)) continue;
                        pre.Add(flt);
                        if (automated)
                        {
                            string target = $"{ParametricEq.FilterName(band.Type)}@{id}";
                            preCmds.AddRange(AudioAutomation.BuildAsendcmdEntries(target, "gain", band.GainPoints, -24, 24));
                        }
                    }
                }

                if (m.DeEsser) pre.Add("deesser=i=0.4");

                if (m.HasCompressorPoints)
                {
                    var pts = m.CompressorPoints.OrderBy(p => p.Time).ToList();
                    double initMix = pts[0].Value >= 0.5 ? 1.0 : 0.0;
                    string id = $"comp{track}";
                    pre.Add($"acompressor@{id}=threshold=0.125:ratio=3:attack=10:release=150:makeup=1.5:mix={N(initMix)}");
                    var normPts = pts.Select(p => new AutomationPoint { Time = p.Time, Value = p.Value >= 0.5 ? 1.0 : 0.0 }).ToList();
                    preCmds.AddRange(AudioAutomation.BuildAsendcmdEntries($"acompressor@{id}", "mix", normPts, 0, 1, step: true));
                }
                else if (m.Compressor)
                {
                    pre.Add("acompressor=threshold=0.125:ratio=3:attack=10:release=150:makeup=1.5");
                }

                if (m.HasPanPoints)
                {
                    var pts = m.PanPoints.OrderBy(p => p.Time).ToList();
                    double initBal = Math.Clamp(pts[0].Value, -100, 100) / 100.0;
                    string id = $"pan{track}";
                    post.Add($"stereotools@{id}=balance_out={N(initBal)}");
                    var panCmds = AudioAutomation.BuildAsendcmdEntries($"stereotools@{id}", "balance_out", pts, -100, 100, scale: 0.01);
                    if (!string.IsNullOrEmpty(reverbBranchTag) && m.HasReverbPoints)
                        postCmds.AddRange(panCmds);
                    else
                        preCmds.AddRange(panCmds);
                }
                else if (Math.Abs(m.Pan) > 0.5)
                {
                    post.Add($"stereotools=balance_out={N(Math.Clamp(m.Pan, -100, 100) / 100)}");
                }
            }

            double g = Gain(track);
            if (m != null && m.HasPoints && g > 0)
                post.Add($"volume='{N(g / Math.Clamp(m.Volume / 100.0, 0.0001, 2))}*({PointsExpr(m.Points)})':eval=frame");
            else if (Math.Abs(g - 1.0) > 0.001)
                post.Add($"volume={N(g)}");

            if (m != null && m.Limiter) post.Add("alimiter=limit=0.89:level=false");

            if (preCmds.Count > 0)
                pre.Insert(0, $"asendcmd=c='{string.Join("; ", preCmds)}'");
            if (postCmds.Count > 0)
                post.Insert(0, $"asendcmd=c='{string.Join("; ", postCmds)}'");

            // Echo / reverb handling
            if (m != null && m.HasReverbPoints)
            {
                if (!string.IsNullOrEmpty(reverbBranchTag))
                {
                    string wetExpr = AudioAutomation.LinearExpr(m.ReverbPoints, 0, 100, 0.01);
                    string preChain = pre.Count > 0 ? string.Join(",", pre) + "," : "";
                    string postChain = post.Count > 0 ? "," + string.Join(",", post) : "";
                    return $"{preChain}asplit=2[{reverbBranchTag}d][{reverbBranchTag}w];" +
                           $"[{reverbBranchTag}w]aecho=0.8:0.88:40|70|110:0.35|0.25|0.15,volume='({wetExpr})':eval=frame[{reverbBranchTag}w2];" +
                           $"[{reverbBranchTag}d][{reverbBranchTag}w2]amix=inputs=2:duration=first:normalize=0{postChain}";
                }
                else
                {
                    // Linear-only fallback for callers that do not pass a branch tag
                    double maxR = Math.Clamp(m.ReverbPoints.Max(p => p.Value), 0, 100) / 100.0;
                    if (maxR > 0.005)
                        pre.Add($"aecho=0.8:0.88:40|70|110:{N(0.35 * maxR)}|{N(0.25 * maxR)}|{N(0.15 * maxR)}");
                }
            }
            else if (m != null && m.Reverb > 0.5)
            {
                double r = Math.Clamp(m.Reverb, 0, 100) / 100;
                pre.Add($"aecho=0.8:0.88:40|70|110:{N(0.35 * r)}|{N(0.25 * r)}|{N(0.15 * r)}");
            }

            var all = new List<string>(pre.Count + post.Count);
            all.AddRange(pre);
            all.AddRange(post);
            return string.Join(",", all);
        }

        /// <summary>v2.0 — the automation as a factor of t (timeline seconds): straight lines between the points.</summary>
        internal static string PointsExpr(List<VolumePoint> points)
        {
            string N(double v) => v.ToString("0.###", CultureInfo.InvariantCulture);
            var p = points.OrderBy(x => x.Time).ToList();
            string G(VolumePoint q) => N(Math.Clamp(q.Volume / 100.0, 0, 4));
            string e = G(p[^1]);
            for (int i = p.Count - 2; i >= 0; i--)
            {
                double span = Math.Max(0.001, p[i + 1].Time - p[i].Time);
                e = $"if(lt(t,{N(p[i + 1].Time)}),{G(p[i])}+({G(p[i + 1])}-{G(p[i])})*(t-({N(p[i].Time)}))/{N(span)},{e})";
            }
            return $"if(lt(t,{N(p[0].Time)}),{G(p[0])},{e})";
        }

        /// <summary>v2.0 — the track's own volume (percent) at a timeline time: its automation, or its steady volume.</summary>
        public static double VolumeAt(int track, double t)
        {
            var m = Get(track);
            if (m == null) return 100;
            if (!m.HasPoints) return m.Volume;
            var p = m.Points.OrderBy(x => x.Time).ToList();
            if (t <= p[0].Time) return p[0].Volume;
            if (t >= p[^1].Time) return p[^1].Volume;
            int i = p.FindIndex(x => x.Time > t);
            double k = (t - p[i - 1].Time) / Math.Max(0.001, p[i].Time - p[i - 1].Time);
            return p[i - 1].Volume + (p[i].Volume - p[i - 1].Volume) * k;
        }

        /// <summary>v2.0 — adds an automation point, or changes the one within 0.05 s; returns the number of points.</summary>
        public static int SetPoint(int track, double t, double volume)
        {
            var m = GetOrAdd(track);
            m.Points ??= new List<VolumePoint>();
            var near = m.Points.FirstOrDefault(p => Math.Abs(p.Time - t) < 0.05);
            if (near != null) near.Volume = volume;
            else m.Points.Add(new VolumePoint { Time = Math.Max(0, t), Volume = volume });
            m.Points = m.Points.OrderBy(p => p.Time).ToList();
            return m.Points.Count;
        }

        /// <summary>v2.0 — removes the automation point nearest to t (within 1 s); false when there is none.</summary>
        public static bool RemovePointNear(int track, double t)
        {
            var m = Get(track);
            if (m?.Points == null || m.Points.Count == 0) return false;
            var near = m.Points.OrderBy(p => Math.Abs(p.Time - t)).First();
            if (Math.Abs(near.Time - t) > 1.0) return false;
            m.Points.Remove(near);
            return true;
        }

        public static void ClearPoints(int track)
        {
            var m = Get(track);
            if (m != null) m.Points = null;
        }

        public static List<VolumePoint> PointsOf(int track) => Get(track)?.Points?.OrderBy(p => p.Time).ToList() ?? new List<VolumePoint>();

        // ── Pan automation (v2.1) ──────────────────────────────────────────────

        public static double PanAt(int track, double t)
        {
            var m = Get(track);
            return m == null ? 0 : AudioAutomation.ValueAt(m.PanPoints, m.Pan, t);
        }

        public static int SetPanPoint(int track, double t, double pan)
        {
            var m = GetOrAdd(track);
            var list = m.PanPoints;
            int n = AudioAutomation.SetPoint(ref list, t, Math.Clamp(pan, -100, 100));
            m.PanPoints = list;
            return n;
        }

        public static bool RemovePanPointNear(int track, double t) =>
            AudioAutomation.RemovePointNear(Get(track)?.PanPoints, t);

        public static void ClearPanPoints(int track)
        {
            var m = Get(track);
            if (m != null) m.PanPoints = null;
        }

        public static List<AutomationPoint> PanPointsOf(int track) =>
            Get(track)?.PanPoints?.OrderBy(p => p.Time).ToList() ?? new List<AutomationPoint>();

        // ── Echo / Reverb automation (v2.1) ────────────────────────────────────

        public static double ReverbAt(int track, double t)
        {
            var m = Get(track);
            return m == null ? 0 : AudioAutomation.ValueAt(m.ReverbPoints, m.Reverb, t);
        }

        public static int SetReverbPoint(int track, double t, double reverb)
        {
            var m = GetOrAdd(track);
            var list = m.ReverbPoints;
            int n = AudioAutomation.SetPoint(ref list, t, Math.Clamp(reverb, 0, 100));
            m.ReverbPoints = list;
            return n;
        }

        public static bool RemoveReverbPointNear(int track, double t) =>
            AudioAutomation.RemovePointNear(Get(track)?.ReverbPoints, t);

        public static void ClearReverbPoints(int track)
        {
            var m = Get(track);
            if (m != null) m.ReverbPoints = null;
        }

        public static List<AutomationPoint> ReverbPointsOf(int track) =>
            Get(track)?.ReverbPoints?.OrderBy(p => p.Time).ToList() ?? new List<AutomationPoint>();

        // ── Compressor on/off automation (v2.1) ────────────────────────────────

        public static bool CompressorAt(int track, double t)
        {
            var m = Get(track);
            if (m == null) return false;
            return AudioAutomation.ValueAt(m.CompressorPoints, m.Compressor ? 1.0 : 0.0, t, step: true) >= 0.5;
        }

        public static int SetCompressorPoint(int track, double t, bool on)
        {
            var m = GetOrAdd(track);
            var list = m.CompressorPoints;
            int n = AudioAutomation.SetPoint(ref list, t, on ? 1.0 : 0.0);
            m.CompressorPoints = list;
            return n;
        }

        public static bool RemoveCompressorPointNear(int track, double t) =>
            AudioAutomation.RemovePointNear(Get(track)?.CompressorPoints, t);

        public static void ClearCompressorPoints(int track)
        {
            var m = Get(track);
            if (m != null) m.CompressorPoints = null;
        }

        public static List<AutomationPoint> CompressorPointsOf(int track) =>
            Get(track)?.CompressorPoints?.OrderBy(p => p.Time).ToList() ?? new List<AutomationPoint>();

        // ── EQ band gain automation (v2.1) ─────────────────────────────────────

        public static List<EqBand> EqBandsOf(int track) => Get(track)?.EffectiveEqBands() ?? new List<EqBand>();

        public static double EqGainAt(int track, int bandIndex, double t)
        {
            var m = Get(track);
            if (m?.EqBands == null || bandIndex < 0 || bandIndex >= m.EqBands.Count) return 0;
            var b = m.EqBands[bandIndex];
            return AudioAutomation.ValueAt(b.GainPoints, b.Gain, t);
        }

        public static int SetEqGainPoint(int track, int bandIndex, double t, double gainDb)
        {
            var m = GetOrAdd(track);
            if (m.EqBands == null) m.EqBands = m.EffectiveEqBands();
            if (bandIndex < 0 || bandIndex >= m.EqBands.Count) return 0;
            var list = m.EqBands[bandIndex].GainPoints;
            int n = AudioAutomation.SetPoint(ref list, t, Math.Clamp(gainDb, -24, 24));
            m.EqBands[bandIndex].GainPoints = list;
            return n;
        }

        public static bool RemoveEqGainPointNear(int track, int bandIndex, double t)
        {
            var m = Get(track);
            if (m?.EqBands == null || bandIndex < 0 || bandIndex >= m.EqBands.Count) return false;
            return AudioAutomation.RemovePointNear(m.EqBands[bandIndex].GainPoints, t);
        }

        public static void ClearEqGainPoints(int track, int bandIndex)
        {
            var m = Get(track);
            if (m?.EqBands != null && bandIndex >= 0 && bandIndex < m.EqBands.Count)
                m.EqBands[bandIndex].GainPoints = null;
        }

        /// <summary>v2.0 — a copy of all mixer settings (undo).</summary>
        public static List<TrackMix> Snapshot() => (Current ?? new List<TrackMix>()).Select(m => m.Clone()).ToList();

        /// <summary>A spoken summary of one track's settings.</summary>
        public static string Describe(int track)
        {
            string T(string k) => LanguageManager.GetText(k, LanguageManager.CurrentLanguage ?? "en");
            var m = Get(track);
            if (m == null || m.IsDefault) return T("mix_d_default");
            var parts = new List<string>();
            if (m.Mute) parts.Add(T("mix_d_muted"));
            if (m.Solo) parts.Add(T("mix_d_solo"));
            if (Math.Abs(m.Volume - 100) > 0.01) parts.Add(string.Format(T("mix_d_volume"), Math.Round(m.Volume)));
            if (m.EqBands == null && (m.Low != 0 || m.Mid != 0 || m.High != 0))
                parts.Add(string.Format(T("mix_d_eq"), Math.Round(m.Low), Math.Round(m.Mid), Math.Round(m.High)));
            else if (m.HasEqBands)
                parts.Add(string.Format(T("mxe_d_eq_bands"), m.EqBands.Count(b => b.Enabled)));
            if (m.Compressor || m.HasCompressorPoints) parts.Add(T("mix_d_comp"));
            if (Math.Abs(m.Pan) > 0.5) parts.Add(string.Format(T(m.Pan < 0 ? "mix_d_pan_left" : "mix_d_pan_right"), Math.Round(Math.Abs(m.Pan))));
            if (m.LowCut) parts.Add(T("mix_d_lowcut"));
            if (m.NoiseReduction) parts.Add(T("mix_d_noise"));
            if (m.DeEsser) parts.Add(T("mix_d_deess"));
            if (m.Reverb > 0.5) parts.Add(string.Format(T("mix_d_reverb"), Math.Round(m.Reverb)));
            if (m.Limiter) parts.Add(T("mix_d_limiter"));
            int autoCount = (m.Points?.Count ?? 0) + (m.PanPoints?.Count ?? 0) + (m.ReverbPoints?.Count ?? 0) +
                            (m.CompressorPoints?.Count ?? 0) + (m.EqBands?.Sum(b => b.GainPoints?.Count ?? 0) ?? 0);
            if (m.HasPoints && autoCount == m.Points.Count)
                parts.Add(string.Format(T("mix_d_points"), m.Points.Count));
            else if (autoCount > 0)
                parts.Add(string.Format(T("mxe_d_auto"), autoCount));
            return string.Join(", ", parts);
        }
    }
}
