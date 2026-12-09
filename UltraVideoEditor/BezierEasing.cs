using System.Globalization;

namespace UltraVideoEditor
{
    /// <summary>
    /// v2.1 — free-form keyframe curves. A curve is two handles (x1, y1) and (x2, y2) of a cubic
    /// Bézier from (0, 0) to (1, 1), as in CSS and most editors. FFmpeg cannot solve the curve
    /// per frame, so it is sampled here into 16 straight pieces (invisible at video speeds).
    /// Also gives a plain-language description of the curve for the screen reader.
    /// </summary>
    public static class BezierEasing
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        private const int Pieces = 16;

        /// <summary>Ready-made curves: key → handles.</summary>
        public static readonly (string Key, double X1, double Y1, double X2, double Y2)[] Presets =
        {
            ("ease", 0.25, 0.1, 0.25, 1.0),
            ("ease_in", 0.42, 0.0, 1.0, 1.0),
            ("ease_out", 0.0, 0.0, 0.58, 1.0),
            ("ease_in_out", 0.42, 0.0, 0.58, 1.0),
            ("strong_in", 0.7, 0.0, 0.84, 0.0),
            ("strong_out", 0.16, 1.0, 0.3, 1.0),
            ("overshoot", 0.34, 1.56, 0.64, 1.0),
            ("anticipate", 0.36, 0.0, 0.66, -0.56),
            ("back_and_forth", 0.68, -0.6, 0.32, 1.6),
            ("slow_middle", 0.1, 0.7, 0.9, 0.3),
        };

        public static bool TryParse(string curve, out double x1, out double y1, out double x2, out double y2)
        {
            x1 = 0.42; y1 = 0; x2 = 0.58; y2 = 1;
            var p = (curve ?? "").Split(new[] { ' ', ';' }, StringSplitOptions.RemoveEmptyEntries);
            if (p.Length != 4) return false;
            var v = new double[4];
            for (int i = 0; i < 4; i++)
                if (!double.TryParse(p[i].Replace(',', '.'), NumberStyles.Float, Inv, out v[i])) return false;
            x1 = Math.Clamp(v[0], 0, 1); y1 = Math.Clamp(v[1], -1, 2); x2 = Math.Clamp(v[2], 0, 1); y2 = Math.Clamp(v[3], -1, 2);
            return true;
        }

        public static string Format(double x1, double y1, double x2, double y2) =>
            string.Join(" ", new[] { x1, y1, x2, y2 }.Select(v => Math.Round(v, 3).ToString("0.###", Inv)));

        /// <summary>The eased value (0 … 1, may overshoot) for progress u (0 … 1).</summary>
        public static double Value(double x1, double y1, double x2, double y2, double u)
        {
            u = Math.Clamp(u, 0, 1);
            // find s with x(s) = u (x is monotonic for 0 ≤ x1, x2 ≤ 1): Newton, then bisection
            double s = u;
            for (int i = 0; i < 8; i++)
            {
                double x = Bez(x1, x2, s) - u, dx = DBez(x1, x2, s);
                if (Math.Abs(x) < 1e-6) return Bez(y1, y2, s);
                if (Math.Abs(dx) < 1e-6) break;
                s = Math.Clamp(s - x / dx, 0, 1);
            }
            double lo = 0, hi = 1; s = u;
            for (int i = 0; i < 40; i++)
            {
                double x = Bez(x1, x2, s);
                if (Math.Abs(x - u) < 1e-6) break;
                if (x < u) lo = s; else hi = s;
                s = (lo + hi) / 2;
            }
            return Bez(y1, y2, s);
        }

        private static double Bez(double a, double b, double s) => 3 * a * (1 - s) * (1 - s) * s + 3 * b * (1 - s) * s * s + s * s * s;
        private static double DBez(double a, double b, double s) => 3 * a * (1 - s) * (1 - s) + 6 * (b - a) * (1 - s) * s + 3 * (1 - b) * s * s;

        /// <summary>FFmpeg expression of the curve for the progress expression <paramref name="u"/> (0 … 1).</summary>
        public static string Expr(string curve, string u)
        {
            if (!TryParse(curve, out double x1, out double y1, out double x2, out double y2)) return u;
            string N(double v) => v.ToString("0.#####", Inv);
            // nested pieces from the end: if(lt(u,k/16), straight piece, …)
            string e = N(Value(x1, y1, x2, y2, 1));
            for (int k = Pieces - 1; k >= 0; k--)
            {
                double a = (double)k / Pieces, b = (double)(k + 1) / Pieces;
                double va = Value(x1, y1, x2, y2, a), vb = Value(x1, y1, x2, y2, b);
                string seg = $"{N(va)}+({N(vb - va)})*(({u})-{N(a)})*{Pieces}";
                e = $"if(lt({u},{N(b)}),{seg},{e})";
            }
            return "(" + e + ")";
        }

        /// <summary>A short spoken description: how it starts, the middle, how it ends, and any overshoot.</summary>
        public static string Describe(string curve)
        {
            string T(string k) => LanguageManager.GetText(k, LanguageManager.CurrentLanguage ?? "en");
            if (!TryParse(curve, out double x1, out double y1, out double x2, out double y2)) return T("bez_desc_even");
            double v10 = Value(x1, y1, x2, y2, 0.1), v50 = Value(x1, y1, x2, y2, 0.5), v90 = Value(x1, y1, x2, y2, 0.9);
            var parts = new List<string>
            {
                T(v10 < 0.06 ? "bez_start_slow" : v10 > 0.16 ? "bez_start_fast" : "bez_start_even"),
                T(v50 < 0.4 ? "bez_mid_behind" : v50 > 0.6 ? "bez_mid_ahead" : "bez_mid_even"),
                T(v90 > 0.94 ? "bez_end_slow" : v90 < 0.84 ? "bez_end_fast" : "bez_end_even"),
            };
            double max = 0, min = 0;
            for (int i = 0; i <= 50; i++) { double v = Value(x1, y1, x2, y2, i / 50.0); max = Math.Max(max, v); min = Math.Min(min, v); }
            if (min < -0.02) parts.Add(string.Format(T("bez_back_first"), Math.Round(-min * 100)));
            if (max > 1.02) parts.Add(string.Format(T("bez_overshoot"), Math.Round((max - 1) * 100)));
            return string.Join(", ", parts) + ".";
        }
    }
}
