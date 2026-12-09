using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace UltraVideoEditor
{
    /// <summary>v1.4 (R5) — one point of a clip's volume curve.</summary>
    public class VolumePoint
    {
        /// <summary>Seconds from the clip's start on the timeline.</summary>
        public double Time { get; set; }
        /// <summary>Volume in percent, on the same scale as the clip volume (100 = unchanged).</summary>
        public double Volume { get; set; } = 100;
    }

    /// <summary>v2.1 — one point of a track mixer parameter automation curve (pan, reverb, EQ gain, compressor).</summary>
    public class AutomationPoint
    {
        public double Time { get; set; }
        public double Value { get; set; }
    }

    /// <summary>
    /// v1.4 (R5) — volume that changes over time ("louder here, quieter there") and lowering the
    /// music under speech in one step. A clip without points simply uses its volume; with points,
    /// the volume moves in straight lines from point to point (before the first point it holds
    /// the first value, after the last point the last value). The final render, the montage mix
    /// (Ctrl+Shift+Space) and the clip preview all use the same curve.
    /// </summary>
    public static class AudioAutomation
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static bool HasCurve(TimelineItem item) => item?.VolumePoints != null && item.VolumePoints.Count > 0;

        /// <summary>Volume in percent at a position inside the clip.</summary>
        public static double VolumeAt(TimelineItem item, double posInClip)
        {
            if (!HasCurve(item)) return item?.Volume ?? 100;
            var pts = item.VolumePoints.OrderBy(p => p.Time).ToList();
            if (posInClip <= pts[0].Time) return pts[0].Volume;
            for (int i = 1; i < pts.Count; i++)
            {
                if (posInClip <= pts[i].Time)
                {
                    var a = pts[i - 1]; var b = pts[i];
                    double span = Math.Max(0.001, b.Time - a.Time);
                    return a.Volume + (b.Volume - a.Volume) * (posInClip - a.Time) / span;
                }
            }
            return pts[^1].Volume;
        }

        /// <summary>
        /// FFmpeg volume filter for the clip, for a chain in which t is TIMELINE time (after adelay):
        /// "volume=0.8", or "volume='if(lt(t,…),…)':eval=frame" when the clip has a curve.
        /// <paramref name="clipStartOnTimeline"/> is where the clip starts in that chain's time.
        /// </summary>
        public static string VolumeFilter(TimelineItem item, double clipStartOnTimeline, double maxGain = 4.0)
        {
            if (!HasCurve(item))
                return "volume=" + Math.Clamp((item?.Volume ?? 100) / 100.0, 0.0, maxGain).ToString("0.###", Inv);

            var pts = item.VolumePoints.OrderBy(p => p.Time).ToList();
            string G(VolumePoint p) => Math.Clamp(p.Volume / 100.0, 0.0, maxGain).ToString("0.###", Inv);
            string T(VolumePoint p) => (clipStartOnTimeline + p.Time).ToString("0.###", Inv);

            // nested if(): before point 0 → g0; between points → straight line; after the last → gN
            var sb = new StringBuilder();
            sb.Append($"if(lt(t,{T(pts[0])}),{G(pts[0])},");
            int open = 1;
            for (int i = 1; i < pts.Count; i++)
            {
                var a = pts[i - 1]; var b = pts[i];
                double span = Math.Max(0.001, b.Time - a.Time);
                sb.Append($"if(lt(t,{T(b)}),{G(a)}+({G(b)}-{G(a)})*(t-{T(a)})/{span.ToString("0.###", Inv)},");
                open++;
            }
            sb.Append(G(pts[^1]));
            sb.Append(')', open);
            return $"volume='{sb}':eval=frame";
        }

        /// <summary>Adds a point, or changes the one within 0.05 s of the same time.</summary>
        public static void SetPoint(TimelineItem item, double time, double volume)
        {
            item.VolumePoints ??= new List<VolumePoint>();
            var near = item.VolumePoints.FirstOrDefault(p => Math.Abs(p.Time - time) < 0.05);
            if (near != null) near.Volume = volume;
            else item.VolumePoints.Add(new VolumePoint { Time = time, Volume = volume });
            item.VolumePoints = item.VolumePoints.OrderBy(p => p.Time).ToList();
        }

        /// <summary>
        /// Lowers <paramref name="music"/> to <paramref name="duckPercent"/> % of its volume wherever one
        /// of the <paramref name="voices"/> sounds, with a short fade down before and up after.
        /// Replaces the music's existing curve. Returns the number of places lowered.
        /// </summary>
        public static int DuckUnder(TimelineItem music, IEnumerable<TimelineItem> voices, double duckPercent = 30, double fade = 0.4)
        {
            double baseVol = music.Volume;
            double low = baseVol * duckPercent / 100.0;
            double mStart = music.Start, mEnd = music.Start + music.Duration;

            // the voice intervals that overlap the music, merged when they nearly touch
            var spans = voices.Where(v => v != null && !ReferenceEquals(v, music) && v.Duration > 0.05)
                              .Select(v => (A: Math.Max(mStart, v.Start), B: Math.Min(mEnd, v.Start + v.Duration)))
                              .Where(s => s.B - s.A > 0.05)
                              .OrderBy(s => s.A).ToList();
            var merged = new List<(double A, double B)>();
            foreach (var s in spans)
            {
                if (merged.Count > 0 && s.A - merged[^1].B < fade * 2 + 0.3)
                    merged[^1] = (merged[^1].A, Math.Max(merged[^1].B, s.B));
                else merged.Add(s);
            }
            if (merged.Count == 0) return 0;

            var pts = new List<VolumePoint>();
            foreach (var (a, b) in merged)
            {
                double ca = a - mStart, cb = b - mStart;   // clip-relative
                pts.Add(new VolumePoint { Time = Math.Max(0, ca - fade), Volume = baseVol });
                pts.Add(new VolumePoint { Time = Math.Max(0, ca), Volume = low });
                pts.Add(new VolumePoint { Time = Math.Min(music.Duration, cb), Volume = low });
                pts.Add(new VolumePoint { Time = Math.Min(music.Duration, cb + fade), Volume = baseVol });
            }
            // a voice right at the very start: the music starts low
            music.VolumePoints = pts.GroupBy(p => Math.Round(p.Time, 2)).Select(g => g.Last()).OrderBy(p => p.Time).ToList();
            return merged.Count;
        }

        /// <summary>Spoken summary of a clip's curve, e.g. "00:04.0 100 %, 00:04.4 30 %".</summary>
        public static string Describe(TimelineItem item)
        {
            if (!HasCurve(item)) return null;
            return string.Join(", ", item.VolumePoints.OrderBy(p => p.Time)
                .Select(p => $"{TimeSpan.FromSeconds(Math.Max(0, p.Time)):mm\\:ss\\.f} {Math.Round(p.Volume)} %"));
        }

        // ── General track parameter automation (v2.1) ──────────────────────────

        public static double ValueAt(List<AutomationPoint> points, double defaultValue, double t, bool step = false)
        {
            if (points == null || points.Count == 0) return defaultValue;
            var p = points.OrderBy(x => x.Time).ToList();
            if (t <= p[0].Time) return p[0].Value;
            if (step)
            {
                double val = p[0].Value;
                foreach (var pt in p)
                {
                    if (pt.Time <= t + 0.0001) val = pt.Value;
                    else break;
                }
                return val;
            }
            if (t >= p[^1].Time) return p[^1].Value;
            int i = p.FindIndex(x => x.Time > t);
            double k = (t - p[i - 1].Time) / Math.Max(0.001, p[i].Time - p[i - 1].Time);
            return p[i - 1].Value + (p[i].Value - p[i - 1].Value) * k;
        }

        public static int SetPoint(ref List<AutomationPoint> points, double t, double value)
        {
            points ??= new List<AutomationPoint>();
            double clampedT = Math.Max(0, t);
            var near = points.FirstOrDefault(p => Math.Abs(p.Time - clampedT) < 0.05);
            if (near != null) near.Value = value;
            else points.Add(new AutomationPoint { Time = clampedT, Value = value });
            points = points.OrderBy(p => p.Time).ToList();
            return points.Count;
        }

        public static bool RemovePointNear(List<AutomationPoint> points, double t, double tolerance = 1.0)
        {
            if (points == null || points.Count == 0) return false;
            var near = points.OrderBy(p => Math.Abs(p.Time - t)).First();
            if (Math.Abs(near.Time - t) > tolerance) return false;
            points.Remove(near);
            return true;
        }

        /// <summary>Linear interpolation FFmpeg expression of t (timeline seconds) for volume='...':eval=frame.</summary>
        public static string LinearExpr(List<AutomationPoint> points, double minVal, double maxVal, double scale = 1.0)
        {
            if (points == null || points.Count == 0) return "0";
            var p = points.OrderBy(x => x.Time).ToList();
            string N(double v) => v.ToString("0.###", Inv);
            string V(AutomationPoint q) => N(Math.Clamp(q.Value, minVal, maxVal) * scale);
            string e = V(p[^1]);
            for (int i = p.Count - 2; i >= 0; i--)
            {
                double span = Math.Max(0.001, p[i + 1].Time - p[i].Time);
                e = $"if(lt(t,{N(p[i + 1].Time)}),{V(p[i])}+({V(p[i + 1])}-{V(p[i])})*(t-({N(p[i].Time)}))/{N(span)},{e})";
            }
            return $"if(lt(t,{N(p[0].Time)}),{V(p[0])},{e})";
        }

        /// <summary>Builds FFmpeg `asendcmd` commands for a filter parameter (`filter@id param`).</summary>
        public static List<string> BuildAsendcmdEntries(
            string filterTarget,
            string paramName,
            List<AutomationPoint> points,
            double minVal,
            double maxVal,
            double scale = 1.0,
            bool step = false)
        {
            var cmds = new List<string>();
            if (points == null || points.Count == 0) return cmds;
            var p = points.OrderBy(x => x.Time).ToList();
            string N(double v) => v.ToString("0.###", Inv);
            double Scaled(double raw) => Math.Clamp(raw, minVal, maxVal) * scale;

            if (step)
            {
                foreach (var pt in p)
                    cmds.Add($"{N(Math.Max(0, pt.Time))} {filterTarget} {paramName} {N(Scaled(pt.Value))}");
                return cmds;
            }

            if (p.Count == 1)
            {
                cmds.Add($"{N(Math.Max(0, p[0].Time))} {filterTarget} {paramName} {N(Scaled(p[0].Value))}");
                return cmds;
            }

            for (int i = 0; i < p.Count - 1; i++)
            {
                double t0 = Math.Max(0, p[i].Time);
                double t1 = Math.Max(t0, p[i + 1].Time);
                double v0 = Scaled(p[i].Value);
                double v1 = Scaled(p[i + 1].Value);
                if (t1 - t0 < 0.001 || Math.Abs(v1 - v0) < 0.0005)
                {
                    cmds.Add($"{N(t0)} {filterTarget} {paramName} {N(v0)}");
                }
                else
                {
                    double dv = v1 - v0;
                    string sign = dv >= 0 ? "+" : "";
                    cmds.Add($"{N(t0)}-{N(t1)} [expr] {filterTarget} {paramName} {N(v0)}{sign}{N(dv)}*TI");
                }
            }
            double tLast = Math.Max(0, p[^1].Time);
            cmds.Add($"{N(tLast)} {filterTarget} {paramName} {N(Scaled(p[^1].Value))}");
            return cmds;
        }
    }
}
