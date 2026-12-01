using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using NAudio.Wave;
using UltraCaptions.Models;
using Whisper.net;

namespace UltraCaptions.Services
{
    /// <summary>
    /// Local Whisper transcription - no internet after the first run, no API key, no Python.
    /// Runs whisper.cpp inside the app (Whisper.net). The first time, the speech model is
    /// downloaded once into %LOCALAPPDATA%\UltraCaptions\models; after that everything stays on
    /// the computer. The media file is first turned into the 16 kHz mono WAV that Whisper needs,
    /// with Windows' own decoders (MP4, MOV, MP3, M4A, WAV and more).
    /// </summary>
    public static class AITranscription
    {
        // The full large-v3 model, compressed (q5_0, about 1.1 GB, downloaded once): the most accurate
        // Whisper model, clearly better than "small" and "turbo" for Serbian and for speech over music.
        // Slower than turbo on the processor, which is the accepted price for accuracy.
        private const string ModelName = "ggml-large-v3-q5_0.bin";
        private const string ModelUrl = "https://huggingface.co/ggerganov/whisper.cpp/resolve/main/ggml-large-v3-q5_0.bin";
        // models used before; deleted once the new one is in place, to free the space
        private static readonly string[] OldModelNames = { "ggml-small.bin", "ggml-large-v3-turbo-q5_0.bin" };

        private static string ModelDir => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "UltraCaptions", "models");

        public static string ModelPath => Path.Combine(ModelDir, ModelName);

        public static bool IsModelDownloaded => File.Exists(ModelPath);

        /// <summary>
        /// Transcribes a media file and returns one CaptionEntry per spoken segment, with start and
        /// end times filled in. <paramref name="status"/> receives short, already-translated
        /// progress messages that are fit to be read out by a screen reader.
        /// </summary>
        public static async Task<List<CaptionEntry>> TranscribeAsync(string mediaPath, IProgress<string> status,
                                                                     string language = "auto", CancellationToken ct = default)
        {
            if (!File.Exists(mediaPath))
                throw new InvalidOperationException(L.T("The media file was not found."));

            await EnsureModelAsync(status, ct);

            status.Report(L.T("Preparing the audio..."));
            string wav = Path.Combine(Path.GetTempPath(), "UltraCaptions_" + Guid.NewGuid().ToString("N") + ".wav");
            try
            {
                await Task.Run(() => ConvertTo16kMono(mediaPath, wav), ct);

                status.Report(L.T("Transcribing... 0%"));
                var result = new List<CaptionEntry>();
                int lastReported = -1;

                using var factory = WhisperFactory.FromPath(ModelPath);
                using var processor = factory.CreateBuilder()
                    .WithLanguage(string.IsNullOrWhiteSpace(language) ? "auto" : language)
                    // Against Whisper's "loop" (the same line over and over, e.g. on music):
                    // don't feed the previous text back in, and when a piece comes out repetitive or
                    // unsure, decode it again with a little more freedom (the standard Whisper fallback).
                    .WithNoContext()
                    .WithTemperature(0f)
                    .WithTemperatureInc(0.2f)
                    .WithEntropyThreshold(2.4f)
                    .WithLogProbThreshold(-1.0f)
                    .WithNoSpeechThreshold(0.6f)
                    .WithProgressHandler(p =>
                    {
                        // announce every 10 %, not every step
                        int step = p / 10 * 10;
                        if (step > lastReported) { lastReported = step; status.Report(L.F("Transcribing... {0}%", step)); }
                    })
                    .Build();

                using var wavStream = File.OpenRead(wav);
                await foreach (var segment in processor.ProcessAsync(wavStream, ct))
                {
                    string text = (segment.Text ?? "").Trim();
                    if (text.Length == 0 || IsNoiseMarker(text) || IsKnownHallucination(text)) continue;
                    result.Add(new CaptionEntry { Start = segment.Start, End = segment.End, Text = SentenceCase(text) });
                }

                result = CleanUp(result);

                // Whisper often writes Serbian in Cyrillic; the Ultra apps use the Latin script.
                if (language == "sr" || LooksLikeSerbianCyrillic(result))
                    foreach (var c in result) c.Text = ToSerbianLatin(c.Text);

                return result;
            }
            finally
            {
                try { File.Delete(wav); } catch { /* temp file, best effort */ }
            }
        }

        private static async Task EnsureModelAsync(IProgress<string> status, CancellationToken ct)
        {
            if (IsModelDownloaded) return;

            Directory.CreateDirectory(ModelDir);
            string part = ModelPath + ".part";
            status.Report(L.T("First use: downloading the speech model (about 1.1 GB, only once)..."));

            using var http = new HttpClient { Timeout = TimeSpan.FromHours(2) };
            using var response = await http.GetAsync(ModelUrl, HttpCompletionOption.ResponseHeadersRead, ct);
            response.EnsureSuccessStatusCode();
            long? total = response.Content.Headers.ContentLength;

            await using (var source = await response.Content.ReadAsStreamAsync(ct))
            await using (var target = File.Create(part))
            {
                var buffer = new byte[1 << 16];
                long done = 0;
                int lastPercent = -1;
                int read;
                while ((read = await source.ReadAsync(buffer, ct)) > 0)
                {
                    await target.WriteAsync(buffer.AsMemory(0, read), ct);
                    done += read;
                    if (total is long t && t > 0)
                    {
                        int percent = (int)(done * 100 / t) / 10 * 10;
                        if (percent > lastPercent)
                        {
                            lastPercent = percent;
                            status.Report(L.F("Downloading the speech model... {0}%", percent));
                        }
                    }
                }
            }
            File.Move(part, ModelPath, overwrite: true);
            foreach (var old in OldModelNames)
                try { File.Delete(Path.Combine(ModelDir, old)); } catch { /* not there, or in use */ }
        }

        internal static void ConvertTo16kMono(string mediaPath, string wavPath)
        {
            try
            {
                using var reader = new MediaFoundationReader(mediaPath);
                using var resampler = new MediaFoundationResampler(reader, new WaveFormat(16000, 16, 1))
                {
                    ResamplerQuality = 60
                };
                WaveFileWriter.CreateWaveFile(wavPath, resampler);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException(
                    L.F("Windows cannot read the sound of this file ({0}). Try an MP4, MP3, M4A or WAV file.", ex.Message), ex);
            }
        }

        /// <summary>
        /// The large models sometimes write whole lines in capitals (often with sung text).
        /// A line that is entirely upper case becomes a normal sentence: first letter capital.
        /// </summary>
        internal static string SentenceCase(string text)
        {
            var letters = text.Where(char.IsLetter).ToList();
            if (letters.Count < 2 || letters.Any(char.IsLower)) return text;
            string lower = text.ToLowerInvariant();
            int first = lower.IndexOf(lower.First(char.IsLetter));
            return lower.Substring(0, first) + char.ToUpperInvariant(lower[first]) + lower.Substring(first + 1);
        }

        /// <summary>
        /// Removes what Whisper invents over music: very long pieces with almost no text (a 30 s
        /// "line" of two words is an instrumental part, not speech), and runs of the same line
        /// repeated three or more times in a row, which become one line spanning the whole run.
        /// A line repeated only twice is kept as it is - choruses do repeat.
        /// </summary>
        internal static List<CaptionEntry> CleanUp(List<CaptionEntry> lines)
        {
            var kept = lines.Where(l =>
            {
                double seconds = (l.End - l.Start).TotalSeconds;
                if (seconds > 10 && l.Text.Length / seconds < 1.0) return false;
                // "Hvala vam!" stretched over seconds of music: a real "thank you" takes about a second.
                if (IsThanksOnly(l.Text) && seconds > 0 && l.Text.Length / seconds < 2.0) return false;
                return true;
            }).ToList();

            var result = new List<CaptionEntry>();
            int i = 0;
            while (i < kept.Count)
            {
                int j = i + 1;
                while (j < kept.Count && string.Equals(Norm(kept[j].Text), Norm(kept[i].Text), StringComparison.OrdinalIgnoreCase)) j++;
                int run = j - i;
                if (run >= 3)
                    result.Add(new CaptionEntry { Start = kept[i].Start, End = kept[i].Start + TimeSpan.FromSeconds(Math.Min(6, Math.Max(1.5, kept[i].Text.Length / 15.0))), Text = kept[i].Text });
                else
                    for (int k = i; k < j; k++) result.Add(kept[k]);
                i = j;
            }
            return result;

            static string Norm(string s) => new string(s.Where(char.IsLetterOrDigit).ToArray());
        }

        /// <summary>
        /// Sentences Whisper is known to invent on silence or music at the end of a recording
        /// (it learned them from YouTube subtitles): "Thanks for watching", "Hvala na pažnji" and the like.
        /// </summary>
        internal static bool IsKnownHallucination(string text)
        {
            string t = new string(text.ToLowerInvariant().Where(c => char.IsLetter(c) || c == ' ').ToArray()).Trim();
            string[] known =
            {
                "thanks for watching", "thank you for watching", "subtitles by", "please subscribe",
                "hvala vam na pozornosti", "hvala na pozornosti", "hvala na pažnji", "hvala vam na pažnji",
                "hvala na gledanju", "hvala što ste gledali", "pretplatite se", "titlovao", "prevod i obrada",
                "хвала на пажњи", "хвала вам на пажњи", "хвала на гледању"
            };
            return known.Any(k => t == k || (t.StartsWith(k) && t.Length < k.Length + 12));
        }

        // Whisper marks music and silence with things like "[Music]", "(muzika)" or just "Muzika".
        internal static bool IsNoiseMarker(string text) =>
            (text.StartsWith("[") && text.EndsWith("]")) || (text.StartsWith("(") && text.EndsWith(")"))
            || text.All(ch => ch == '♪' || ch == '♫' || char.IsWhiteSpace(ch) || char.IsPunctuation(ch))
            || NoiseWords.Contains(LettersOnly(text));

        // A line that is only one of these words is Whisper's label for a sound, not something said.
        private static readonly HashSet<string> NoiseWords = new()
        {
            "muzika", "music", "glazba", "musik", "музика", "aplauz", "applause", "smeh", "laughter"
        };

        // Short thanks Whisper invents at the end of songs and over music. Removed only when the line is
        // stretched over several seconds (see CleanUp); a real, spoken "Hvala vam!" is kept.
        private static readonly HashSet<string> ThanksPhrases = new()
        {
            "hvala", "hvala vam", "hvala vam puno", "hvala puno", "hvala lijepa", "hvala lepa",
            "thank you", "thanks", "thank you very much", "хвала", "хвала вам"
        };

        internal static bool IsThanksOnly(string text) => ThanksPhrases.Contains(LettersOnly(text));

        private static string LettersOnly(string text) =>
            string.Join(' ', new string(text.ToLowerInvariant().Select(c => char.IsLetter(c) ? c : ' ').ToArray())
                .Split(' ', StringSplitOptions.RemoveEmptyEntries));

        internal static bool LooksLikeSerbianCyrillic(List<CaptionEntry> lines)
        {
            string all = string.Concat(lines.Select(l => l.Text));
            int cyr = all.Count(c => c >= 'Ѐ' && c <= 'ӿ');
            if (cyr == 0 || cyr < all.Count(char.IsLetter) / 2) return false;
            // letters that only Serbian (and Macedonian) use, or Serbian-only words
            return all.IndexOfAny("ђјљњћџЂЈЉЊЋЏ".ToCharArray()) >= 0;
        }

        internal static string ToSerbianLatin(string s)
        {
            var map = new Dictionary<char, string>
            {
                ['а'] = "a", ['б'] = "b", ['в'] = "v", ['г'] = "g", ['д'] = "d", ['ђ'] = "đ", ['е'] = "e", ['ж'] = "ž",
                ['з'] = "z", ['и'] = "i", ['ј'] = "j", ['к'] = "k", ['л'] = "l", ['љ'] = "lj", ['м'] = "m", ['н'] = "n",
                ['њ'] = "nj", ['о'] = "o", ['п'] = "p", ['р'] = "r", ['с'] = "s", ['т'] = "t", ['ћ'] = "ć", ['у'] = "u",
                ['ф'] = "f", ['х'] = "h", ['ц'] = "c", ['ч'] = "č", ['џ'] = "dž", ['ш'] = "š",
                ['А'] = "A", ['Б'] = "B", ['В'] = "V", ['Г'] = "G", ['Д'] = "D", ['Ђ'] = "Đ", ['Е'] = "E", ['Ж'] = "Ž",
                ['З'] = "Z", ['И'] = "I", ['Ј'] = "J", ['К'] = "K", ['Л'] = "L", ['Љ'] = "Lj", ['М'] = "M", ['Н'] = "N",
                ['Њ'] = "Nj", ['О'] = "O", ['П'] = "P", ['Р'] = "R", ['С'] = "S", ['Т'] = "T", ['Ћ'] = "Ć", ['У'] = "U",
                ['Ф'] = "F", ['Х'] = "H", ['Ц'] = "C", ['Ч'] = "Č", ['Џ'] = "Dž", ['Ш'] = "Š",
            };
            var sb = new StringBuilder(s.Length);
            foreach (char c in s) sb.Append(map.TryGetValue(c, out var latin) ? latin : c.ToString());
            return sb.ToString();
        }
    }
}
