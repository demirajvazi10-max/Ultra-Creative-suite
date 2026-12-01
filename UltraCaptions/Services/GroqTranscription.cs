using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using NAudio.MediaFoundation;
using NAudio.Wave;
using UltraCaptions.Models;

namespace UltraCaptions.Services
{
    /// <summary>
    /// Optional online transcription through Groq (whisper-large-v3 on Groq's servers): the most
    /// accurate Whisper model, in seconds instead of minutes. Free with a Groq key. Only the sound is
    /// sent, compressed; the key is stored on this computer, encrypted for the current Windows user.
    /// </summary>
    public static class GroqTranscription
    {
        private const string Endpoint = "https://api.groq.com/openai/v1/audio/transcriptions";
        private const string Model = "whisper-large-v3";
        private const long MaxUploadBytes = 25L * 1024 * 1024;   // Groq's limit per request

        private static string KeyPath => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "UltraCaptions", "groq.key");

        public static bool HasKey => !string.IsNullOrWhiteSpace(LoadKey());

        public static string? LoadKey()
        {
            try
            {
                if (!File.Exists(KeyPath)) return null;
                var plain = ProtectedData.Unprotect(File.ReadAllBytes(KeyPath), null, DataProtectionScope.CurrentUser);
                return Encoding.UTF8.GetString(plain);
            }
            catch { return null; }
        }

        public static void SaveKey(string? key)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(KeyPath)!);
            if (string.IsNullOrWhiteSpace(key)) { try { File.Delete(KeyPath); } catch { } return; }
            var data = ProtectedData.Protect(Encoding.UTF8.GetBytes(key.Trim()), null, DataProtectionScope.CurrentUser);
            File.WriteAllBytes(KeyPath, data);
        }

        // Whisper listens in 30-second windows. When a window starts with music it sometimes writes one
        // short line (e.g. "Muzika") and jumps to the next window, so up to ~30 s of singing or speech
        // is simply not in Groq's answer. Every silent stretch at least this long is therefore sent
        // again on its own, cut from the same sound, so that Whisper starts listening right there.
        private const double MinGapSeconds = 4.0;
        private const int MaxGapRequests = 10;   // Groq's free plan allows about 20 requests a minute
        // Each skipped part is cut a little longer, so a line sung across its end is heard to the end.
        private const double GapOverlapSeconds = 3.0;

        private sealed record RawSegment(double Start, double End, string Text,
                                         double CompressionRatio, double NoSpeechProb, double AvgLogProb);

        public static async Task<List<CaptionEntry>> TranscribeAsync(string mediaPath, IProgress<string> status,
                                                                     string language = "auto", CancellationToken ct = default)
        {
            string key = LoadKey() ?? throw new InvalidOperationException(L.T("Enter your Groq key first (Groq key...)."));
            if (!File.Exists(mediaPath))
                throw new InvalidOperationException(L.T("The media file was not found."));

            status.Report(L.T("Preparing the audio..."));
            string tmpDir = Path.Combine(Path.GetTempPath(), "UltraCaptions_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tmpDir);
            try
            {
                var (upload, wav) = await Task.Run(() => MakeUploadFile(mediaPath, tmpDir), ct);
                if (new FileInfo(upload).Length > MaxUploadBytes)
                    throw new InvalidOperationException(L.T("The recording is too long for one Groq request (about 50 minutes at most). Use local transcription for it."));

                status.Report(L.T("Sending the sound to Groq and transcribing..."));
                using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
                http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", key);

                string body = await SendAsync(http, upload, language, ct);
                string logDir = Path.GetDirectoryName(KeyPath)!;
                // The last raw answer is kept next to the settings, to look into odd results
                // (e.g. a missing part of the recording). Overwritten every time.
                try { File.WriteAllText(Path.Combine(logDir, "last-groq-response.json"), body); } catch { }

                var raw = ParseSegments(body, 0);

                // Fill the parts Whisper skipped (see MinGapSeconds).
                double duration;
                using (var r = new WaveFileReader(wav)) duration = r.TotalTime.TotalSeconds;
                var gaps = FindGaps(raw, duration);
                var gapLog = new List<object>();
                int done = 0;
                foreach (var (from, to) in gaps)
                {
                    if (done >= MaxGapRequests) break;
                    done++;
                    status.Report(L.F("Checking a part Groq skipped ({0} of {1})...", done, Math.Min(gaps.Count, MaxGapRequests)));
                    string clip = Path.Combine(tmpDir, $"gap{done}.wav");
                    double cutTo = Math.Min(duration, to + GapOverlapSeconds);
                    await Task.Run(() => CutWav(wav, clip, from, cutTo), ct);
                    string gapBody;
                    try { gapBody = await SendAsync(http, clip, language, ct); }
                    catch (OperationCanceledException) { throw; }
                    catch (Exception ex)
                    {
                        gapLog.Add(new { from, to, error = ex.Message });
                        if (ex is GroqLimitException) break;   // free limit reached: keep what we have
                        continue;
                    }
                    gapLog.Add(new { from, to, response = JsonDocument.Parse(gapBody).RootElement.Clone() });
                    foreach (var seg in ParseSegments(gapBody, from))
                    {
                        // What starts in the overlap belongs to text Groq already gave.
                        if (seg.Start >= to - 0.3) continue;
                        // A line that only repeats the one Groq gave right after the gap is not added twice.
                        var next = raw.Where(r => r.Start >= to - 0.3).OrderBy(r => r.Start).FirstOrDefault();
                        if (next != null && SameWords(next.Text, seg.Text)) continue;
                        raw.Add(seg with { End = Math.Min(seg.End, to) });
                    }
                }
                try
                {
                    File.WriteAllText(Path.Combine(logDir, "last-groq-gaps.json"),
                        JsonSerializer.Serialize(gapLog, new JsonSerializerOptions { WriteIndented = true }));
                }
                catch { }
                raw.Sort((a, b) => a.Start.CompareTo(b.Start));

                var result = new List<CaptionEntry>();
                foreach (var seg in raw)
                {
                    string text = seg.Text.Trim();
                    if (text.Length == 0 || AITranscription.IsNoiseMarker(text) || AITranscription.IsKnownHallucination(text)) continue;
                    // Whisper's own signals for invented text: very repetitive, or "no speech here" and unsure
                    if (seg.CompressionRatio > 2.4) continue;
                    if (seg.NoSpeechProb > 0.6 && seg.AvgLogProb < -1.0) continue;
                    result.Add(new CaptionEntry
                    {
                        Start = TimeSpan.FromSeconds(seg.Start),
                        End = TimeSpan.FromSeconds(seg.End),
                        Text = AITranscription.SentenceCase(text)
                    });
                }

                result = AITranscription.CleanUp(result);
                if (language == "sr" || AITranscription.LooksLikeSerbianCyrillic(result))
                    foreach (var c in result) c.Text = AITranscription.ToSerbianLatin(c.Text);
                return result;
            }
            finally
            {
                try { Directory.Delete(tmpDir, true); } catch { /* temp folder, best effort */ }
            }
        }

        private sealed class GroqLimitException : InvalidOperationException
        {
            public GroqLimitException(string message) : base(message) { }
        }

        /// <summary>Sends one sound file to Groq and returns the raw verbose_json answer.</summary>
        private static async Task<string> SendAsync(HttpClient http, string path, string language, CancellationToken ct)
        {
            using var form = new MultipartFormDataContent();
            var file = new ByteArrayContent(await File.ReadAllBytesAsync(path, ct));
            file.Headers.ContentType = new MediaTypeHeaderValue(path.EndsWith(".mp3") ? "audio/mpeg" : "audio/wav");
            form.Add(file, "file", Path.GetFileName(path));
            form.Add(new StringContent(Model), "model");
            form.Add(new StringContent("verbose_json"), "response_format");
            form.Add(new StringContent("0"), "temperature");
            if (!string.IsNullOrWhiteSpace(language) && language != "auto")
                form.Add(new StringContent(language), "language");

            using var response = await http.PostAsync(Endpoint, form, ct);
            string body = await response.Content.ReadAsStringAsync(ct);
            if (response.IsSuccessStatusCode) return body;

            int code = (int)response.StatusCode;
            if (code == 429)
                throw new GroqLimitException(L.T("Groq's free limit is used up for now. Try again a bit later, or use local transcription."));
            throw new InvalidOperationException(code switch
            {
                401 => L.T("Groq did not accept the key. Check it under Groq key..."),
                413 => L.T("The file is too large for Groq."),
                _ => $"{code} {response.ReasonPhrase}"
            });
        }

        private static bool SameWords(string a, string b)
        {
            static string Norm(string s) => new string(s.Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();
            return Norm(a) == Norm(b);
        }

        /// <summary>The segments of a verbose_json answer, moved by <paramref name="offset"/> seconds.</summary>
        private static List<RawSegment> ParseSegments(string body, double offset)
        {
            var list = new List<RawSegment>();
            using var doc = JsonDocument.Parse(body);
            if (!doc.RootElement.TryGetProperty("segments", out var segments)) return list;
            foreach (var seg in segments.EnumerateArray())
            {
                double Num(string name) => seg.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDouble() : 0;
                list.Add(new RawSegment(offset + Num("start"), offset + Num("end"),
                                        seg.TryGetProperty("text", out var t) ? t.GetString() ?? "" : "",
                                        Num("compression_ratio"), Num("no_speech_prob"), Num("avg_logprob")));
            }
            return list;
        }

        /// <summary>
        /// Stretches of the recording with no segment at all, at least MinGapSeconds long: before the
        /// first segment, between segments, and after the last one. Longest first.
        /// </summary>
        private static List<(double From, double To)> FindGaps(List<RawSegment> segments, double duration)
        {
            var gaps = new List<(double, double)>();
            double covered = 0;
            foreach (var s in segments.OrderBy(s => s.Start))
            {
                if (s.Start - covered >= MinGapSeconds) gaps.Add((covered, s.Start));
                covered = Math.Max(covered, s.End);
            }
            if (duration - covered >= MinGapSeconds) gaps.Add((covered, duration));
            return gaps.OrderByDescending(g => g.Item2 - g.Item1).ToList();
        }

        /// <summary>Copies the part from..to seconds of a WAV file into a new WAV file.</summary>
        private static void CutWav(string wav, string clip, double from, double to)
        {
            using var reader = new WaveFileReader(wav);
            var format = reader.WaveFormat;
            long Align(double seconds) =>
                Math.Clamp((long)(seconds * format.AverageBytesPerSecond) / format.BlockAlign * format.BlockAlign, 0, reader.Length);
            long start = Align(from), end = Align(to);
            reader.Position = start;
            using var writer = new WaveFileWriter(clip, format);
            var buffer = new byte[format.AverageBytesPerSecond];
            while (reader.Position < end)
            {
                int read = reader.Read(buffer, 0, (int)Math.Min(buffer.Length, end - reader.Position));
                if (read <= 0) break;
                writer.Write(buffer, 0, read);
            }
        }

        /// <summary>
        /// The sound as a small MP3 (mono, 64 kbit/s, about 0.5 MB a minute) so that long recordings
        /// fit Groq's 25 MB limit; if Windows has no MP3 encoder, a 16 kHz mono WAV (about 2 MB a minute).
        /// </summary>
        private static (string Upload, string Wav) MakeUploadFile(string mediaPath, string dir)
        {
            string wav = Path.Combine(dir, "audio.wav");   // also used to cut the skipped parts
            AITranscription.ConvertTo16kMono(mediaPath, wav);
            try
            {
                MediaFoundationApi.Startup();
                string mp3 = Path.Combine(dir, "audio.mp3");
                using (var reader = new MediaFoundationReader(mediaPath))
                using (var resampler = new MediaFoundationResampler(reader, new WaveFormat(44100, 16, 1)) { ResamplerQuality = 60 })
                    MediaFoundationEncoder.EncodeToMp3(resampler, mp3, 64000);
                return (mp3, wav);
            }
            catch
            {
                return (wav, wav);
            }
        }
    }
}
