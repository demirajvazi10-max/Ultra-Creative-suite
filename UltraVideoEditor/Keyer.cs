namespace UltraVideoEditor
{
    /// <summary>
    /// v2.1 — helpers for the green / blue screen keyer of layers: the key colour, and which
    /// spill (reflected colour on edges and hair) to remove.
    /// </summary>
    public static class Keyer
    {
        /// <summary>The key colour as FFmpeg writes it ("0x00B140"), or null when there is none.</summary>
        public static string ColorOf(LayerSettings ls) => ls?.ChromaKey switch
        {
            "green" => "0x00B140",
            "blue" => "0x0047BB",
            "custom" when ColorAnalyzer.TryParseHex(ls.KeyColor, out _, out _, out _) => "0x" + ls.KeyColor.Trim().TrimStart('#').ToUpperInvariant(),
            _ => null
        };

        /// <summary>"green" or "blue" for despill; null when the key colour is neither.</summary>
        public static string SpillType(LayerSettings ls)
        {
            if (ls?.ChromaKey == "green") return "green";
            if (ls?.ChromaKey == "blue") return "blue";
            if (ls?.ChromaKey == "custom" && ColorAnalyzer.TryParseHex(ls.KeyColor, out int r, out int g, out int b))
                return g > r && g >= b ? "green" : b > r && b > g ? "blue" : null;
            return null;
        }
    }
}
