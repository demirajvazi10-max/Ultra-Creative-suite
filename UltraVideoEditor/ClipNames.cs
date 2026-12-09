using System.Text.RegularExpressions;

namespace UltraVideoEditor
{
    /// <summary>
    /// v2.1 — names the program gives clips ("Outro text: …", "🎵 Uvod - instrumental",
    /// "… (deo 2)") are shown and spoken in the program's language. The stored name stays as
    /// it is, because the render recognises some clips by it ("Intro text:", "Title:"), and old
    /// projects keep working; only what you see and hear is translated.
    /// </summary>
    public static class ClipNames
    {
        // stored prefix → text key (the rest of the name follows the translated prefix)
        private static readonly (string Prefix, string Key)[] Prefixes =
        {
            ("Intro text: ", "cn_intro_text"), ("Outro text: ", "cn_outro_text"), ("Title: ", "cn_title"),
            ("Animation: ", "cn_animation"), ("Anim: ", "cn_animation"), ("AI: ", "cn_ai_picture"),
            ("Audio: ", "cn_audio"), ("🔊 Tranzicija: ", "cn_transition_sound"), ("🌳 Ambient sound: ", "cn_ambient"),
            ("🔊 Video Engine: ", "cn_video_engine"),
        };

        // whole stored names → text key
        private static readonly Dictionary<string, string> Whole = new(StringComparer.Ordinal)
        {
            ["AI Voice"] = "cn_ai_voice", ["🎵 AI-generated music"] = "cn_ai_music", ["Logo kanala"] = "cn_channel_logo",
            ["Channel logo - Growing with Iskra"] = "cn_channel_logo", ["🎵 Uvod - instrumental"] = "cn_intro_instr",
            ["🎵 Uvod - nastavak"] = "cn_intro_cont", ["🎵 Outro - instrumental"] = "cn_outro_instr",
            ["🎵 Outro - end"] = "cn_outro_end", ["🎵 Outro - fadeout"] = "cn_outro_fade",
        };

        private static readonly Regex PartSuffix = new(@"^(.*) \((?:deo|part|Teil) (\d+)\)$", RegexOptions.Compiled);

        /// <summary>The name as it should be shown and spoken now.</summary>
        public static string Display(string stored)
        {
            if (string.IsNullOrEmpty(stored)) return stored ?? "";
            string name = stored;
            int bar = name.IndexOf('|');           // "🎵 Outro - end|fadeout=1": the tag is not part of the name
            if (bar > 0) name = name.Substring(0, bar);

            var m = PartSuffix.Match(name);
            if (m.Success) return LanguageManager.F("cn_part", Display(m.Groups[1].Value), m.Groups[2].Value);

            if (Whole.TryGetValue(name, out var key)) return LanguageManager.T(key);
            foreach (var (prefix, k) in Prefixes)
                if (name.StartsWith(prefix, StringComparison.Ordinal))
                    return LanguageManager.T(k) + ": " + name.Substring(prefix.Length);
            return name;
        }
    }
}
