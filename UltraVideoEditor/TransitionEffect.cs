using System;

namespace UltraVideoEditor
{
    public enum TransitionType
    {
        None,
        Fade,
        Crossfade,
        SlideLeft,
        SlideRight,
        SlideUp,
        SlideDown,
        WipeLeft,
        WipeRight,
        WipeUp,
        WipeDown,
        ZoomIn,
        ZoomOut
    }

    public class TransitionEffect
    {
        public string Name { get; set; }
        public TransitionType Type { get; set; }
        public string XfadeName { get; set; }
        public string Category { get; set; }
        public string Description { get; set; }
        public double Duration { get; set; } = 1.0;
        public int ClipIndex1 { get; set; }
        public int ClipIndex2 { get; set; }

        public string EffectiveXfadeName =>
            !string.IsNullOrWhiteSpace(XfadeName) && RenderEngine.IsValidXfade(XfadeName)
                ? XfadeName
                : ToXfadeName(Type);

        public string Icon => Type switch
        {
            TransitionType.Fade      => "🌅",
            TransitionType.Crossfade => "🔄",
            TransitionType.SlideLeft  => "⬅️",
            TransitionType.SlideRight => "➡️",
            TransitionType.SlideUp    => "⬆️",
            TransitionType.SlideDown  => "⬇️",
            TransitionType.WipeLeft   => "🧹",
            TransitionType.WipeRight  => "🧹",
            TransitionType.ZoomIn     => "🔍➕",
            TransitionType.ZoomOut    => "🔍➖",
            _ => "📄"
        };

        /// <summary>
        /// v1.4 — FFmpeg xfade name for a transition type. "zoom" (used before) is not a valid
        /// xfade transition and made the whole crossfade pass fail.
        /// Fade In/Out = through black; Crossfade = the two clips blend.
        /// </summary>
        public static string ToXfadeName(TransitionType t) => t switch
        {
            TransitionType.Fade       => "fadeblack",
            TransitionType.Crossfade  => "fade",
            TransitionType.SlideLeft  => "slideleft",
            TransitionType.SlideRight => "slideright",
            TransitionType.SlideUp    => "slideup",
            TransitionType.SlideDown  => "slidedown",
            TransitionType.WipeLeft   => "wipeleft",
            TransitionType.WipeRight  => "wiperight",
            TransitionType.WipeUp     => "wipeup",
            TransitionType.WipeDown   => "wipedown",
            TransitionType.ZoomIn     => "zoomin",
            TransitionType.ZoomOut    => "circleclose",
            _ => "fade"
        };

        public string FFmpegFilter
        {
            get
            {
                string d = Duration.ToString(System.Globalization.CultureInfo.InvariantCulture);
                return $"xfade=transition={EffectiveXfadeName}:duration={d}:offset={d}";
            }
        }

        public string AudioCrossfadeFilter =>
            $"acrossfade=d={Duration.ToString(System.Globalization.CultureInfo.InvariantCulture)}:c1=1:c2=1";

        /// <summary>
        /// Bira tip tranzicije na osnovu energije scene i sezone.
        /// Energy 1-2 (slow): mekani fade — ne remeti mirne scene.
        /// Energy 3 (standard): alternating wipe and crossfade — provides rhythm.
        /// Energy 4-5 (fast): slide/wipe — prati akciju.
        /// Sezona winter: preferira slidedown (kao snijeg koji pada).
        /// Sezona spring/summer: preferira slideup (rast, energija).
        /// Seed is based on clip index — deterministic but varied.
        /// </summary>
        public static TransitionType PickForEnergy(int energy, string season, int clipIndex)
        {
            int seed = clipIndex * 7 + energy * 13;
            // We don't use Random(seed) because C# Random is not guaranteed to be the same between sessions,
            // ali seed % N daje stabilan, raznovrstan odabir koji nije uvijek isti.

            if (energy <= 2)
            {
                // Tihe scene — samo fade, nikad slide/wipe
                return TransitionType.Fade;
            }
            else if (energy == 3)
            {
                // Standard scenes — 4 options, alternating
                var options = new[]
                {
                    TransitionType.Crossfade,
                    TransitionType.WipeLeft,
                    TransitionType.WipeRight,
                    TransitionType.Fade
                };
                // Sezonska modulacija
                if (season == "spring" || season == "summer")
                {
                    options = new[]
                    {
                        TransitionType.WipeLeft,
                        TransitionType.WipeRight,
                        TransitionType.SlideUp,
                        TransitionType.Crossfade
                    };
                }
                else if (season == "winter")
                {
                    options = new[]
                    {
                        TransitionType.Fade,
                        TransitionType.SlideDown,
                        TransitionType.WipeLeft,
                        TransitionType.Crossfade
                    };
                }
                return options[seed % options.Length];
            }
            else
            {
                // Energetic scenes — dynamic slides
                var options = new[]
                {
                    TransitionType.SlideLeft,
                    TransitionType.SlideRight,
                    TransitionType.WipeLeft,
                    TransitionType.WipeRight,
                    TransitionType.ZoomIn
                };
                if (season == "winter")
                {
                    options = new[]
                    {
                        TransitionType.SlideLeft,
                        TransitionType.SlideRight,
                        TransitionType.SlideDown,
                        TransitionType.WipeLeft,
                        TransitionType.WipeRight
                    };
                }
                return options[seed % options.Length];
            }
        }
    }
}
