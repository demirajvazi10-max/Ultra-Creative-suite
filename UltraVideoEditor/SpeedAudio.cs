using System.Globalization;

namespace UltraVideoEditor
{
    /// <summary>
    /// v2.1 — the sound of a clip whose speed was changed (Ctrl+Alt+S). Before, such clips were
    /// silent in the export and in the sound-only preview. The sound now follows the picture:
    /// faster or slower, with the pitch kept (FFmpeg's atempo). Clips with a speed ramp
    /// (speed changing inside the clip) stay silent, as in most editors.
    /// </summary>
    public static class SpeedAudio
    {
        /// <summary>The clip's constant speed (1 = normal), limited to 0.25–4.</summary>
        public static double SpeedOf(TimelineItem item) =>
            Math.Clamp(item?.VideoEffect?.Speed is double s && s > 0.01 ? s : 1.0, 0.25, 4.0);

        /// <summary>True when the clip's sound can be heard (no speed ramp).</summary>
        public static bool CanPlay(TimelineItem item) => item != null && !SpeedRamp.Has(item);

        /// <summary>Seconds of the source file the clip uses on the timeline.</summary>
        public static double SourceLength(TimelineItem item) => Math.Max(0.05, (item?.Duration ?? 0) * SpeedOf(item));

        /// <summary>
        /// The atempo chain for the clip's speed, or "" at normal speed. atempo accepts
        /// 0.5–2 per stage in every FFmpeg version, so 4× is "atempo=2,atempo=2".
        /// </summary>
        public static string Tempo(TimelineItem item)
        {
            double s = SpeedOf(item);
            if (Math.Abs(s - 1.0) < 0.001) return "";
            var parts = new List<string>();
            while (s > 2.0) { parts.Add("atempo=2"); s /= 2.0; }
            while (s < 0.5) { parts.Add("atempo=0.5"); s /= 0.5; }
            parts.Add("atempo=" + s.ToString("0.#####", CultureInfo.InvariantCulture));
            return string.Join(",", parts);
        }
    }
}
