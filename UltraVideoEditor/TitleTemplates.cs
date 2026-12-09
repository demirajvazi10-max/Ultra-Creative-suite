using System;
using System.Collections.Generic;
using System.Linq;

namespace UltraVideoEditor
{
    /// <summary>v2.1 — visual style preset for title templates (clean, bold, cinematic, playful).</summary>
    public sealed class TitleStyle
    {
        public string Id { get; set; } = "";
        public string NameKey { get; set; } = "";
        public string DescriptionKey { get; set; } = "";
        public string Color { get; set; } = "#FFFFFF";
        public bool Box { get; set; }
        public string PreferredAnimation { get; set; } = "Fade";
        public double FontScale { get; set; } = 1.0;

        public string Name => LanguageManager.T(NameKey);
        public string Description => LanguageManager.T(DescriptionKey);
    }

    /// <summary>v2.1 — ready-made title template stored as pure data.</summary>
    public sealed class TitleTemplate
    {
        public string Id { get; set; } = "";
        public string NameKey { get; set; } = "";
        public string DescriptionKey { get; set; } = "";
        public string DefaultTextKey { get; set; } = "";
        public string DefaultSubtitleKey { get; set; } = "";
        public string Position { get; set; } = "Center";
        public string Animation { get; set; } = "Fade";
        public int FontSize { get; set; } = 64;
        public string Color { get; set; } = "#FFFFFF";
        public bool Box { get; set; }
        public double StartIn { get; set; } = 0;
        public double Length { get; set; } = 4.0;

        public string Name => LanguageManager.T(NameKey);
        public string Description => LanguageManager.T(DescriptionKey);
        public string DefaultText => string.IsNullOrEmpty(DefaultTextKey) ? "" : LanguageManager.T(DefaultTextKey);
        public string DefaultSubtitle => string.IsNullOrEmpty(DefaultSubtitleKey) ? "" : LanguageManager.T(DefaultSubtitleKey);
    }

    /// <summary>
    /// v2.1 — data catalog of title templates and styles, plus helper to build TextOverlayData.
    /// </summary>
    public static class TitleTemplates
    {
        public static readonly IReadOnlyList<TitleStyle> Styles = new List<TitleStyle>
        {
            new TitleStyle
            {
                Id = "clean",
                NameKey = "ttp_style_clean",
                DescriptionKey = "ttp_style_clean_desc",
                Color = "#FFFFFF",
                Box = false,
                PreferredAnimation = "Fade",
                FontScale = 1.0
            },
            new TitleStyle
            {
                Id = "bold",
                NameKey = "ttp_style_bold",
                DescriptionKey = "ttp_style_bold_desc",
                Color = "#FFD700",
                Box = true,
                PreferredAnimation = "Zoom",
                FontScale = 1.15
            },
            new TitleStyle
            {
                Id = "cinematic",
                NameKey = "ttp_style_cinematic",
                DescriptionKey = "ttp_style_cinematic_desc",
                Color = "#FFFFFF",
                Box = false,
                PreferredAnimation = "Fade",
                FontScale = 0.92
            },
            new TitleStyle
            {
                Id = "playful",
                NameKey = "ttp_style_playful",
                DescriptionKey = "ttp_style_playful_desc",
                Color = "#42A5F5",
                Box = true,
                PreferredAnimation = "SlideUp",
                FontScale = 1.08
            }
        };

        public static readonly IReadOnlyList<TitleTemplate> All = new List<TitleTemplate>
        {
            new TitleTemplate
            {
                Id = "lower_third",
                NameKey = "ttp_tpl_lower_third",
                DescriptionKey = "ttp_tpl_lower_third_desc",
                DefaultTextKey = "ttp_tpl_lower_third_txt",
                DefaultSubtitleKey = "ttp_tpl_lower_third_sub",
                Position = "Lower third",
                Animation = "SlideLeft",
                FontSize = 52,
                Color = "#FFFFFF",
                Box = true,
                StartIn = 0,
                Length = 5.0
            },
            new TitleTemplate
            {
                Id = "chapter",
                NameKey = "ttp_tpl_chapter",
                DescriptionKey = "ttp_tpl_chapter_desc",
                DefaultTextKey = "ttp_tpl_chapter_txt",
                DefaultSubtitleKey = "ttp_tpl_chapter_sub",
                Position = "Center",
                Animation = "Fade",
                FontSize = 84,
                Color = "#FFFFFF",
                Box = false,
                StartIn = 0,
                Length = 4.0
            },
            new TitleTemplate
            {
                Id = "credits",
                NameKey = "ttp_tpl_credits",
                DescriptionKey = "ttp_tpl_credits_desc",
                DefaultTextKey = "ttp_tpl_credits_txt",
                DefaultSubtitleKey = "ttp_tpl_credits_sub",
                Position = "Bottom center",
                Animation = "SlideUp",
                FontSize = 44,
                Color = "#FFFFFF",
                Box = false,
                StartIn = 0,
                Length = 0
            },
            new TitleTemplate
            {
                Id = "quote",
                NameKey = "ttp_tpl_quote",
                DescriptionKey = "ttp_tpl_quote_desc",
                DefaultTextKey = "ttp_tpl_quote_txt",
                DefaultSubtitleKey = "ttp_tpl_quote_sub",
                Position = "Center",
                Animation = "Fade",
                FontSize = 56,
                Color = "#FFD700",
                Box = true,
                StartIn = 0,
                Length = 6.0
            },
            new TitleTemplate
            {
                Id = "countdown",
                NameKey = "ttp_tpl_countdown",
                DescriptionKey = "ttp_tpl_countdown_desc",
                DefaultTextKey = "ttp_tpl_countdown_txt",
                DefaultSubtitleKey = "ttp_tpl_countdown_sub",
                Position = "Center",
                Animation = "Zoom",
                FontSize = 120,
                Color = "#FFD700",
                Box = false,
                StartIn = 0,
                Length = 3.0
            },
            new TitleTemplate
            {
                Id = "social_caption",
                NameKey = "ttp_tpl_social",
                DescriptionKey = "ttp_tpl_social_desc",
                DefaultTextKey = "ttp_tpl_social_txt",
                DefaultSubtitleKey = "ttp_tpl_social_sub",
                Position = "Bottom center",
                Animation = "SlideUp",
                FontSize = 60,
                Color = "#FFFFFF",
                Box = true,
                StartIn = 0,
                Length = 4.0
            },
            new TitleTemplate
            {
                Id = "subscribe",
                NameKey = "ttp_tpl_subscribe",
                DescriptionKey = "ttp_tpl_subscribe_desc",
                DefaultTextKey = "ttp_tpl_subscribe_txt",
                DefaultSubtitleKey = "ttp_tpl_subscribe_sub",
                Position = "Bottom right",
                Animation = "SlideLeft",
                FontSize = 48,
                Color = "#E53935",
                Box = true,
                StartIn = 0,
                Length = 5.0
            },
            new TitleTemplate
            {
                Id = "main_title",
                NameKey = "ttp_tpl_main_title",
                DescriptionKey = "ttp_tpl_main_title_desc",
                DefaultTextKey = "ttp_tpl_main_title_txt",
                DefaultSubtitleKey = "ttp_tpl_main_title_sub",
                Position = "Center",
                Animation = "Zoom",
                FontSize = 96,
                Color = "#FFFFFF",
                Box = false,
                StartIn = 0,
                Length = 4.5
            },
            new TitleTemplate
            {
                Id = "location_stamp",
                NameKey = "ttp_tpl_location",
                DescriptionKey = "ttp_tpl_location_desc",
                DefaultTextKey = "ttp_tpl_location_txt",
                DefaultSubtitleKey = "ttp_tpl_location_sub",
                Position = "Top left",
                Animation = "Fade",
                FontSize = 40,
                Color = "#FFFFFF",
                Box = true,
                StartIn = 0,
                Length = 4.0
            }
        };

        public static TitleTemplate FindTemplate(string id) =>
            All.FirstOrDefault(t => string.Equals(t.Id, id, StringComparison.OrdinalIgnoreCase));

        public static TitleStyle FindStyle(string id) =>
            Styles.FirstOrDefault(s => string.Equals(s.Id, id, StringComparison.OrdinalIgnoreCase));

        /// <summary>Checks whether <paramref name="text"/> is empty or equal to any template's sample text.</summary>
        public static bool IsEmptyOrSampleText(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return true;
            string trimmed = text.Trim();
            return All.Any(t => string.Equals(t.DefaultText, trimmed, StringComparison.Ordinal));
        }

        public static bool IsEmptyOrSampleSubtitle(string subtitle)
        {
            if (string.IsNullOrWhiteSpace(subtitle)) return true;
            string trimmed = subtitle.Trim();
            return All.Any(t => string.Equals(t.DefaultSubtitle, trimmed, StringComparison.Ordinal));
        }

        /// <summary>Builds a TextOverlayData from a template, optional style, and clip length.</summary>
        public static TextOverlayData Build(TitleTemplate tpl, TitleStyle style, double clipDuration)
        {
            if (tpl == null) return new TextOverlayData();
            double dur = Math.Max(0.5, clipDuration);
            int size = (int)Math.Round(tpl.FontSize * (style?.FontScale ?? 1.0));
            return new TextOverlayData
            {
                Enabled = true,
                Text = tpl.DefaultText,
                Subtitle = tpl.DefaultSubtitle,
                Position = tpl.Position,
                Animation = style?.PreferredAnimation ?? tpl.Animation,
                SelectedFontSize = Math.Clamp(size, 16, 200),
                Color = style?.Color ?? tpl.Color,
                Box = style?.Box ?? tpl.Box,
                StartIn = Math.Clamp(tpl.StartIn, 0, dur),
                Length = tpl.Length <= 0 ? 0 : Math.Clamp(tpl.Length, 0.5, dur)
            };
        }
    }
}
