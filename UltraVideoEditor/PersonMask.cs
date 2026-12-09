using System.IO;
using System.Diagnostics;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;

namespace UltraVideoEditor
{
    /// <summary>
    /// v2.1 — a mask that follows a person's outline (like Magic Mask): every frame of the layer
    /// is shown to a small person-cut-out model (U²-Net human segmentation, run on this computer
    /// with ONNX Runtime), and the result is written as a grey mask video that the compositor
    /// merges into the layer's transparency. The model (about 170 MB) is downloaded once, when
    /// the user chooses this mask. Masks are made at 12 frames a second and kept, so the same
    /// clip is not worked on twice.
    /// </summary>
    public static class PersonMask
    {
        public const string ModelUrl = "https://github.com/danielgatis/rembg/releases/download/v0.0.0/u2net_human_seg.onnx";
        private const int Size = 320, MaskFps = 12;
        private static readonly float[] Mean = { 0.485f, 0.456f, 0.406f }, Std = { 0.229f, 0.224f, 0.225f };

        public static string ModelPath => Path.Combine(AppPaths.DataDir, "Models", "u2net_human_seg.onnx");
        public static string CacheDir => Path.Combine(AppPaths.DataDir, "PersonMasks");
        public static bool ModelReady => File.Exists(ModelPath) && new FileInfo(ModelPath).Length > 1_000_000;

        /// <summary>Downloads the model once. Progress is reported in percent.</summary>
        public static async Task<bool> DownloadModelAsync(IProgress<int> progress, CancellationToken ct)
        {
            if (ModelReady) return true;
            string tmp = ModelPath + ".part";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ModelPath));
                using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(30) };
                http.DefaultRequestHeaders.UserAgent.ParseAdd("UltraVideoEditor");
                using var resp = await http.GetAsync(ModelUrl, HttpCompletionOption.ResponseHeadersRead, ct);
                resp.EnsureSuccessStatusCode();
                long total = resp.Content.Headers.ContentLength ?? -1, done = 0;
                int lastPct = -1;
                await using (var net = await resp.Content.ReadAsStreamAsync(ct))
                await using (var file = File.Create(tmp))
                {
                    var buf = new byte[81920];
                    int n;
                    while ((n = await net.ReadAsync(buf, ct)) > 0)
                    {
                        await file.WriteAsync(buf.AsMemory(0, n), ct);
                        done += n;
                        if (total > 0) { int pct = (int)(done * 100 / total); if (pct / 10 != lastPct / 10) { lastPct = pct; progress?.Report(pct); } }
                    }
                }
                File.Move(tmp, ModelPath, true);
                return ModelReady;
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex) { AppLog.Error("Downloading the person model", ex); return false; }
            finally { try { if (File.Exists(tmp)) File.Delete(tmp); } catch (Exception ex) { AppLog.Info("Person model cleanup: " + ex.Message); } }
        }

        /// <summary>Where the mask video for this part of the file is kept.</summary>
        public static string CachePathOf(string source, double from, double length)
        {
            long size = 0, stamp = 0;
            try { var fi = new FileInfo(source); size = fi.Length; stamp = fi.LastWriteTimeUtc.Ticks; } catch { }
            byte[] h = SHA1.HashData(Encoding.UTF8.GetBytes($"{Path.GetFullPath(source).ToLowerInvariant()}|{size}|{stamp}|{from:F3}|{length:F3}"));
            return Path.Combine(CacheDir, "person_" + Convert.ToHexString(h, 0, 8) + ".mkv");
        }

        /// <summary>
        /// The mask video (grey, white = the person) for <paramref name="length"/> seconds of the
        /// file from <paramref name="from"/>; made now if it is not there yet. Null when it cannot be made.
        /// </summary>
        public static async Task<string> GetOrMakeAsync(string source, double from, double length, IProgress<int> progress, CancellationToken ct)
        {
            if (string.IsNullOrEmpty(source) || !File.Exists(source) || length <= 0.05) return null;
            string target = CachePathOf(source, from, length);
            if (File.Exists(target) && new FileInfo(target).Length > 500) return target;
            if (!ModelReady) { AppLog.Warn("Person mask: the model is not downloaded"); return null; }
            Directory.CreateDirectory(CacheDir);
            string tmp = Path.ChangeExtension(target, ".part.mkv");
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            try
            {
                using var session = MakeSession();
                string inputName = session.InputMetadata.Keys.First();

                var decode = new ProcessStartInfo(AppPaths.FFmpeg,
                    $"-nostdin -v error -ss {from.ToString("0.###", inv)} -t {length.ToString("0.###", inv)} -i \"{source}\" " +
                    $"-vf \"fps={MaskFps},scale={Size}:{Size}:flags=bilinear\" -f rawvideo -pix_fmt rgb24 pipe:1")
                { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
                var encode = new ProcessStartInfo(AppPaths.FFmpeg,
                    $"-nostdin -v error -y -f rawvideo -pix_fmt gray -s {Size}x{Size} -r {MaskFps} -i pipe:0 -c:v ffv1 \"{tmp}\"")
                { UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardError = true };

                using var dec = Process.Start(decode);
                using var enc = Process.Start(encode);
                var decErr = dec.StandardError.ReadToEndAsync();
                var encErr = enc.StandardError.ReadToEndAsync();
                var input = dec.StandardOutput.BaseStream;
                var output = enc.StandardInput.BaseStream;

                int frameBytes = Size * Size * 3;
                var frame = new byte[frameBytes];
                var mask = new byte[Size * Size];
                int expected = Math.Max(1, (int)Math.Ceiling(length * MaskFps)), count = 0, lastPct = -1;
                while (true)
                {
                    ct.ThrowIfCancellationRequested();
                    int got = 0;
                    while (got < frameBytes)
                    {
                        int n = await input.ReadAsync(frame.AsMemory(got, frameBytes - got), ct);
                        if (n == 0) break;
                        got += n;
                    }
                    if (got < frameBytes) break;
                    Segment(session, inputName, frame, mask);
                    await output.WriteAsync(mask, ct);
                    count++;
                    int pct = Math.Min(100, count * 100 / expected);
                    if (pct / 10 != lastPct / 10) { lastPct = pct; progress?.Report(pct); }
                }
                output.Close();
                await dec.WaitForExitAsync(ct);
                await enc.WaitForExitAsync(ct);
                string err = (await decErr) + (await encErr);
                if (count > 0 && File.Exists(tmp) && new FileInfo(tmp).Length > 500)
                {
                    File.Move(tmp, target, true);
                    AppLog.Info($"Person mask made: {count} frames, {target}");
                    return target;
                }
                AppLog.Warn("Person mask failed: " + err.Trim());
                return null;
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex) { AppLog.Error("Making the person mask", ex); return null; }
            finally { try { if (File.Exists(tmp)) File.Delete(tmp); } catch (Exception ex) { AppLog.Info("Person mask cleanup: " + ex.Message); } }
        }

        /// <summary>The model on the processor (ONNX Runtime picks the fastest way it has).</summary>
        private static InferenceSession MakeSession()
        {
            var opt = new SessionOptions { GraphOptimizationLevel = GraphOptimizationLevel.ORT_ENABLE_ALL };
            return new InferenceSession(ModelPath, opt);
        }

        /// <summary>One 320 × 320 RGB frame in, one grey mask out (min–max normalised, as the model's authors do).</summary>
        private static void Segment(InferenceSession session, string inputName, byte[] rgb, byte[] mask)
        {
            var t = new DenseTensor<float>(new[] { 1, 3, Size, Size });
            // the model expects the picture scaled so its brightest value is 1, then mean / std per channel
            float max = 1;
            for (int i = 0; i < rgb.Length; i++) if (rgb[i] > max) max = rgb[i];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    int p = (y * Size + x) * 3;
                    for (int c = 0; c < 3; c++) t[0, c, y, x] = (rgb[p + c] / max - Mean[c]) / Std[c];
                }
            using var results = session.Run(new[] { NamedOnnxValue.CreateFromTensor(inputName, t) });
            var o = results.First().AsTensor<float>();
            float lo = float.MaxValue, hi = float.MinValue;
            foreach (float v in o) { if (v < lo) lo = v; if (v > hi) hi = v; }
            float range = Math.Max(1e-6f, hi - lo);
            int k = 0;
            foreach (float v in o)
            {
                if (k >= mask.Length) break;
                mask[k++] = (byte)Math.Clamp((int)((v - lo) / range * 255f + 0.5f), 0, 255);
            }
        }

        /// <summary>Deletes the kept masks; returns the bytes freed.</summary>
        public static long DeleteCache()
        {
            long freed = 0;
            try
            {
                if (!Directory.Exists(CacheDir)) return 0;
                foreach (var f in Directory.GetFiles(CacheDir))
                    try { freed += new FileInfo(f).Length; File.Delete(f); } catch (Exception ex) { AppLog.Info("Deleting a person mask: " + ex.Message); }
            }
            catch (Exception ex) { AppLog.Error("Deleting person masks", ex); }
            return freed;
        }
    }
}
