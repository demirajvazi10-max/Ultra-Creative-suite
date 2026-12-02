// Localization for Ultra Captions: English and Serbian (Latin script).
//
// How it works: the English text is the key. L.T("Open") returns the Serbian text when Serbian is on,
// and the English text otherwise (also for anything not translated yet, so nothing ever shows a blank).
// L.Apply(window) walks the window and translates every fixed label (Content, Header, Text, Title,
// tooltips and screen-reader names) in place; it can be called again after switching the language,
// so the switch is instant, no restart. Values that come from bindings are never touched.
// Inside DataTemplates use {loc:T 'English text'} in XAML.
//
// The choice is saved in %LOCALAPPDATA%\UltraCaptions\language.txt. Until the user picks one,
// the app starts in English, like every other Ultra app; Serbian is one click away.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Markup;

namespace UltraCaptions
{
    public static partial class L
    {
        private static readonly string SettingsPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "UltraCaptions", "language.txt");

        private static Dictionary<string, string>? _toEnglish;

        public static bool Serbian { get; private set; }

        /// <summary>Raised after the language changes, so windows can refresh texts they build in code.</summary>
        public static event Action? Changed;

        static L()
        {
            try
            {
                if (File.Exists(SettingsPath))
                {
                    Serbian = File.ReadAllText(SettingsPath).Trim() == "sr";
                    return;
                }
            }
            catch { }
            // No choice saved yet: English, the default of the whole Ultra family.
            Serbian = false;
        }

        public static string T(string english)
            => Serbian && Sr.TryGetValue(english, out var s) ? s : english;

        public static string F(string englishFormat, params object?[] args)
        {
            try { return string.Format(T(englishFormat), args); }
            catch (FormatException) { return string.Format(englishFormat, args); }
        }

        public static void SetLanguage(bool serbian)
        {
            Serbian = serbian;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
                File.WriteAllText(SettingsPath, serbian ? "sr" : "en");
            }
            catch { }
            foreach (Window w in Application.Current.Windows) Apply(w);
            Changed?.Invoke();
        }

        /// <summary>Switches between English and Serbian and says so (the button that calls this keeps focus).</summary>
        public static void Toggle(Button languageButton)
        {
            SetLanguage(!Serbian);
            UpdateLanguageButton(languageButton);
            var peer = UIElementAutomationPeer.FromElement(languageButton) ?? UIElementAutomationPeer.CreatePeerForElement(languageButton);
            peer?.RaiseNotificationEvent(AutomationNotificationKind.Other, AutomationNotificationProcessing.ImportantMostRecent,
                Serbian ? "Jezik: srpski" : "Language: English", "UltraLanguage");
        }

        /// <summary>The language button always shows the OTHER language, written in that language.</summary>
        public static void UpdateLanguageButton(Button b)
        {
            // The name is just the other language's name, like the visible text; the explanation is
            // in the help text, in the language the user is reading now - never two languages mixed.
            b.Content = Serbian ? "English" : "Srpski";
            AutomationProperties.SetName(b, Serbian ? "English" : "Srpski");
            AutomationProperties.SetHelpText(b, Serbian ? "Prebacuje ceo program na engleski." : "Switches the whole program to Serbian.");
        }

        private static string Translate(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            if (_toEnglish == null)
            {
                _toEnglish = new Dictionary<string, string>();
                foreach (var kv in Sr) _toEnglish[kv.Value] = kv.Key;
            }
            string english = _toEnglish.TryGetValue(text, out var en) ? en : text;
            return T(english);
        }

        // Translates one property only when it holds a plain local string (not a binding or resource).
        private static void Fix(DependencyObject o, DependencyProperty p)
        {
            if (o.ReadLocalValue(p) is string s && !BindingOperations.IsDataBound(o, p))
            {
                var t = Translate(s);
                if (!ReferenceEquals(t, s) && t != s) o.SetValue(p, t);
            }
        }

        /// <summary>Translates every fixed label under <paramref name="root"/> to the current language.</summary>
        public static void Apply(DependencyObject root)
        {
            var seen = new HashSet<DependencyObject>();
            Walk(root, seen);
        }

        private static void Walk(DependencyObject o, HashSet<DependencyObject> seen)
        {
            if (!seen.Add(o)) return;
            // The language button always shows the other language's own name ("Srpski" / "English");
            // it must never be translated.
            if (o is FrameworkElement fe && fe.Tag as string == "no-translate") return;

            Fix(o, AutomationProperties.NameProperty);
            Fix(o, AutomationProperties.HelpTextProperty);
            Fix(o, FrameworkElement.ToolTipProperty);
            switch (o)
            {
                case Window w: Fix(w, Window.TitleProperty); break;
                case TextBlock tb: Fix(tb, TextBlock.TextProperty); break;
                case HeaderedContentControl hc: Fix(hc, HeaderedContentControl.HeaderProperty); break;
                case HeaderedItemsControl hi: Fix(hi, HeaderedItemsControl.HeaderProperty); break;
            }
            if (o is ContentControl cc && o is not Window) Fix(cc, ContentControl.ContentProperty);
            if (o is ListView lv && lv.View is GridView gv)
                foreach (var col in gv.Columns) Fix(col, GridViewColumn.HeaderProperty);

            // Logical children (also reaches things not yet shown, like other tabs) ...
            foreach (var child in LogicalTreeHelper.GetChildren(o))
                if (child is DependencyObject d) Walk(d, seen);
            // ... and visual children (reaches the inside of controls such as UserControls and templates).
            if (o is System.Windows.Media.Visual || o is System.Windows.Media.Media3D.Visual3D)
            {
                int n = System.Windows.Media.VisualTreeHelper.GetChildrenCount(o);
                for (int i = 0; i < n; i++) Walk(System.Windows.Media.VisualTreeHelper.GetChild(o, i), seen);
            }
        }
    }

    /// <summary>XAML: {loc:T 'English text'} - for texts inside DataTemplates.</summary>
    [MarkupExtensionReturnType(typeof(string))]
    public sealed class TExtension : MarkupExtension
    {
        public TExtension() { }
        public TExtension(string text) { Text = text; }
        [ConstructorArgument("text")] public string Text { get; set; } = "";
        public override object ProvideValue(IServiceProvider serviceProvider) => L.T(Text);
    }

    public static partial class L
    {
        // English text -> Serbian (Latin script).
        private static readonly Dictionary<string, string> Sr = new()
        {
            ["Theme:"] = "Tema:",
            ["Theme selector"] = "Izbor teme",
            ["Light"] = "Svetla",
            ["Dark"] = "Tamna",
            ["High Contrast"] = "Visok kontrast",
            ["_Theme:"] = "_Tema:",
            ["Theme"] = "Tema",
            ["Same as Windows"] = "Kao u Windowsu",
            ["High contrast"] = "Visok kontrast",
            ["About"] = "O programu",
            ["Close"] = "Zatvori",
            ["Close about dialog"] = "Zatvori prozor O programu",
            ["How to support this project"] = "Kako podržati projekat",
            ["Created by Demir Ajvazi"] = "Autor: Demir Ajvazi",
            ["Version 0.1 (early skeleton)"] = "Verzija 0.1 (rana osnovna verzija)",
            ["Ready."] = "Spremno.",
            ["Open Media..."] = "Otvori medij...",
            ["Open media file"] = "Otvori medijski fajl",
            ["Transcribe with Whisper"] = "Transkribuj pomoću Whisper-a",
            ["Transcribe media with Whisper"] = "Transkribuj medij pomoću Whisper-a",
            ["Import .srt"] = "Uvezi .srt",
            ["Import SRT file"] = "Uvezi SRT fajl",
            ["Import .srt / .txt"] = "Uvezi .srt / .txt",
            ["Import subtitles or text (SRT or TXT file)"] = "Uvezi titl ili tekst (SRT ili TXT fajl)",
            ["Subtitles and text (*.srt;*.txt)|*.srt;*.txt|SubRip subtitle (*.srt)|*.srt|Text file (*.txt)|*.txt"] = "Titlovi i tekst (*.srt;*.txt)|*.srt;*.txt|SubRip titl (*.srt)|*.srt|Tekstualni fajl (*.txt)|*.txt",
            ["Imported {0} lines from {1}. They have no times yet: play the media and mark each line with [ and ]."] = "Uvezeno {0} redova iz {1}. Još nemaju vremena: pusti medij i svaki red označi tasterima [ i ].",
            ["Import failed: {0}"] = "Uvoz nije uspeo: {0}",
            ["Open a media file first (Open Media...)."] = "Prvo otvori medijski fajl (Otvori medij...).",
            ["Transcription is already running."] = "Transkripcija je već u toku.",
            ["The media file was not found."] = "Medijski fajl nije pronađen.",
            ["Preparing the audio..."] = "Pripremam zvuk...",
            ["Transcribing... 0%"] = "Transkribujem... 0%",
            ["Transcribing... {0}%"] = "Transkribujem... {0}%",
            ["First use: downloading the speech model (about 1.1 GB, only once)..."] = "Prvo korišćenje: preuzimam model za govor (oko 1,1 GB, samo jednom)...",
            ["Language of the speech"] = "Jezik govora",
            ["Where to transcribe"] = "Gde da se transkribuje",
            ["On this computer (private)"] = "Na ovom računaru (privatno)",
            ["Groq (online, faster)"] = "Groq (onlajn, brže)",
            ["Groq key..."] = "Groq ključ...",
            ["Enter or change the Groq key"] = "Unesi ili promeni Groq ključ",
            ["Groq key"] = "Groq ključ",
            ["_Groq key:"] = "_Groq ključ:",
            ["Save"] = "Sačuvaj",
            ["Cancel"] = "Otkaži",
            ["Groq key saved."] = "Groq ključ je sačuvan.",
            ["Groq transcribes with the most accurate Whisper model in seconds. It is free: sign in at console.groq.com, open API Keys and create a key. Only the sound of the media is sent to Groq. The key is stored on this computer, encrypted for your Windows account."] = "Groq transkribuje najpreciznijim Whisper modelom za nekoliko sekundi. Besplatan je: prijavi se na console.groq.com, otvori API Keys i napravi ključ. Groq-u se šalje samo zvuk medija. Ključ se čuva na ovom računaru, šifrovan za tvoj Windows nalog.",
            ["Enter your Groq key first (Groq key...)."] = "Prvo unesi Groq ključ (Groq ključ...).",
            ["The recording is too long for one Groq request (about 50 minutes at most). Use local transcription for it."] = "Snimak je predugačak za jedan Groq zahtev (najviše oko 50 minuta). Za njega koristi transkripciju na računaru.",
            ["Sending the sound to Groq and transcribing..."] = "Šaljem zvuk Groq-u i transkribujem...",
            ["Checking a part Groq skipped ({0} of {1})..."] = "Proveravam deo koji je Groq preskočio ({0} od {1})...",
            ["Groq did not accept the key. Check it under Groq key..."] = "Groq nije prihvatio ključ. Proveri ga pod Groq ključ...",
            ["The file is too large for Groq."] = "Fajl je prevelik za Groq.",
            ["Groq's free limit is used up for now. Try again a bit later, or use local transcription."] = "Besplatni Groq limit je trenutno potrošen. Probaj malo kasnije ili koristi transkripciju na računaru.",
            ["Detect language"] = "Prepoznaj jezik",
            ["Serbian"] = "Srpski",
            ["Croatian"] = "Hrvatski",
            ["Bosnian"] = "Bosanski",
            ["English"] = "Engleski",
            ["German"] = "Nemački",
            ["Downloading the speech model... {0}%"] = "Preuzimam model za govor... {0}%",
            ["Windows cannot read the sound of this file ({0}). Try an MP4, MP3, M4A or WAV file."] = "Windows ne može da pročita zvuk ovog fajla ({0}). Probaj MP4, MP3, M4A ili WAV fajl.",
            ["Export .srt"] = "Izvezi .srt",
            ["Export SRT file"] = "Izvezi SRT fajl",
            ["New Line (Ctrl+N)"] = "Novi red (Ctrl+N)",
            ["Add new caption line"] = "Dodaj novi red titla",
            ["Delete Line"] = "Obriši red",
            ["Delete selected caption line"] = "Obriši izabrani red titla",
            ["About Ultra Captions"] = "O programu Ultra Captions",
            ["Caption lines"] = "Redovi titla",
            ["Start"] = "Početak",
            ["End"] = "Kraj",
            ["Text"] = "Tekst",
            ["Selected line"] = "Izabrani red",
            ["Text:"] = "Tekst:",
            ["Caption text for selected line"] = "Tekst titla za izabrani red",
            ["Start:"] = "Početak:",
            ["End:"] = "Kraj:",
            ["Mark Start at current position ( [ )"] = "Označi početak na trenutnoj poziciji ( [ )",
            ["Mark start time at current playback position"] = "Označi vreme početka na trenutnoj poziciji reprodukcije",
            ["Mark End at current position ( ] )"] = "Označi kraj na trenutnoj poziciji ( ] )",
            ["Mark end time at current playback position"] = "Označi vreme kraja na trenutnoj poziciji reprodukcije",
            ["Play / Pause (Space)"] = "Pusti / pauza (razmak)",
            ["Play or pause playback"] = "Pusti ili pauziraj reprodukciju",
            ["Playback position"] = "Pozicija reprodukcije",
            ["Media files (*.mp4;*.mkv;*.mov;*.mp3;*.wav;*.m4a)|*.mp4;*.mkv;*.mov;*.mp3;*.wav;*.m4a|All files (*.*)|*.*"] = "Medijski fajlovi (*.mp4;*.mkv;*.mov;*.mp3;*.wav;*.m4a)|*.mp4;*.mkv;*.mov;*.mp3;*.wav;*.m4a|Svi fajlovi (*.*)|*.*",
            ["SubRip subtitle (*.srt)|*.srt"] = "SubRip titl (*.srt)|*.srt",
            ["Loaded: {0}"] = "Učitano: {0}",
            ["Start marked at {0}."] = "Početak označen na {0}.",
            ["End marked at {0}."] = "Kraj označen na {0}.",
            ["Transcribing with Whisper — this can take a while for longer files..."] = "Transkribujem pomoću Whisper-a — za duže fajlove ovo može da potraje...",
            ["Transcription complete: {0} lines. Review and adjust timing as needed."] = "Transkripcija je gotova: {0} redova. Pregledaj ih i po potrebi doteraj vreme.",
            ["Transcription failed: {0}"] = "Transkripcija nije uspela: {0}",
            ["Imported {0} lines from {1}."] = "Uvezeno {0} redova iz {1}.",
            ["Exported {0} lines to {1}."] = "Izvezeno {0} redova u {1}.",
            ["Whisper not found. Install it with: pip install openai-whisper (requires Python + ffmpeg)."] = "Whisper nije pronađen. Instaliraj ga komandom: pip install openai-whisper (potrebni su Python i ffmpeg).",
            ["Failed to start Whisper process."] = "Whisper nije mogao da se pokrene.",
            ["Whisper finished but produced no .srt file."] = "Whisper je završio, ali nije napravio .srt fajl.",
            ["{0} to {1}: {2}"] = "{0} do {1}: {2}",
            ["An accessible subtitle/caption editor, combining local Whisper auto-transcription with manual keyboard-driven timing. Part of the Ultra suite of accessible software."] = "Pristupačan uređivač titlova: automatska transkripcija pomoću lokalnog Whisper-a i ručno određivanje vremena sa tastature. Deo Ultra porodice pristupačnih programa.",
        };
    }
}
