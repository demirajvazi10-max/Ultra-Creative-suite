using System.IO;
using System.Collections.Concurrent;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace UltraVideoEditor
{
    /// <summary>
    /// v2.1 — stabilisation shown while playing the timeline. Stabilising properly takes two
    /// passes over the whole clip (measure the shake, then steady the picture), which cannot
    /// happen in real time. So the first time a stabilised clip is played, a steadied preview
    /// copy (960 wide) is made in the background, and from then on live playback uses it.
    /// Until the copy is ready, live playback uses FFmpeg's one-pass "deshake", which is close.
    /// The export always stabilises the original file with the full two-pass method.
    /// </summary>
    public static class StabilizedPreview
    {
        public static string Folder => Path.Combine(AppPaths.DataDir, "StabilizedPreview");
        private static readonly ConcurrentDictionary<string, Task> _running = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>Raised (on a background thread) when a steadied copy is ready: the original's path.</summary>
        public static event Action<string> Ready;

        private static int Shakiness(TimelineItem item) => (int)Math.Clamp(Math.Round(item?.VideoEffect?.StabilizeStrength ?? 5), 1, 10);

        /// <summary>Where the steadied copy of this clip's file at this strength is (or will be).</summary>
        public static string PathOf(TimelineItem item)
        {
            string original = item.Path;
            long size = 0, stamp = 0;
            try { var fi = new FileInfo(original); size = fi.Length; stamp = fi.LastWriteTimeUtc.Ticks; } catch { }
            byte[] hash = SHA1.HashData(Encoding.UTF8.GetBytes($"{Path.GetFullPath(original).ToLowerInvariant()}|{size}|{stamp}|{Shakiness(item)}"));
            return Path.Combine(Folder, Path.GetFileNameWithoutExtension(original) + "_" + Convert.ToHexString(hash, 0, 6) + "_stab.mp4");
        }

        /// <summary>
        /// The steadied copy when it is ready; otherwise null, and making it is started in the
        /// background (once per file and strength).
        /// </summary>
        public static string Get(TimelineItem item)
        {
            if (item?.VideoEffect?.Stabilize != true || string.IsNullOrEmpty(item.Path) || !File.Exists(item.Path) || item.IsImage) return null;
            string target;
            try { target = PathOf(item); } catch (Exception ex) { AppLog.Error("Stabilised preview path", ex); return null; }
            if (File.Exists(target) && new FileInfo(target).Length > 1000) return target;
            _running.GetOrAdd(target, _ => Task.Run(() => MakeAsync(item.Path, Shakiness(item), target)));
            return null;
        }

        /// <summary>The one-pass filter used until the steadied copy is ready.</summary>
        public static string QuickFilter => "deshake=rx=32:ry=32:edge=mirror";

        private static async Task MakeAsync(string source, int shaky, string target)
        {
            string trf = Path.ChangeExtension(target, ".trf");
            string tmp = Path.ChangeExtension(target, ".part.mp4");
            try
            {
                Directory.CreateDirectory(Folder);
                var inv = CultureInfo.InvariantCulture;
                string scale = "scale='min(960,iw)':-2";
                string detect = $"-nostdin -y -i \"{source}\" -vf \"{scale},vidstabdetect=shakiness={shaky}:accuracy=9:result='{Esc(trf)}'\" -an -f null -";
                if (!await ExportHelpers.RunFfmpegAsync(detect, CancellationToken.None) || !File.Exists(trf))
                {
                    AppLog.Warn("Stabilised preview: measuring the shake failed for " + source);
                    return;
                }
                string transform = $"-nostdin -y -i \"{source}\" -vf \"{scale},vidstabtransform=input='{Esc(trf)}':smoothing={(8 + shaky * 3).ToString(inv)}:zoom=0:optzoom=1:interpol=bilinear\" " +
                                   "-c:v libx264 -preset veryfast -crf 24 -g 15 -pix_fmt yuv420p -an \"" + tmp + "\"";
                if (await ExportHelpers.RunFfmpegAsync(transform, CancellationToken.None) && File.Exists(tmp) && new FileInfo(tmp).Length > 1000)
                {
                    File.Move(tmp, target, true);
                    AppLog.Info("Stabilised preview ready: " + target);
                    Ready?.Invoke(source);
                }
            }
            catch (Exception ex) { AppLog.Error("Making the stabilised preview", ex); }
            finally
            {
                try { if (File.Exists(trf)) File.Delete(trf); } catch (Exception ex) { AppLog.Info("Stabilised preview cleanup: " + ex.Message); }
                try { if (File.Exists(tmp)) File.Delete(tmp); } catch (Exception ex) { AppLog.Info("Stabilised preview cleanup: " + ex.Message); }
                _running.TryRemove(target, out _);
            }
        }

        /// <summary>A Windows path inside an FFmpeg filter option: C\:/folder/file.trf</summary>
        private static string Esc(string path) => path.Replace("\\", "/").Replace(":", "\\:").Replace("'", "\\'");

        /// <summary>Deletes all steadied copies; returns the bytes freed.</summary>
        public static long DeleteAll()
        {
            long freed = 0;
            try
            {
                if (!Directory.Exists(Folder)) return 0;
                foreach (var f in Directory.GetFiles(Folder))
                {
                    try { freed += new FileInfo(f).Length; File.Delete(f); } catch (Exception ex) { AppLog.Info("Deleting a stabilised preview: " + ex.Message); }
                }
            }
            catch (Exception ex) { AppLog.Error("Deleting the stabilised previews", ex); }
            return freed;
        }
    }
}
