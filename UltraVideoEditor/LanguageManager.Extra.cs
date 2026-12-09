using System.Collections.Generic;

namespace UltraVideoEditor
{
    /// <summary>
    /// v2.1 — texts of features added after 2.0. Kept apart from the big LanguageManager.cs so
    /// new work does not have to touch that file. Lookup order: LanguageManager.cs, then
    /// this file, then LanguageManager.Antigravity.cs; English is the fallback in each.
    /// Each line is: key, English, Serbian (Latin script), German.
    /// </summary>
    public static partial class LanguageManager
    {
        private static readonly Dictionary<string, Dictionary<string, string>> _extra = BuildExtra();

        private static string ExtraText(string key, string language)
        {
            foreach (var table in new[] { _extra, AgTexts })
            {
                if (table == null) continue;
                if (table.TryGetValue(language ?? "en", out var d) && d.TryGetValue(key, out var v)) return v;
                if (table.TryGetValue("en", out var en) && en.TryGetValue(key, out var ve)) return ve;
            }
            return null;
        }

        private static Dictionary<string, Dictionary<string, string>> BuildExtra()
        {
            var sr = new Dictionary<string, string>();
            var en = new Dictionary<string, string>();
            var de = new Dictionary<string, string>();
            void T(string key, string e, string s, string d) { en[key] = e; sr[key] = s; de[key] = d; }

            // ── Timeline exchange (placeholders until FCPXML / AAF land) ──
            T("xch_not_ready", "This export format is not ready yet.", "Ovaj format izvoza još nije spreman.", "Dieses Exportformat ist noch nicht fertig.");
            T("mnu_export_fcpxml", "Export timeline as Final Cut Pro X (FCPXML)...", "Izvezi montažu kao Final Cut Pro X (FCPXML)...", "Timeline als Final Cut Pro X (FCPXML) exportieren...");
            T("mnu_export_aaf", "Export timeline as AAF (Avid, Pro Tools)...", "Izvezi montažu kao AAF (Avid, Pro Tools)...", "Timeline als AAF (Avid, Pro Tools) exportieren...");

            // ── Project files (.ultra, older .iskra) ──
            T("proj_filter_ultra", "Ultra project", "Ultra projekat", "Ultra-Projekt");
            T("proj_filter_iskra", "Older Ultra project (.iskra)", "Stariji Ultra projekat (.iskra)", "Älteres Ultra-Projekt (.iskra)");
            T("proj_filter_all", "Ultra projects", "Ultra projekti", "Ultra-Projekte");
            T("proj_filter_any", "All files", "Svi fajlovi", "Alle Dateien");
            T("proj_default_name", "project", "projekat", "Projekt");
            T("tpl_filter", "Ultra template", "Ultra šablon", "Ultra-Vorlage");
            T("mnu_media_providers", "Media providers (API keys)...", "Medijski provajderi (API ključevi)...", "Medienanbieter (API-Schlüssel)...");

            // ── Settings ──
            T("set_title", "Settings", "Podešavanja", "Einstellungen");
            T("set_intro", "Settings of the program. They are kept for your Windows user and stay after an update.",
              "Podešavanja programa. Čuvaju se za tvog Windows korisnika i ostaju posle ažuriranja.",
              "Einstellungen des Programms. Sie gelten für Ihren Windows-Benutzer und bleiben nach einem Update erhalten.");
            T("set_h_general", "Language and look", "Jezik i izgled", "Sprache und Aussehen");
            T("set_lbl_language", "_Language", "_Jezik", "_Sprache");
            T("set_lbl_theme", "_Theme", "_Tema", "_Design");
            T("set_theme_dark", "Dark", "Tamna", "Dunkel");
            T("set_theme_light", "Light", "Svetla", "Hell");
            T("set_theme_contrast", "High contrast", "Visok kontrast", "Hoher Kontrast");
            T("set_h_projects", "Projects", "Projekti", "Projekte");
            T("set_lbl_folder", "_Folder for projects", "_Folder za projekte", "_Ordner für Projekte");
            T("set_btn_browse", "_Browse...", "_Pretraži...", "_Durchsuchen...");
            T("set_folder_chosen", "Folder for projects: {0}", "Folder za projekte: {0}", "Ordner für Projekte: {0}");
            T("set_folder_bad", "The folder {0} cannot be created. Choose another one.", "Folder {0} ne može da se napravi. Izaberi drugi.", "Der Ordner {0} kann nicht angelegt werden. Wählen Sie einen anderen.");
            T("set_lbl_autosave", "_Automatic save", "_Automatsko snimanje", "_Automatisches Speichern");
            T("set_auto_1", "Every minute", "Svakog minuta", "Jede Minute");
            T("set_auto_2", "Every 2 minutes", "Na svaka 2 minuta", "Alle 2 Minuten");
            T("set_auto_5", "Every 5 minutes", "Na svakih 5 minuta", "Alle 5 Minuten");
            T("set_auto_10", "Every 10 minutes", "Na svakih 10 minuta", "Alle 10 Minuten");
            T("set_chk_position", "Say the position every 30 seconds while playing", "Izgovaraj poziciju na svakih 30 sekundi dok svira", "Position alle 30 Sekunden ansagen, während abgespielt wird");
            T("set_chk_updates", "Check for a new version when the program starts", "Proveri da li ima nova verzija kad se program pokrene", "Beim Start nach einer neuen Version suchen");
            T("set_h_ai", "AI models (Ollama)", "AI modeli (Ollama)", "KI-Modelle (Ollama)");
            T("set_ai_intro", "The installer chose the models for your computer. Change them only if you installed others in Ollama; the lists show what is installed.",
              "Instaler je izabrao modele prema tvom računaru. Menjaj ih samo ako si u Ollamu instalirao druge; liste prikazuju šta je instalirano.",
              "Das Installationsprogramm hat die Modelle für Ihren Computer gewählt. Ändern Sie sie nur, wenn Sie andere in Ollama installiert haben; die Listen zeigen, was installiert ist.");
            T("set_lbl_query_model", "_Text model (AI creator, Timeline AI)", "_Tekstualni model (AI kreator, Timeline AI)", "_Textmodell (KI-Ersteller, Timeline-KI)");
            T("set_lbl_vision_model", "_Picture model (descriptions of shots)", "_Model za sliku (opisi kadrova)", "_Bildmodell (Beschreibungen der Einstellungen)");
            T("set_model_default", "As the installer chose", "Kako je instaler izabrao", "Wie vom Installationsprogramm gewählt");
            T("set_models_found", "{0} installed models found in Ollama.", "U Ollami je nađeno {0} instaliranih modela.", "{0} installierte Modelle in Ollama gefunden.");
            T("set_h_keys", "Keys for online services", "Ključevi za servise na internetu", "Schlüssel für Online-Dienste");
            T("set_keys_intro", "Leave a field empty to keep the key that is saved. Keys are stored encrypted for your Windows user.",
              "Ostavi polje prazno da zadržiš sačuvan ključ. Ključevi se čuvaju šifrovano za tvog Windows korisnika.",
              "Lassen Sie ein Feld leer, um den gespeicherten Schlüssel zu behalten. Schlüssel werden verschlüsselt für Ihren Windows-Benutzer gespeichert.");
            T("set_key_saved", "{0} key (one is saved; type a new one to replace it)", "{0} ključ (sačuvan je; upiši novi da ga zameniš)", "{0}-Schlüssel (gespeichert; neuen eingeben, um ihn zu ersetzen)");
            T("set_key_none", "{0} key (none saved)", "{0} ključ (nije sačuvan)", "{0}-Schlüssel (keiner gespeichert)");
            T("set_h_export", "Export", "Izvoz", "Export");
            T("set_btn_export", "Save and open the _export settings...", "Sačuvaj i otvori podešavanja _izvoza...", "Speichern und _Exporteinstellungen öffnen...");
            T("set_btn_ok", "_OK", "_U redu", "_OK");
            T("set_btn_cancel", "Cancel", "Otkaži", "Abbrechen");
            T("set_saved", "Settings saved. Changed: {0}.", "Podešavanja su sačuvana. Promenjeno: {0}.", "Einstellungen gespeichert. Geändert: {0}.");
            T("set_saved_nothing", "Settings saved, nothing was changed.", "Podešavanja su sačuvana, ništa nije promenjeno.", "Einstellungen gespeichert, nichts wurde geändert.");
            T("set_save_failed", "The settings could not be saved. Details are in the log file.", "Podešavanja nisu mogla da se sačuvaju. Detalji su u log fajlu.", "Die Einstellungen konnten nicht gespeichert werden. Details stehen in der Protokolldatei.");
            T("set_update_found", "A new version, {0}, is available: Help, Check for updates.", "Dostupna je nova verzija, {0}: Pomoć, Proveri ažuriranja.", "Eine neue Version, {0}, ist verfügbar: Hilfe, Nach Updates suchen.");


            // ── Graphic timeline (v2.1) ──
            T("gt_selected_count", "{0} clips selected", "Izabrano klipova: {0}", "{0} Clips ausgewählt");
            T("gt_added_to_selection", "{0} added to the selection, {1} selected.", "{0} dodat u izbor, izabrano {1}.", "{0} zur Auswahl hinzugefügt, {1} ausgewählt.");
            T("gt_removed_from_selection", "{0} removed from the selection, {1} selected.", "{0} uklonjen iz izbora, izabrano {1}.", "{0} aus der Auswahl entfernt, {1} ausgewählt.");


            // ── Names the program gives clips (ClipNames) ──
            T("cn_intro_text", "Intro text", "Uvodni tekst", "Introtext");
            T("cn_outro_text", "Outro text", "Odjavni tekst", "Abspanntext");
            T("cn_title", "Title", "Naslov", "Titel");
            T("cn_animation", "Animation", "Animacija", "Animation");
            T("cn_ai_picture", "AI picture", "AI slika", "KI-Bild");
            T("cn_audio", "Audio", "Zvuk", "Audio");
            T("cn_transition_sound", "🔊 Transition sound", "🔊 Zvuk prelaza", "🔊 Übergangsgeräusch");
            T("cn_ambient", "🌳 Ambient sound", "🌳 Ambijentalni zvuk", "🌳 Umgebungsgeräusch");
            T("cn_video_engine", "🔊 Video Engine", "🔊 Video Engine", "🔊 Video Engine");
            T("cn_ai_voice", "AI voice", "AI glas", "KI-Stimme");
            T("cn_ai_music", "🎵 AI-generated music", "🎵 Muzika koju je napravio AI", "🎵 KI-generierte Musik");
            T("cn_channel_logo", "Channel logo", "Logo kanala", "Kanallogo");
            T("cn_intro_instr", "🎵 Intro, instrumental", "🎵 Uvod, instrumental", "🎵 Intro, instrumental");
            T("cn_intro_cont", "🎵 Intro, continued", "🎵 Uvod, nastavak", "🎵 Intro, Fortsetzung");
            T("cn_outro_instr", "🎵 Outro, instrumental", "🎵 Kraj, instrumental", "🎵 Outro, instrumental");
            T("cn_outro_end", "🎵 Outro, last shot", "🎵 Kraj, poslednji kadar", "🎵 Outro, letzte Einstellung");
            T("cn_outro_fade", "🎵 Outro, fading out", "🎵 Kraj, utišavanje", "🎵 Outro, Ausblenden");
            T("cn_part", "{0} (part {1})", "{0} (deo {1})", "{0} (Teil {1})");


            // ── Keyframe curves (v2.1) ──
            T("kf_ease_Custom", "Custom curve...", "Sopstvena kriva...", "Eigene Kurve...");
            T("bez_title", "Keyframe curve", "Kriva do sledećeg ključnog kadra", "Kurve bis zum nächsten Keyframe");
            T("bez_intro", "How the movement goes from this keyframe to the next one. Start from a ready-made curve, then move the two handles; the movement is described after every change.",
              "Kako ide pokret od ovog ključnog kadra do sledećeg. Kreni od gotove krive, pa pomeri dve ručke; posle svake promene čuješ opis pokreta.",
              "Wie die Bewegung von diesem Keyframe zum nächsten verläuft. Beginnen Sie mit einer fertigen Kurve und verschieben Sie dann die zwei Griffe; nach jeder Änderung wird die Bewegung beschrieben.");
            T("bez_lbl_preset", "_Ready-made curve", "_Gotova kriva", "_Fertige Kurve");
            T("bez_preset_own", "Own curve", "Sopstvena kriva", "Eigene Kurve");
            T("bez_preset_ease", "Smooth (start and end gently)", "Glatko (blag početak i kraj)", "Weich (sanfter Anfang und Ende)");
            T("bez_preset_ease_in", "Speeds up", "Ubrzava", "Beschleunigt");
            T("bez_preset_ease_out", "Slows down", "Usporava", "Bremst ab");
            T("bez_preset_ease_in_out", "Speeds up, then slows down", "Ubrzava, pa usporava", "Beschleunigt, dann bremst ab");
            T("bez_preset_strong_in", "Very slow start, fast end", "Vrlo spor početak, brz kraj", "Sehr langsamer Anfang, schnelles Ende");
            T("bez_preset_strong_out", "Fast start, very slow end", "Brz početak, vrlo spor kraj", "Schneller Anfang, sehr langsames Ende");
            T("bez_preset_overshoot", "Overshoots, then settles", "Prebaci, pa se smiri", "Schießt über das Ziel, dann pendelt sich ein");
            T("bez_preset_anticipate", "Pulls back first, then goes", "Prvo se povuče unazad, pa krene", "Holt zuerst Schwung, dann geht es los");
            T("bez_preset_back_and_forth", "Pulls back and overshoots", "Povuče se unazad i prebaci", "Holt Schwung und schießt über");
            T("bez_preset_slow_middle", "Fast, slow in the middle, fast", "Brzo, sporo u sredini, brzo", "Schnell, in der Mitte langsam, schnell");
            T("bez_lbl_x1", "First handle, _time (percent)", "Prva ručka, _vreme (procenti)", "Erster Griff, _Zeit (Prozent)");
            T("bez_lbl_y1", "First handle, _amount (percent)", "Prva ručka, _iznos (procenti)", "Erster Griff, _Betrag (Prozent)");
            T("bez_lbl_x2", "Second handle, t_ime (percent)", "Druga ručka, v_reme (procenti)", "Zweiter Griff, Z_eit (Prozent)");
            T("bez_lbl_y2", "Second handle, a_mount (percent)", "Druga ručka, i_znos (procenti)", "Zweiter Griff, B_etrag (Prozent)");
            T("bez_drawing", "Drawing of the curve", "Crtež krive", "Zeichnung der Kurve");
            T("bez_btn_describe", "_Describe the movement", "_Opiši pokret", "Bewegung _beschreiben");
            T("bez_desc_even", "Even movement.", "Ravnomeran pokret.", "Gleichmäßige Bewegung.");
            T("bez_start_slow", "starts slowly", "počinje polako", "beginnt langsam");
            T("bez_start_fast", "starts fast", "počinje brzo", "beginnt schnell");
            T("bez_start_even", "starts evenly", "počinje ravnomerno", "beginnt gleichmäßig");
            T("bez_mid_behind", "is behind in the middle", "u sredini kasni", "ist in der Mitte zurück");
            T("bez_mid_ahead", "is ahead in the middle", "u sredini je ispred", "ist in der Mitte voraus");
            T("bez_mid_even", "is halfway in the middle", "u sredini je na pola puta", "ist in der Mitte auf halbem Weg");
            T("bez_end_slow", "ends gently", "završava blago", "endet sanft");
            T("bez_end_fast", "ends fast", "završava brzo", "endet schnell");
            T("bez_end_even", "ends evenly", "završava ravnomerno", "endet gleichmäßig");
            T("bez_back_first", "first goes back by {0} percent", "prvo ode unazad za {0} posto", "geht zuerst um {0} Prozent zurück");
            T("bez_overshoot", "overshoots by {0} percent", "prebaci za {0} posto", "schießt um {0} Prozent über");
            T("bez_set", "Curve set: {0} Press Apply keyframe to keep it.", "Kriva je postavljena: {0} Pritisni Primeni ključni kadar da je sačuvaš.", "Kurve gesetzt: {0} Drücken Sie Keyframe übernehmen, um sie zu behalten.");
            T("bez_cancelled", "The curve was not changed.", "Kriva nije promenjena.", "Die Kurve wurde nicht geändert.");

            // ── Node grading (v2.1) ──
            T("node_head", "Node grading", "Kolor korekcija u čvorovima", "Farbkorrektur in Nodes");
            T("node_help", "More corrections after the one above, one after the other (for example sky, then skin). Ctrl+Alt+Shift+C from the clip list.",
              "Još korekcija posle ove gore, jedna za drugom (na primer nebo, pa koža). Iz liste klipova: Ctrl+Alt+Shift+C.",
              "Weitere Korrekturen nach der obigen, eine nach der anderen (zum Beispiel Himmel, dann Haut). Aus der Clipliste: Strg+Alt+Umschalt+C.");
            T("node_btn_open", "_Nodes ({0})...", "Č_vorovi ({0})...", "_Nodes ({0})...");
            T("node_count_now", "{0} nodes after the main correction.", "Čvorova posle glavne korekcije: {0}.", "{0} Nodes nach der Hauptkorrektur.");
            T("node_title", "Node grading — {0}", "Čvorovi boje — {0}", "Farb-Nodes — {0}");
            T("node_intro", "Node 1 is the clip's own colour settings. The nodes here come after it, in this order. Enter edits a node, Delete removes it.",
              "Čvor 1 su podešavanja boje samog klipa. Čvorovi ovde dolaze posle njega, ovim redom. Enter menja čvor, Delete ga briše.",
              "Node 1 sind die Farbeinstellungen des Clips. Die Nodes hier folgen danach, in dieser Reihenfolge. Eingabe bearbeitet einen Node, Entf löscht ihn.");
            T("node_lbl_list", "_Nodes", "Č_vorovi", "_Nodes");
            T("node_lbl_name", "N_ame of the node", "_Ime čvora", "N_ame des Nodes");
            T("node_lbl_mix", "_Mix (percent)", "_Mešanje (procenti)", "_Mischung (Prozent)");
            T("node_chk_off", "Switched _off (to compare)", "_Isključen (za poređenje)", "_Ausgeschaltet (zum Vergleichen)");
            T("node_btn_add", "_Add node", "_Dodaj čvor", "Node _hinzufügen");
            T("node_btn_edit", "_Edit node...", "_Uredi čvor...", "Node _bearbeiten...");
            T("node_btn_up", "Move _up", "Pomeri _gore", "Nach _oben");
            T("node_btn_down", "Move do_wn", "Pomeri _dole", "Nach _unten");
            T("node_btn_copy", "Co_py", "_Kopiraj", "_Kopieren");
            T("node_btn_delete", "De_lete", "_Obriši", "_Löschen");
            T("node_item", "Node {0}: {1}, {2}, mix {3} percent, {4}", "Čvor {0}: {1}, {2}, mešanje {3} posto, {4}", "Node {0}: {1}, {2}, Mischung {3} Prozent, {4}");
            T("node_default_name", "Node {0}", "Čvor {0}", "Node {0}");
            T("node_copy_name", "{0} copy", "{0} kopija", "{0} Kopie");
            T("node_state_on", "on", "uključen", "an");
            T("node_state_off", "off", "isključen", "aus");
            T("node_desc_empty", "no changes yet", "još bez promena", "noch keine Änderungen");
            T("node_desc_light", "brightness or contrast", "svetlina ili kontrast", "Helligkeit oder Kontrast");
            T("node_desc_count", "{0} more nodes", "još {0} čvora", "{0} weitere Nodes");
            T("node_none_yet", "No nodes yet. Add node makes the first one.", "Još nema čvorova. Dodaj čvor pravi prvi.", "Noch keine Nodes. Node hinzufügen erstellt den ersten.");
            T("node_added", "Node {0} added.", "Dodat čvor {0}.", "Node {0} hinzugefügt.");
            T("node_moved", "Now node {0}.", "Sada je čvor {0}.", "Jetzt Node {0}.");
            T("node_cannot_move", "It cannot move further.", "Ne može dalje.", "Weiter geht es nicht.");
            T("node_deleted", "Deleted. {0} nodes left.", "Obrisano. Ostalo čvorova: {0}.", "Gelöscht. {0} Nodes übrig.");
            T("node_select_first", "Select a node first.", "Prvo izaberi čvor.", "Wählen Sie zuerst einen Node.");
            T("node_say_off", "Node switched off.", "Čvor je isključen.", "Node ausgeschaltet.");
            T("node_say_on", "Node switched on.", "Čvor je uključen.", "Node eingeschaltet.");
            T("node_picture_only", "Nodes are for picture clips.", "Čvorovi su za klipove sa slikom.", "Nodes gibt es nur für Bildclips.");
            T("node_cancelled", "Nodes not changed.", "Čvorovi nisu promenjeni.", "Nodes nicht geändert.");
            T("node_saved", "{0} nodes on {1}.", "Čvorova na klipu {1}: {0}.", "{0} Nodes auf {1}.");

            // ── Power window that follows an object (v2.1) ──
            T("pw_chk_follows", "The window _follows the tracked object", "Prozor _prati praćeni objekat", "Das Fenster _folgt dem verfolgten Objekt");
            T("pw_chk_follows_none", "The window follows an object (first follow one with Ctrl+Alt+O)", "Prozor prati objekat (prvo ga zaprati sa Ctrl+Alt+O)", "Das Fenster folgt einem Objekt (zuerst mit Strg+Alt+O verfolgen)");
            T("pw_desc_follows", "following the tracked object", "prati praćeni objekat", "folgt dem verfolgten Objekt");

            // ── Keyer and person mask (v2.1) ──
            T("lay_key_custom", "Own colour", "Sopstvena boja", "Eigene Farbe");
            T("lay_lbl_key_color", "Key _colour (#RRGGBB)", "_Boja za uklanjanje (#RRGGBB)", "_Keyfarbe (#RRGGBB)");
            T("lay_btn_key_pick", "_Take the colour from the picture", "_Uzmi boju sa slike", "Farbe aus dem _Bild nehmen");
            T("lay_lbl_key_soft", "Soft _edge", "_Mekana ivica", "Weiche _Kante");
            T("lay_chk_key_spill", "Remove green or blue _spill from edges and hair", "Ukloni zeleni ili plavi _odsjaj sa ivica i kose", "Grünen oder blauen _Überstrahl an Kanten und Haaren entfernen");
            T("lay_key_picking", "Taking the colour from the corner of the picture...", "Uzimam boju iz ugla slike...", "Farbe wird aus der Bildecke genommen...");
            T("lay_key_picked", "Key colour: {0}, {1}.", "Boja za uklanjanje: {0}, {1}.", "Keyfarbe: {0}, {1}.");
            T("lay_key_pick_failed", "The colour could not be taken from the picture.", "Boja nije mogla da se uzme sa slike.", "Die Farbe konnte nicht aus dem Bild genommen werden.");
            T("lay_mask_person", "Person (follows the outline)", "Osoba (prati obris)", "Person (folgt dem Umriss)");
            T("lay_person_title", "Person mask", "Maska osobe", "Personenmaske");
            T("lay_person_download_ask", "The person mask needs a small AI model (about 170 MB) that works on this computer. Download it now? This happens only once.",
              "Maski osobe treba mali AI model (oko 170 MB) koji radi na ovom računaru. Da ga preuzmem sada? To se radi samo jednom.",
              "Die Personenmaske braucht ein kleines KI-Modell (etwa 170 MB), das auf diesem Computer läuft. Jetzt herunterladen? Das passiert nur einmal.");
            T("lay_person_downloading", "Downloading the person model...", "Preuzimam model za osobu...", "Das Personenmodell wird heruntergeladen...");
            T("lay_person_progress", "{0} percent", "{0} posto", "{0} Prozent");
            T("lay_person_ready", "The person model is ready. The mask is made when the layer is exported (the first time it takes a while).",
              "Model za osobu je spreman. Maska se pravi pri izvozu sloja (prvi put potraje).",
              "Das Personenmodell ist bereit. Die Maske entsteht beim Export der Ebene (beim ersten Mal dauert es etwas).");
            T("lay_person_not_downloaded", "Not downloaded. Without the model the layer is shown without a mask.", "Nije preuzeto. Bez modela sloj se prikazuje bez maske.", "Nicht heruntergeladen. Ohne Modell wird die Ebene ohne Maske gezeigt.");
            T("lay_person_download_failed", "The download failed. Details are in the log file.", "Preuzimanje nije uspelo. Detalji su u log fajlu.", "Der Download ist fehlgeschlagen. Details stehen in der Protokolldatei.");

            // ── Compound clips (v2.1) ──
            T("cmpe_opened", "Inside {0}: {1} clips, level {2}. Edit as usual; Ctrl+Alt+Enter closes it and makes it again.",
              "Unutar klipa {0}: {1} klipova, nivo {2}. Menjaj kao i obično; Ctrl+Alt+Enter ga zatvara i ponovo pravi.",
              "In {0}: {1} Clips, Ebene {2}. Bearbeiten wie gewohnt; Strg+Alt+Eingabe schließt ihn und erstellt ihn neu.");
            T("cmpe_making", "Making the compound clip again from {0} clips, {1}...", "Ponovo pravim spojeni klip od {0} klipova, {1}...", "Der zusammengesetzte Clip wird aus {0} Clips neu erstellt, {1}...");
            T("cmpe_closed_saved", "Back on the timeline. {0} is updated, now {1} long.", "Nazad na montaži. {0} je osvežen, sada traje {1}.", "Zurück in der Timeline. {0} ist aktualisiert, jetzt {1} lang.");
            T("cmpe_closed_discarded", "Back on the timeline. {0} stays as it was.", "Nazad na montaži. {0} ostaje kakav je bio.", "Zurück in der Timeline. {0} bleibt wie er war.");
            T("cmpe_failed_stay", "The compound clip could not be made again; you are still inside it and nothing is lost. Details are in the log file.",
              "Spojeni klip nije mogao ponovo da se napravi; i dalje si unutar njega i ništa nije izgubljeno. Detalji su u log fajlu.",
              "Der zusammengesetzte Clip konnte nicht neu erstellt werden; Sie sind noch darin und nichts ist verloren. Details stehen in der Protokolldatei.");
            T("cmpe_not_inside", "No compound clip is open.", "Nijedan spojeni klip nije otvoren.", "Kein zusammengesetzter Clip ist geöffnet.");
            T("cmpe_save_inside", "A compound clip is open. Close it first with Ctrl+Alt+Enter, then save.", "Otvoren je spojeni klip. Prvo ga zatvori sa Ctrl+Alt+Enter, pa sačuvaj.", "Ein zusammengesetzter Clip ist geöffnet. Schließen Sie ihn zuerst mit Strg+Alt+Eingabe, dann speichern.");
            T("mnu_cmp_open", "Open compound clip for editing", "Otvori spojeni klip za menjanje", "Zusammengesetzten Clip zum Bearbeiten öffnen");
            T("mnu_cmp_close", "Close compound clip and keep changes", "Zatvori spojeni klip i sačuvaj izmene", "Zusammengesetzten Clip schließen und Änderungen behalten");
            T("mnu_cmp_discard", "Leave compound clip without changes", "Izađi iz spojenog klipa bez izmena", "Zusammengesetzten Clip ohne Änderungen verlassen");
            T("mnu_nodes", "Node grading of the clip...", "Čvorovi boje klipa...", "Farb-Nodes des Clips...");
            T("mnu_kf_curve", "Keyframe curve...", "Kriva ključnog kadra...", "Keyframe-Kurve...");

            // ── Export (v2.1) ──
            T("exp_fmt_hdr10", "MP4, HDR10 (H.265 10-bit, PQ, BT.2020)", "MP4, HDR10 (H.265 10-bit, PQ, BT.2020)", "MP4, HDR10 (H.265 10-Bit, PQ, BT.2020)");
            T("exp_fmt_hlg", "MP4, HLG HDR (H.265 10-bit, BT.2020)", "MP4, HLG HDR (H.265 10-bit, BT.2020)", "MP4, HLG-HDR (H.265 10-Bit, BT.2020)");
            T("set_chk_autoproxy", "Make small preview copies of 4K clips on their own, so the timeline plays smoothly", "Sam pravi male kopije za pregled 4K klipova, da montaža glatko svira", "Von 4K-Clips selbst kleine Vorschaukopien erstellen, damit die Timeline flüssig läuft");

            T("trl_mnu_library", "Transition library...", "Biblioteka prelaza...", "Übergangsbibliothek...");

            AddMore(T);

            return new Dictionary<string, Dictionary<string, string>> { ["sr"] = sr, ["en"] = en, ["de"] = de };
        }

        /// <summary>Texts of the other v2.1 parts (LanguageManager.Extra2.cs).</summary>
        static partial void AddMore(Action<string, string, string, string> T);
    }
}
