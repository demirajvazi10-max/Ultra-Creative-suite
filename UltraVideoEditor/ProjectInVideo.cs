using System.IO;
using System.IO.Compression;
using System.Text;
using Newtonsoft.Json;

namespace UltraVideoEditor
{
    /// <summary>
    /// v2.1 — "a video that remembers how it was made". After an export, the whole project
    /// (timeline, subtitles, markers, transitions, mixer, tracks) is written into the MP4 / MOV
    /// file itself, as one extra top-level box of the kind the ISO media format reserves for
    /// private data ('uuid'). Players, YouTube and every other program skip boxes they do not
    /// know, so the video plays as before; Ultra Video Editor finds the box and opens the video
    /// again as a timeline (File → Open project from a video), even when the project file is
    /// long gone or the video came from somebody else.
    ///
    /// Clip paths are stored as they are and also relative to the video's folder, so a video
    /// moved together with its media still finds it. Settings can switch the embedding off
    /// (the project lists file paths, which a shared video then carries along).
    /// </summary>
    public static class ProjectInVideo
    {
        /// <summary>What travels inside the video.</summary>
        public sealed class Envelope
        {
            public int Version { get; set; } = 1;
            public string App { get; set; } = "Ultra Video Editor";
            public DateTime ExportedUtc { get; set; }
            public string ProjectPath { get; set; }
            public string ProjectName { get; set; }
            public ProjectData Project { get; set; }
        }

        // a fixed id for our box (random, generated once)
        private static readonly byte[] BoxId =
        {
            0x55, 0x4C, 0x54, 0x52, 0x41, 0x8A, 0x4E, 0x1B, 0x9C, 0x3D, 0x62, 0x71, 0xE5, 0x07, 0xB4, 0x2F
        };
        private static readonly byte[] Magic = Encoding.ASCII.GetBytes("ULTRAPRJ");

        public static bool Supports(string videoPath) =>
            Path.GetExtension(videoPath ?? "").ToLowerInvariant() is ".mp4" or ".m4v" or ".mov";

        /// <summary>Appends the project to the video (replacing an older embedded project). Returns false on failure.</summary>
        public static bool Embed(string videoPath, Envelope envelope)
        {
            if (!Supports(videoPath) || !File.Exists(videoPath)) return false;
            try
            {
                byte[] json = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(envelope));
                byte[] packed;
                using (var ms = new MemoryStream())
                {
                    using (var gz = new GZipStream(ms, CompressionLevel.Optimal, leaveOpen: true)) gz.Write(json, 0, json.Length);
                    packed = ms.ToArray();
                }
                long boxSize = 8 + 16 + Magic.Length + packed.Length;
                if (boxSize > uint.MaxValue) return false;

                using var fs = new FileStream(videoPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
                long existing = FindOurBox(fs, out long existingSize);
                if (existing >= 0 && existing + existingSize == fs.Length) fs.SetLength(existing);   // ours is last: replace it
                else if (existing >= 0) return false;   // ours sits in the middle: leave the file alone

                fs.Seek(0, SeekOrigin.End);
                var head = new byte[8];
                head[0] = (byte)(boxSize >> 24); head[1] = (byte)(boxSize >> 16); head[2] = (byte)(boxSize >> 8); head[3] = (byte)boxSize;
                head[4] = (byte)'u'; head[5] = (byte)'u'; head[6] = (byte)'i'; head[7] = (byte)'d';
                fs.Write(head);
                fs.Write(BoxId);
                fs.Write(Magic);
                fs.Write(packed);
                return true;
            }
            catch (Exception ex)
            {
                AppLog.Error("Embedding the project in the video", ex);
                return false;
            }
        }

        /// <summary>Reads the project out of a video; null when the video carries none.</summary>
        public static Envelope Read(string videoPath)
        {
            try
            {
                using var fs = new FileStream(videoPath, FileMode.Open, FileAccess.Read, FileShare.Read);
                long at = FindOurBox(fs, out long size);
                if (at < 0) return null;
                long payloadAt = at + 8 + 16 + Magic.Length;
                long payloadLen = size - (8 + 16 + Magic.Length);
                if (payloadLen <= 0 || payloadLen > 512L * 1024 * 1024) return null;
                fs.Seek(payloadAt, SeekOrigin.Begin);
                var packed = new byte[payloadLen];
                fs.ReadExactly(packed);
                using var gz = new GZipStream(new MemoryStream(packed), CompressionMode.Decompress);
                using var reader = new StreamReader(gz, Encoding.UTF8);
                return JsonConvert.DeserializeObject<Envelope>(reader.ReadToEnd());
            }
            catch (Exception ex)
            {
                AppLog.Info("Reading a project from a video: " + ex.Message);
                return null;
            }
        }

        /// <summary>Walks the top-level boxes and returns where our box starts (-1 = none).</summary>
        private static long FindOurBox(FileStream fs, out long size)
        {
            size = 0;
            long pos = 0, len = fs.Length;
            var head = new byte[16];
            var id = new byte[16];
            var magic = new byte[Magic.Length];
            for (int guard = 0; pos + 8 <= len && guard < 100000; guard++)
            {
                fs.Seek(pos, SeekOrigin.Begin);
                if (fs.Read(head, 0, 8) < 8) break;
                long boxSize = ((long)head[0] << 24) | ((long)head[1] << 16) | ((long)head[2] << 8) | head[3];
                int header = 8;
                if (boxSize == 1)
                {
                    if (fs.Read(head, 8, 8) < 8) break;
                    boxSize = 0;
                    for (int i = 8; i < 16; i++) boxSize = (boxSize << 8) | head[i];
                    header = 16;
                }
                else if (boxSize == 0) boxSize = len - pos;   // runs to the end of the file
                if (boxSize < header || pos + boxSize > len) break;

                if (head[4] == 'u' && head[5] == 'u' && head[6] == 'i' && head[7] == 'd' && header == 8 &&
                    boxSize >= 8 + 16 + Magic.Length)
                {
                    fs.Read(id, 0, 16);
                    fs.Read(magic, 0, magic.Length);
                    if (id.AsSpan().SequenceEqual(BoxId) && magic.AsSpan().SequenceEqual(Magic)) { size = boxSize; return pos; }
                }
                pos += boxSize;
            }
            return -1;
        }
    }
}
