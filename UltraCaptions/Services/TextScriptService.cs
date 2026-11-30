using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UltraCaptions.Models;

namespace UltraCaptions.Services
{
    /// <summary>
    /// Reads captions from a plain .txt file. Understands:
    ///  - lines with a time in front: "00:31.0 | text", "01:02:03.5 | text", "[00:31] text", "00:31 text"
    ///    (the "mm:ss.s | text" form is what Ultra Audio Description Maker writes);
    ///  - lines without any time: every non-empty line becomes one caption line with no time yet,
    ///    to be timed by hand with [ and ] while the media plays.
    /// A line's end is set just before the next line starts, but never longer than the time
    /// needed to read it (about 15 characters a second, at least 1.5 s).
    /// </summary>
    public static class TextScriptService
    {
        private static readonly Regex Timed = new(
            @"^\s*\[?\s*(?:(\d{1,2}):)?(\d{1,2}):(\d{2})(?:[.,](\d{1,3}))?\s*\]?\s*(?:\||-|–|—|:)?\s*(.+)$",
            RegexOptions.Compiled);

        /// <summary>True when at least one line had a time.</summary>
        public static List<CaptionEntry> Import(string path, out bool hadTimes)
        {
            var timed = new List<(TimeSpan start, string text)>();
            var plain = new List<string>();

            foreach (var raw in File.ReadAllLines(path))
            {
                string line = raw.Trim();
                if (line.Length == 0) continue;
                var m = Timed.Match(line);
                if (m.Success)
                {
                    int h = m.Groups[1].Success ? int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) : 0;
                    int min = int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
                    int sec = int.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture);
                    double frac = m.Groups[4].Success ? double.Parse("0." + m.Groups[4].Value, CultureInfo.InvariantCulture) : 0;
                    timed.Add((new TimeSpan(0, h, min, sec) + TimeSpan.FromSeconds(frac), m.Groups[5].Value.Trim()));
                }
                else plain.Add(line);
            }

            hadTimes = timed.Count > 0;
            if (!hadTimes)
                return plain.Select(t => new CaptionEntry { Start = TimeSpan.Zero, End = TimeSpan.Zero, Text = t }).ToList();

            timed = timed.OrderBy(t => t.start).ToList();
            var result = new List<CaptionEntry>();
            for (int i = 0; i < timed.Count; i++)
            {
                var (start, text) = timed[i];
                var reading = TimeSpan.FromSeconds(Math.Max(1.5, text.Length / 15.0));
                var end = start + reading;
                if (i + 1 < timed.Count)
                {
                    var beforeNext = timed[i + 1].start - TimeSpan.FromMilliseconds(100);
                    if (beforeNext < end) end = beforeNext > start ? beforeNext : start;
                }
                result.Add(new CaptionEntry { Start = start, End = end, Text = text });
            }
            return result;
        }
    }
}
