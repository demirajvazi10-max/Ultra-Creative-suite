namespace UltraVideoEditor
{
    /// <summary>v2.1 phase 5 texts: voice commands, check before publishing, shared projects, the Export submenu.</summary>
    public static partial class LanguageManager
    {
        static partial void AddMore(Action<string, string, string, string> T)
        {
            // ── File menu ──
            T("mnu_export_submenu", "_Export", "Iz_voz", "_Exportieren");
            T("collab_submenu", "S_hared project", "_Zajednički projekat", "_Gemeinsames Projekt");
            T("collab_mnu_share", "Share this project (who has it open, version history)", "Deli ovaj projekat (ko ga ima otvorenog, istorija verzija)", "Dieses Projekt teilen (wer es geöffnet hat, Versionsverlauf)");
            T("collab_mnu_who", "Who is working on it...", "Ko radi na njemu...", "Wer arbeitet daran...");
            T("collab_mnu_history", "Version history...", "Istorija verzija...", "Versionsverlauf...");
            T("collab_mnu_reload", "Load the latest saved version", "Učitaj poslednju sačuvanu verziju", "Neueste gespeicherte Version laden");

            // ── Voice commands ──
            T("vc_mnu", "Voice command", "Glasovna komanda", "Sprachbefehl");
            T("vc_busy", "Still working on the last voice command.", "Još radim na prethodnoj glasovnoj komandi.", "Der letzte Sprachbefehl wird noch bearbeitet.");
            T("vc_no_whisper", "Voice commands need Whisper (speech recognition on this computer). It comes with the installer (AI part); place faster-whisper-xxl.exe next to UltraVideoEditor.exe, then press F9 again.",
              "Za glasovne komande treba Whisper (prepoznavanje govora na ovom računaru). Dolazi uz instaler (AI deo); stavi faster-whisper-xxl.exe pored UltraVideoEditor.exe, pa ponovo pritisni F9.",
              "Sprachbefehle brauchen Whisper (Spracherkennung auf diesem Computer). Es kommt mit dem Installer (KI-Teil); legen Sie faster-whisper-xxl.exe neben UltraVideoEditor.exe und drücken Sie dann wieder F9.");
            T("vc_no_mic", "No microphone found.", "Nije pronađen mikrofon.", "Kein Mikrofon gefunden.");
            T("vc_listening", "Listening. Say a command.", "Slušam. Reci komandu.", "Ich höre. Sagen Sie einen Befehl.");
            T("vc_mic_error", "The microphone could not be started: {0}", "Mikrofon nije mogao da se pokrene: {0}", "Das Mikrofon konnte nicht gestartet werden: {0}");
            T("vc_heard_nothing", "I heard nothing. Press F9 and speak.", "Nisam ništa čuo. Pritisni F9 i govori.", "Ich habe nichts gehört. Drücken Sie F9 und sprechen Sie.");
            T("vc_failed", "The voice command did not work: {0}", "Glasovna komanda nije uspela: {0}", "Der Sprachbefehl hat nicht funktioniert: {0}");
            T("vc_not_understood", "I heard \"{0}\", but that is not a command I know. Say \"help\" to hear the commands.",
              "Čuo sam \"{0}\", ali to nije komanda koju znam. Reci \"pomoć\" da čuješ komande.",
              "Ich habe \"{0}\" gehört, aber diesen Befehl kenne ich nicht. Sagen Sie \"Hilfe\", um die Befehle zu hören.");
            T("vc_help",
              "Voice commands, after F9: play, pause, play everything, play from the chorus (or from the second verse, from 1 minute 20), go to clip 3, next clip, previous clip, go to the start, go to the end, where am I, describe, cut, delete, add a marker, louder, quieter, move this clip to the chorus, on the line \"walking through the city\" put the street shot, make the montage by lyric lines, undo, redo, save, check, export.",
              "Glasovne komande, posle F9: pusti, pauza, pusti celu montažu, pusti od refrena (ili od drugog stiha, od 1 minut 20), idi na klip 3, sledeći klip, prethodni klip, idi na početak, idi na kraj, gde sam, opiši, iseci, obriši, dodaj marker, jače, tiše, pomeri ovaj klip na refren, na stih \"idem kroz grad\" stavi kadar ulice, napravi montažu po stihovima, poništi, ponovi, sačuvaj, proveri, izvezi.",
              "Sprachbefehle nach F9: abspielen, Pause, alles abspielen, ab dem Refrain abspielen (oder ab der zweiten Strophe, ab 1 Minute 20), gehe zu Clip 3, nächster Clip, vorheriger Clip, zum Anfang, zum Ende, wo bin ich, beschreibe, schneiden, löschen, Markierung setzen, lauter, leiser, verschiebe diesen Clip auf den Refrain, auf die Zeile \"ich gehe durch die Stadt\" setze die Straße, erstelle die Montage nach Liedzeilen, rückgängig, wiederholen, speichern, prüfen, exportieren.");
            T("vc_paused", "Paused.", "Pauza.", "Pause.");
            T("vc_no_such_clip", "There is no clip {0}; the timeline has {1}.", "Nema klipa {0}; montaža ih ima {1}.", "Es gibt keinen Clip {0}; die Timeline hat {1}.");
            T("vc_on_clip", "Clip {0}: {1}.", "Klip {0}: {1}.", "Clip {0}: {1}.");
            T("vc_last_clip", "This is the last clip.", "Ovo je poslednji klip.", "Das ist der letzte Clip.");
            T("vc_first_clip", "This is the first clip.", "Ovo je prvi klip.", "Das ist der erste Clip.");
            T("vc_place_not_found", "I did not find \"{0}\" among the clips. Name the clips (for example \"Chorus 1\") or say a clip number.",
              "Nisam našao \"{0}\" među klipovima. Daj klipovima imena (na primer \"Refren 1\") ili reci broj klipa.",
              "\"{0}\" wurde unter den Clips nicht gefunden. Benennen Sie die Clips (zum Beispiel \"Refrain 1\") oder sagen Sie eine Clipnummer.");
            T("vc_volume", "{0}: volume {1} percent.", "{0}: jačina {1} posto.", "{0}: Lautstärke {1} Prozent.");
            T("vc_at_time", "At {0}.", "Na {0}.", "Bei {0}.");
            T("vc_moved", "{0} moved before {1}, it now starts at {2}.", "{0} pomeren ispred {1}, sada počinje na {2}.", "{0} vor {1} verschoben, beginnt jetzt bei {2}.");

            // ── Check before publishing ──
            T("ppc_mnu", "Check before publishing...", "Provera pre objavljivanja...", "Prüfung vor dem Veröffentlichen...");
            T("ppc_title", "Check before publishing", "Provera pre objavljivanja", "Prüfung vor dem Veröffentlichen");
            T("ppc_intro",
              "Checks the subtitles and titles (reading speed, length, contrast), fast flashes that can trigger seizures, the loudness of the mix compared with YouTube, and where the clips and sounds come from. Nothing is changed. Enter on a finding goes to its place on the timeline.",
              "Proverava titlove i natpise (brzinu čitanja, dužinu, kontrast), brze bljeskove koji mogu da izazovu napad, jačinu zvuka miksa u odnosu na YouTube i odakle su klipovi i zvuci. Ništa se ne menja. Enter na nalazu vodi na njegovo mesto u montaži.",
              "Prüft Untertitel und Titel (Lesegeschwindigkeit, Länge, Kontrast), schnelle Blitze, die Anfälle auslösen können, die Lautheit der Mischung im Vergleich zu YouTube und woher Clips und Klänge stammen. Es wird nichts geändert. Enter auf einem Befund springt zu seiner Stelle in der Timeline.");
            T("ppc_running", "Checking...", "Proveravam...", "Prüfe...");
            T("ppc_failed", "The check stopped: {0}", "Provera je stala: {0}", "Die Prüfung wurde abgebrochen: {0}");
            T("ppc_empty", "The timeline is empty, there is nothing to check.", "Montaža je prazna, nema šta da se proveri.", "Die Timeline ist leer, es gibt nichts zu prüfen.");
            T("ppc_step_text", "Checking subtitles and titles...", "Proveravam titlove i natpise...", "Prüfe Untertitel und Titel...");
            T("ppc_step_flash", "Checking for flashes...", "Proveravam bljeskove...", "Prüfe auf Blitze...");
            T("ppc_step_flash_n", "Checking for flashes, clip {0} of {1}...", "Proveravam bljeskove, klip {0} od {1}...", "Prüfe auf Blitze, Clip {0} von {1}...");
            T("ppc_step_loud", "Measuring the loudness of the mix...", "Merim jačinu zvuka miksa...", "Messe die Lautheit der Mischung...");
            T("ppc_step_licence", "Checking where clips and sounds come from...", "Proveravam odakle su klipovi i zvuci...", "Prüfe, woher Clips und Klänge stammen...");
            T("ppc_list_label", "_Findings", "_Nalazi", "_Befunde");
            T("ppc_list_name", "Findings", "Nalazi", "Befunde");
            T("ppc_btn_go", "_Go to the place", "_Idi na mesto", "_Zur Stelle");
            T("ppc_btn_copy", "_Copy the report", "_Kopiraj izveštaj", "Bericht _kopieren");
            T("ppc_btn_again", "Check _again", "Proveri _ponovo", "_Erneut prüfen");
            T("ppc_btn_close", "Close", "Zatvori", "Schließen");
            T("ppc_btn_cancel", "Cancel", "Otkaži", "Abbrechen");
            T("ppc_copied", "The report is on the clipboard.", "Izveštaj je u klipbordu.", "Der Bericht ist in der Zwischenablage.");
            T("ppc_no_place", "This finding is about the whole video, not one place.", "Ovaj nalaz se odnosi na ceo video, ne na jedno mesto.", "Dieser Befund betrifft das ganze Video, nicht eine Stelle.");
            T("ppc_summary", "Done: {0} problems, {1} warnings. The list starts with the problems.", "Gotovo: problema {0}, upozorenja {1}. Lista počinje problemima.", "Fertig: {0} Probleme, {1} Warnungen. Die Liste beginnt mit den Problemen.");
            T("ppc_summary_clean", "Done: no problems and no warnings.", "Gotovo: nema problema ni upozorenja.", "Fertig: keine Probleme und keine Warnungen.");
            T("ppc_went", "At {0}.", "Na {0}.", "Bei {0}.");
            T("ppc_lvl_problem", "Problem", "Problem", "Problem");
            T("ppc_lvl_warning", "Warning", "Upozorenje", "Warnung");
            T("ppc_lvl_info", "Note", "Napomena", "Hinweis");
            T("ppc_lvl_ok", "OK", "U redu", "OK");
            T("ppc_area_text", "subtitles and titles", "titlovi i natpisi", "Untertitel und Titel");
            T("ppc_area_flash", "flashes", "bljeskovi", "Blitze");
            T("ppc_area_loud", "loudness", "jačina zvuka", "Lautheit");
            T("ppc_area_licence", "licences", "licence", "Lizenzen");
            T("ppc_sub_short", "subtitle at {0} (\"{1}\") is on screen only {2} s; give it at least one second.",
              "titl na {0} (\"{1}\") je na ekranu samo {2} s; neka traje bar jednu sekundu.",
              "Untertitel bei {0} (\"{1}\") ist nur {2} s zu sehen; geben Sie ihm mindestens eine Sekunde.");
            T("ppc_sub_fast", "subtitle at {0} (\"{1}\") needs {2} characters a second; most viewers cannot read over 20. Shorten it or show it longer.",
              "titl na {0} (\"{1}\") traži {2} slova u sekundi; većina gledalaca ne stigne da pročita preko 20. Skrati ga ili ga drži duže.",
              "Untertitel bei {0} (\"{1}\") braucht {2} Zeichen pro Sekunde; über 20 können die meisten nicht lesen. Kürzen Sie ihn oder zeigen Sie ihn länger.");
            T("ppc_sub_fastish", "subtitle at {0} (\"{1}\") is fast: {2} characters a second (comfortable is up to 17).",
              "titl na {0} (\"{1}\") je brz: {2} slova u sekundi (prijatno je do 17).",
              "Untertitel bei {0} (\"{1}\") ist schnell: {2} Zeichen pro Sekunde (angenehm sind bis 17).");
            T("ppc_sub_long", "subtitle at {0} (\"{1}\") has a line of {2} characters; up to 42 reads well, split it into two lines.",
              "titl na {0} (\"{1}\") ima red od {2} slova; do 42 se dobro čita, podeli ga u dva reda.",
              "Untertitel bei {0} (\"{1}\") hat eine Zeile mit {2} Zeichen; bis 42 liest sich gut, teilen Sie ihn auf zwei Zeilen auf.");
            T("ppc_sub_lines", "subtitle at {0} (\"{1}\") has more than two lines.", "titl na {0} (\"{1}\") ima više od dva reda.", "Untertitel bei {0} (\"{1}\") hat mehr als zwei Zeilen.");
            T("ppc_sub_overlap", "two subtitles overlap at {0}.", "dva titla se preklapaju na {0}.", "zwei Untertitel überlappen bei {0}.");
            T("ppc_sub_ok", "all {0} subtitles are long enough and comfortable to read.", "svih {0} titlova je dovoljno dugo i lako se čita.", "alle {0} Untertitel sind lang genug und gut lesbar.");
            T("ppc_title_fast", "title at {0} (\"{1}\") is on screen {2} s, short for its length.", "natpis na {0} (\"{1}\") je na ekranu {2} s, kratko za toliko teksta.", "Titel bei {0} (\"{1}\") ist {2} s zu sehen, kurz für seine Länge.");
            T("ppc_title_contrast", "title at {0} (\"{1}\") hardly stands out from the picture (contrast {2} to 1, at least 3 is needed). Change its colour or turn on the dark band behind the text.",
              "natpis na {0} (\"{1}\") se jedva razlikuje od slike (kontrast {2} prema 1, treba bar 3). Promeni mu boju ili uključi tamnu traku iza teksta.",
              "Titel bei {0} (\"{1}\") hebt sich kaum vom Bild ab (Kontrast {2} zu 1, mindestens 3 nötig). Ändern Sie die Farbe oder schalten Sie das dunkle Band hinter dem Text ein.");
            T("ppc_title_contrast_low", "title at {0} (\"{1}\") has a weak contrast with the picture ({2} to 1; 4.5 reads well for everyone).",
              "natpis na {0} (\"{1}\") ima slab kontrast sa slikom ({2} prema 1; 4,5 se svima dobro čita).",
              "Titel bei {0} (\"{1}\") hat einen schwachen Kontrast zum Bild ({2} zu 1; 4,5 ist für alle gut lesbar).");
            T("ppc_flash", "at {0}, in {1}: {2} flashes in one second. More than three can trigger seizures in people with photosensitive epilepsy; cut or darken this part.",
              "na {0}, u klipu {1}: {2} bljeska u jednoj sekundi. Više od tri može da izazove napad kod ljudi sa fotosenzitivnom epilepsijom; iseci ili zatamni ovaj deo.",
              "bei {0}, in {1}: {2} Blitze in einer Sekunde. Mehr als drei können bei Menschen mit fotosensitiver Epilepsie Anfälle auslösen; schneiden Sie diese Stelle heraus oder dunkeln Sie sie ab.");
            T("ppc_flash_near", "at {0}, in {1}: close to three flashes in one second. Check it.", "na {0}, u klipu {1}: blizu tri bljeska u jednoj sekundi. Proveri.", "bei {0}, in {1}: fast drei Blitze in einer Sekunde. Bitte prüfen.");
            T("ppc_flash_ok", "no fast flashes in {0} video clips.", "nema brzih bljeskova u {0} video klipova.", "keine schnellen Blitze in {0} Videoclips.");
            T("ppc_fast_cuts", "from {0}, {1} clips in a row are shorter than a third of a second; such fast cuts flicker like a strobe.",
              "od {0}, {1} klipova zaredom je kraće od trećine sekunde; tako brzi rezovi trepere kao stroboskop.",
              "ab {0} sind {1} Clips hintereinander kürzer als eine Drittelsekunde; so schnelle Schnitte flackern wie ein Stroboskop.");
            T("ppc_loud_none", "there is no sound in the montage.", "u montaži nema zvuka.", "die Montage hat keinen Ton.");
            T("ppc_loud_failed", "the loudness could not be measured.", "jačina zvuka nije mogla da se izmeri.", "die Lautheit konnte nicht gemessen werden.");
            T("ppc_loud_silent", "the mix is silent.", "miks je nečujan.", "die Mischung ist stumm.");
            T("ppc_loud_high", "the mix is {0} LUFS, louder than YouTube's -14. YouTube will turn it down, and loud mixes lose punch; lower the music or the whole mix.",
              "miks je {0} LUFS, glasniji od YouTube-ovih -14. YouTube će ga utišati, a preglasan miks gubi udarnost; smanji muziku ili ceo miks.",
              "die Mischung hat {0} LUFS, lauter als YouTubes -14. YouTube regelt sie herunter, und laute Mischungen verlieren Druck; senken Sie die Musik oder die ganze Mischung.");
            T("ppc_loud_low", "the mix is {0} LUFS, quieter than YouTube's -14; it will sound quiet next to other videos. Raise the volume of the tracks.",
              "miks je {0} LUFS, tiši od YouTube-ovih -14; zvučaće tiho pored drugih videa. Pojačaj trake.",
              "die Mischung hat {0} LUFS, leiser als YouTubes -14; sie klingt neben anderen Videos leise. Heben Sie die Lautstärke der Spuren an.");
            T("ppc_loud_ok", "the mix is {0} LUFS, right for YouTube and most platforms.", "miks je {0} LUFS, taman za YouTube i većinu platformi.", "die Mischung hat {0} LUFS, passend für YouTube und die meisten Plattformen.");
            T("ppc_peak_high", "the loudest peak is {0} dB; over -1 dB can crackle after upload. Lower the loudest part a little.",
              "najjači vrh je {0} dB; preko -1 dB može da krcka posle postavljanja. Malo utišaj najglasniji deo.",
              "die lauteste Spitze liegt bei {0} dB; über -1 dB kann es nach dem Hochladen knacken. Senke die lauteste Stelle etwas.");
            T("ppc_lic_youtube", "{0} was downloaded from YouTube. Unless it is your own video or its owner allows it, publishing it can get your video blocked, muted or claimed.",
              "{0} je preuzet sa YouTube-a. Osim ako je to tvoj video ili ti je vlasnik dozvolio, objavljivanje može da dovede do blokiranja, utišavanja ili preuzimanja zarade od tvog videa.",
              "{0} wurde von YouTube heruntergeladen. Wenn es nicht Ihr eigenes Video ist oder der Inhaber es erlaubt, kann Ihr Video gesperrt, stummgeschaltet oder beansprucht werden.");
            T("ppc_lic_stock", "{0} clips come from free stock services (Pixabay, Pexels, Coverr): they may be used in videos, also commercially, without credit; do not sell them unchanged, and take care with recognisable people, brands and logos.",
              "{0} klipova je sa besplatnih servisa (Pixabay, Pexels, Coverr): smeju u video, i komercijalno, bez navođenja autora; ne prodaj ih neizmenjene i pazi na prepoznatljive ljude, marke i logoe.",
              "{0} Clips stammen von kostenlosen Diensten (Pixabay, Pexels, Coverr): Sie dürfen in Videos verwendet werden, auch kommerziell, ohne Nennung; verkaufen Sie sie nicht unverändert und achten Sie auf erkennbare Personen, Marken und Logos.");
            T("ppc_lic_ai", "{0} pictures were made by an AI service; read that service's terms before commercial use.",
              "{0} slika je napravio AI servis; pre komercijalne upotrebe pročitaj uslove tog servisa.",
              "{0} Bilder hat ein KI-Dienst erstellt; lesen Sie vor kommerzieller Nutzung die Bedingungen des Dienstes.");
            T("ppc_lic_adobe", "{0} sounds are from Adobe's free sound library: you may use them in your productions, but not share the sound files themselves.",
              "{0} zvukova je iz Adobe-ove besplatne biblioteke: smeš da ih koristiš u svojim radovima, ali ne i da deliš same zvučne fajlove.",
              "{0} Klänge stammen aus Adobes kostenloser Geräuschbibliothek: Sie dürfen sie in Ihren Produktionen verwenden, aber die Dateien selbst nicht weitergeben.");
            T("ppc_lic_bundled", "{0} files came with Ultra Video Editor; their licences are in Help → Third-party licences.",
              "{0} fajlova je došlo uz Ultra Video Editor; njihove licence su u Pomoć → Licence korišćenih programa.",
              "{0} Dateien wurden mit Ultra Video Editor geliefert; ihre Lizenzen stehen unter Hilfe → Lizenzen von Drittanbietern.");
            T("ppc_lic_own", "{0} files are your own (or from a source the editor does not know); make sure you have the rights to them.",
              "{0} fajlova je tvojih (ili iz izvora koji program ne prepoznaje); proveri da imaš prava na njih.",
              "{0} Dateien sind Ihre eigenen (oder aus einer Quelle, die das Programm nicht kennt); stellen Sie sicher, dass Sie die Rechte daran haben.");

            // ── Video that remembers its project ──
            T("piv_mnu", "Open project from a video...", "Otvori projekat iz videa...", "Projekt aus einem Video öffnen...");
            T("piv_filter", "Videos made with Ultra Video Editor", "Video snimci napravljeni u Ultra Video Editoru", "Mit Ultra Video Editor erstellte Videos");
            T("piv_embedded", "The project is saved inside the video too: File → Open project from a video brings the timeline back.",
              "Projekat je sačuvan i u samom videu: Fajl → Otvori projekat iz videa vraća montažu.",
              "Das Projekt steckt auch im Video selbst: Datei → Projekt aus einem Video öffnen holt die Timeline zurück.");
            T("piv_none", "{0} does not carry a project. Only MP4 and MOV videos exported from Ultra Video Editor 3.0 or later do.",
              "{0} ne nosi projekat. Projekat nose samo MP4 i MOV snimci izvezeni iz Ultra Video Editora 3.0 ili novijeg.",
              "{0} enthält kein Projekt. Nur MP4- und MOV-Videos, die mit Ultra Video Editor 3.0 oder neuer exportiert wurden, enthalten eines.");
            T("piv_opened", "Opened the project of {0}, exported {1}: {2} clips.", "Otvoren projekat videa {0}, izvezenog {1}: klipova {2}.", "Projekt von {0} geöffnet, exportiert am {1}: {2} Clips.");
            T("piv_original_exists", "The original project file still exists: {0}.", "Originalni fajl projekta još postoji: {0}.", "Die ursprüngliche Projektdatei gibt es noch: {0}.");
            T("piv_save_hint", "It is not saved yet: Ctrl+S saves it as a project.", "Još nije sačuvan: Ctrl+S ga čuva kao projekat.", "Es ist noch nicht gespeichert: Strg+S speichert es als Projekt.");
            T("set_chk_embed_project", "Save the project inside exported MP4 and MOV videos (they can be opened again as a timeline; the project lists your file paths)",
              "Čuvaj projekat u izvezenim MP4 i MOV snimcima (mogu ponovo da se otvore kao montaža; projekat sadrži putanje tvojih fajlova)",
              "Projekt in exportierten MP4- und MOV-Videos speichern (sie lassen sich wieder als Timeline öffnen; das Projekt enthält Ihre Dateipfade)");

            // ── Feel the montage ──
            T("hap_mnu_toggle", "Feel the montage (game controller) on or off", "Osećaj montaže (džojstik) uključi ili isključi", "Montage fühlen (Gamecontroller) ein oder aus");
            T("hap_mnu_settings", "Feel the montage settings...", "Podešavanja osećaja montaže...", "Einstellungen für Montage fühlen...");
            T("hap_title", "Feel the montage", "Osećaj montaže", "Montage fühlen");
            T("hap_intro", "Hold an Xbox-compatible game controller: while the montage plays or you move through it, a cut is a sharp tap, a beat a soft pulse (the first beat of a bar a stronger one), a marker a double tap, and the loudness a steady rumble.",
              "Uzmi džojstik kompatibilan sa Xbox-om: dok montaža svira ili se krećeš kroz nju, rez je oštar udarac, takt blag puls (prvi takt u taktu jači), marker dupli udarac, a jačina zvuka ravnomerna vibracija.",
              "Nehmen Sie einen Xbox-kompatiblen Gamecontroller: Während die Montage läuft oder Sie sich durch sie bewegen, ist ein Schnitt ein scharfer Stoß, ein Beat ein sanfter Puls (der erste Schlag eines Takts ein stärkerer), eine Markierung ein Doppelstoß und die Lautheit ein gleichmäßiges Brummen.");
            T("hap_chk_on", "Feel the montage is _on", "Osećaj montaže je _uključen", "Montage fühlen ist _an");
            T("hap_chk_cuts", "_Cuts between clips", "_Rezovi između klipova", "_Schnitte zwischen Clips");
            T("hap_chk_beats", "_Beats of the music", "_Taktovi muzike", "_Beats der Musik");
            T("hap_chk_markers", "_Markers", "_Markeri", "_Markierungen");
            T("hap_chk_loud", "_Loudness of the mix", "_Jačina zvuka miksa", "_Lautheit der Mischung");
            T("hap_lbl_strength", "_Strength (percent)", "_Jačina vibracije (posto)", "_Stärke (Prozent)");
            T("hap_btn_test", "_Test", "_Proba", "_Testen");
            T("hap_btn_ok", "OK", "U redu", "OK");
            T("hap_found", "A game controller is connected.", "Džojstik je povezan.", "Ein Gamecontroller ist verbunden.");
            T("hap_no_controller", "No game controller found. Connect an Xbox-compatible controller (PlayStation controllers through Steam or DS4Windows).",
              "Nije pronađen džojstik. Poveži džojstik kompatibilan sa Xbox-om (PlayStation džojstike preko Steam-a ili DS4Windows-a).",
              "Kein Gamecontroller gefunden. Schließen Sie einen Xbox-kompatiblen Controller an (PlayStation-Controller über Steam oder DS4Windows).");
            T("hap_testing", "Feel: a cut, a beat, a first beat, a marker.", "Osetićeš: rez, takt, prvi takt, marker.", "Sie fühlen: einen Schnitt, einen Beat, einen ersten Schlag, eine Markierung.");
            T("hap_on", "Feel the montage is on.", "Osećaj montaže je uključen.", "Montage fühlen ist an.");
            T("hap_off", "Feel the montage is off.", "Osećaj montaže je isključen.", "Montage fühlen ist aus.");

            // ── Montage by lyric line ──
            T("lyr_mnu", "Montage by lyric line...", "Montaža po stihovima...", "Montage nach Liedzeilen...");
            T("lyr_title", "Montage by lyric line", "Montaža po stihovima", "Montage nach Liedzeilen");
            T("lyr_intro", "Every line of the song gets its own shot, on a track of its own above the picture, from the start of the line to the start of the next one. Enter chooses a shot, A lets the AI choose one by the meaning of the words, Delete removes the line's shot, P plays from the line. The AI chooses better when the clips are described (AI → Describe all my clips). Ctrl+Z after closing undoes everything done here.",
              "Svaki stih pesme dobija svoj kadar, na posebnoj traci iznad slike, od početka stiha do početka sledećeg. Enter bira kadar, A pušta AI da ga izabere po smislu reči, Delete uklanja kadar stiha, P pušta od stiha. AI bolje bira kad su klipovi opisani (Veštačka inteligencija → Opiši sve moje klipove). Ctrl+Z posle zatvaranja poništava sve urađeno ovde.",
              "Jede Liedzeile bekommt ihre eigene Einstellung, auf einer eigenen Spur über dem Bild, vom Beginn der Zeile bis zum Beginn der nächsten. Enter wählt eine Einstellung, A lässt die KI nach der Bedeutung der Worte wählen, Entf entfernt die Einstellung der Zeile, P spielt ab der Zeile. Die KI wählt besser, wenn die Clips beschrieben sind (Künstliche Intelligenz → Alle meine Clips beschreiben). Strg+Z nach dem Schließen macht alles hier Getane rückgängig.");
            T("lyr_list", "_Lines of the song", "_Stihovi pesme", "_Zeilen des Liedes");
            T("lyr_line", "{0}. {1} — {2} — {3}", "{0}. {1} — {2} — {3}", "{0}. {1} — {2} — {3}");
            T("lyr_seen_own", "shot: {0}", "kadar: {0}", "Einstellung: {0}");
            T("lyr_seen_under", "no own shot, under it: {0}", "bez svog kadra, ispod: {0}", "keine eigene Einstellung, darunter: {0}");
            T("lyr_seen_nothing", "no own shot, nothing under it", "bez svog kadra, ispod nema ničega", "keine eigene Einstellung, darunter nichts");
            T("lyr_summary", "{0} lines, {1} without their own shot; {2} clips to choose from.", "Stihova: {0}, bez svog kadra: {1}; klipova za izbor: {2}.", "{0} Zeilen, {1} ohne eigene Einstellung; {2} Clips zur Auswahl.");
            T("lyr_btn_choose", "_Choose a shot...", "_Izaberi kadar...", "Einstellung _wählen...");
            T("lyr_btn_ai_one", "AI for this _line", "AI za ovaj _stih", "KI für diese _Zeile");
            T("lyr_btn_ai_all", "AI for every line _without a shot", "AI za svaki stih _bez kadra", "KI für jede Zeile _ohne Einstellung");
            T("lyr_btn_remove", "_Remove the shot", "_Ukloni kadar", "Einstellung _entfernen");
            T("lyr_btn_play", "_Play from the line", "_Pusti od stiha", "Ab der Zeile _abspielen");
            T("lyr_btn_use", "_Use this shot", "_Koristi ovaj kadar", "Diese Einstellung _verwenden");
            T("lyr_pick_title", "Shot for line {0}: {1}", "Kadar za stih {0}: {1}", "Einstellung für Zeile {0}: {1}");
            T("lyr_pick_list", "_Clips", "_Klipovi", "_Clips");
            T("lyr_track_name", "Lyric shots", "Kadrovi stihova", "Einstellungen der Zeilen");
            T("lyr_placed", "Line {0} ({1}): {2}.", "Stih {0} ({1}): {2}.", "Zeile {0} ({1}): {2}.");
            T("lyr_removed", "Line {0} has no shot of its own now.", "Stih {0} više nema svoj kadar.", "Zeile {0} hat jetzt keine eigene Einstellung mehr.");
            T("lyr_no_own_shot", "This line has no shot of its own.", "Ovaj stih nema svoj kadar.", "Diese Zeile hat keine eigene Einstellung.");
            T("lyr_no_lyrics", "There are no lyrics yet. Sync the lyrics with the song first (Artificial intelligence → Sync lyrics) and add them as subtitles.",
              "Još nema teksta pesme. Prvo sinhronizuj tekst sa pesmom (Veštačka inteligencija → Sinhronizuj tekst) i dodaj ga kao titlove.",
              "Es gibt noch keinen Liedtext. Synchronisieren Sie zuerst den Text mit dem Lied (Künstliche Intelligenz → Text synchronisieren) und fügen Sie ihn als Untertitel hinzu.");
            T("lyr_no_clips", "There are no picture clips on the timeline to choose shots from.", "Na tajmlajnu nema klipova slike iz kojih se biraju kadrovi.", "Auf der Timeline gibt es keine Bildclips, aus denen Einstellungen gewählt werden können.");
            T("lyr_line_not_found", "I did not find the line \"{0}\" in the lyrics.", "Nisam našao stih \"{0}\" u tekstu pesme.", "Die Zeile \"{0}\" wurde im Liedtext nicht gefunden.");
            T("lyr_shot_not_found", "I did not find a clip for \"{0}\". Say a clip number, its name, or words from its description.",
              "Nisam našao klip za \"{0}\". Reci broj klipa, njegovo ime ili reči iz njegovog opisa.",
              "Für \"{0}\" wurde kein Clip gefunden. Sagen Sie eine Clipnummer, seinen Namen oder Wörter aus seiner Beschreibung.");
            T("lyr_all_have_shots", "Every line already has its own shot.", "Svaki stih već ima svoj kadar.", "Jede Zeile hat schon ihre eigene Einstellung.");
            T("lyr_ai_start", "The AI is choosing shots for {0} lines...", "AI bira kadrove za stihova: {0}...", "Die KI wählt Einstellungen für {0} Zeilen...");
            T("lyr_ai_progress", "Lines {0} to {1} of {2}...", "Stihovi od {0} do {1}, od ukupno {2}...", "Zeilen {0} bis {1} von {2}...");
            T("lyr_ai_done", "The AI chose shots for {0} of {1} lines. Ctrl+Z undoes it.", "AI je izabrao kadrove za {0} od {1} stihova. Ctrl+Z to poništava.", "Die KI hat für {0} von {1} Zeilen Einstellungen gewählt. Strg+Z macht es rückgängig.");
            T("lyr_ai_nothing", "The AI did not give a usable answer. Try again, or choose the shots yourself.", "AI nije dao upotrebljiv odgovor. Probaj ponovo ili izaberi kadrove sam.", "Die KI hat keine brauchbare Antwort gegeben. Versuchen Sie es erneut oder wählen Sie selbst.");
            T("lyr_ai_failed", "The AI could not choose: {0}", "AI nije mogao da izabere: {0}", "Die KI konnte nicht wählen: {0}");
            T("lyr_ai_not_running", "the local AI (Ollama) is not running", "lokalni AI (Ollama) nije pokrenut", "die lokale KI (Ollama) läuft nicht");

            // ── Shared projects ──
            T("collab_who_line", "{0} on {1} (since {2})", "{0} na računaru {1} (od {2})", "{0} auf {1} (seit {2})");
            T("collab_shared", "{0} is now a shared project. Keep it with its media in a folder the others reach (OneDrive, Dropbox, Google Drive, a network share). Everyone who opens it sees who else has it open, and every save goes into the version history.",
              "{0} je sada zajednički projekat. Drži ga zajedno sa medijima u fascikli do koje drugi dolaze (OneDrive, Dropbox, Google Drive, mreža). Svako ko ga otvori čuje ko ga još ima otvorenog, a svako čuvanje ide u istoriju verzija.",
              "{0} ist jetzt ein gemeinsames Projekt. Bewahren Sie es mit seinen Medien in einem Ordner auf, den die anderen erreichen (OneDrive, Dropbox, Google Drive, Netzwerkfreigabe). Wer es öffnet, erfährt, wer es sonst noch geöffnet hat, und jedes Speichern landet im Versionsverlauf.");
            T("collab_unshared", "The project is no longer shared. Its history stays in the folder next to it.", "Projekat više nije zajednički. Njegova istorija ostaje u fascikli pored njega.", "Das Projekt ist nicht mehr gemeinsam. Sein Verlauf bleibt im Ordner daneben.");
            T("collab_not_shared", "This project is not shared. File → Shared project → Share this project.", "Ovaj projekat nije zajednički. Fajl → Zajednički projekat → Deli ovaj projekat.", "Dieses Projekt ist nicht gemeinsam. Datei → Gemeinsames Projekt → Dieses Projekt teilen.");
            T("collab_nobody", "Nobody else has the project open.", "Niko drugi nema projekat otvoren.", "Niemand sonst hat das Projekt geöffnet.");
            T("collab_only_you", "Only you have the project open.", "Samo ti imaš projekat otvoren.", "Nur Sie haben das Projekt geöffnet.");
            T("collab_you_readonly", "You opened the project read-only; someone else is working on it.", "Otvorio si projekat samo za čitanje; neko drugi radi na njemu.", "Sie haben das Projekt schreibgeschützt geöffnet; jemand anderes arbeitet daran.");
            T("collab_other_has", "Open now by {0}.", "Sada ga ima otvorenog {0}.", "Gerade geöffnet von {0}.");
            T("collab_last_saved", "Last saved by {0} at {1}: {2}.", "Poslednji put sačuvao {0} u {1}: {2}.", "Zuletzt gespeichert von {0} um {1}: {2}.");
            T("collab_open_busy", "This project is open right now: {0}.\n\nYes: open it anyway (whoever saves later keeps their version; the other one stays in the history).\nNo: open it read-only.\nCancel: do not open it.",
              "Ovaj projekat je upravo otvoren: {0}.\n\nDa: ipak ga otvori (ko kasnije sačuva, njegova verzija ostaje; druga ostaje u istoriji).\nNe: otvori ga samo za čitanje.\nOtkaži: ne otvaraj ga.",
              "Dieses Projekt ist gerade geöffnet: {0}.\n\nJa: trotzdem öffnen (wer später speichert, behält seine Version; die andere bleibt im Verlauf).\nNein: schreibgeschützt öffnen.\nAbbrechen: nicht öffnen.");
            T("collab_opened_readonly", "Opened read-only. To keep your changes, use Save as.", "Otvoreno samo za čitanje. Da sačuvaš izmene, koristi Sačuvaj kao.", "Schreibgeschützt geöffnet. Um Änderungen zu behalten, nutzen Sie Speichern unter.");
            T("collab_opened_shared", "Shared project.", "Zajednički projekat.", "Gemeinsames Projekt.");
            T("collab_readonly_save", "The project is open read-only because someone else is working on it. Use Save as (F12) to keep your version.",
              "Projekat je otvoren samo za čitanje jer neko drugi radi na njemu. Koristi Sačuvaj kao (F12) da zadržiš svoju verziju.",
              "Das Projekt ist schreibgeschützt geöffnet, weil jemand anderes daran arbeitet. Nutzen Sie Speichern unter (F12), um Ihre Version zu behalten.");
            T("collab_someone", "someone", "neko", "jemand");
            T("collab_save_conflict", "{0} saved a newer version of this project after you opened it. Save yours over it? Their version stays in the version history.",
              "{0} je sačuvao noviju verziju ovog projekta pošto si ga ti otvorio. Da li da sačuvam tvoju preko nje? Njegova verzija ostaje u istoriji verzija.",
              "{0} hat eine neuere Version dieses Projekts gespeichert, nachdem Sie es geöffnet haben. Ihre darüber speichern? Die andere Version bleibt im Versionsverlauf.");
            T("collab_new_version", "{0} saved a new version at {1}: {2}. File → Shared project → Load the latest saved version.",
              "{0} je sačuvao novu verziju u {1}: {2}. Fajl → Zajednički projekat → Učitaj poslednju sačuvanu verziju.",
              "{0} hat um {1} eine neue Version gespeichert: {2}. Datei → Gemeinsames Projekt → Neueste gespeicherte Version laden.");
            T("collab_new_version_unknown", "Someone saved a new version of the project. File → Shared project → Load the latest saved version.",
              "Neko je sačuvao novu verziju projekta. Fajl → Zajednički projekat → Učitaj poslednju sačuvanu verziju.",
              "Jemand hat eine neue Version des Projekts gespeichert. Datei → Gemeinsames Projekt → Neueste gespeicherte Version laden.");
            T("collab_restored", "Version of {0} from {1} is loaded. It is not saved yet: Ctrl+S makes it the current version.",
              "Učitana je verzija koju je sačuvao {0}, {1}. Još nije sačuvana: Ctrl+S je pravi trenutnom verzijom.",
              "Die Version von {0} vom {1} ist geladen. Sie ist noch nicht gespeichert: Strg+S macht sie zur aktuellen Version.");
            T("collab_hist_title", "Version history", "Istorija verzija", "Versionsverlauf");
            T("collab_hist_intro", "Every save of this shared project, newest first. Enter opens the chosen version in the editor; it becomes the current version only when you save.",
              "Svako čuvanje ovog zajedničkog projekta, najnovije prvo. Enter otvara izabranu verziju u editoru; trenutna verzija postaje tek kad sačuvaš.",
              "Jedes Speichern dieses gemeinsamen Projekts, neueste zuerst. Enter öffnet die gewählte Version im Editor; zur aktuellen Version wird sie erst beim Speichern.");
            T("collab_hist_open", "_Open this version", "_Otvori ovu verziju", "Diese Version ö_ffnen");
            T("collab_hist_list", "_Versions", "_Verzije", "_Versionen");
            T("collab_hist_line", "{0} — {1} ({2}): {3}", "{0} — {1} ({2}): {3}", "{0} — {1} ({2}): {3}");
            T("collab_hist_count", "{0} versions.", "Verzija: {0}.", "{0} Versionen.");
            T("collab_sum_first", "first shared version, {0} clips", "prva zajednička verzija, klipova {0}", "erste gemeinsame Version, {0} Clips");
            T("collab_sum_added", "added {0} ({1})", "dodato {0} ({1})", "{0} hinzugefügt ({1})");
            T("collab_sum_removed", "removed {0} ({1})", "uklonjeno {0} ({1})", "{0} entfernt ({1})");
            T("collab_sum_changed", "changed {0} clips", "izmenjeno klipova: {0}", "{0} Clips geändert");
            T("collab_sum_subs", "subtitles {0} → {1}", "titlovi {0} → {1}", "Untertitel {0} → {1}");
            T("collab_sum_subs_edited", "subtitles edited", "titlovi izmenjeni", "Untertitel bearbeitet");
            T("collab_sum_markers", "markers {0} → {1}", "markeri {0} → {1}", "Markierungen {0} → {1}");
            T("collab_sum_mixer", "track mixer changed", "mikser traka izmenjen", "Spurmischer geändert");
            T("collab_sum_none", "no changes", "bez izmena", "keine Änderungen");
        }
    }
}
