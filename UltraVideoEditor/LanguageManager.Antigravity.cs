using System;
using System.Collections.Generic;

namespace UltraVideoEditor
{
    /// <summary>
    /// v2.1 — texts for the features built in this file's work package (transitions, title
    /// templates, track mixer EQ and automation, FCPXML / AAF exchange). Add every new
    /// user-facing string here in all three languages: "sr" (Serbian, Latin script),
    /// "en" (English) and "de" (German). Read them with L("key") / LF("key", args) in
    /// MainWindow, or LanguageManager.T / LanguageManager.F anywhere else.
    /// </summary>
    public static partial class LanguageManager
    {
        private static readonly Dictionary<string, Dictionary<string, string>> AgTexts = BuildAgTexts();

        private static Dictionary<string, Dictionary<string, string>> BuildAgTexts()
        {
            var sr = new Dictionary<string, string>();
            var en = new Dictionary<string, string>();
            var de = new Dictionary<string, string>();
            void T(string key, string e, string s, string d) { en[key] = e; sr[key] = s; de[key] = d; }

            AddTransitionTexts(T);
            AddTitleTemplateTexts(T);
            AddMixerTexts(T);
            AddExchangeTexts(T);

            return new Dictionary<string, Dictionary<string, string>> { ["sr"] = sr, ["en"] = en, ["de"] = de };
        }

        private static void AddExchangeTexts(Action<string, string, string, string> T)
        {
            T("xch2_fcpxml_filter", "Final Cut Pro X (FCPXML)|*.fcpxml", "Final Cut Pro X (FCPXML)|*.fcpxml", "Final Cut Pro X (FCPXML)|*.fcpxml");
            T("xch2_fcpxml_done", "Exported timeline as Final Cut Pro X ({0}), {1} clips.",
              "Montaža je izvezena kao Final Cut Pro X ({0}), {1} klipova.",
              "Timeline als Final Cut Pro X ({0}) exportiert, {1} Clips.");
            T("xch2_imp_fcpxml", "Final Cut Pro X (FCPXML)", "Final Cut Pro X (FCPXML)", "Final Cut Pro X (FCPXML)");
            T("xch2_aaf_unavailable",
              "Direct AAF export is not available offline because AAF requires the native SMPTE AAF library. Export as FCPXML, Final Cut Pro 7 XML, or OpenTimelineIO (.otio) instead.",
              "Direktan AAF izvoz nije dostupan oflajn jer AAF zahteva izvornu SMPTE AAF biblioteku. Umesto toga izvezi kao FCPXML, Final Cut Pro 7 XML ili OpenTimelineIO (.otio).",
              "Direkter AAF-Export ist offline nicht verfügbar, da AAF die native SMPTE-AAF-Bibliothek benötigt. Exportieren Sie stattdessen als FCPXML, Final Cut Pro 7 XML oder OpenTimelineIO (.otio).");
        }

        private static void AddMixerTexts(Action<string, string, string, string> T)
        {
            // Parametric EQ
            T("mxe_lbl_eq_preset", "{0} — EQ _preset", "{0} — EQ _šablon", "{0} — EQ-_Vorgabe");
            T("mxe_lbl_eq_bands", "{0} — parametric _EQ bands ({1})", "{0} — parametrijski _EQ opsezi ({1})", "{0} — Parametrische _EQ-Bänder ({1})");
            T("mxe_lbl_band_type", "Band _type", "_Tip opsega", "Band_typ");
            T("mxe_lbl_band_freq", "_Frequency (Hz, 20–20000)", "_Frekvencija (Hz, 20–20000)", "_Frequenz (Hz, 20–20000)");
            T("mxe_lbl_band_gain", "_Gain (dB, -24 to +24)", "_Pojačanje (dB, -24 do +24)", "_Verstärkung (dB, -24 bis +24)");
            T("mxe_lbl_band_q", "_Q width (0.1–18)", "_Q širina (0.1–18)", "_Q-Faktor (0,1–18)");
            T("mxe_chk_band_on", "Band _enabled", "Opseg _uključen", "Band _aktiviert");

            T("mxe_btn_add_band", "_Add EQ band", "_Dodaj EQ opseg", "EQ-Band _hinzufügen");
            T("mxe_btn_rem_band", "_Remove EQ band", "_Ukloni EQ opseg", "EQ-Band _entfernen");
            T("mxe_btn_up_band", "Move band _up", "Pomeri opseg _gore", "Band nach _oben");
            T("mxe_btn_down_band", "Move band _down", "Pomeri opseg _dole", "Band nach _unten");
            T("mxe_btn_automation", "Track a_utomation...", "_Automatizacija trake...", "Spur-A_utomation...");

            T("mxe_type_lowshelf", "Low shelf", "Niski shelf", "Tiefenshelving");
            T("mxe_type_peak", "Peak / Bell", "Peak / Zvono", "Peak / Glocke");
            T("mxe_type_highshelf", "High shelf", "Visoki shelf", "Höhenshelving");
            T("mxe_type_lowcut", "Low cut (high-pass)", "Sečenje niskih (high-pass)", "Tiefenschnitt (Hochpass)");
            T("mxe_type_highcut", "High cut (low-pass)", "Sečenje visokih (low-pass)", "Höhenschnitt (Tiefpass)");
            T("mxe_type_notch", "Notch (band-reject)", "Uski rez (notch)", "Kerbfilter (Notch)");

            T("mxe_preset_custom", "Custom", "Prilagođeno", "Benutzerdefiniert");
            T("mxe_preset_flat", "Flat (no EQ)", "Ravno (bez EQ)", "Linear (kein EQ)");
            T("mxe_preset_voice", "Voice clarity", "Jasnoća glasa", "Sprachklarheit");
            T("mxe_preset_warm", "Warm", "Toplina", "Warm");
            T("mxe_preset_rumble", "Remove rumble", "Ukloni tutnjavu", "Rumpeln entfernen");
            T("mxe_preset_phone", "Telephone", "Telefon", "Telefon");
            T("mxe_preset_podcast", "Podcast", "Podkast", "Podcast");

            T("mxe_band_item", "{0}, {1} Hz, {2} dB, Q {3}", "{0}, {1} Hz, {2} dB, Q {3}", "{0}, {1} Hz, {2} dB, Q {3}");
            T("mxe_band_item_nogain", "{0}, {1} Hz, Q {2}", "{0}, {1} Hz, Q {2}", "{0}, {1} Hz, Q {2}");
            T("mxe_band_off", "off", "isključeno", "aus");
            T("mxe_band_pts", "{0} automation points", "{0} tačaka automatizacije", "{0} Automationspunkte");
            T("mxe_band_added", "{0}: added EQ band {1}.", "{0}: dodat EQ opseg {1}.", "{0}: EQ-Band {1} hinzugefügt.");
            T("mxe_band_removed", "{0}: EQ band removed, {1} left.", "{0}: EQ opseg uklonjen, ostalo {1}.", "{0}: EQ-Band entfernt, {1} übrig.");
            T("mxe_band_moved", "{0}: band moved to position {1}.", "{0}: opseg pomeren na mesto {1}.", "{0}: Band auf Position {1} verschoben.");
            T("mxe_preset_applied", "{0}: EQ preset {1} applied ({2} bands).", "{0}: primenjen EQ šablon {1} ({2} opsega).", "{0}: EQ-Vorgabe {1} angewendet ({2} Bänder).");
            T("mxe_invalid_freq", "Enter a frequency between 20 and 20000 Hz.", "Unesi frekvenciju između 20 i 20000 Hz.", "Geben Sie eine Frequenz zwischen 20 und 20000 Hz ein.");
            T("mxe_invalid_q", "Enter a Q value between 0.1 and 18.", "Unesi Q vrednost između 0.1 i 18.", "Geben Sie einen Q-Wert zwischen 0,1 und 18 ein.");

            // Automation
            T("mxe_auto_title", "Track automation — {0}", "Automatizacija trake — {0}", "Spur-Automation — {0}");
            T("mxe_auto_intro", "Animate track parameters over time. Pick a parameter, enter the time in seconds and the value, and add points. Values glide smoothly between points (compressor switches on or off).",
              "Menjaj parametre trake kroz vreme. Izaberi parametar, unesi vreme u sekundama i vrednost i dodaj tačke. Vrednosti klize glatko između tačaka (kompresor se uključuje ili isključuje).",
              "Automatisieren Sie Spurparameter über die Zeit. Wählen Sie einen Parameter, geben Sie Zeit in Sekunden und Wert ein und fügen Sie Punkte hinzu.");
            T("mxe_auto_lbl_lane", "_Parameter", "_Parametar", "_Parameter");
            T("mxe_auto_lbl_points", "Automation _points ({0})", "_Tačke automatizacije ({0})", "Automations_punkte ({0})");
            T("mxe_auto_lbl_time", "_Time (seconds)", "_Vreme (sekunde)", "_Zeit (Sekunden)");
            T("mxe_auto_lbl_value", "_Value", "_Vrednost", "_Wert");
            T("mxe_auto_btn_add", "_Add / update point", "_Dodaj / izmeni tačku", "Punkt _hinzufügen / aktualisieren");
            T("mxe_auto_btn_rem", "_Remove point", "_Ukloni tačku", "Punkt _entfernen");
            T("mxe_auto_btn_clear", "C_lear parameter", "_Obriši parametar", "Parameter _leeren");
            T("mxe_auto_btn_close", "_Close", "_Zatvori", "_Schließen");

            T("mxe_lane_volume", "Volume (0–200 %)", "Jačina (0–200 %)", "Lautstärke (0–200 %)");
            T("mxe_lane_pan", "Pan (-100 left to +100 right)", "Pan (-100 levo do +100 desno)", "Panorama (-100 links bis +100 rechts)");
            T("mxe_lane_reverb", "Echo / reverb (0–100 %)", "Eho / odjek (0–100 %)", "Echo / Hall (0–100 %)");
            T("mxe_lane_comp", "Compressor (0 off, 1 on)", "Kompresor (0 isključeno, 1 uključeno)", "Kompressor (0 aus, 1 an)");
            T("mxe_lane_eq", "EQ band {0}: {1} ({2} Hz) gain dB", "EQ opseg {0}: {1} ({2} Hz) pojačanje dB", "EQ-Band {0}: {1} ({2} Hz) Verstärkung dB");

            T("mxe_auto_pt_fmt", "{0} s — {1}", "{0} s — {1}", "{0} s — {1}");
            T("mxe_auto_on", "On", "Uključen", "Ein");
            T("mxe_auto_off", "Off", "Isključen", "Aus");
            T("mxe_auto_invalid_time", "Enter a valid time in seconds (0 or greater).", "Unesi ispravno vreme u sekundama (0 ili veće).", "Geben Sie eine gültige Zeit in Sekunden ein (0 oder größer).");
            T("mxe_auto_invalid_val", "Enter a valid value for {0} ({1} to {2}).", "Unesi ispravnu vrednost za {0} (od {1} do {2}).", "Geben Sie einen gültigen Wert für {0} ein ({1} bis {2}).");
            T("mxe_auto_set_msg", "{0}: {1} at {2} s set to {3} ({4} points).", "{0}: {1} na {2} s postavljeno na {3} (tačaka: {4}).", "{0}: {1} bei {2} s auf {3} gesetzt ({4} Punkte).");
            T("mxe_auto_rem_msg", "{0}: removed {1} point at {2} s ({3} left).", "{0}: uklonjena tačka {1} na {2} s (ostalo: {3}).", "{0}: Punkt {1} bei {2} s entfernt ({3} übrig).");
            T("mxe_auto_cleared_msg", "{0}: cleared all {1} points.", "{0}: obrisane sve tačke za {1}.", "{0}: alle Punkte für {1} gelöscht.");
            T("mxe_auto_none_sel", "Select a point to remove.", "Izaberi tačku za uklanjanje.", "Wählen Sie einen zu entfernenden Punkt.");

            T("mxe_prompt_title", "{0} — {1}", "{0} — {1}", "{0} — {1}");
            T("mxe_prompt_ok", "_OK", "_U redu", "_OK");
            T("mxe_prompt_cancel", "Cancel", "Otkaži", "Abbrechen");
            T("mxe_no_eq_bands", "{0} has no parametric EQ bands yet. Open the Track Mixer (Ctrl+Alt+M) to add EQ bands first.",
              "{0} još nema parametrijske EQ opsege. Otvori Mikser traka (Ctrl+Alt+M) da prvo dodaš EQ opseg.",
              "{0} hat noch keine parametrischen EQ-Bänder. Öffnen Sie zuerst den Spurmixer (Strg+Alt+M), um EQ-Bänder hinzuzufügen.");
            T("mxe_pick_band_lbl", "EQ _band", "EQ _opseg", "EQ-_Band");
            T("mxe_auto_info", "{0}: automation — {1}.", "{0}: automatizacija — {1}.", "{0}: Automation — {1}.");
            T("mxe_d_eq_bands", "EQ {0} bands", "EQ {0} opsega", "EQ {0} Bänder");
            T("mxe_d_auto", "automation ({0})", "automatizacija ({0})", "Automation ({0})");
        }

        private static void AddTitleTemplateTexts(Action<string, string, string, string> T)
        {
            T("ttp_lbl_template", "_Template", "Ša_blon", "_Vorlage");
            T("ttp_lbl_style", "St_yle", "St_il", "St_il");
            T("ttp_tpl_custom", "Custom (current settings)", "Prilagođeno (trenutna podešavanja)", "Benutzerdefiniert (aktuelle Einstellungen)");
            T("ttp_style_default", "Template default", "Podrazumevano za šablon", "Vorlagenstandard");
            T("ttp_btn_sample", "_Fill sample text", "_Ubaci primer teksta", "_Beispieltext einfügen");
            T("ttp_applied", "Template {0}: {1}", "Šablon {0}: {1}", "Vorlage {0}: {1}");
            T("ttp_style_applied", "Style {0}: {1}", "Stil {0}: {1}", "Stil {0}: {1}");
            T("ttp_sample_filled", "Sample text filled for {0}.", "Ubačen primer teksta za šablon {0}.", "Beispieltext für {0} eingefügt.");

            // Styles
            T("ttp_style_clean", "Clean", "Čist", "Schlicht");
            T("ttp_style_clean_desc", "Crisp white text with no background box and a gentle fade.",
              "Čist beli tekst bez pozadinske trake, sa blagim pojavljivanjem.",
              "Klarer weißer Text ohne Hintergrundbalken mit sanfter Einblendung.");
            T("ttp_style_bold", "Bold", "Naglašen", "Kräftig");
            T("ttp_style_bold_desc", "Larger golden text inside a dark contrast box with a zoom entrance.",
              "Veći zlatni tekst na tamnoj traci sa zum ulazom.",
              "Größerer goldener Text in einer dunklen Box mit Zoom-Einblendung.");
            T("ttp_style_cinematic", "Cinematic", "Filmski", "Kinoreif");
            T("ttp_style_cinematic_desc", "Refined white title without a box and a slow fade.",
              "Odmeren beli naslov bez pozadinske trake, sa sporim pretapanjem.",
              "Dezenter weißer Titel ohne Box mit ruhiger Einblendung.");
            T("ttp_style_playful", "Playful", "Razigran", "Verspielt");
            T("ttp_style_playful_desc", "Bright blue text in a dark box that slides up onto the screen.",
              "Vedro plavi tekst na tamnoj traci koji klizi odozdo na ekran.",
              "Leuchtend blauer Text in einer dunklen Box, der von unten einschiebt.");

            // Templates
            T("ttp_tpl_lower_third", "Lower third (name and role)", "Potpis u donjoj trećini (ime i uloga)", "Bauchbinde (Name und Rolle)");
            T("ttp_tpl_lower_third_desc", "Slides in at the lower third with a dark band behind a name and role for 5 seconds.",
              "Klizi u donju trećinu ekrana sa tamnom trakom iza imena i uloge, traje 5 sekundi.",
              "Gleitet im unteren Drittel mit dunklem Balken hinter Name und Rolle für 5 Sekunden ein.");
            T("ttp_tpl_lower_third_txt", "Alex Morgan", "Marko Marković", "Max Mustermann");
            T("ttp_tpl_lower_third_sub", "Host & Producer", "Voditelj i producent", "Moderator & Produzent");

            T("ttp_tpl_chapter", "Chapter title", "Naslov poglavlja", "Kapiteltitel");
            T("ttp_tpl_chapter_desc", "Large centered chapter heading that fades in and stays for 4 seconds.",
              "Veliki centrirani naslov poglavlja koji se blago pojavljuje i traje 4 sekunde.",
              "Große zentrierte Kapitelüberschrift, die 4 Sekunden lang sanft einblendet.");
            T("ttp_tpl_chapter_txt", "Chapter 1: The Beginning", "Poglavlje 1: Početak", "Kapitel 1: Der Anfang");
            T("ttp_tpl_chapter_sub", "Key highlights from the journey", "Glavni trenuci sa putovanja", "Wichtige Höhepunkte der Reise");

            T("ttp_tpl_credits", "End credits (scrolling)", "Odjavna špica (klizajuća)", "Abspann (rollend)");
            T("ttp_tpl_credits_desc", "Bottom-aligned credits text that slides upward and stays until the clip ends.",
              "Tekst odjavne špice pri dnu koji klizi nagore i traje do kraja klipa.",
              "Unten ausgerichteter Abspann, der nach oben gleitet und bis zum Clip-Ende bleibt.");
            T("ttp_tpl_credits_txt", "Directed & Edited by Ultra Video Editor", "Režija i montaža: Ultra Video Editor", "Regie & Schnitt: Ultra Video Editor");
            T("ttp_tpl_credits_sub", "Thank you for watching", "Hvala na gledanju", "Vielen Dank fürs Zuschauen");

            T("ttp_tpl_quote", "Quote", "Citat", "Zitat");
            T("ttp_tpl_quote_desc", "Centered golden quote inside a dark readable band with the author underneath.",
              "Centrirani zlatni citat na tamnoj traci sa imenom autora ispod.",
              "Zentriertes goldenes Zitat in einem dunklen Balken mit Autor darunter.");
            T("ttp_tpl_quote_txt", "\"Every frame tells a story.\"", "\"Svaki kadar priča svoju priču.\"", "\"Jedes Bild erzählt eine Geschichte.\"");
            T("ttp_tpl_quote_sub", "— Unknown", "— Nepoznat autor", "— Unbekannt");

            T("ttp_tpl_countdown", "Countdown", "Odbrojavanje", "Countdown");
            T("ttp_tpl_countdown_desc", "Extra-large centered golden number with a zoom punch for 3 seconds.",
              "Veoma krupan centrirani zlatni broj sa zum ulazom u trajanju od 3 sekunde.",
              "Extra große zentrierte goldene Zahl mit Zoom-Effekt für 3 Sekunden.");
            T("ttp_tpl_countdown_txt", "3... 2... 1...", "3... 2... 1...", "3... 2... 1...");
            T("ttp_tpl_countdown_sub", "Get ready", "Pripremi se", "Mach dich bereit");

            T("ttp_tpl_social", "Social-media caption", "Natpis za društvene mreže", "Social-Media-Untertitel");
            T("ttp_tpl_social_desc", "Bold readable caption at the bottom with a dark box, sliding up for 4 seconds.",
              "Čitak natpis pri dnu ekrana sa tamnom podlogom, klizi nagore 4 sekunde.",
              "Gut lesbare Bildunterschrift unten mit dunkler Box, gleitet 4 Sekunden hoch.");
            T("ttp_tpl_social_txt", "Watch until the end!", "Pogledaj do kraja!", "Bis zum Ende ansehen!");
            T("ttp_tpl_social_sub", "Link in description", "Link je u opisu", "Link in der Beschreibung");

            T("ttp_tpl_subscribe", "Subscribe reminder", "Podsetnik za pretplatu", "Abo-Erinnerung");
            T("ttp_tpl_subscribe_desc", "Red call-to-action badge in the bottom-right corner that slides in from the right.",
              "Crveni poziv na pretplatu u donjem desnom uglu koji ulazi s desne strane.",
              "Roter Hinweis in der unteren rechten Ecke, der von rechts einschiebt.");
            T("ttp_tpl_subscribe_txt", "SUBSCRIBE", "PRIJAVI SE", "ABONNIEREN");
            T("ttp_tpl_subscribe_sub", "Like & turn on notifications", "Lajkuj i uključi zvonce", "Liken & Glocke aktivieren");

            T("ttp_tpl_main_title", "Opening main title", "Glavni uvodni naslov", "Haupttitel");
            T("ttp_tpl_main_title_desc", "Big centered opening title with a zoom entrance and subtitle.",
              "Veliki centrirani uvodni naslov sa zum ulazom i podnaslovom.",
              "Großer zentrierter Eröffnungstitel mit Zoom-Einblendung und Untertitel.");
            T("ttp_tpl_main_title_txt", "MAIN TITLE", "GLAVNI NASLOV", "HAUPTTITEL");
            T("ttp_tpl_main_title_sub", "Episode 1", "Epizoda 1", "Folge 1");

            T("ttp_tpl_location", "Location and time stamp", "Mesto i vreme", "Orts- und Zeitangabe");
            T("ttp_tpl_location_desc", "Compact label in the top-left corner with a dark box for location and date.",
              "Kratka oznaka u gornjem levom uglu sa tamnom trakom za mesto i datum.",
              "Kompakte Angabe oben links mit dunkler Box für Ort und Datum.");
            T("ttp_tpl_location_txt", "Belgrade, Serbia", "Beograd, Srbija", "Belgrad, Serbien");
            T("ttp_tpl_location_sub", "Day 1 — Morning", "Dan 1 — Jutro", "Tag 1 — Morgen");
        }

        private static void AddTransitionTexts(Action<string, string, string, string> T)
        {
            // ── Transition Library (trl_) ─────────────────────────────────────────
            T("trl_title", "Transition library", "Biblioteka prelaza", "Übergangsbibliothek");
            T("trl_intro", "Choose a transition from FFmpeg's library, set its duration in seconds, and apply it to a cut, selected clips, or all cuts. Press F to toggle favourite.",
              "Izaberi prelaz iz FFmpeg biblioteke, podesi trajanje u sekundama i primeni ga na rez, izabrane klipove ili sve rezove. Pritisni F za omiljeni.",
              "Wählen Sie einen Übergang aus der FFmpeg-Bibliothek, legen Sie die Dauer in Sekunden fest und wenden Sie ihn auf einen Schnitt, ausgewählte Clips oder alle Schnitte an. F schaltet Favorit um.");
            T("trl_lbl_category", "_Category", "_Kategorija", "_Kategorie");
            T("trl_lbl_search", "_Search transitions", "_Pretraga prelaza", "Übergänge _suchen");
            T("trl_lbl_list", "_Transitions ({0})", "_Prelazi ({0})", "_Übergänge ({0})");
            T("trl_lbl_duration", "_Duration (seconds)", "_Trajanje (sekunde)", "_Dauer (Sekunden)");
            T("trl_lbl_clip_num", "First clip _number (1 to {0})", "_Broj prvog klipa (1 do {0})", "_Nummer des ersten Clips (1 bis {0})");
            T("trl_cat_all", "All transitions", "Svi prelazi", "Alle Übergänge");
            T("trl_cat_favorites", "Favourites", "Omiljeni", "Favoriten");
            T("trl_cat_fades", "Fades and dissolves", "Potamnjenja i pretapanja", "Blenden und Überblendungen");
            T("trl_cat_wipes", "Wipes", "Brisanja", "Wischblenden");
            T("trl_cat_slides", "Slides", "Klizanja", "Schiebeblenden");
            T("trl_cat_cover", "Push, cover and reveal", "Prekrivanja i otkrivanja", "Überdecken und Aufdecken");
            T("trl_cat_shapes", "Shapes and slices", "Oblici i rezovi", "Formen und Schnitte");
            T("trl_cat_blurs", "Blurs and pixelation", "Zamućenja i pikselizacija", "Unschärfe und Verpixelung");
            T("trl_cat_zooms", "Zooms and squeezes", "Zumiranja i sužavanja", "Zooms und Stauchungen");

            T("trl_btn_fav_add", "_Add to favourites", "_Dodaj u omiljene", "Zu _Favoriten hinzufügen");
            T("trl_btn_fav_rem", "_Remove from favourites", "_Ukloni iz omiljenih", "Aus _Favoriten entfernen");
            T("trl_btn_apply_cut", "Apply to _clip cut", "Primeni na _rez klipa", "Auf _Clipschnitt anwenden");
            T("trl_btn_apply_sel", "Apply to _selected clips", "Primeni na _izabrane klipove", "Auf _ausgewählte Clips anwenden");
            T("trl_btn_apply_all", "Apply to _all cuts", "Primeni na _sve rezove", "Auf a_lle Schnitte anwenden");
            T("trl_btn_cancel", "Cancel", "Otkaži", "Abbrechen");

            T("trl_fav_badge", "★ ", "★ ", "★ ");
            T("trl_item_fmt", "{0}{1} ({2})", "{0}{1} ({2})", "{0}{1} ({2})");
            T("trl_selected_msg", "{0}. {1}", "{0}. {1}", "{0}. {1}");
            T("trl_filter_count", "{0} transitions shown.", "Prikazano prelaza: {0}.", "{0} Übergänge angezeigt.");
            T("trl_fav_added", "{0} added to favourites.", "{0} dodat u omiljene.", "{0} zu Favoriten hinzugefügt.");
            T("trl_fav_removed", "{0} removed from favourites.", "{0} uklonjen iz omiljenih.", "{0} aus Favoriten entfernt.");
            T("trl_invalid_duration", "Enter a transition duration between 0.1 and 30 seconds.", "Unesi trajanje prelaza između 0.1 i 30 sekundi.", "Geben Sie eine Übergangsdauer zwischen 0,1 und 30 Sekunden ein.");
            T("trl_invalid_clip", "Enter a valid clip number between 1 and {0}.", "Unesi ispravan broj klipa između 1 i {0}.", "Geben Sie eine gültige Clipnummer zwischen 1 und {0} ein.");
            T("trl_none_selected", "Select a transition first.", "Prvo izaberi prelaz.", "Wählen Sie zuerst einen Übergang.");
            T("trl_no_cuts", "At least 2 video or image clips are needed for a transition.", "Potrebna su bar 2 video ili slikovna klipa za prelaz.", "Für einen Übergang werden mindestens 2 Video- oder Bildclips benötigt.");
            T("trl_applied_one", "Applied {0} ({1} s) after clip {2}.", "Primenjen prelaz {0} ({1} s) posle klipa {2}.", "{0} ({1} s) nach Clip {2} angewendet.");
            T("trl_applied_many", "Applied {0} ({1} s) to {2} cuts.", "Primenjen prelaz {0} ({1} s) na {2} rezova.", "{0} ({1} s) auf {2} Schnitte angewendet.");

            // Individual transitions (58 FFmpeg xfade transitions)
            T("trl_name_fade", "Crossfade", "Unakrsno pretapanje", "Überblenden");
            T("trl_desc_fade", "The old picture smoothly fades out while the new picture fades in.", "Stara slika se postepeno gubi dok se nova pojavljuje.", "Das alte Bild blendet weich aus, während das neue einblendet.");

            T("trl_name_fadeblack", "Fade through black", "Potamnjenje kroz crnu", "Blende über Schwarz");
            T("trl_desc_fadeblack", "The picture fades out to solid black and then fades back in to the next clip.", "Slika se zatamni do crne, pa se pojavi sledeći klip.", "Das Bild blendet nach Schwarz aus und dann in den nächsten Clip ein.");

            T("trl_name_fadewhite", "Fade through white", "Blesak kroz belu", "Blende über Weiß");
            T("trl_desc_fadewhite", "The picture flashes to solid white and reveals the next clip.", "Slika zasija u belu i prelazi u sledeći klip.", "Das Bild blendet über Weiß in den nächsten Clip über.");

            T("trl_name_fadegrays", "Fade through grayscale", "Prelaz kroz crno-belu", "Blende über Graustufen");
            T("trl_desc_fadegrays", "The picture drains to grayscale and then returns to colour for the next clip.", "Slika gubi boju u sivu skalu i prelazi u boje sledećeg klipa.", "Das Bild verblasst in Graustufen und kehrt dann zur Farbe des nächsten Clips zurück.");

            T("trl_name_dissolve", "Dissolve", "Zrnasto pretapanje", "Auflösen");
            T("trl_desc_dissolve", "Pixels of the old picture randomly dissolve away to reveal the new one.", "Tačkice stare slike nasumično nestaju i otkrivaju novu sliku.", "Pixel des alten Bildes lösen sich zufällig auf und geben das neue frei.");

            T("trl_name_fadefast", "Fast fade", "Brzo pretapanje", "Schnelle Blende");
            T("trl_desc_fadefast", "A quick crossfade with a rapid midpoint transition.", "Brzo pretapanje sa naglim prelazom na sredini.", "Eine schnelle Überblendung mit zügigem Übergang in der Mitte.");

            T("trl_name_fadeslow", "Slow fade", "Sporo pretapanje", "Langsame Blende");
            T("trl_desc_fadeslow", "A gentle crossfade that lingers through the middle of the cut.", "Blago pretapanje koje duže zadržava preklapanje na sredini reza.", "Eine sanfte Überblendung, die in der Mitte länger verweilt.");

            T("trl_name_wipeleft", "Wipe left", "Brisanje ulevo", "Wischen nach links");
            T("trl_desc_wipeleft", "A vertical edge sweeps from right to left, wiping the new picture over the old one.", "Vertikalna ivica prolazi s desna na levo i otkriva novu sliku.", "Eine vertikale Kante wischt von rechts nach links und deckt das neue Bild auf.");

            T("trl_name_wiperight", "Wipe right", "Brisanje udesno", "Wischen nach rechts");
            T("trl_desc_wiperight", "A vertical edge sweeps from left to right, wiping the new picture over the old one.", "Vertikalna ivica prolazi s leva na desno i otkriva novu sliku.", "Eine vertikale Kante wischt von links nach rechts und deckt das neue Bild auf.");

            T("trl_name_wipeup", "Wipe up", "Brisanje nagore", "Wischen nach oben");
            T("trl_desc_wipeup", "A horizontal edge sweeps upward from the bottom to reveal the new picture.", "Horizontalna ivica prolazi odozdo nagore i otkriva novu sliku.", "Eine horizontale Kante wischt von unten nach oben und zeigt das neue Bild.");

            T("trl_name_wipedown", "Wipe down", "Brisanje nadole", "Wischen nach unten");
            T("trl_desc_wipedown", "A horizontal edge sweeps downward from the top to reveal the new picture.", "Horizontalna ivica prolazi odozgo nadole i otkriva novu sliku.", "Eine horizontale Kante wischt von oben nach unten und zeigt das neue Bild.");

            T("trl_name_wipetl", "Wipe from top-left", "Brisanje iz gornjeg levog ugla", "Wischen von oben links");
            T("trl_desc_wipetl", "The new picture wipes across starting from the top-left corner.", "Nova slika se briše počevši od gornjeg levog ugla.", "Das neue Bild wischt von der oberen linken Ecke aus herein.");

            T("trl_name_wipetr", "Wipe from top-right", "Brisanje iz gornjeg desnog ugla", "Wischen von oben rechts");
            T("trl_desc_wipetr", "The new picture wipes across starting from the top-right corner.", "Nova slika se briše počevši od gornjeg desnog ugla.", "Das neue Bild wischt von der oberen rechten Ecke aus herein.");

            T("trl_name_wipebl", "Wipe from bottom-left", "Brisanje iz donjeg levog ugla", "Wischen von unten links");
            T("trl_desc_wipebl", "The new picture wipes across starting from the bottom-left corner.", "Nova slika se briše počevši od donjeg levog ugla.", "Das neue Bild wischt von der unteren linken Ecke aus herein.");

            T("trl_name_wipebr", "Wipe from bottom-right", "Brisanje iz donjeg desnog ugla", "Wischen von unten rechts");
            T("trl_desc_wipebr", "The new picture wipes across starting from the bottom-right corner.", "Nova slika se briše počevši od donjeg desnog ugla.", "Das neue Bild wischt von der unteren rechten Ecke aus herein.");

            T("trl_name_hlwind", "Wind wipe left", "Vetar brisanje ulevo", "Windwischen links");
            T("trl_desc_hlwind", "Wind-like horizontal streaks sweep leftward to bring in the new picture.", "Horizontalni potezi nalik vetru brišu ulevo i donose novu sliku.", "Windartige horizontale Streifen fegen nach links ins neue Bild.");

            T("trl_name_hrwind", "Wind wipe right", "Vetar brisanje udesno", "Windwischen rechts");
            T("trl_desc_hrwind", "Wind-like horizontal streaks sweep rightward to bring in the new picture.", "Horizontalni potezi nalik vetru brišu udesno i donose novu sliku.", "Windartige horizontale Streifen fegen nach rechts ins neue Bild.");

            T("trl_name_vuwind", "Wind wipe up", "Vetar brisanje nagore", "Windwischen oben");
            T("trl_desc_vuwind", "Wind-like vertical streaks sweep upward to bring in the new picture.", "Vertikalni potezi nalik vetru brišu nagore i donose novu sliku.", "Windartige vertikale Streifen fegen nach oben ins neue Bild.");

            T("trl_name_vdwind", "Wind wipe down", "Vetar brisanje nadole", "Windwischen unten");
            T("trl_desc_vdwind", "Wind-like vertical streaks sweep downward to bring in the new picture.", "Vertikalni potezi nalik vetru brišu nadole i donose novu sliku.", "Windartige vertikale Streifen fegen nach unten ins neue Bild.");

            T("trl_name_slideleft", "Slide left", "Klizanje ulevo", "Schieben nach links");
            T("trl_desc_slideleft", "The new picture slides in from the right and pushes the old one out to the left.", "Nova slika ulazi s desne strane i gura staru ulevo.", "Das neue Bild schiebt sich von rechts herein und drückt das alte nach links heraus.");

            T("trl_name_slideright", "Slide right", "Klizanje udesno", "Schieben nach rechts");
            T("trl_desc_slideright", "The new picture slides in from the left and pushes the old one out to the right.", "Nova slika ulazi s leve strane i gura staru udesno.", "Das neue Bild schiebt sich von links herein und drückt das alte nach rechts heraus.");

            T("trl_name_slideup", "Slide up", "Klizanje nagore", "Schieben nach oben");
            T("trl_desc_slideup", "The new picture slides in from the bottom and pushes the old one upward.", "Nova slika ulazi odozdo i gura staru nagore.", "Das neue Bild schiebt sich von unten herein und drückt das alte nach oben.");

            T("trl_name_slidedown", "Slide down", "Klizanje nadole", "Schieben nach unten");
            T("trl_desc_slidedown", "The new picture slides in from the top and pushes the old one downward.", "Nova slika ulazi odozgo i gura staru nadole.", "Das neue Bild schiebt sich von oben herein und drückt das alte nach unten.");

            T("trl_name_smoothleft", "Smooth slide left", "Glatko klizanje ulevo", "Weiches Schieben links");
            T("trl_desc_smoothleft", "A soft-edged slide that moves smoothly from right to left.", "Klizanje sa mekom ivicom koje glatko prelazi s desna na levo.", "Ein weichkantiger Übergang, der sanft von rechts nach links gleitet.");

            T("trl_name_smoothright", "Smooth slide right", "Glatko klizanje udesno", "Weiches Schieben rechts");
            T("trl_desc_smoothright", "A soft-edged slide that moves smoothly from left to right.", "Klizanje sa mekom ivicom koje glatko prelazi s leva na desno.", "Ein weichkantiger Übergang, der sanft von links nach rechts gleitet.");

            T("trl_name_smoothup", "Smooth slide up", "Glatko klizanje nagore", "Weiches Schieben oben");
            T("trl_desc_smoothup", "A soft-edged slide that moves smoothly upward.", "Klizanje sa mekom ivicom koje glatko prelazi nagore.", "Ein weichkantiger Übergang, der sanft nach oben gleitet.");

            T("trl_name_smoothdown", "Smooth slide down", "Glatko klizanje nadole", "Weiches Schieben unten");
            T("trl_desc_smoothdown", "A soft-edged slide that moves smoothly downward.", "Klizanje sa mekom ivicom koje glatko prelazi nadole.", "Ein weichkantiger Übergang, der sanft nach unten gleitet.");

            T("trl_name_coverleft", "Cover left", "Prekrivanje ulevo", "Überdecken links");
            T("trl_desc_coverleft", "The new picture slides in from the right and covers the stationary old picture.", "Nova slika ulazi s desna i prekriva staru sliku koja miruje.", "Das neue Bild gleitet von rechts herein und überdeckt das stehende alte Bild.");

            T("trl_name_coverright", "Cover right", "Prekrivanje udesno", "Überdecken rechts");
            T("trl_desc_coverright", "The new picture slides in from the left and covers the stationary old picture.", "Nova slika ulazi s leva i prekriva staru sliku koja miruje.", "Das neue Bild gleitet von links herein und überdeckt das stehende alte Bild.");

            T("trl_name_coverup", "Cover up", "Prekrivanje nagore", "Überdecken oben");
            T("trl_desc_coverup", "The new picture slides up from the bottom over the stationary old picture.", "Nova slika ulazi odozdo i prekriva staru sliku koja miruje.", "Das neue Bild gleitet von unten nach oben über das stehende alte Bild.");

            T("trl_name_coverdown", "Cover down", "Prekrivanje nadole", "Überdecken unten");
            T("trl_desc_coverdown", "The new picture slides down from the top over the stationary old picture.", "Nova slika ulazi odozgo i prekriva staru sliku koja miruje.", "Das neue Bild gleitet von oben nach unten über das stehende alte Bild.");

            T("trl_name_revealleft", "Reveal left", "Otkrivanje ulevo", "Aufdecken links");
            T("trl_desc_revealleft", "The old picture slides off to the left to uncover the new picture underneath.", "Stara slika klizi ulevo i otkriva novu sliku ispod sebe.", "Das alte Bild gleitet nach links weg und legt das neue Bild darunter frei.");

            T("trl_name_revealright", "Reveal right", "Otkrivanje udesno", "Aufdecken rechts");
            T("trl_desc_revealright", "The old picture slides off to the right to uncover the new picture underneath.", "Stara slika klizi udesno i otkriva novu sliku ispod sebe.", "Das alte Bild gleitet nach rechts weg und legt das neue Bild darunter frei.");

            T("trl_name_revealup", "Reveal up", "Otkrivanje nagore", "Aufdecken oben");
            T("trl_desc_revealup", "The old picture slides upward to uncover the new picture underneath.", "Stara slika klizi nagore i otkriva novu sliku ispod sebe.", "Das alte Bild gleitet nach oben weg und legt das neue Bild darunter frei.");

            T("trl_name_revealdown", "Reveal down", "Otkrivanje nadole", "Aufdecken unten");
            T("trl_desc_revealdown", "The old picture slides downward to uncover the new picture underneath.", "Stara slika klizi nadole i otkriva novu sliku ispod sebe.", "Das alte Bild gleitet nach unten weg und legt das neue Bild darunter frei.");

            T("trl_name_circleopen", "Circle open", "Otvaranje kruga", "Kreis öffnen");
            T("trl_desc_circleopen", "A circle expands from the center to reveal the new picture.", "Krug se širi iz centra i otkriva novu sliku.", "Ein Kreis öffnet sich aus der Mitte und enthüllt das neue Bild.");

            T("trl_name_circleclose", "Circle close", "Zatvaranje kruga", "Kreis schließen");
            T("trl_desc_circleclose", "The old picture shrinks inside a closing circle to reveal the new picture.", "Stara slika se sužava u krug koji se zatvara i otkriva novu sliku.", "Das alte Bild schrumpft in einem sich schließenden Kreis zum neuen Bild.");

            T("trl_name_circlecrop", "Circle crop", "Kružni izrez", "Kreisblende");
            T("trl_desc_circlecrop", "A circle closes around the old picture and opens back out into the new one.", "Krug se skupi oko stare slike pa se ponovo otvori u novu.", "Ein Kreis schließt sich um das alte Bild und öffnet sich zum neuen.");

            T("trl_name_rectcrop", "Rectangle crop", "Pravougaoni izrez", "Rechteckblende");
            T("trl_desc_rectcrop", "A rectangle closes inward on the old picture and opens into the new one.", "Pravougaonik se zatvara prema sredini stare slike pa se otvara u novu.", "Ein Rechteck schließt sich zum Zentrum und öffnet sich zum neuen Bild.");

            T("trl_name_vertopen", "Vertical open", "Vertikalno otvaranje", "Vertikal öffnen");
            T("trl_desc_vertopen", "Two halves part from the center top and bottom like vertical curtains.", "Dve polovine se razdvajaju iz sredine gore i dole kao zavesa.", "Zwei Hälften öffnen sich von der Mitte nach oben und unten wie Vorhänge.");

            T("trl_name_vertclose", "Vertical close", "Vertikalno zatvaranje", "Vertikal schließen");
            T("trl_desc_vertclose", "Top and bottom curtains close inward toward the center to show the new picture.", "Gornja i donja ivica se zatvaraju ka sredini i donose novu sliku.", "Oberer und unterer Rand schließen zur Mitte hin ins neue Bild.");

            T("trl_name_horzopen", "Horizontal open", "Horizontalno otvaranje", "Horizontal öffnen");
            T("trl_desc_horzopen", "Curtains open outward from the vertical center to reveal the new picture.", "Zavese se razmiču iz sredine levo i desno i otkrivaju novu sliku.", "Vorhänge öffnen sich von der Mitte nach links und rechts zum neuen Bild.");

            T("trl_name_horzclose", "Horizontal close", "Horizontalno zatvaranje", "Horizontal schließen");
            T("trl_desc_horzclose", "Left and right edges close inward toward the middle into the new picture.", "Leva i desna ivica se zatvaraju ka sredini i prelaze u novu sliku.", "Linker und rechter Rand schließen sich zur Mitte ins neue Bild.");

            T("trl_name_diagtl", "Diagonal top-left", "Dijagonala gore-levo", "Diagonale oben links");
            T("trl_desc_diagtl", "A diagonal wipe starts from the top-left corner.", "Dijagonalno brisanje kreće iz gornjeg levog ugla.", "Ein diagonales Wischen beginnt in der oberen linken Ecke.");

            T("trl_name_diagtr", "Diagonal top-right", "Dijagonala gore-desno", "Diagonale oben rechts");
            T("trl_desc_diagtr", "A diagonal wipe starts from the top-right corner.", "Dijagonalno brisanje kreće iz gornjeg desnog ugla.", "Ein diagonales Wischen beginnt in der oberen rechten Ecke.");

            T("trl_name_diagbl", "Diagonal bottom-left", "Dijagonala dole-levo", "Diagonale unten links");
            T("trl_desc_diagbl", "A diagonal wipe starts from the bottom-left corner.", "Dijagonalno brisanje kreće iz donjeg levog ugla.", "Ein diagonales Wischen beginnt in der unteren linken Ecke.");

            T("trl_name_diagbr", "Diagonal bottom-right", "Dijagonala dole-desno", "Diagonale unten rechts");
            T("trl_desc_diagbr", "A diagonal wipe starts from the bottom-right corner.", "Dijagonalno brisanje kreće iz donjeg desnog ugla.", "Ein diagonales Wischen beginnt in der unteren rechten Ecke.");

            T("trl_name_radial", "Radial clock wipe", "Kružni prelaz sata", "Uhrzeiger-Wischblende");
            T("trl_desc_radial", "A sweeping hand rotates around the center like a clock to reveal the new picture.", "Linija kruži oko centra kao kazaljka sata i otkriva novu sliku.", "Ein Zeiger dreht sich um die Mitte und deckt das neue Bild auf.");

            T("trl_name_hlslice", "Horizontal slice left", "Horizontalni isečci ulevo", "Horizontale Streifen links");
            T("trl_desc_hlslice", "Horizontal strips slice across from right to left.", "Horizontalne trake se smenjuju s desna na levo.", "Horizontale Streifen schneiden von rechts nach links.");

            T("trl_name_hrslice", "Horizontal slice right", "Horizontalni isečci udesno", "Horizontale Streifen rechts");
            T("trl_desc_hrslice", "Horizontal strips slice across from left to right.", "Horizontalne trake se smenjuju s leva na desno.", "Horizontale Streifen schneiden von links nach rechts.");

            T("trl_name_vuslice", "Vertical slice up", "Vertikalni isečci nagore", "Vertikale Streifen oben");
            T("trl_desc_vuslice", "Vertical strips slice upward into the new picture.", "Vertikalne trake se smenjuju odozdo nagore u novu sliku.", "Vertikale Streifen schneiden nach oben ins neue Bild.");

            T("trl_name_vdslice", "Vertical slice down", "Vertikalni isečci nadole", "Vertikale Streifen unten");
            T("trl_desc_vdslice", "Vertical strips slice downward into the new picture.", "Vertikalne trake se smenjuju odozgo nadole u novu sliku.", "Vertikale Streifen schneiden nach unten ins neue Bild.");

            T("trl_name_hblur", "Horizontal blur", "Horizontalno zamućenje", "Horizontale Unschärfe");
            T("trl_desc_hblur", "The picture blurs horizontally between the two clips and sharpens back.", "Slika se horizontalno zamuti između dva klipa i ponovo izoštri.", "Das Bild verschwimmt horizontal zwischen beiden Clips und wird wieder scharf.");

            T("trl_name_pixelize", "Pixelize", "Pikselizacija", "Verpixeln");
            T("trl_desc_pixelize", "The picture breaks into large mosaic blocks that resolve into the next clip.", "Slika se raspada u krupne kvadrate mozaika i sklapa u sledeći klip.", "Das Bild zerfällt in grobe Mosaikblöcke und setzt sich zum nächsten Clip zusammen.");

            T("trl_name_distance", "Distance blend", "Udaljeno pretapanje", "Distanz-Überblendung");
            T("trl_desc_distance", "A smooth spatial blend based on brightness distance between the two frames.", "Glatko pretapanje zasnovano na razlici osvetljenja između dva kadra.", "Eine weiche räumliche Überblendung nach Helligkeitsabstand der Bilder.");

            T("trl_name_zoomin", "Zoom in", "Zumiranje unutra", "Hineinzoomen");
            T("trl_desc_zoomin", "The picture zooms forward toward the center and enters the next clip.", "Slika se približava ka centru i ulazi u sledeći klip.", "Das Bild zoomt nach vorn zur Mitte und geht in den nächsten Clip über.");

            T("trl_name_squeezeh", "Horizontal squeeze", "Horizontalno sužavanje", "Horizontales Stauchen");
            T("trl_desc_squeezeh", "The old picture squeezes horizontally while the new picture expands into view.", "Stara slika se horizontalno sužava dok se nova širi.", "Das alte Bild wird horizontal gestaucht, während sich das neue ausbreitet.");

            T("trl_name_squeezev", "Vertical squeeze", "Vertikalno sužavanje", "Vertikales Stauchen");
            T("trl_desc_squeezev", "The old picture squeezes vertically while the new picture expands into view.", "Stara slika se vertikalno sužava dok se nova širi.", "Das alte Bild wird vertikal gestaucht, während sich das neue ausbreitet.");
        }
    }
}
