using System;
using System.Collections.Generic;
using System.IO;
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
                string upload = await Task.Run(() => MakeUploadFile(mediaPath, tmpDir), ct);
                if (new FileInfo(upload).Length > MaxUploadBytes)
                    throw new InvalidOperationException(L.T("The recording is too long for one Groq request (about 50 minutes at most). Use local transcription for it."));

                status.Report(L.T("Sending the sound to Groq and transcribing..."));
                using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
                http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", key);

                using var form = new MultipartFormDataContent();
                var file = new ByteArrayContent(await File.ReadAllBytesAsync(upload, ct));
                file.Headers.ContentType = new MediaTypeHeaderValue(upload.EndsWith(".mp3") ? "audio/mpeg" : "audio/wav");
                form.Add(file, "file", Path.GetFileName(upload));
                form.Add(new StringContent(Model), "model");
                form.Add(new StringContent("verbose_json"), "response_format");
                form.Add(new StringContent("0"), "temperature");
                if (!string.IsNullOrWhiteSpace(language) && language != "auto")
                    form.Add(new StringContent(language), "language");

                using var response = await http.PostAsync(Endpoint, form, ct);
                string body = await response.Content.ReadAsStringAsync(ct);
                if (!response.IsSuccessStatusCode)
                {
                    string reason = (int)response.StatusCode switch
                    {
                        401 => L.T("Groq did not accept the key. Check it under Groq key..."),
                        413 => L.T("The file is too large for Groq."),
                        429 => L.T("Groq's free limit is used up for now. Try again a bit later, or use local transcription."),
                        _ => $"{(int)response.StatusCode} {response.ReasonPhrase}"
                    };
                    throw new InvalidOperationException(reason);
                }

                // The last raw answer is kept next to the settings, to look into odd results
                // (e.g. a missing part of the recording). Overwritten every time.
                try { File.WriteAllText(Path.Combine(Path.GetDirectoryName(KeyPath)!, "last-groq-response.json"), body); } catch { }

                var result = new List<CaptionEntry>();
                using (var doc = JsonDocument.Parse(body))
                {
                    if (doc.RootElement.TryGetProperty("segments", out var segments))
                        foreach (var seg in segments.EnumerateArray())
                        {
                            string text = (seg.GetProperty("text").GetString() ?? "").Trim();
                            if (text.Length == 0 || AITranscription.IsNoiseMarker(text) || AITranscription.IsKnownHallucination(text)) continue;
                            // Whisper's own signals for invented text: very repetitive, or "no speech here" and unsure
                            double Num(string name) => seg.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDouble() : 0;
                            if (Num("compression_ratio") > 2.4) continue;
                            if (Num("no_speech_prob") > 0.6 && Num("avg_logprob") < -1.0) continue;
                            result.Add(new CaptionEntry
                            {
                                Start = TimeSpan.FromSeconds(seg.GetProperty("start").GetDouble()),
                                End = TimeSpan.FromSeconds(seg.GetProperty("end").GetDouble()),
                                Text = AITranscription.SentenceCase(text)
                            });
                        }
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

        /// <summary>
        /// The sound as a small MP3 (mono, 64 kbit/s, about 0.5 MB a minute) so that long recordings
        /// fit Groq's 25 MB limit; if Windows has no MP3 encoder, a 16 kHz mono WAV (about 2 MB a minute).
        /// </summary>
        private static string MakeUploadFile(string mediaPath, string dir)
        {
            string wav = Path.Combine(dir, "audio.wav");
            AITranscription.ConvertTo16kMono(mediaPath, wav);
            try
            {
                MediaFoundationApi.Startup();
                string mp3 = Path.Combine(dir, "audio.mp3");
                using (var reader = new MediaFoundationReader(mediaPath))
                using (var resampler = new MediaFoundationResampler(reader, new WaveFormat(44100, 16, 1)) { ResamplerQuality = 60 })
                    MediaFoundationEncoder.EncodeToMp3(resampler, mp3, 64000);
                return mp3;
            }
            catch
            {
                return wav;
            }
        }
    }
}
