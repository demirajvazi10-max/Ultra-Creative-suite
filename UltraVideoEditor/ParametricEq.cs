using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace UltraVideoEditor
{
    public enum EqBandType
    {
        LowShelf,
        Peak,
        HighShelf,
        LowCut,
        HighCut,
        Notch
    }

    /// <summary>
    /// v2.1 — one band of a track's parametric equaliser, with optional gain automation over time.
    /// </summary>
    public class EqBand
    {
        public EqBandType Type { get; set; } = EqBandType.Peak;
        public double Frequency { get; set; } = 1000;
        public double Gain { get; set; } = 0;
        public double Q { get; set; } = 1.0;
        public bool Enabled { get; set; } = true;
        public List<AutomationPoint> GainPoints { get; set; }

        public bool HasGainPoints => GainPoints != null && GainPoints.Count > 0;

        public bool SupportsGain =>
            Type == EqBandType.LowShelf || Type == EqBandType.Peak || Type == EqBandType.HighShelf;

        public EqBand Clone() => new EqBand
        {
            Type = Type,
            Frequency = Frequency,
            Gain = Gain,
            Q = Q,
            Enabled = Enabled,
            GainPoints = GainPoints?.Select(p => new AutomationPoint { Time = p.Time, Value = p.Value }).ToList()
        };

        public override string ToString()
        {
            var inv = CultureInfo.InvariantCulture;
            string typeName = ParametricEq.TypeName(Type);
            string freq = Math.Round(Math.Clamp(Frequency, 20, 20000)).ToString("0", inv);
            string q = Math.Clamp(Q, 0.1, 18.0).ToString("0.##", inv);
            string baseStr = SupportsGain
                ? LanguageManager.F("mxe_band_item", typeName, freq, (Gain >= 0 ? "+" : "") + Gain.ToString("0.#", inv), q)
                : LanguageManager.F("mxe_band_item_nogain", typeName, freq, q);
            if (!Enabled) baseStr += ", " + LanguageManager.T("mxe_band_off");
            if (HasGainPoints) baseStr += ", " + LanguageManager.F("mxe_band_pts", GainPoints.Count);
            return baseStr;
        }
    }

    public sealed class EqPreset
    {
        public string Id { get; set; } = "";
        public string NameKey { get; set; } = "";
        public Func<List<EqBand>> CreateBands { get; set; }
        public string Name => LanguageManager.T(NameKey);
    }

    /// <summary>
    /// v2.1 — parametric EQ presets, legacy 3-band migration, and FFmpeg filter builder.
    /// </summary>
    public static class ParametricEq
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static readonly IReadOnlyList<EqPreset> Presets = new List<EqPreset>
        {
            new EqPreset
            {
                Id = "flat",
                NameKey = "mxe_preset_flat",
                CreateBands = () => new List<EqBand>()
            },
            new EqPreset
            {
                Id = "voice_clarity",
                NameKey = "mxe_preset_voice",
                CreateBands = () => new List<EqBand>
                {
                    new EqBand { Type = EqBandType.LowCut, Frequency = 85, Q = 0.707 },
                    new EqBand { Type = EqBandType.Peak, Frequency = 250, Gain = -3.0, Q = 1.4 },
                    new EqBand { Type = EqBandType.Peak, Frequency = 3200, Gain = 3.5, Q = 1.2 },
                    new EqBand { Type = EqBandType.HighShelf, Frequency = 9000, Gain = 2.5, Q = 0.7 }
                }
            },
            new EqPreset
            {
                Id = "warm",
                NameKey = "mxe_preset_warm",
                CreateBands = () => new List<EqBand>
                {
                    new EqBand { Type = EqBandType.LowShelf, Frequency = 140, Gain = 3.5, Q = 0.7 },
                    new EqBand { Type = EqBandType.Peak, Frequency = 3500, Gain = -2.0, Q = 1.2 },
                    new EqBand { Type = EqBandType.HighShelf, Frequency = 8500, Gain = -2.0, Q = 0.7 }
                }
            },
            new EqPreset
            {
                Id = "remove_rumble",
                NameKey = "mxe_preset_rumble",
                CreateBands = () => new List<EqBand>
                {
                    new EqBand { Type = EqBandType.LowCut, Frequency = 100, Q = 0.707 },
                    new EqBand { Type = EqBandType.Notch, Frequency = 50, Q = 6.0 }
                }
            },
            new EqPreset
            {
                Id = "telephone",
                NameKey = "mxe_preset_phone",
                CreateBands = () => new List<EqBand>
                {
                    new EqBand { Type = EqBandType.LowCut, Frequency = 350, Q = 0.8 },
                    new EqBand { Type = EqBandType.HighCut, Frequency = 3400, Q = 0.8 },
                    new EqBand { Type = EqBandType.Peak, Frequency = 1400, Gain = 4.0, Q = 1.2 }
                }
            },
            new EqPreset
            {
                Id = "podcast",
                NameKey = "mxe_preset_podcast",
                CreateBands = () => new List<EqBand>
                {
                    new EqBand { Type = EqBandType.LowCut, Frequency = 80, Q = 0.707 },
                    new EqBand { Type = EqBandType.LowShelf, Frequency = 120, Gain = 2.5, Q = 0.7 },
                    new EqBand { Type = EqBandType.Peak, Frequency = 320, Gain = -2.5, Q = 1.6 },
                    new EqBand { Type = EqBandType.Peak, Frequency = 4000, Gain = 3.0, Q = 1.1 },
                    new EqBand { Type = EqBandType.HighShelf, Frequency = 10000, Gain = 2.0, Q = 0.7 }
                }
            }
        };

        public static EqPreset FindPreset(string id) =>
            Presets.FirstOrDefault(p => string.Equals(p.Id, id, StringComparison.OrdinalIgnoreCase));

        public static string TypeName(EqBandType t) => LanguageManager.T(t switch
        {
            EqBandType.LowShelf => "mxe_type_lowshelf",
            EqBandType.Peak => "mxe_type_peak",
            EqBandType.HighShelf => "mxe_type_highshelf",
            EqBandType.LowCut => "mxe_type_lowcut",
            EqBandType.HighCut => "mxe_type_highcut",
            EqBandType.Notch => "mxe_type_notch",
            _ => "mxe_type_peak"
        });

        public static string FilterName(EqBandType t) => t switch
        {
            EqBandType.LowShelf => "bass",
            EqBandType.Peak => "equalizer",
            EqBandType.HighShelf => "treble",
            EqBandType.LowCut => "highpass",
            EqBandType.HighCut => "lowpass",
            EqBandType.Notch => "bandreject",
            _ => "equalizer"
        };

        /// <summary>Converts a legacy 3-band EQ (Low/Mid/High) into parametric EQ bands.</summary>
        public static List<EqBand> MigrateLegacyThreeBand(double low, double mid, double high)
        {
            var list = new List<EqBand>();
            if (Math.Abs(low) > 0.01) list.Add(new EqBand { Type = EqBandType.Peak, Frequency = 120, Gain = Math.Clamp(low, -24, 24), Q = 0.7 });
            if (Math.Abs(mid) > 0.01) list.Add(new EqBand { Type = EqBandType.Peak, Frequency = 1000, Gain = Math.Clamp(mid, -24, 24), Q = 0.7 });
            if (Math.Abs(high) > 0.01) list.Add(new EqBand { Type = EqBandType.Peak, Frequency = 8000, Gain = Math.Clamp(high, -24, 24), Q = 0.7 });
            return list;
        }

        /// <summary>Builds the FFmpeg filter string for one parametric EQ band, or null if inactive.</summary>
        public static string BuildBandFilter(EqBand band, string instanceId = null)
        {
            if (band == null || !band.Enabled) return null;
            bool hasPts = band.SupportsGain && band.HasGainPoints;
            if (band.SupportsGain && Math.Abs(band.Gain) < 0.01 && !hasPts) return null;

            double freq = Math.Clamp(band.Frequency, 20, 20000);
            double q = Math.Clamp(band.Q > 0 ? band.Q : 0.707, 0.1, 18.0);
            string fn = FilterName(band.Type);
            string head = string.IsNullOrEmpty(instanceId) ? fn : $"{fn}@{instanceId}";
            string N(double v) => v.ToString("0.###", Inv);

            if (!band.SupportsGain)
                return $"{head}=f={N(freq)}:width_type=q:w={N(q)}";

            double initGain = hasPts
                ? Math.Clamp(band.GainPoints.OrderBy(p => p.Time).First().Value, -24, 24)
                : Math.Clamp(band.Gain, -24, 24);
            return $"{head}=f={N(freq)}:width_type=q:w={N(q)}:g={N(initGain)}";
        }
    }
}
