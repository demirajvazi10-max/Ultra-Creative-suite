using System;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace UltraVideoEditor
{
    public class OllamaClient
    {
        // Language helper
        private static string _LangCode => LanguageManager.CurrentLanguage ?? "en";
        private static string L(string key) => LanguageManager.GetText(key, _LangCode);
        private static string LF(string key, params object[] args) => string.Format(LanguageManager.GetText(key, _LangCode), args);

        // ── Model selekcija ────────────────────────────────────────────────────
        // Modeli se biraju dinamicki na osnovu installer_config.json koji kreira
        // UltraInstaller.ps1 tokom instalacije (detektuje GPU i VRAM).
        //
        // Fallback vrijednosti ako config ne postoji (rucna instalacija / dev):
        //   QueryModel  → "qwen2.5:14b"
        //   VisionModel → "qwen2.5vl"
        //
        // Promena modela: ili kroz installer (automatski), ili rucno u config fajlu.
        // Putanja: [AppDir]\installer_config.json

        private static InstallerConfig _cachedConfig = null;
        private static readonly object _configLock   = new object();

        private static InstallerConfig GetInstallerConfig()
        {
            if (_cachedConfig != null) return _cachedConfig;

            lock (_configLock)
            {
                if (_cachedConfig != null) return _cachedConfig;

                try
                {
                    string configPath = Path.Combine(
                        AppDomain.CurrentDomain.BaseDirectory,
                        "installer_config.json");

                    if (File.Exists(configPath))
                    {
                        string json = File.ReadAllText(configPath);
                        _cachedConfig = JsonConvert.DeserializeObject<InstallerConfig>(json)
                                        ?? new InstallerConfig();
                    }
                    else
                    {
                        // Config ne postoji — dev/rucna instalacija, koristimo defaults
                        _cachedConfig = new InstallerConfig();
                    }
                }
                catch
                {
                    _cachedConfig = new InstallerConfig();
                }

                return _cachedConfig;
            }
        }

        /// <summary>
        /// Query model izabran na osnovu GPU-a korisnika (ili default ako nema config-a).
        /// Primjeri: "qwen2.5:14b" (NVIDIA 8GB+), "qwen2.5:7b" (4-8GB), "qwen2.5:3b" (CPU/slabiji)
        /// </summary>
        public static string QueryModel  => !string.IsNullOrWhiteSpace(UserSettings.Current.QueryModel)
            ? UserSettings.Current.QueryModel.Trim() : GetInstallerConfig().OllamaQueryModel;   // v2.1: Settings first

        /// <summary>
        /// Vision model izabran na osnovu GPU-a korisnika.
        /// Primjeri: "qwen2.5vl:7b" (NVIDIA 6GB+), "moondream" (CPU/slabiji GPU)
        /// </summary>
        public static string VisionModel => !string.IsNullOrWhiteSpace(UserSettings.Current.VisionModel)
            ? UserSettings.Current.VisionModel.Trim() : GetInstallerConfig().OllamaVisionModel;   // v2.1: Settings first

        /// <summary>
        /// Resets configuration cache — call if installer_config.json changes at runtime.
        /// </summary>
        public static void ResetConfigCache() { lock (_configLock) { _cachedConfig = null; } }

        private readonly HttpClient _httpClient;
        private readonly string _ollamaUrl = "http://localhost:11434/api/generate";

        // Static HttpClient for availability checks — prevents socket exhaustion
        // kada se IsOllamaRunning poziva 30+ puta po video generisanju
        private static readonly HttpClient _checkClient = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(5)
        };

        public OllamaClient()
        {
            _httpClient = new HttpClient();
            _httpClient.Timeout = TimeSpan.FromSeconds(600); // 10 minutes — Qwen2.5:14B first load can be slow
        }

        public async Task<string> GenerateAsync(string prompt, string model = null, CancellationToken ct = default)
        {
            model ??= QueryModel;
            try
            {
                // Provjeri da li Ollama radi prije slanja zahtjeva
                if (!await IsOllamaRunning())
                {
                    return L("ol_not_running");
                }

                var request = new
                {
                    model = model,
                    prompt = prompt,
                    stream = false,
                    keep_alive = "30m",   // v1.4: no reload between scenes
                    options = new
                    {
                        temperature = 0.3,
                        num_predict = 2000,  // Increased for longer responses
                        top_p = 0.9,
                        top_k = 40
                    }
                };

                var json = JsonConvert.SerializeObject(request);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await _httpClient.PostAsync(_ollamaUrl, content, ct);
                var responseBody = await response.Content.ReadAsStringAsync(ct);

                if (response.IsSuccessStatusCode)
                {
                    var result = JsonConvert.DeserializeObject<OllamaResponse>(
                        responseBody,
                        new JsonSerializerSettings
                        {
                            MissingMemberHandling = MissingMemberHandling.Ignore,
                            Error = (sender, args) => { args.ErrorContext.Handled = true; }
                        });
                    return result?.response?.Trim() ?? "";
                }
                else
                {
                    return LF("ol_status_error", response.StatusCode, responseBody);
                }
            }
            catch (OperationCanceledException)
            {
                return "Operation cancelled.";
            }
            catch (Exception ex)
            {
                return LF("ol_connection_error", ex.Message);
            }
        }

        public async Task<bool> IsOllamaRunning()
        {
            try
            {
                // Using static _checkClient — not creating a new instance on each call
                var response = await _checkClient.GetAsync("http://localhost:11434/api/tags");
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Sends image (Base64) to Qwen2-VL model and returns image description/analysis.
        /// imagePath: putanja do PNG/JPG fajla (ekstrahovanog frejma iz videa).
        /// prompt: what to analyze, e.g. "Describe the scene in this image. Is it outdoor or indoor?
        ///         Are there children, faces, animals? Rate image quality 1-10. List key visual elements."
        /// </summary>
        /// <summary>
        /// Vraca par (odgovor, greska) — greska je null ako je sve ok.
        /// Koristiti VisionAsync za backward compat, VisionAsyncEx za debug info.
        /// </summary>
        public async Task<(string response, string error)> VisionAsyncEx(
            string imagePath,
            string prompt,
            string model = null,
            CancellationToken ct = default)
        {
            model ??= VisionModel;
            // imagePath == null → tekstualni warm-up ping (bez slike), samo ucitava model
            string[] imageArray = null;
            if (imagePath != null)
            {
                if (!File.Exists(imagePath))
                    return (null, $"File does not exist: {imagePath}");

                byte[] imageBytes;
                try
                {
                    imageBytes = await File.ReadAllBytesAsync(imagePath, ct);
                }
                catch (Exception ex)
                {
                    return (null, $"Error reading image: {ex.Message}");
                }

                if (imageBytes.Length < 100)
                    return (null, $"Image too small ({imageBytes.Length} B) — skipped");

                imageArray = new[] { Convert.ToBase64String(imageBytes) };
            }

            var request = new OllamaVisionRequest
            {
                model  = model,
                prompt = string.IsNullOrEmpty(prompt) ? "Hello" : prompt,
                images = imageArray,   // null = tekst-only poziv za warm-up
                stream = false,
                options = new
                {
                    temperature = 0.1,
                    // v1.4: the answer is a short JSON (about 150 tokens); 1000 let a rambling answer
                    // run for half a minute. A fixed 4096 context keeps the KV cache small enough to
                    // stay on the graphics card instead of spilling to the CPU.
                    num_predict = imageArray == null ? 10 : 400,
                    num_ctx     = 4096,
                    top_p       = 0.9
                }
            };

            string json = JsonConvert.SerializeObject(request);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            HttpResponseMessage response;
            string responseBody;
            try
            {
                response     = await _httpClient.PostAsync(_ollamaUrl, content, ct);
                responseBody = await response.Content.ReadAsStringAsync(ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                return (null, "User cancelled the analysis");
            }
            catch (OperationCanceledException)
            {
                // Nije korisnik — Qwen timeout (model jos procesira)
                return (null, $"Qwen timeout — the model did not respond in time. " +
                              $"Try reducing the analysis interval or restarting Ollama.");
            }
            catch (HttpRequestException ex)
            {
                return (null, $"HTTP error: {ex.Message} — is Ollama running?");
            }
            catch (Exception ex)
            {
                return (null, $"Unexpected error: {ex.Message}");
            }

            if (!response.IsSuccessStatusCode)
            {
                // Uzmi kratki dio body-ja za log
                string snippet = responseBody?.Length > 200
                    ? responseBody.Substring(0, 200) + "..."
                    : responseBody;
                return (null, $"HTTP {(int)response.StatusCode}: {snippet}");
            }

            if (string.IsNullOrWhiteSpace(responseBody))
                return (null, "Ollama returned an empty body");

            OllamaResponse result;
            try
            {
                result = JsonConvert.DeserializeObject<OllamaResponse>(
                    responseBody,
                    new JsonSerializerSettings
                    {
                        // Ako Ollama doda novo polje ili tip ne odgovara — ignorisi, ne pucaj
                        MissingMemberHandling = MissingMemberHandling.Ignore,
                        Error = (sender, args) => { args.ErrorContext.Handled = true; }
                    });
            }
            catch (Exception ex)
            {
                return (null, $"JSON parse error: {ex.Message}");
            }

            string text = result?.response?.Trim();
            if (string.IsNullOrWhiteSpace(text))
                return (null, "Ollama answered, but the 'response' field is empty");

            return (text, null);
        }

        public async Task<string> VisionAsync(
            string imagePath,
            string prompt,
            string model = null,
            CancellationToken ct = default)
        {
            var (response, _) = await VisionAsyncEx(imagePath, prompt, model, ct);
            return response;
        }

        /// <summary>
        /// Check whether a specific model is available in Ollama.
        /// </summary>
        public async Task<bool> IsModelAvailable(string modelName)
        {
            try
            {
                var response = await _checkClient.GetAsync("http://localhost:11434/api/tags");
                if (!response.IsSuccessStatusCode) return false;

                string body = await response.Content.ReadAsStringAsync();
                return body.Contains(modelName, StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }
    }

    public class OllamaResponse
    {
        public string response      { get; set; }
        public bool   done          { get; set; }
        public long?  eval_count    { get; set; }  // moze biti velik broj
        public long?  eval_duration { get; set; }  // nanosekunde — mora biti long, ne int!
        public long?  total_duration { get; set; }
        public long?  load_duration  { get; set; }
        public long?  prompt_eval_duration { get; set; }
    }

    // Ollama vision request (sa slikom)
    public class OllamaVisionRequest
    {
        public string   model   { get; set; }
        public string   prompt  { get; set; }
        public string[] images  { get; set; }
        public bool     stream  { get; set; } = false;
        public object   options { get; set; }

        /// <summary>v1.4 — keep the model in memory between clips (Ollama unloads it after 5 minutes by default).</summary>
        public string   keep_alive { get; set; } = "30m";
    }

    // ── InstallerConfig ────────────────────────────────────────────────────────
    // Deserijalizacija installer_config.json koji kreira UltraInstaller.ps1
    // Format: { "ollama_query_model": "qwen2.5:14b", "ollama_vision_model": "qwen2.5vl:7b", ... }
    public class InstallerConfig
    {
        // JSON property names moraju da odgovaraju onome sto installer pise
        [JsonProperty("ollama_query_model")]
        public string OllamaQueryModel  { get; set; } = "qwen2.5:14b";

        [JsonProperty("ollama_vision_model")]
        public string OllamaVisionModel { get; set; } = "qwen2.5vl";

        [JsonProperty("gpu_type")]
        public string GpuType           { get; set; } = "unknown";

        [JsonProperty("gpu_name")]
        public string GpuName           { get; set; } = "";

        [JsonProperty("vram_gb")]
        public double VramGB            { get; set; } = 0;

        [JsonProperty("install_date")]
        public string InstallDate       { get; set; } = "";
    }
}