using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace UltraVideoEditor
{
    /// <summary>
    /// v2.1 — understanding spoken commands ("iseci ovde", "pusti od drugog stiha",
    /// "go to clip five", "pomeri ovaj klip na refren"). Works on the text Whisper heard, in
    /// Serbian (Latin or Cyrillic), English and German, without the internet. What the rules do
    /// not understand can be passed to the local AI (see MainWindow.Voice.cs).
    /// </summary>
    public static class VoiceCommands
    {
        public enum Kind
        {
            None, Play, Pause, PlayMix, Cut, Undo, Redo, Save, Marker, Delete, WhereAmI,
            GoToClip, NextClip, PreviousClip, GoToStart, GoToEnd, GoToTime, PlayFrom, MoveTo,
            Louder, Quieter, Export, Check, Help, Describe,
            LyricShot, LyricAuto   // v2.1: montage by lyric line
        }

        public sealed class Command
        {
            public Kind Kind;
            public int Number;          // clip number, verse number …
            public double Seconds;      // for GoToTime
            public string Target = "";  // words to look for: "refren", "drugi stih", a lyric line
            public string Shot = "";    // LyricShot: which shot ("kadar ulice", "klip 4")
            public override string ToString() => $"{Kind} {Number} {Seconds} {Target}".Trim();
        }

        /// <summary>The command ids the local AI may answer with (Kind names, lower case).</summary>
        public static readonly string[] AiKinds = Enum.GetNames(typeof(Kind)).Where(n => n != "None").Select(n => n.ToLowerInvariant()).ToArray();

        // ── words ─────────────────────────────────────────────────────────────
        private static readonly Dictionary<string, int> NumberWords = new(StringComparer.Ordinal)
        {
            // Serbian (cardinal and ordinal, the usual case endings), English, German
            ["jedan"] = 1, ["jedna"] = 1, ["jedno"] = 1, ["prvi"] = 1, ["prvog"] = 1, ["prvom"] = 1, ["prva"] = 1, ["prve"] = 1, ["prvu"] = 1,
            ["dva"] = 2, ["dve"] = 2, ["drugi"] = 2, ["drugog"] = 2, ["drugom"] = 2, ["druga"] = 2, ["druge"] = 2, ["drugu"] = 2,
            ["tri"] = 3, ["treci"] = 3, ["treceg"] = 3, ["trecem"] = 3, ["treca"] = 3, ["trece"] = 3, ["trecu"] = 3,
            ["cetiri"] = 4, ["cetvrti"] = 4, ["cetvrtog"] = 4, ["cetvrta"] = 4, ["cetvrtu"] = 4,
            ["pet"] = 5, ["peti"] = 5, ["petog"] = 5, ["peta"] = 5, ["petu"] = 5,
            ["sest"] = 6, ["sesti"] = 6, ["sestog"] = 6, ["sesta"] = 6, ["sestu"] = 6,
            ["sedam"] = 7, ["sedmi"] = 7, ["sedmog"] = 7, ["sedma"] = 7, ["sedmu"] = 7,
            ["osam"] = 8, ["osmi"] = 8, ["osmog"] = 8, ["osma"] = 8, ["osmu"] = 8,
            ["devet"] = 9, ["deveti"] = 9, ["devetog"] = 9, ["deveta"] = 9, ["devetu"] = 9,
            ["deset"] = 10, ["deseti"] = 10, ["desetog"] = 10, ["deseta"] = 10, ["desetu"] = 10,
            ["jedanaest"] = 11, ["dvanaest"] = 12, ["trinaest"] = 13, ["cetrnaest"] = 14, ["petnaest"] = 15,
            ["dvadeset"] = 20, ["trideset"] = 30, ["cetrdeset"] = 40, ["pedeset"] = 50,
            ["one"] = 1, ["first"] = 1, ["two"] = 2, ["second"] = 2, ["three"] = 3, ["third"] = 3, ["four"] = 4, ["fourth"] = 4,
            ["five"] = 5, ["fifth"] = 5, ["six"] = 6, ["sixth"] = 6, ["seven"] = 7, ["seventh"] = 7, ["eight"] = 8, ["eighth"] = 8,
            ["nine"] = 9, ["ninth"] = 9, ["ten"] = 10, ["tenth"] = 10, ["eleven"] = 11, ["twelve"] = 12, ["fifteen"] = 15,
            ["twenty"] = 20, ["thirty"] = 30, ["forty"] = 40, ["fifty"] = 50,
            ["eins"] = 1, ["erste"] = 1, ["ersten"] = 1, ["zwei"] = 2, ["zweite"] = 2, ["zweiten"] = 2, ["drei"] = 3, ["dritte"] = 3, ["dritten"] = 3,
            ["vier"] = 4, ["vierte"] = 4, ["vierten"] = 4, ["funf"] = 5, ["funfte"] = 5, ["funften"] = 5, ["sechs"] = 6, ["sechste"] = 6,
            ["sieben"] = 7, ["siebte"] = 7, ["acht"] = 8, ["achte"] = 8, ["neun"] = 9, ["neunte"] = 9, ["zehn"] = 10, ["zehnte"] = 10,
            ["zwanzig"] = 20, ["dreissig"] = 30, ["vierzig"] = 40, ["funfzig"] = 50,
        };

        /// <summary>Lower case, no punctuation, Cyrillic to Latin, no diacritics (č → c, ß → ss, ü → u); "1:20" becomes "1 tq 20".</summary>
        public static string Normalize(string text)
        {
            string s = Regex.Replace((text ?? "").Replace("ß", "ss"), @"(\d)\s*[:.]\s*(\d)", "$1 tq $2");
            return SerbianText.Normalize(s);
        }

        private static bool Has(string s, params string[] words) =>
            words.Any(w => Regex.IsMatch(s, $@"(^| ){Regex.Escape(w)}( |$)"));

        private static bool Starts(string s, params string[] words) =>
            words.Any(w => s == w || s.StartsWith(w + " ", StringComparison.Ordinal));

        /// <summary>The first number in the text (digits or a number word), or 0.</summary>
        public static int FirstNumber(string s)
        {
            var m = Regex.Match(s, @"\b(\d{1,4})\b");
            if (m.Success) return int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
            int total = 0;
            foreach (var w in s.Split(' '))
                if (NumberWords.TryGetValue(w, out int n))
                {
                    if (total >= 20 && n < 10) return total + n;   // "dvadeset pet"
                    if (total > 0) return total;
                    total = n;
                }
            return total;
        }

        /// <summary>A time like "1:20", "80 sekundi", "jedan minut i dvadeset sekundi", "2 minutes", or -1.</summary>
        public static double TimeIn(string s)
        {
            var mmss = Regex.Match(s, @"\b(\d{1,2}) tq (\d{2})\b");
            if (mmss.Success) return int.Parse(mmss.Groups[1].Value, CultureInfo.InvariantCulture) * 60 + int.Parse(mmss.Groups[2].Value, CultureInfo.InvariantCulture);
            double total = 0; bool any = false;
            var parts = Regex.Matches(s, @"(\d+(?: tq \d+)?|[a-z]+)\s+(minut\w*|min|sekund\w*|sek|second\w*|sec|s|minute\w*)\b");
            foreach (Match p in parts)
            {
                string num = p.Groups[1].Value;
                double v = double.TryParse(num.Replace(" tq ", "."), NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ? d
                         : NumberWords.TryGetValue(num, out int w) ? w : -1;
                if (v < 0) continue;
                // "dvadeset pet sekundi": a tens word just before
                var before = s.Substring(0, p.Index).TrimEnd().Split(' ').LastOrDefault();
                if (before != null && NumberWords.TryGetValue(before, out int tens) && tens >= 20 && v < 10) v += tens;
                total += p.Groups[2].Value.StartsWith("min") ? v * 60 : v;
                any = true;
            }
            return any ? total : -1;
        }

        /// <summary>Understands the heard text, or returns Kind.None.</summary>
        public static Command Parse(string heard)
        {
            string s = Normalize(heard);
            var c = new Command();
            if (s.Length == 0) return c;

            // most specific first
            // v2.1 montage by lyric line: "na stih idem kroz grad stavi kadar ulice",
            // "stavi klip 4 na stih idem kroz grad", "on the line ... put ...", "auf die Zeile ... setze ..."
            if (LyricShotParts(s, out string lyric, out string shot))
            { c.Kind = Kind.LyricShot; c.Target = lyric; c.Shot = shot; c.Number = FirstNumber(lyric); return c; }
            if ((Has(s, "napravi", "slozi", "make", "build", "mach", "erstelle") || s.Contains("izaberi kadrove") || s.Contains("choose shots")) &&
                (s.Contains("stih") || s.Contains("lyric") || s.Contains("zeile") || s.Contains("text")))
            { c.Kind = Kind.LyricAuto; return c; }

            if (Has(s, "pomoc", "help", "hilfe") || s.Contains("sta mogu") || s.Contains("what can i")) { c.Kind = Kind.Help; return c; }
            if (Has(s, "ponisti", "undo", "ruckgangig") || s.Contains("vrati izmen")) { c.Kind = Kind.Undo; return c; }
            if (Has(s, "redo", "wiederholen") || s.Contains("ponovi izmenu") || Starts(s, "ponovi")) { c.Kind = Kind.Redo; return c; }
            if (Has(s, "sacuvaj", "snimi projekat", "save", "speichern", "speichere")) { c.Kind = Kind.Save; return c; }
            if (Has(s, "izvezi", "eksportuj", "export", "exportiere", "exportieren", "renderuj", "render")) { c.Kind = Kind.Export; return c; }
            if (s.Contains("proveri") || s.Contains("provera") || s.Contains("check") || s.Contains("prufe") || s.Contains("prufen")) { c.Kind = Kind.Check; return c; }
            if (Has(s, "gde sam", "where am i", "wo bin ich") || s.Contains("gde sam")) { c.Kind = Kind.WhereAmI; return c; }
            if (Has(s, "opisi", "describe", "beschreibe") || s.Contains("sta se vidi") || s.Contains("what is on")) { c.Kind = Kind.Describe; return c; }
            if (Has(s, "marker", "markera", "oznaku", "oznaka", "markierung")) { c.Kind = Kind.Marker; return c; }
            if (Has(s, "iseci", "isecii", "seci", "preseci", "rez", "cut", "split", "schneide", "schneiden", "teilen")) { c.Kind = Kind.Cut; return c; }
            if (Has(s, "obrisi", "izbrisi", "ukloni", "delete", "remove", "losche", "loschen", "entferne")) { c.Kind = Kind.Delete; return c; }
            if (Has(s, "jace", "glasnije", "pojacaj", "louder", "lauter")) { c.Kind = Kind.Louder; return c; }
            if (Has(s, "tise", "smanji", "utisaj", "quieter", "softer", "leiser")) { c.Kind = Kind.Quieter; return c; }

            // move the selected clip: "pomeri ovaj klip na refren", "move this clip to chorus"
            if (Has(s, "pomeri", "premesti", "prebaci", "move", "verschiebe", "verschieben"))
            {
                c.Kind = Kind.MoveTo;
                c.Target = AfterAny(s, " na ", " ispred ", " pre ", " to ", " before ", " auf ", " vor ", " nach ");
                c.Number = FirstNumber(c.Target);
                return c;
            }

            // play from: "pusti od drugog stiha", "play from the chorus", "spiele ab refrain"
            bool play = Has(s, "pusti", "pustaj", "sviraj", "play", "spiele", "spiel", "abspielen", "abspiele");
            string from = AfterAny(s, " od ", " from ", " ab ", " von ");
            if (play && from.Length > 0)
            {
                double t = TimeIn(from);
                if (t >= 0) { c.Kind = Kind.GoToTime; c.Seconds = t; c.Target = "play"; return c; }
                c.Kind = Kind.PlayFrom; c.Target = from; c.Number = FirstNumber(from); return c;
            }
            if (play && (Has(s, "montazu", "montaza", "sve", "ceo", "celu", "timeline", "montage", "alles", "everything", "mix")))
            { c.Kind = Kind.PlayMix; return c; }

            if (Has(s, "pauza", "pauziraj", "stani", "stop", "stoj", "pause", "halt", "anhalten")) { c.Kind = Kind.Pause; return c; }
            if (play) { c.Kind = Kind.Play; return c; }

            // navigation
            if (Has(s, "sledeci", "sledeca", "naredni", "next", "nachste", "nachster", "weiter")) { c.Kind = Kind.NextClip; return c; }
            if (Has(s, "prethodni", "prethodna", "previous", "back", "vorherige", "vorheriger")) { c.Kind = Kind.PreviousClip; return c; }
            if (Has(s, "pocetak", "pocetku", "start", "beginning", "anfang")) { c.Kind = Kind.GoToStart; return c; }
            if (Has(s, "kraj", "kraju", "end", "ende")) { c.Kind = Kind.GoToEnd; return c; }
            if (Has(s, "idi", "skoci", "go", "jump", "gehe", "geh", "springe") || Has(s, "klip", "clip", "klipu"))
            {
                double t = TimeIn(s);
                if (t >= 0) { c.Kind = Kind.GoToTime; c.Seconds = t; return c; }
                int n = FirstNumber(s);
                if (n > 0) { c.Kind = Kind.GoToClip; c.Number = n; return c; }
            }
            return c;
        }

        private static readonly string[] LineWords = { " stih ", " stihu ", " line ", " lyric ", " zeile ", " textzeile " };
        private static readonly string[] PutWords = { " stavi ", " postavi ", " ubaci ", " put ", " place ", " use ", " setze ", " lege ", " nimm " };

        /// <summary>Splits "na stih X stavi Y" / "stavi Y na stih X" (and English, German) into the line and the shot.</summary>
        public static bool LyricShotParts(string normalized, out string lyric, out string shot)
        {
            lyric = shot = "";
            string s = " " + normalized + " ";
            int li = -1, lw = 0;
            foreach (var w in LineWords) { int i = s.IndexOf(w, StringComparison.Ordinal); if (i >= 0 && (li < 0 || i < li)) { li = i; lw = w.Length; } }
            int pi = -1, pw = 0;
            foreach (var w in PutWords) { int i = s.IndexOf(w, StringComparison.Ordinal); if (i >= 0 && (pi < 0 || i < pi)) { pi = i; pw = w.Length; } }
            if (li < 0 || pi < 0) return false;
            string[] glue = { " na ", " on ", " the ", " auf ", " die ", " der ", " to " };
            string Clean(string x)
            {
                x = " " + x.Trim() + " ";
                bool again = true;
                while (again)
                {
                    again = false;
                    foreach (var g in glue)
                    {
                        if (x.EndsWith(g, StringComparison.Ordinal)) { x = x.Substring(0, x.Length - g.Length + 1); again = true; }
                        if (x.StartsWith(g, StringComparison.Ordinal)) { x = x.Substring(g.Length - 1); again = true; }
                    }
                }
                return x.Trim();
            }
            // the words share their spaces: " stih " and " stavi " can touch
            string Between(int from, int to) => to > from ? s.Substring(from, to - from) : "";
            if (li < pi)
            {
                lyric = Clean(Between(li + lw, pi + 1));
                if (lyric.Length == 0) lyric = Clean(s.Substring(0, li + 1));   // "na treci stih stavi more": the number is before the word
                shot = Clean(s.Substring(Math.Min(s.Length, pi + pw - 1)));
            }
            else
            {
                shot = Clean(Between(pi + pw - 1, li + 1));
                lyric = Clean(s.Substring(Math.Min(s.Length, li + lw - 1)));
            }
            return lyric.Length > 0 && shot.Length > 0;
        }

        private static string AfterAny(string s, params string[] seps)
        {
            string padded = " " + s + " ";
            int best = -1; string sep = null;
            foreach (var x in seps)
            {
                int i = padded.IndexOf(x, StringComparison.Ordinal);
                if (i >= 0 && (best < 0 || i < best)) { best = i; sep = x; }
            }
            return best < 0 ? "" : padded.Substring(best + sep.Length).Trim();
        }

        // ── finding a place on the timeline ───────────────────────────────────
        private static readonly string[] ChorusWords = { "refren", "refrena", "refrenu", "chorus", "refrain" };
        private static readonly string[] VerseWords = { "stih", "stiha", "stihu", "strofa", "strofe", "strofu", "verse", "strophe", "vers" };
        private static readonly string[] IntroWords = { "uvod", "uvoda", "intro" };
        private static readonly string[] OutroWords = { "kraj", "odjava", "outro", "ende", "abspann" };

        /// <summary>
        /// The clip a spoken place means: "refren", "drugi stih", "uvod", "klip 4", or words from
        /// a clip's name (a lyric line). Clips are the picture clips in timeline order.
        /// </summary>
        public static TimelineItem FindTarget(string target, IList<TimelineItem> ordered)
        {
            string t = Normalize(target);
            if (t.Length == 0 || ordered == null || ordered.Count == 0) return null;
            int n = FirstNumber(t);
            string Name(TimelineItem i) => Normalize(ClipNames.Display(i.Name) + " " + i.Name + " " + (i.TextOverlay?.Text ?? ""));

            if (Has(t, "klip", "klipa", "klipu", "clip", "slika", "sliku", "slike") && n > 0 && n <= ordered.Count) return ordered[n - 1];
            if (ChorusWords.Any(w => Has(t, w)))
            {
                var hits = ordered.Where(i => ChorusWords.Any(w => Name(i).Contains(w))).ToList();
                return hits.Count == 0 ? null : hits[Math.Clamp((n > 0 ? n : 1) - 1, 0, hits.Count - 1)];
            }
            if (VerseWords.Any(w => Has(t, w)))
            {
                var hits = ordered.Where(i => VerseWords.Any(w => Name(i).Contains(w))).ToList();
                if (hits.Count > 0) return hits[Math.Clamp((n > 0 ? n : 1) - 1, 0, hits.Count - 1)];
                return null;
            }
            if (IntroWords.Any(w => Has(t, w))) return ordered.FirstOrDefault(i => IntroWords.Any(w => Name(i).Contains(w))) ?? ordered[0];
            if (OutroWords.Any(w => Has(t, w))) return ordered.LastOrDefault(i => OutroWords.Any(w => Name(i).Contains(w))) ?? ordered[^1];
            if (n > 0 && n <= ordered.Count && t.Split(' ').Length <= 2) return ordered[n - 1];

            // words from a clip's name: the clip sharing the most words (at least half of them)
            var words = t.Split(' ').Where(w => w.Length > 2).ToArray();
            if (words.Length == 0) return null;
            TimelineItem best = null; int bestHits = 0;
            foreach (var i in ordered)
            {
                string name = Name(i);
                int hits = words.Count(w => name.Contains(w));
                if (hits > bestHits) { bestHits = hits; best = i; }
            }
            return bestHits * 2 >= words.Length ? best : null;
        }
    }
}
