using System;
using System.Globalization;
using System.Linq;
using System.Threading;

namespace UltraVideoEditor
{
    /// <summary>
    /// v2.0 — power windows: a clip's colour correction (and sharpening, vignette, blur) only
    /// inside an oval or rectangle, or in a soft graduated part of the picture (the sky at the
    /// top, the ground at the bottom, one side) — or everywhere except there. The mask is drawn
    /// by FFmpeg from a formula, so it needs no extra files and works in the export, in live
    /// playback, in the preview and in the spoken colour analysis.
    /// </summary>
    public static class PowerWindow
    {
        public static readonly string[] Shapes = { "Oval", "Rectangle", "Top", "Bottom", "Left", "Right" };

        private static int _n;
        private static string N(double v) => v.ToString("0.####", CultureInfo.InvariantCulture);

        /// <summary>
        /// v2.1 — where a picture stream sits in its clip's file: file time = FileStart + t × Speed.
        /// With it, a window set to follow the tracked object moves with that object.
        /// </summary>
        public sealed class FollowContext
        {
            public TrackingData Tracking;
            public double FileStart;
            public double Speed = 1;
        }

        /// <summary>The context for a clip whose window follows its tracked object, or null.</summary>
        public static FollowContext Follow(TimelineItem item, double fileStart, double speed)
        {
            if (item?.VideoEffect?.PwFollows != true || item.Tracking?.Path == null || item.Tracking.Path.Count == 0) return null;
            return new FollowContext { Tracking = item.Tracking, FileStart = fileStart, Speed = speed > 0.01 ? speed : 1 };
        }

        /// <summary>The mask's brightness (0 … 255) for a pixel at X, Y of a W × H picture, as a geq expression.</summary>
        public static string Expr(VideoEffectData e) => Expr(e, null);

        public static string Expr(VideoEffectData e, FollowContext follow)
        {
            double cx = Math.Clamp(e.PwX, 0, 100) / 100, cy = Math.Clamp(e.PwY, 0, 100) / 100;
            string cxs = N(cx), cys = N(cy);
            if (follow != null && e.PwShape is "Oval" or "Rectangle")
            {
                // v2.1: the centre follows the object (file time → stream time T)
                var path = ObjectTracker.Simplify(follow.Tracking.Path, 40)
                    .Select(p => ((p.T - follow.FileStart) / follow.Speed, p.X, p.Y, p.W, p.H)).ToList();
                cxs = "(" + LayerCompositor.Pw(path, p => p.X, "T") + ")";
                cys = "(" + LayerCompositor.Pw(path, p => p.Y, "T") + ")";
            }
            double w = Math.Clamp(e.PwW, 1, 200) / 100, h = Math.Clamp(e.PwH, 1, 200) / 100;
            double f = Math.Clamp(e.PwFeather, 0, 100) / 100;
            f = Math.Max(0.01, f);
            // d: 0 in the middle of the area, 1 on its edge; the edge is soft over ±f/2
            string d = e.PwShape switch
            {
                "Oval" => $"hypot((X/W-{cxs})/{N(w / 2)},(Y/H-{cys})/{N(h / 2)})",
                "Rectangle" => $"max(abs(X/W-{cxs})/{N(w / 2)},abs(Y/H-{cys})/{N(h / 2)})",
                "Top" => $"(Y/H)/{N(h)}",
                "Bottom" => $"(1-Y/H)/{N(h)}",
                "Left" => $"(X/W)/{N(w)}",
                "Right" => $"(1-X/W)/{N(w)}",
                _ => "0"
            };
            string inside = $"clip((1-{d})/{N(f)}+0.5,0,1)";
            return $"255*{(e.PwInvert ? $"(1-{inside})" : inside)}";
        }

        /// <summary>
        /// One input, one output: <paramref name="fx"/> applied only through the window. The
        /// labels are unique, so the result can sit in any filter chain or filter graph.
        /// </summary>
        public static string Wrap(VideoEffectData e, string fx) => Wrap(e, fx, null);

        public static string Wrap(VideoEffectData e, string fx, FollowContext follow)
        {
            int n = Interlocked.Increment(ref _n);
            string a = $"[pwa{n}]", b = $"[pwb{n}]", m = $"[pwm{n}]", k = $"[pwk{n}]", c = $"[pwc{n}]", o = $"[pwo{n}]";
            bool moving = follow != null && e.PwFollows && e.PwShape is "Oval" or "Rectangle";
            return $"split=3{a}{b}{m};" +
                   (moving
                       ? $"{m}format=gray,geq=lum='{Expr(e, follow)}'{k};"   // v2.1: drawn for every frame, following the object
                       : $"{m}trim=end_frame=1,format=gray,geq=lum='{Expr(e)}'{k};") +   // drawn once, then held for every frame
                   $"{b}{fx},format=yuva420p{c};" +
                   $"{c}{k}alphamerge{o};" +
                   $"{a}{o}overlay=format=auto:eof_action=pass,format=yuv420p";
        }

        public static string Describe(VideoEffectData e)
        {
            string T(string k) => LanguageManager.GetText(k, LanguageManager.CurrentLanguage ?? "en");
            string where = e.PwShape is "Oval" or "Rectangle"
                ? string.Format(T("pw_desc_box"), T("pw_shape_" + e.PwShape), Math.Round(e.PwX), Math.Round(e.PwY), Math.Round(e.PwW), Math.Round(e.PwH))
                : string.Format(T("pw_desc_side"), T("pw_shape_" + e.PwShape), Math.Round(e.PwShape is "Top" or "Bottom" ? e.PwH : e.PwW));
            string s = string.Format(T(e.PwInvert ? "pw_desc_outside" : "pw_desc_inside"), where);
            return e.PwFollows ? s + ", " + T("pw_desc_follows") : s;   // v2.1
        }
    }
}
