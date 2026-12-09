using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace UltraVideoEditor
{
    /// <summary>
    /// v1.4 — how clips get their place on the timeline. Shared by the editor (MainWindow)
    /// and Batch Export so a project renders the same way everywhere.
    ///
    /// Tracks run in parallel (Video 1, Video 2, Audio 1, Audio 2 each start at 0).
    /// Within a track clips follow each other in list order; a clip with a fixed position
    /// stays exactly there and the others flow around it.
    /// </summary>
    public static class TimelineLayout
    {
        public static void Recalculate(IList<TimelineItem> allItems)
        {
            if (allItems == null) return;
            foreach (var track in allItems.GroupBy(i => i.TrackIndex))
            {
                var items = track.ToList();
                var fixedItems = items.Where(i => i.UseFixedPosition).ToList();
                foreach (var f in fixedItems)
                {
                    f.Start = Math.Max(0, f.FixedPosition);
                    f.End = f.Start + f.Duration;
                }

                double cursor = 0;
                foreach (var it in items)
                {
                    if (it.UseFixedPosition)
                    {
                        cursor = Math.Max(cursor, it.End);
                        continue;
                    }
                    bool moved = true;
                    while (moved)
                    {
                        moved = false;
                        foreach (var f in fixedItems)
                        {
                            if (f.Start < cursor + it.Duration - 0.001 && f.End > cursor + 0.001)
                            {
                                cursor = f.End;
                                moved = true;
                            }
                        }
                    }
                    it.Start = cursor;
                    it.End = cursor + it.Duration;
                    cursor = it.End;
                }
            }
        }
    }

    /// <summary>
    /// v1.4 — small export helpers used by Final Render and Batch Export:
    ///  • audio-only export (the "Export audio only" option and batch MP3 never worked —
    ///    the renderer was asked for a video in resolution "audio" and crashed);
    ///  • WebM / AVI output (the renderer always writes H.264 + AAC, which a .webm file
    ///    cannot hold, so WebM renders failed at the very end).
    /// </summary>
    public static class ExportHelpers
    {
        private static string FfmpegPath => AppPaths.FFmpeg;

        public static async Task<bool> RunFfmpegAsync(string args, CancellationToken ct)
        {
            if (!File.Exists(FfmpegPath)) return false;
            using var p = new Process
            {
                StartInfo = new ProcessStartInfo(FfmpegPath, args)
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardError = true,
                    RedirectStandardOutput = true
                }
            };
            p.Start();
            p.DrainAll();
            await p.WaitForExitOrKillAsync(ct);
            return p.ExitCode == 0;
        }

        /// <summary>
        /// Writes the project's main audio (the longest audio clip, from its in-point) to an
        /// MP3 or WAV file, depending on the extension of <paramref name="outPath"/>.
        /// </summary>
        public static async Task<bool> ExportAudioOnlyAsync(IEnumerable<TimelineItem> items, string outPath, CancellationToken ct)
        {
            var audio = items?
                .Where(i => (i.Type == "Audio" || i.IsAudio) && !string.IsNullOrEmpty(i.Path) && File.Exists(i.Path))
                .OrderByDescending(i => i.Duration)
                .FirstOrDefault();
            if (audio == null) return false;

            var inv = CultureInfo.InvariantCulture;
            string seek = audio.SourceOffset > 0.01 ? $"-ss {audio.SourceOffset.ToString("F3", inv)} " : "";
            bool wav = outPath.EndsWith(".wav", StringComparison.OrdinalIgnoreCase);
            string codec = wav ? "-c:a pcm_s16le" : "-c:a libmp3lame -b:a 192k";
            string args = $"-nostdin -y {seek}-i \"{audio.Path}\" -vn {codec} \"{outPath}\"";
            return await RunFfmpegAsync(args, ct) && File.Exists(outPath);
        }

        /// <summary>
        /// v1.4 — cuts the highlight segments out of their source videos and joins them into one
        /// 1080p MP4 that keeps the clips' own sound (silence for sources without sound).
        /// Phase 3 used to export the whole SOURCE video instead of the highlight.
        /// </summary>
        public static async Task<bool> CutSegmentsAsync(IList<HighlightSegment> segments, string outPath, CancellationToken ct)
        {
            if (segments == null || segments.Count == 0) return false;
            var inv = CultureInfo.InvariantCulture;
            var inputs = new System.Text.StringBuilder();
            var graph = new System.Text.StringBuilder();
            var concatIn = new System.Text.StringBuilder();
            int i = 0;
            foreach (var seg in segments.OrderBy(s => s.Order))
            {
                if (string.IsNullOrEmpty(seg.SourcePath) || !File.Exists(seg.SourcePath) || seg.Duration <= 0.05) continue;
                string dur = seg.Duration.ToString("F3", inv);
                inputs.Append($"-ss {Math.Max(0, seg.SourceStart).ToString("F3", inv)} -t {dur} -i \"{seg.SourcePath}\" ");
                graph.Append($"[{i}:v]scale=1920:1080:force_original_aspect_ratio=decrease,pad=1920:1080:(ow-iw)/2:(oh-ih)/2,setsar=1,fps=30,format=yuv420p[v{i}];");
                graph.Append(await HasAudioAsync(seg.SourcePath, ct)
                    ? $"[{i}:a]aformat=sample_rates=48000:channel_layouts=stereo[a{i}];"
                    : $"anullsrc=r=48000:cl=stereo,atrim=duration={dur}[a{i}];");
                concatIn.Append($"[v{i}][a{i}]");
                i++;
            }
            if (i == 0) return false;
            graph.Append($"{concatIn}concat=n={i}:v=1:a=1[v][a]");
            string args = $"-nostdin -y {inputs}-filter_complex \"{graph}\" -map \"[v]\" -map \"[a]\" " +
                          $"-c:v libx264 -preset veryfast -crf 18 -c:a aac -b:a 192k -movflags +faststart \"{outPath}\"";
            return await RunFfmpegAsync(args, ct) && File.Exists(outPath) && new FileInfo(outPath).Length > 1000;
        }

        /// <summary>True when the file has at least one audio stream (ffprobe next to ffmpeg.exe).</summary>
        public static async Task<bool> HasAudioAsync(string path, CancellationToken ct)
        {
            string probe = Path.Combine(Path.GetDirectoryName(FfmpegPath) ?? "", "ffprobe.exe");
            if (!File.Exists(probe)) return true;   // can't tell — assume the usual case
            try
            {
                using var p = new Process
                {
                    StartInfo = new ProcessStartInfo(probe,
                        $"-v error -select_streams a -show_entries stream=index -of csv=p=0 \"{path}\"")
                    {
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true
                    }
                };
                p.Start();
                var outTask = p.StandardOutput.ReadToEndAsync();
                var errTask = p.StandardError.ReadToEndAsync();
                await p.WaitForExitOrKillAsync(ct);
                string output = await outTask;
                await errTask;
                return !string.IsNullOrWhiteSpace(output);
            }
            catch (OperationCanceledException) { throw; }
            catch { return true; }
        }

        /// <summary>
        /// Converts a finished MP4 render into WebM (VP9 + Opus) or AVI (MPEG-4 + MP3).
        /// Returns true when <paramref name="outPath"/> was written.
        /// </summary>
        public static async Task<bool> ConvertContainerAsync(string mp4Path, string outPath, CancellationToken ct,
                                                             string codec = "H264", string quality = "Medium", bool useGpu = false)
        {
            string ext = Path.GetExtension(outPath).ToLowerInvariant();
            // v2.0: H.265 (HEVC) and ProRes 422 HQ. The quality follows Export options.
            int hevcCrf = quality switch { "Maximum" => 16, "High" => 20, "Low" => 30, _ => 25 };
            string codecs = ext switch
            {
                ".webm" => $"-c:v libvpx-vp9 -crf {(quality == "Maximum" ? 20 : quality == "High" ? 26 : 32)} -b:v 0 -row-mt 1 -c:a libopus -b:a 160k",
                ".avi" => "-c:v mpeg4 -q:v 3 -c:a libmp3lame -b:a 192k",
                // v2.0: DNxHR (Avid / Resolve intermediate), HQ 8-bit or HQX 10-bit
                ".mov" when codec == "DNxHR" => "-c:v dnxhd -profile:v dnxhr_hq -pix_fmt yuv422p -c:a pcm_s16le -ar 48000",
                ".mov" when codec == "DNxHR10" => "-c:v dnxhd -profile:v dnxhr_hqx -pix_fmt yuv422p10le -c:a pcm_s24le -ar 48000",
                ".mov" => "-c:v prores_ks -profile:v 3 -vendor apl0 -pix_fmt yuv422p10le -c:a pcm_s16le -ar 48000",
                // v2.0: lossless archive (FFV1, 10-bit) in Matroska
                ".mkv" => "-c:v ffv1 -level 3 -g 1 -slices 16 -slicecrc 1 -pix_fmt yuv422p10le -c:a flac",
                ".mp4" when codec == "H265" => $"-c:v libx265 -preset medium -crf {hevcCrf} -tag:v hvc1 -pix_fmt yuv420p -c:a copy -movflags +faststart",
                // v2.0: H.265 Main 10 (10-bit)
                ".mp4" when codec == "H265_10" => $"-c:v libx265 -preset medium -crf {hevcCrf} -profile:v main10 -tag:v hvc1 -pix_fmt yuv420p10le -c:a copy -movflags +faststart",
                _ => "-c copy"
            };
            // v2.1: HDR10 (PQ) or HLG — H.265 10-bit in BT.2020 with the HDR signalling, made from the
            // finished picture (SDR white placed at 203 nits, as broadcasters do); zscale does the colour
            if (ext == ".mp4" && codec is "HDR10" or "HLG")
            {
                bool pq = codec == "HDR10";
                string trc = pq ? "smpte2084" : "arib-std-b67";
                string x265 = "repeat-headers=1:colorprim=bt2020:colormatrix=bt2020nc:transfer=" + trc +
                              (pq ? ":hdr10=1:hdr10-opt=1:master-display=G(8500,39850)B(6550,2300)R(35400,14600)WP(15635,16450)L(10000000,1):max-cll=1000,400" : "");
                string tags = $"-color_primaries bt2020 -color_trc {trc} -colorspace bt2020nc -color_range tv";
                string vf = $"zscale=transferin=bt709:primariesin=bt709:matrixin=bt709:rangein=tv:transfer={(pq ? "smpte2084" : "arib-std-b67")}:primaries=bt2020:matrix=bt2020nc:range=tv:npl=203,format=yuv420p10le";
                string hdr = $"-nostdin -y -i \"{mp4Path}\" -vf \"{vf}\" -c:v libx265 -preset medium -crf {hevcCrf} -profile:v main10 -x265-params \"{x265}\" {tags} -tag:v hvc1 -c:a copy -movflags +faststart \"{outPath}\"";
                if (await RunFfmpegAsync(hdr, ct) && File.Exists(outPath) && new FileInfo(outPath).Length > 1000) return true;
                // FFmpeg without zscale: the same file, only marked as HDR (the colours are not converted)
                AppLog.Warn("HDR export: zscale not available, writing HDR signalling only");
                string tagOnly = $"-nostdin -y -i \"{mp4Path}\" -vf format=yuv420p10le -c:v libx265 -preset medium -crf {hevcCrf} -profile:v main10 -x265-params \"{x265}\" {tags} -tag:v hvc1 -c:a copy -movflags +faststart \"{outPath}\"";
                return await RunFfmpegAsync(tagOnly, ct) && File.Exists(outPath) && new FileInfo(outPath).Length > 1000;
            }
            if (ext == ".mp4" && (codec == "H265" || codec == "H265_10") && useGpu)
            {
                // the NVIDIA encoder first (much faster); the CPU encoder if it is not there
                string tenBit = codec == "H265_10" ? "-profile:v main10 -pix_fmt p010le" : "-pix_fmt yuv420p";
                string gpu = $"-nostdin -y -i \"{mp4Path}\" -c:v hevc_nvenc -preset p5 -rc vbr -cq {hevcCrf} -b:v 0 -tag:v hvc1 {tenBit} -c:a copy -movflags +faststart \"{outPath}\"";
                if (await RunFfmpegAsync(gpu, ct) && File.Exists(outPath) && new FileInfo(outPath).Length > 1000) return true;
            }
            string args = $"-nostdin -y -i \"{mp4Path}\" {codecs} \"{outPath}\"";
            return await RunFfmpegAsync(args, ct) && File.Exists(outPath) && new FileInfo(outPath).Length > 1000;
        }
    }
}
