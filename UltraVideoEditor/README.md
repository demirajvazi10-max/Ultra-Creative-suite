# Ultra Video Editor

> **Creative tools that start with the keyboard, not the mouse.**
>
> A video editor for Windows, built keyboard- and screen-reader-first, with built-in AI audio description and an AI music video creator. Fully usable with JAWS and NVDA, and equally usable for sighted and low-vision users.

Part of [Ultra Creative Suite](../README.md). Made by Demir Ajvazi and used daily with JAWS for Windows.

---

## What is this?

Ultra Video Editor is a WPF desktop application (.NET 8) with two sides:

- **A timeline video editor.** You can add video, images and audio, cut, arrange, add effects, transitions, keyframe animations and subtitles, and export, all from the keyboard with full screen reader feedback.
- **An AI music video creator.** It takes an audio file and song lyrics and produces a finished music video. A local LLM (Ollama/Qwen) analyzes the lyrics, matching stock footage is downloaded from Pixabay, cuts are synced to the music, and FFmpeg renders the result with color grading, transitions and ambient sound.

---

## Download and Install

Download the latest installer (`UltraVideoEditorSetup-vX.Y.Z.exe`) from the [Releases page](https://github.com/demirajvazi10-max/Ultra-Creative-suite/releases) and run it. Windows will ask for administrator permission; this is expected.

The installer:

- Lets you choose the language at the start (English, German or Serbian). This also becomes the app's default language.
- Automatically downloads and sets up **FFmpeg** (video processing), **VLC** (preview) and **Ollama** with AI models chosen for your hardware (GPU and RAM are detected automatically).
- Optionally installs AI transcription and subtitles (**Faster-Whisper-XXL**, about 1.3 GB). This is left as a checkbox because of its size.
- Starts the app when it finishes.

The ambient sound/SFX library is **not** included in the installer. If you want it, unpack it into the `Assets\` folder next to the `.exe`.

The app checks for new versions itself (**Help → Updates**) and can download and start the new installer for you.

---

## Features

### Editing
- **Unlimited tracks (2.0):** up to 60 video and 60 audio tracks, each with its own name, lockable, and layer tracks can be switched off; a Track column in the clip list
- **Video layers (2.0):** layer tracks drawn over the main picture: picture-in-picture, position and size, opacity, green/blue screen, the layer's own sound
- **Colour LUTs (2.0)** (.cube) per clip
- **Ripple delete, detached sound and J/L cuts (2.0)**, and **F4 "Where am I"**, which speaks what is under the playhead on every track
- **Exchange (2.0):** export the timeline to DaVinci Resolve / Premiere (OpenTimelineIO), as Final Cut 7 XML (all tracks) or as an EDL, and **import** timelines in all three formats; preview copies (proxies) for 4K
- **Live playback of the whole timeline (2.0):** Ctrl+Shift+Space plays everything — main track with its transitions, layers, colour, titles, subtitles and the full sound mix — in real time, without rendering first, up to 1920 × 1080, forwards and backwards (J) at 1, 2 or 4 times the speed
- **Whole-video preview (2.0):** Ctrl+Alt+Space renders the whole timeline small and fast — picture, layers, titles, colour and sound — and plays it
- **Clip effects (2.0):** colour correction (brightness, contrast, saturation, temperature, tint, mid-tones, shadows, highlights, vignette, sharpness), stabilisation, smooth slow motion (optical flow), and per-clip sound (three-band EQ, noise reduction, clearer voice, compressor, fades)
- **Titles (2.0):** animated text on any picture clip — lower thirds, headings, corners — with fade, slide or zoom
- **Slip, roll and slide edits (2.0)** from the keyboard
- **Track mixer (2.0):** volume, mute, solo, EQ, compressor, pan, low cut, noise reduction, de-esser, room echo and limiter per track, and **mixer automation** (the track's volume over time)
- **Follow an object (2.0):** describe something in words and the picture AI finds it (or pick a part of the picture); it is followed through the clip and can be blurred, pixelated, covered or put in a spotlight, a layer's mask can follow it, and a layer can be attached to it
- **Masks of any shape (2.0):** oval, rectangle, rounded rectangle, diamond, triangle, star, heart or your own points; placed and sized inside the layer, inside out, moving, or following an object
- **Colour (2.0):** curves for all colours and for red, green and blue; a colour picked from the picture; **spoken colour analysis instead of scopes** (Ctrl+Alt+C) and **shot matching** (one clip's colour matched to another), and **power windows** (correct only an oval, a rectangle or a graduated part of the picture)
- **Multicam (2.0):** 2 to 9 cameras lined up automatically by their sound; cut live with the keys 1 to 9
- **Speed ramps, keyframe curves and compound clips (2.0):** speed changing smoothly inside a clip, ease in / ease out / hold between keyframes, and several clips turned into one (and back)
- **Blend modes and masks (2.0)** for layers; **colour balance** per tonal range and **one-colour** changes (qualifier)
- Cut, copy, paste, move clips left/right/up/down, set clip duration and volume
- Markers, including "cut at all markers"
- Video and audio effects, transitions between clips, keyframe animations (zoom, rotation, position)
- Text overlays and synchronized subtitles
- Project templates, batch export, and export for Shorts/TikTok/Instagram (9:16 and square)
- Export to MP4 (H.264, H.265 or H.265 10-bit), MOV (ProRes 422 HQ, DNxHR HQ, DNxHR HQX 10-bit), MKV (lossless FFV1), WebM or AVI, quality up to near-lossless, at the frame rate of the source (or 24–60 fps by choice)
- GPU-accelerated encoding (NVIDIA NVENC) with automatic fallback to `libx264`

### Accessibility
- Three display modes: **Sighted**, **Accessibility (screen reader)** and **Low Vision**
- Dark, light and high-contrast themes, plus adjustable text and control size
- Every action is available from the keyboard; every menu command is read with its shortcut ("Open Ctrl+O")
- Status changes, progress and errors are announced to JAWS/NVDA through live regions, so you never need to open the log window to know what happened
- AI-generated audio descriptions of clips and an exportable accessibility report

### Import from YouTube (Timeline → Import from YouTube)
- Video (MP4, choice of quality) or audio (MP3, choice of bitrate)
- **Playlist links are never downloaded in full by accident.** When a link is part of a playlist you choose:
  - **Just this video**: the default when the link points to a specific video. Only that video is downloaded.
  - **Entire playlist**: private or deleted videos are skipped, and the rest is still downloaded.
  - **Choose specific tracks**: use the arrow keys to move and Space to select. Each selection is announced ("3 of 15 tracks selected"), and **Select all** / **Clear selection** buttons are available.
- Downloaded files can be added straight to the timeline
- Progress is announced at 25/50/75% and per track ("Track 2 of 5"); **Cancel** really stops the download
- Uses [yt-dlp](https://github.com/yt-dlp/yt-dlp). If it is missing, the app offers to download it, and keeps its own copy up to date weekly. If YouTube requires the Deno JavaScript helper, the app offers to download it and retries.

### AI tools
- AI music video creator (Video Engine, AUTO), with word-level lyric sync, karaoke subtitles and an accessible scene review
- AI video review, clip descriptions (vision AI), smart scene detection, AI highlight engine
- Voice generation, audio transcription, lyric sync
- Timeline AI assistant and color grading engine

### Languages
- English, German and Serbian. Change the language anytime from **View → Language**.
- Since 1.4.6 every dialog follows the chosen language: the texts written in the window layouts (labels, buttons, tooltips, window titles and the names screen readers announce) are translated when a window opens and again when you switch the language. The editor's status and log messages are translated too. Choices inside drop-down lists stay in English for now, because the program reads them as settings. The example commands in the Timeline AI Assistant also stay in English, because that is the language the assistant understands.

---

## What's New in 3.0

- **Settings (Tools → Settings, Ctrl+,):** language, theme, the folder for projects, how often the project is saved automatically, the spoken position, the update check at start, small preview copies of 4K clips, the AI models (lists what Ollama has installed) and the keys for Gemini, Google Text-to-Speech, Pixabay, Pexels and Coverr, in one window. Settings are kept per Windows user in `%LOCALAPPDATA%\UltraVideoEditor\settings.json`, so they survive updates; the interface language is now remembered (it always started in English), and the theme is no longer written next to the program (which failed in Program Files).
- **Project files are `.ultra`.** New projects are saved as `.ultra`; older `.iskra` projects open as before and keep their type when saved. Templates are `.ultrat`, provider files `.ultraprovider` (the older ones still load), the highlight exports go to `Videos\Ultra Exports`.
- **Names follow the language.** Names the program gives clips (intro and outro text, titles, ambient sounds, parts of a cut clip…) are shown and spoken in the interface language, also in older projects. A few window texts that were still in English or Serbian are translated.
- **F1 in any window** opens the manual at the part about that window (in the main window F1 still lists the shortcuts).
- **Graphic timeline:** colours follow the theme (dark, light, high contrast); Ctrl+click adds a clip to the selection and Shift+click selects a range (the same selection as in the clip list); right click opens the clip menu; volume points are drawn as a line on the clip.
- **Sound of clips with a changed speed** is heard in the export and in the montage mix, at that speed with the pitch kept (before, such clips were silent). Clips with a speed ramp stay silent.
- **Stabilisation while playing:** live playback shows stabilised clips steadied. The first time, a steadied preview copy is made in the background (one-pass deshake until it is ready); the export still uses the full two-pass stabilisation of the original.
- **4K timelines play smoothly:** 4K clips get a small preview copy on their own the first time the timeline is played (can be switched off in Settings); decoding uses the graphics card where possible.
- **Node grading (Ctrl+Alt+Shift+C, or Nodes in Clip effects):** after the clip's own colour correction, more corrections one after the other — each a full correction with its own window, curves and one-colour change, with a name, switched on or off to compare, mixed in partly, moved up or down, copied. Read and changed as a list.
- **Colour windows that follow an object:** in Clip effects, an oval or rectangular window can follow the object tracked in the clip (Ctrl+Alt+O), so a face stays brightened while it moves.
- **Person mask:** a layer mask that follows a person's outline, frame by frame. A small cut-out model (U²-Net human segmentation, about 170 MB) is downloaded once and runs on this computer with ONNX Runtime; masks are kept, so a clip is worked on only once.
- **Better green and blue screen:** keying by colour (not brightness), so shadows on the screen disappear cleanly; any key colour (typed or taken from the picture); soft edge; green or blue spill removed from edges and hair.
- **Keyframe curves:** "Custom curve" in the keyframe list (or Ctrl+Alt+Shift+K) opens a curve editor: two handles with time and amount, ready-made curves (smooth, speeds up, overshoots, pulls back first…) and a spoken description of the movement. The curve is drawn too.
- **Editing inside a compound clip:** Ctrl+Alt+Enter on a compound clip opens it; you edit its clips with every tool, and Ctrl+Alt+Enter again makes it again and puts it back in place (Timeline → *Leave compound clip without changes* goes back without changes). Compound clips inside compound clips open one level at a time. While a compound clip is open, the project is not saved.
- **HDR export:** File → Export options offers HDR10 (PQ) and HLG: H.265 10-bit in BT.2020 with the HDR signalling, made from the finished picture (SDR white at 203 nits).
- **YouTube import:** chosen tracks of a playlist are always downloaded by their own plain link, and the exact yt-dlp command goes to the daily log, so a wrong download can be traced.
- **Transition library (Edit → Transition library, Ctrl+Alt+Shift+L, or the button in the Transitions tab):** every transition FFmpeg offers, in seven categories (fades, wipes, slides, cover and reveal, shapes, blurs, zooms), each with a spoken description of what it does. Transitions the installed FFmpeg does not know are hidden. Favourites (F), duration in seconds, and apply to one cut, to the selected clips or to all cuts.
- **Title templates:** nine ready-made titles (lower third with name and role, chapter title, scrolling end credits, quote, countdown, social-media caption, subscribe reminder, opening title, place and time) in four styles (clean, bold, cinematic, playful). A template fills in position, animation, size, colour and timing; every field stays editable.
- **Track mixer: parametric EQ** with any number of bands (low and high shelf, peak, low and high cut, notch; frequency, gain, Q) and presets (voice clarity, warm, remove rumble, telephone, podcast). Older projects keep their three-band EQ and sound the same.
- **Automation of pan, echo, compressor and EQ** per track, like the volume points: Ctrl+Alt+Shift+P (pan), R (echo), T (compressor on or off), Q (EQ band gain) set a point at the playhead, and Ctrl+Alt+Shift+A opens the automation window with every point of the track. Heard in the montage mix and in the export.
- **Final Cut Pro X exchange:** File → Export timeline as FCPXML (1.10, with lanes, in-points and volume), and Import timeline now reads `.fcpxml` and `.fcpxmld`. AAF export is not available yet; the menu item says so and suggests FCPXML, XML or OTIO.
- **Clean-up:** unused code (FoundryIQ client, an old real-time effects class) removed.
- **File → Export submenu:** every export is now in one place: the video (Ctrl+E), the selected clip, between markers, several formats at once, export options, the check before publishing, and the timeline for other editors (OTIO, EDL, XML, FCPXML, AAF). Import timeline reads FCPXML too.
- **Voice commands (F9, or Tools → Voice command):** press F9, say a command, and the editor does it and says what it did. Listening stops on its own after a short pause (or press F9 again). Speech is recognised on this computer with Whisper, in Serbian, English or German (the interface language). Commands: play, pause, play everything, play from the chorus / from the second verse / from 1 minute 20, go to clip 3, next and previous clip, start, end, where am I, describe, cut, delete, add a marker, louder, quieter (the selected clip, 10 % a step), move this clip to the chorus, undo, redo, save, check, export, help. Places like "the chorus" or "the second verse" are found by the clips' names and titles. What the rules do not understand goes to the local AI model (Ollama), if it runs, which may only answer with one of these commands.
- **Check before publishing (File → Export → Check before publishing, Ctrl+Alt+Shift+F, or say "check"):** a list of findings, problems first, each with its place on the timeline (Enter goes there): subtitles too fast to read (over 20 characters a second), too short, lines over 42 characters, overlapping subtitles; titles whose colour is too close to the picture behind them (contrast measured on the frame, WCAG); fast flashes that can trigger seizures in people with photosensitive epilepsy (more than three a second, measured on each clip, WCAG 2.3.1) and strobe-like runs of very short clips; the loudness of the whole mix (EBU R128) against YouTube's −14 LUFS, and peaks over −1 dB; and where clips and sounds come from (YouTube downloads, free stock services, AI pictures, Adobe's sound library, your own files) with what each licence asks. Nothing is changed; the report can be copied.
- **A video that remembers how it was made:** every MP4 or MOV exported from the timeline also carries the whole project (timeline, subtitles, markers, transitions, mixer), in a private box of the file that players, YouTube and other programs skip. File → Open project from a video (or simply open the video with Open, Ctrl+O) brings the timeline back, even when the project file is gone or the video came from someone else; clips are looked for next to the video first. It can be switched off in Settings (the project lists your file paths).
- **Feel the montage (Tools, Ctrl+Alt+Shift+U):** with an Xbox-compatible game controller in hand, the montage is felt while it plays and while you move through it with the keyboard: a cut is a sharp tap, a beat of the music a soft pulse (the first beat of a bar a stronger one), a marker a double tap, and, if you want, the loudness of the mix a steady rumble. Jumping somewhere taps once when you land on a cut or a marker. Beats and loudness come from the montage mix and are worked out again when the timeline changes. Tools → Feel the montage settings chooses the layers and the strength and has a Test button. Uses XInput, which is part of Windows; PlayStation controllers work through Steam or DS4Windows.
- **Montage by lyric line (Artificial intelligence → Montage by lyric line, Ctrl+Alt+Shift+Y):** the song's lines (the synced lyrics or the subtitles) become the places of the montage. Each line gets its own shot, chosen from the clips on the timeline by hand (Enter), by the local AI from the meaning of the words and the clips' descriptions (A for one line, or every line without a shot at once), or by voice: "na stih idem kroz grad stavi kadar ulice" / "on the line walking through the city put the street shot", and "make the montage by lyric lines". Shots go on their own track above the picture, silent, from the start of their line to the start of the next, so nothing under them changes; Delete removes one, P plays from the line, Ctrl+Z undoes everything done in the window.
- **Shared projects (File → Shared project):** a project in a folder several people reach (OneDrive, Dropbox, Google Drive, a network share) can be marked shared. Then opening it says who else has it open (and offers read-only), every save goes to a version history (`name_history`, the last 50) with who saved it, when and what changed (clips added, removed and changed, subtitles, markers, mixer), any version can be opened again, and the editor says when someone else saved a newer version (Load the latest saved version brings it in). Ctrl+Alt+Shift+W says who is working on it, Ctrl+Alt+Shift+H opens the history. No server or account: only files next to the project.

## What's New in 2.0 (professional editing)

- **Frame rate follows the source.** The export used to be fixed at 30 fps. It now takes the frame rate of the first video (23.976, 25, 29.97, 50, 59.94, 60…) or the one chosen in **File → Export options**. Projects of the AI music video creator stay at 30.
- **Export options rebuilt:** MP4 H.264 or H.265/HEVC, MOV ProRes 422 HQ (for further editing elsewhere), WebM VP9 or AVI; quality Low / Medium / High / **Maximum** (near-lossless); 48 kHz sound; the fade from and to black (on by default) and the warm colour look (by default only for AI music videos) can now be switched off. The choice is remembered.
- **Video layers (video over video).** **Ctrl+Alt+L** opens *Layer and colour* for the selected picture clip. Moved to the layer track (Video 2), a clip is drawn over the main picture while it lasts: full frame, centre, a corner or a custom position, size, opacity, green or blue screen, and its own sound mixed in or not. Earlier, a second video track was simply left out of the render.
- **Colour LUTs:** a `.cube` file per clip, on the main picture or on a layer.
- **Keyframe animation in the render:** zoom, rotation, position and opacity keyframes of video clips are now drawn in the final video.
- **Editing:** **Shift+Delete** ripple delete (the gap closes; fixed clips and layers after it move back); **Ctrl+Alt+U** detaches the sound of a video clip onto Audio 2; **Ctrl+[** / **Ctrl+]** move the start or the end of a clip by half a second (with Shift the other way) — J and L cuts.
- **F4, Where am I:** speaks the position, what is under the playhead on every track, how long until the next cut, and the picture description when there is one.
- **Exchange with other editors:** **File → Export the timeline for DaVinci Resolve / Premiere (OTIO)** and **as EDL** (CMX 3600).
- **Proxies:** **View → Make preview copies of large clips**: clips taller than 1080 lines get a light copy for smooth playback; the render always uses the originals.
- **Live playback of the whole timeline:** **Ctrl+Shift+Space** now plays the whole timeline in real time with its picture — before, it played only the sound. FFmpeg assembles the picture live at a small size (main track clip after clip with in-points, speed and colour, then layers with blend modes and masks, LUTs, animation, titles and subtitles, using the same drawing code as the export), and the frames are shown in the player in step with the montage mix, which is the clock. Pause is instant; seeking, comma/period and J restart the picture at the new place in a moment. Long timelines play in windows of a few minutes. L pressed again while playing goes 2 and then 4 times faster (picture only, the sound is muted while fast); Space or Ctrl+Shift+Space returns to normal speed with sound, K pauses. L at the end of the timeline starts again from the beginning, and the position never runs past the end. Ken Burns motion, stabilisation and smooth slow motion are left out live (they show in the export and in Ctrl+Alt+Space); transitions are shown live too (see "Live playback, complete" below). If the live picture cannot start, the sound-only mix plays as before.
- **Faster masks:** a layer's mask is made once as a picture and merged into the layer, instead of being computed for every pixel of every frame (that was about ten times slower).
- **Whole-video preview:** **Ctrl+Alt+Space** renders the whole timeline at low resolution — picture, layers, titles, colour and sound — and plays it in the player (before, the player showed one clip at a time and the full result was only seen after the export). While it plays, the shots are announced as in the sound-only montage mix. An unchanged timeline replays at once.
- **Clip effects (Ctrl+Alt+E):** colour correction per clip (brightness, contrast, saturation, temperature, tint, mid-tones, shadows, highlights, vignette, sharpness), optionally copied to every picture clip of the track; stabilisation of shaky shots (two-pass vid.stab); speed with smooth slow motion (motion-interpolated frames); and per-clip sound: three-band equaliser, noise reduction, clearer voice, compressor, fade in and out — in the export and in the sound-only montage mix.
- **Titles (Ctrl+Alt+T):** text on any picture clip with an optional second line, position (centre, lower third, top, bottom, corners), size, colour, a dark band, and an entrance (fade, slide up, slide in from the right, zoom), start and length. Text added to clips with the older text dialogs is now drawn in the video too — before, it was stored but never rendered.
- **Slip and roll:** **Alt+[** / **Alt+]** show an earlier / later part of the clip's file in the same place; **Ctrl+Alt+[** / **Ctrl+Alt+]** move the cut between two clips.
- **Blend modes and masks for layers:** screen, multiply, overlay, soft light, lighten, darken, add and difference; an oval or rectangular mask with soft edges (Layer and colour, Ctrl+Alt+L).
- **Colour balance and one colour:** in Clip effects, colour balance for shadows, mid-tones and highlights separately (colour wheels as sliders), and a qualifier for one colour range — shift its hue, saturation or brightness, or keep only that colour and turn the rest black and white.
- **Track mixer (Ctrl+Alt+M):** volume, mute, solo, three-band EQ and compressor per track, saved with the project; applied in the export, the whole-video preview, the sound-only mix and to the layers' sound.
- **Curves.** *Clip effects* (Ctrl+Alt+E) has curves for all colours together and for red, green and blue separately: five points per curve (the output at black, a quarter, half, three quarters and white), each a labelled slider, and ready shapes — gentle or strong S for more contrast, faded film, lifted shadows, brighter or darker mid-tones.
- **A colour picked from the picture.** In *One colour only*, *Pick the colour* takes the average colour of a part of the picture (centre, top left … bottom right) at the playhead, says what it is ("a dark, strong orange") and chooses its colour range; *keep only that colour* then keeps exactly that colour (with an adjustable closeness) and turns the rest black and white.
- **Spoken colour analysis instead of scopes.** **Ctrl+Alt+C** (*Colour here*) measures the picture on screen at the playhead, with its colour settings, and says what a waveform and a vectorscope would show: brightness in percent, contrast, how much is pure black or pure white (lost details), whether the picture is warm, cool, green or magenta, how strong the colours are, and the main colours with their share. Pressed again within a few seconds, it describes the whole clip. *Clip effects* has the same analysis for the settings in the window before they are saved.
- **Shot matching.** In *Clip effects*, *Match the colour* makes the clip look like another clip chosen from a list: both are measured, the difference is spoken ("18 percent brighter, cooler, paler"), and brightness, contrast, saturation, temperature and tint are set by measuring, correcting and measuring again, up to six rounds; what is still different is spoken at the end, and the sliders can be changed after.
- **More sound per track:** the track mixer also has left/right (pan), low cut (rumble and wind below 80 Hz), noise reduction (hiss, hum, fans), a de-esser (softer "s" sounds), room echo and a limiter that keeps the track from ever getting too loud.
- **Mixer automation:** **Ctrl+Alt+Shift+V** sets a volume point on the current track at the playhead (the same volume window as for clips); the track's volume moves smoothly from point to point, like a fader moved by hand — for example the whole music track down under a scene with speech and up again after it, independent of the clips on it. *Timeline* has *Read the track volume points*, *Remove the track volume point at the playhead* and *Remove all track volume points*; the track mixer says how many points a track has and can remove them; F4 says the track's volume at the playhead when it is automated. Track mixer changes, the automation included, are now undone and redone with Ctrl+Z / Ctrl+Y together with the clips.
- **Slide edit:** **Shift+Alt+[** / **Shift+Alt+]** move a clip between its neighbours, keeping its content and length.
- **Follow an object (Ctrl+Alt+O).** Describe what to follow in words — "the man in the red jacket", "the licence plate", "the dog" — and the picture AI (Gemini, or the local vision model) finds it on the frame at the playhead; without AI, choose the part of the picture where it is (centre, top left … bottom right) and its size. The editor then follows it forwards and backwards through the clip (ten small frames a second, matching its look, following slow changes of light and size, searching wider when it is lost) and says what happened: for how long it was followed, where it went ("from the left to the top right") and where it was not seen. What happens to it: **blur**, **pixelate**, a **black box**, or a **spotlight** (the rest of the picture darker), with strength and a margin around the object — in live playback, the whole-video preview and the export, on the main track and on layers. On a layer clip, its **mask can follow the object**. And a layer clip — a label, an arrow, a logo — can be **moved along with an object in the picture below it**: the layer gets position keyframes that keep its centre on the object. Everything is spoken while it works, can be stopped with Escape, and is saved with the clip; F4 says when a clip blurs or covers something.
- **Masks of any shape.** *Layer and colour* (Ctrl+Alt+L) now offers oval, rectangle, rounded rectangle, diamond, triangle, star, heart and **your own shape** typed as points ("50 0; 100 100; 0 100" — percent of the mask's box, read and checked as you confirm). The mask has its own centre and size inside the layer, a soft edge, can be **turned inside out** (the shape is cut away), can **move** during the clip from one place and size to another, or can **follow an object** (see above). Masks are drawn once as small grey pictures by the editor itself and merged by FFmpeg, so they cost almost nothing during playback.
- **Unlimited tracks.** There used to be exactly four tracks (Video 1, Video 2, Audio 1, Audio 2), and *Add video track* only selected Video 2. Now **Ctrl+Alt+N** really adds a video track and **Ctrl+Alt+Shift+N** an audio track, up to 60 of each; every higher video track is drawn over the ones below it (Video 3 over Video 2, and so on), and every audio track is mixed. **Ctrl+Alt+Page Up / Page Down** go to the previous or next track (the clip list shows it, and its name, clip count, lock and mixer settings are spoken); after the last track comes *All tracks*. **Ctrl+Up / Ctrl+Down** move the selected clip to the track above or below of the same kind — picture to video tracks, sound to audio tracks, skipping locked ones — and moving below the last track makes a new one. **Ctrl+Alt+R** gives the track its own name ("Video 3: Titles"), **Ctrl+Alt+K** locks it (its clips cannot be moved, cut, trimmed, deleted or dragged in the graphic timeline, and nothing is pasted or added onto it), **Ctrl+Alt+H** switches a layer track off and on (its picture and its clips' own sound are left out of live playback, the whole-video preview, the sound-only mix and the export), **Ctrl+Alt+I** reads every track, and *Timeline → Remove an empty track* removes the current track when it holds no clips (the tracks after it move up, with their names, locks and mixer settings). The clip list has a new **Track** column, the track selector lists every track by name, the graphic timeline draws one lane per track (with 🔒 and 🚫 marks and a vertical scroll bar), the track mixer offers every audio track, and *Where am I* (F4) goes through the tracks in order. Everything is saved with the project; older projects open as before.
- **Multicam editing.** **Ctrl+Alt+Shift+M** (*Timeline → Make multicam from cameras*) takes 2 to 9 video clips of the same event: tick the cameras, choose the main sound (or the first camera's sound) and how to line them up. *By sound* listens to every camera, compares its sound with the main sound and finds the offset to the hundredth of a second (each camera's offset and how sure the match is are spoken); *by place* keeps their timeline places. The cameras are replaced by one multicam clip: the picture on a video track and the main sound on an audio track. Play the timeline and press **1 to 9** to cut to that camera at the playhead; when stopped, a number switches the camera of the part under the playhead (neighbouring parts with the same camera are joined). A camera that has no picture at a place is refused with its name. *Timeline → Read the multicam cuts* lists every cut with its time and camera. Multicams are saved with the project.
- **Speed ramps.** **Ctrl+Alt+Shift+S** (*Timeline → Speed ramp*) changes the speed smoothly inside a video clip: ready shapes (speeds up towards the end, slows down towards the end, slow motion in the middle, fast in the middle), or points set at the playhead with a speed in percent (10–400). Between points the speed changes evenly, and the source time is computed exactly, so the clip keeps its length on the timeline and the window says how many seconds of the recording it uses. Ramps are used in the export, in live playback and in the whole-video preview; the clip's own sound is muted while ramped.
- **Keyframe curves.** Every animation keyframe has a curve to the next one: linear, ease in, ease out, ease in and out, or hold (the value stays and jumps at the next keyframe). The curve is chosen in the animation panel, read with each keyframe in the list, and used in the export and in live playback.
- **Compound clips.** **Ctrl+Alt+G** turns the selected clips (two or more) into one compound clip: they are rendered once — picture, layers, titles, colour and sound, without fades — into the project's *Compound clips* folder, and the compound takes their place on the lowest of their video tracks. The original clips stay inside it; **Ctrl+Alt+Shift+G** breaks it apart and puts them back at their places, ready for changes. Both are undoable.
- **More export formats:** MP4 H.265 **10-bit** (Main10, on NVIDIA with hevc_nvenc), MOV **DNxHR HQ** and **DNxHR HQX 10-bit** (with 24-bit PCM sound), and MKV **FFV1** lossless 10-bit with FLAC sound for archiving.
- **XML exchange:** *File → Export timeline as XML* writes Final Cut 7 XML (xmeml), read by Premiere Pro, DaVinci Resolve and Final Cut — every video track in its order, every audio track, and the sound of the video clips, with in-points and frame rate (including 23.976 / 29.97).
- **Timeline import:** *File → Import a timeline* (**Ctrl+Alt+Shift+I**) reads Final Cut 7 XML (from Premiere Pro, DaVinci Resolve, Final Cut 7), OpenTimelineIO (.otio) and CMX 3600 EDL files: every video and audio track, places, lengths and in-points. A video clip's own sound (the same file at the same place on an audio track, also as a stereo pair of mono tracks) is joined back to the clip; empty tracks are dropped. Files that moved are looked for by name next to the timeline file and in its subfolders; clips whose files are still missing are left out and named. The imported timeline replaces the current one or is added after its end (asked with Yes / No / Cancel), and is one undo step. Transitions, nested sequences and generators are not brought over, and the editor says how many.
- **Power windows.** *Clip effects* (Ctrl+Alt+E) has a new section, *Power window*: the clip's colour correction — brightness, contrast, saturation, temperature, tint, curves, colour balance, one colour, sharpness, vignette and blur — is applied only inside an **oval** or **rectangle** (centre, width and height in percent of the picture, a soft edge), or in a soft **graduated** part of the picture (top for the sky, bottom, left or right), or **everywhere except** the window. Only the sliders that matter for the chosen shape are enabled, and what to set is spoken. The mask is drawn by FFmpeg once per clip from a formula, so it costs almost nothing, and the window works in the export, live playback, the whole-video preview and the spoken colour analysis.
- **Live playback, complete:** live playback (Ctrl+Shift+Space) now shows the **transitions** exactly as the export makes them — the dissolve, fade, wipe, slide or other transition chosen in the Transitions tab, of its length, or the default soft dissolve — and, as in the export, every main-track clip lasts until the next one starts (a gap no longer shows black live while the export filled it). The **picture size** can be chosen with **Ctrl+Alt+Shift+Space** (*Timeline → Live picture size*): automatic, 640 × 360, 960 × 540, 1280 × 720 or 1920 × 1080 (tall and square projects in the same steps); the choice is remembered and spoken. *Automatic* starts at 960 × 540 and goes one size down, with a spoken note, when the computer twice cannot keep up. **J plays backwards** — once at normal speed, again 2 and then 4 times faster (the picture only, without sound): short pieces of the timeline are rendered in reverse, the next one always prepared while the current one plays. L or Space play forwards again with sound, K stops, and the start of the timeline is announced. A frame that FFmpeg delivers before its time is now held until the sound reaches it (the picture could run slightly ahead of the sound on fast computers).
- **Fix:** the export's choice between a dissolve and a fade for AI music video clips compared each clip with itself (so it was always a dissolve); it now compares with the clip before, as intended.
- **Help that screen readers read completely.** The help window showed its text in a way JAWS and NVDA could not reach (only its Close button was read). Help is now two web pages, opened in the default browser, with headings, lists and tables:
  - **Keyboard shortcuts (F1):** made from the program's own menus each time it opens, in the language in use — one heading and one table (command, shortcut) per menu, then the keys that are not on any menu (playback, the clip list, the transitions list). It always matches the menus.
  - **Help → Manual (Ctrl+F1):** a complete guide in sections (getting started, basic editing, playback, tracks and layers, advanced editing, colour, sound, titles and animation, masks, AI tools, audio description step by step, export and exchange, settings), built into the program in English, Serbian and German (`Help/manual.en.html`, `manual.sr.html`, `manual.de.html`); it opens in the language chosen in the program, and a new language only needs its own file.
  - **Everything follows the program's language,** the key names too: German shows "Strg+Umschalt+Pfeil links", Serbian "Ctrl+Shift+Strelica levo", in the menus, in the names read by screen readers and on the shortcuts page (language keys `kn_…`).
- **The whole program follows the chosen language.** About 600 texts that were written straight into the code, always in English (and some in Serbian), now come from the language files in English, Serbian and German: the progress and checks of the AI music video creator, the render's messages, the AI highlight, scene detection, colour grading, video review, batch export, template, timeline assistant and media provider windows, Whisper transcription and alignment, file dialog titles and filters, the screen-reader names of the main window's buttons, sliders and tabs (updated when the language changes), and the items of drop-down lists (colours, positions, picture sizes, categories, quality) — their values are kept, so choices still work in every language. Developer traces that were spoken to the user (request bodies, "…called") now go only to the log file.
  - Both are written to `%LOCALAPPDATA%\UltraVideoEditor\Help` and link to each other.
  - **Fix:** the manual could not be opened in any language ("Help could not be opened"). The build treated `manual.en.html`, `manual.sr.html` and `manual.de.html` as resources for the English, Serbian and German cultures and moved them into separate satellite files, so the program did not find them; they are now built into the program itself (`WithCulture="false"`).
- **Menu commands are read with their shortcuts:** every menu command's accessible name now ends with its shortcut, as in other Windows programs ("Open Ctrl+O"); access-key underscores and emoji are left out of the names. Two menu items showed a shortcut that belonged to another command (Import from YouTube "Ctrl+Y", which is Redo; Media providers "Ctrl+M", which adds a marker); those wrong shortcuts are removed.
- **Screen fixes:** drop-down lists (track filter, AI video creator, video review, Pixabay search and the rest) showed white text on a white box and could not be read — they now use the system text colour; the timeline buttons wrap onto a second row instead of being cut off ("Zoom out (Ctr…"), and the main window always fits the screen (no more window-wide scrollbars that pushed the toolbar out of view); the AI video review's report no longer fills up with start-up checks (FFmpeg path, every Qwen model probed, half in Serbian) — it lists only real problems, and the status line says when Ollama and the model are ready; the Pixabay search's "Color (images only)" label is no longer cut off.
- **AI video review is much faster:** every sampled frame is one call to the vision model (several seconds each on a typical graphics card), and a 10-minute video at the old default of one frame every 2 s meant about 300 calls plus a second full pass to read on-screen text — well over an hour. The default is now one frame every 5 s (2, 5, 10 or 15 s to choose), long videos are sampled at most 120 times (the interval grows by itself and the report says which one was used), and reading on-screen text such as lyrics is a separate option, **Read on-screen text (slower)**, off by default. Internal trace lines (temp folders, model warm-up, half of them in Serbian) no longer appear in the report.
- **More screen fixes:** the video preview stays at the top of the window (it had moved to the middle and covered the timeline buttons); the timeline list's columns size to their content on high-DPI screens (clip names and headers were cut to "T…", "Du…"); the AI video review no longer stops at 90 % with "Format string can be only D, d, N…" (a wrong file-name format broke the frozen-frame check), and its results are fully in English ("2 frames", "score", "Serious / Noticeable / Minor", "▶ Go to") instead of half Serbian; drop-down boxes now get the readable system text colour in every window (the first fix only reached some of them).
- **Toolbar and playback bar:** the toolbar's buttons (New, Open, Save, Undo, Redo, Cut, Copy, Paste, Delete, Accessibility, Log, Render, Auto-arrange) were drawn black on the dark bar and could not be seen — they now use the theme's text colour; the playback buttons (Seek back, Play, Seek forward, Play montage) are no longer cut off or covered by the status bar.
- **AI video review — repeated scenes:** a scene now counts as repeated only when it comes back after something else was shown, at least 20 s later; each return is reported once, and neighbouring frames of the same returning shot are joined into one finding. Before, every similar pair of frames was listed, so a long outdoor shot produced dozens of identical "Repeated scene" lines (98 "problems" for a 10-minute film).
- **Export only part of a project:** **File → Export selected clip (Ctrl+Alt+Shift+E)** exports just the clip selected in the list, and **File → Export between markers (Ctrl+Alt+Shift+B)** exports the stretch of the timeline between two markers (Ctrl+M) — the two around the playhead, otherwise the first two — on every track, with subtitles. Both use the normal export (Export options, resolution, effects, colour, speed); the clips are copied and trimmed for the export only, so the project itself is not changed and nothing has to be cut or deleted first.
- **Moving between clips after a cut:** Up / Down in the clip list now really switch clips. Windows reports every arrow key as two selection changes (old clip off, new clip on), and the editor only listened to the first one, so it went on playing and cutting the previous clip — after a cut you could not get to the part below. After **Cut (Ctrl+X)** the second part is now selected straight away and loaded paused at its first frame, so playing, describing or cutting again continues from the cut point.
- **Fixes:** a video file that holds only sound (an .mp4 without a picture) no longer stops the render — its place gets a black picture and the editor says so; 4K at 50/60 fps uses H.264 level 5.2 (NVENC refused level 5.1 above 30 fps).

## What's New in 1.4.6 (audio description that sounds human)

- **Gemini watches the whole video:** with a free Gemini key, Gemini watches picture and sound together and writes the audio description like a human describer — natural Serbian, English or German, characters kept consistent, on-screen text read out, descriptions placed in the pauses (or over the singing in a song, so the picture is never left undescribed for long). Films and series are described in 10-minute parts. See *Audio description for viewers* below.
- **Natural voices:** Microsoft neural voices (Serbian: Sofija and Nikola) free and without a key, and Google Cloud Chirp 3 HD voices with your own key.
- **Better local model:** Qwen3-VL replaces Qwen2.5-VL for describing pictures without the internet.
- **Every dialog follows the interface language**, and all editor messages are translated (Serbian in ekavian).
- **Audio description window:** opens with Ctrl+Alt+A, takes any video (also a clip from the timeline), speaks its own progress, and works with an empty timeline.
- **Help (F1) is now a guide too:** a step-by-step guide to the audio description and to describing clips, every keyboard shortcut (including the AI tool windows, Ctrl+G, Ctrl+R and the low-vision text size), and where to find the rest in the menus — in English, Serbian and German.
- **Fixes:** descriptions are never cut in the middle; no more long silent stretches; descriptions in the chosen language (they came back in English after switching); times past one hour are kept in scripts (films).

## What's New in 1.4 (released as 1.4.5: AI music video creator, editing without sight, audio description)

**Lyrics follow the singing**
- Your own lyrics (typed or pasted) are now aligned to the song word by word. Whisper listens to the song, and every word you wrote is matched to a word it heard. Misheard words, extra words and repeated choruses are handled. Before, typed lyrics had no timing at all and scenes were spread evenly over the song.
- If you edit or re-split the lyrics after transcription, the timing is redone automatically (from cached words, no new Whisper run).
- Works with Whisper's Cyrillic output too; Serbian Latin and Cyrillic are compared after normalization.
- Transcription with faster-whisper-xxl failed with "Whisper did not generate SRT file": the command used `--vad_parameters`, an option faster-whisper-xxl does not have (it comes from whisperX), so the program printed its usage and stopped. It now uses the real options `--vad_threshold` and `--vad_min_silence_duration_ms`. The compute type is `auto` instead of a fixed `float16`, so it also works on computers without an NVIDIA card.
- If a Whisper build ever rejects an output option, transcription retries automatically with `srt json`, and finally with plain `srt` (lines only, without word timing).
- **Vocal separation before transcription:** faster-whisper-xxl first separates the voice from the music (its built-in MDX "Kim_Vocal_2" filter, `--ff_vocal_extract mdx_kim2`; the model is downloaded once on first use). Whisper then no longer hears instruments as words or misses quiet lines. If separation fails (for example no internet for the first download), the full mix is transcribed instead, automatically.
- **Choruses typed once get every repeat:** *Sync lyrics* now aligns the lyrics as they are sung. Each piece of what Whisper heard is matched to the typed line that was sung there, any number of times and in any order, so a chorus typed once gets a subtitle every time it is sung. Heard words that match no line (instrumental "hallucinations" such as "Mala pauza...") are skipped.
- **Transcribe uses your lyrics when you have them:** if the song's lyrics are in the lyrics box, *Transcribe* uses them instead of Whisper's text (Whisper only provides the timing). For example "moja đele, da ti hotoneš u san" becomes "moj Anđele, da tiho toneš u san".

**Karaoke subtitles** (new option: *Karaoke: each word lights up while it is sung*)
- When *Show lyrics on screen* is on, each word fills from white to gold exactly while it is sung (ASS karaoke via libass). If the FFmpeg build has no libass, plain subtitles are rendered automatically instead.

**Scene review** (new option, on by default; skipped when auto-render is on)
- After all clips are downloaded and before the video is built, a list of all scenes opens. For every scene you hear the lyric, **what the clip shows** (described by the vision AI), its score and the search words.
- Any scene can get a new clip: change the search words if you like and press Enter. The new clip and its description are announced; the old clip is kept if nothing better is found. *Open clip* plays it in the default player for sighted users.

**Director pass**
- The AI now plans the whole song at once: it fixes one visual identity (main character, setting, palette) and plans every line against it. Repeated lines (chorus) get the same search, so the video has a recurring visual motif.
- The scene loop uses these plans directly instead of asking Ollama again for every line, which is also faster. The literal keyword map and the director's own fallback are tried before the generic fallback.

**Better vision analysis**
- Qwen2.5-VL now sees a strip of 3 frames spread over the part of the clip that is actually used, at 448 px width with the correct aspect ratio. Before it saw one frame from second 1, squeezed to 224×224.
- Qwen also writes a one-sentence description of each clip (used in the scene review).

**Ambient sounds, fixed**
- Neighbouring scenes with the same sound are now one continuous sound, started at a random point in the recording. Before, the sound restarted from second 0 with a fade on every cut (every 2-4 seconds), which was heard as stuttering.
- Ambient sounds were sometimes attached to the wrong scene (scene numbers were shifted by the intro/instrumental clips). Fixed.
- Ambient sounds came in too early by the length of the silence at the start of the song. Fixed.
- With ambient sounds on, the last seconds of the song were cut off. Fixed; the mix keeps the full song.
- The ambient bed now ducks under the vocals, and the mix is lossless WAV (the song is no longer encoded twice). AAC audio in the final video is 256 kbps, 48 kHz.
- Lyric words are matched at word starts after removing diacritics, so "šuma", "kiša" and "čizme" are recognised, and "gledaj" no longer triggers a blizzard, "opasno" a dog or "nagrada" city traffic.
- If mixing fails, it is announced instead of silently falling back.

**Bug fixes**
- The AI's keywords were thrown away almost always (a check meant for Serbian letters š, đ, č, ć, ž tested for s, d, j, c, z).
- The per-line season ("Kad je zima...") was reset to the song's season just before the search, so winter lines could get spring clips.
- Whisper word timestamps were parsed with a regex that broke on Serbian letters in openai-whisper JSON; now parsed as real JSON.
- Video creation stopped with "An item with the same key has already been added" at the first line that needed a literal search query (for example a winter line naming clothes: boots, gloves, hat, scarf). The Serbian→English word list contained "prolece" twice. Fixed, and an unexpected error while finding media for one scene no longer ends the whole video: it is logged and that scene falls back to a safe query.
- **Long lines get several clips:** a scene now lasts until the next line starts. Before, every scene was cut to one shot (6 s in a lullaby), and in a slow song the render then looped that one clip for up to 40 seconds. Long scenes become a montage of up to 8 different clips; a long scene planned as one photo uses video clips instead.
- Clips downloaded while the project had never been saved got a path without a folder ("AI_1234.mp4"), so the render could not find them. They now go to the creator's temporary folder (copied into the project on save), and any folder-less path is resolved before rendering and saving.
- The literal query builder turned winter into summer ("zima" → "summer", "sneg" → "sunny") and removed snow/winter/cold from every query, an old "seasonal lock". Winter lines now get winter clips.

### Editor fixes in 1.4 (whole-program review)

**Timeline**
- Tracks now run in parallel: Video 1, Video 2, Audio 1 and Audio 2 each start at 0. Before, every refresh of the timeline list put all clips of all tracks one after another, so the AI creator's timing, pinned positions and overlays were destroyed as soon as the list was shown.
- Pinned clips (fixed position) stay exactly where they are, and the other clips on the same track flow around them. The editor, the renderer and Batch Export use the same layout code (`TimelineLayout`).
- Opening a project keeps the saved positions. *Save* writes to the current project file; *Save as* asks for a new one. *New project* really starts from an empty state.
- *Move up/down* swaps clips on the same track only. *Set duration* takes its undo snapshot only when you press OK.
- Undo now works for scene detection, Timeline AI, colour grading, templates and *Set image position*; cancelling these dialogs leaves no empty undo step.
- The Timeline AI assistant works only on the picture and video clips of Video 1. Before, commands such as "keep only clips with faces" also applied to the song, ambient sounds and overlays, and could remove the song. It now works on copies, so Cancel leaves the timeline untouched.
- *Set image position*: a typed *End* time is used (it was ignored), *Evenly distribute* works only on the selected clip's track, and Cancel really undoes the distribution.

**Projects**
- The program asks to save unsaved changes before closing, opening another project or starting a new one.
- Saving is crash-safe: the project is written to a temporary file and swapped in, and the previous version is kept as `.bak`.
- Clips that the AI tools downloaded into the Windows TEMP folder are copied into `<project>_media` next to the project when it is saved (Windows cleans TEMP on its own, so older AI projects could lose their clips).
- Closing the main window always closes the program (the hidden log window could keep it running in the background).

**Cut and markers**
- *Cut at playhead* did nothing in most cases: the player position is inside the current clip, but the code treated it as a timeline position. Fixed.
- A cut part now continues from where the cut was made (new `SourceOffset` = in-point) instead of replaying the clip from its start. *Cut at all markers* only cuts the tracks you are editing.
- Markers, "go to marker" and keyframes use timeline time consistently. Playing a cut part starts and stops at its in-point and out-point.

**Rendering**
- The video follows the timeline exactly: each picture lasts until the next one starts, gaps are kept, clips start at their in-point, and crossfades no longer pull the pictures ahead of the music (before, the picture drifted ahead of the song a little on every cut).
- The main audio is placed where it is on the timeline (with its in-point), and extra audio clips play at their real volume (a 15 % ambience was played at 50 %).
- Transitions chosen per clip are stored on the clip and used by the renderer, including transitions picked by the AI. Invalid FFmpeg transition names ("zoom") are mapped to valid ones.
- The quality setting is honoured (CRF 18 / 23 / 28).
- Numbers are always written with a decimal point. On Windows with Serbian regional settings (decimal comma) many FFmpeg commands failed.

**Export**
- *Export audio only* and Batch Export MP3 work (they used to crash).
- WebM (VP9 + Opus) and AVI (MPEG-4 + MP3) exports work; the video is rendered to MP4 first and then converted.
- The resolution question is always asked, and Cancel stops the export. If the project was never saved, *Save as* is offered first.
- Square (1:1) export crops to the centre instead of failing.
- Highlight *Phase 3* exports the highlight itself. It used to export the whole source video with a highlight-length music mix. The segments are now cut from their sources first (keeping their own sound), then mixed and exported. The output folder is chosen with a real folder picker, and the accessibility report follows the app language.

**AI tools**
- Cloudflare: the account ID is no longer hard-coded; it is asked for once and saved with the API token.
- Transcription adds subtitles at the real line times (shifted by the clip's start) and stops cleanly on errors. *Sync lyrics* uses the language you selected and the large-v3 model.
- Text-to-speech splits long texts into chunks with unique file names on Audio 2.
- Highlights and scene detection add clips that start at the right place in the source video (before, every highlight played from the very beginning).
- Video Engine: the ambient sound chosen for each shot is now actually heard (it was stored on the clip but never mixed); only Video 1 is replaced, overlays on Video 2 stay.
- Pixabay videos keep their real length (they were all cut to 5 seconds).
- The video review window runs on the main UI thread. Before, it ran on its own thread and crashed or did nothing when it read texts or sought the player. *From timeline* now picks the last rendered video.
- The AI music video creator places the song on Audio 1 at the timeline cursor and pins all scenes, ambient sounds and pops so that nothing moves afterwards.

**Accessibility**
- Buttons and menu items whose visible text starts with an emoji get a clean accessible name, so the screen reader no longer reads emoji names before the label.
- Missing names were added to the subtitle lists and the Pixabay *Editor's choice* checkbox. Text overlay on images opens a simple, focused dialog.
- Items in the log, batch export, animation scenes, Video Engine shots, video review findings and Pixabay results now have readable names. Before, screen readers could read the class name (for example "UltraVideoEditor.LogEntry") instead of the text.
- Pixabay search announces how many results were found.
- Fewer double announcements. Play/Pause labels are translated. Previous-marker has an accessible name.
- *Help → User manual* opens the keyboard help instead of a "coming soon" message. *Settings* explains where language, theme and display mode are set (View menu).

**Fixes after the first real test (1.4)**
- **"Serious error" when a clip finished playing:** the player reports the end of a clip on its own thread, and the program read the interface language from there, which WPF does not allow. The language is now readable from any thread, and player events no longer wait for the UI thread.
- **Error messages follow the interface language** (they were always Serbian), say what happened and where the log file is. The position announcement and the log window are translated too.
- **Text in videos (titles, outro, subtitles):** the Windows FFmpeg build crashed on every text step ("Fontconfig error: Cannot load default config file"). The program now writes a small font configuration that points to the Windows fonts and hands it to FFmpeg.
- **GPU encoder fallback:** when a render step fails with the NVIDIA encoder (NVENC), it is repeated with the CPU encoder, and the rest of the render stays on the CPU. Every failed step of a render is now kept in `Logs\render_last_error.log`, not just the last one.
- **The song is never cut short:** if some clips failed and the picture is shorter than the song, the last picture is held until the music ends and you hear a warning. Before, the song was silently cut to the length of the picture (a 3:30 song became a 36-second video).

**Editing review from a blind editor's point of view (roadmap R2)**
- **Your own footage is no longer changed behind your back:** the automatic children's-video look (warm grade, seasonal colours, denoise, Ken Burns zoom and pan) was applied to EVERY video, including your own recordings. It is now used only for clips the AI music video creator made; your clips render exactly as shot.
- **Your clips keep their sound:** every video was rendered without its audio, so a recording of children talking or singing came out silent. The original sound of your own video clips is now mixed in at its place on the timeline, with the clip's volume (AI stock clips, muted clips and clips with a changed speed stay silent). A project with no music track still gets the clips' sound.
- **Effects reach the video:** brightness, contrast and blur from the Effects tab, and the clip speed, were stored on the clip and never rendered. They are applied now. The volume of the music clip (Ctrl+Alt+V) is honoured too.
- **Shortcuts that only existed in the menus now work:** Ctrl+Z (undo), Ctrl+Y (redo), Ctrl+A (select all), Ctrl+I (add video or image), Ctrl+Shift+I (add audio), Ctrl+Shift+E (apply effects) and F1 (help) were shown in the menus, but WPF menus only display gesture text, and nothing handled the keys. In a text field, Ctrl+Z, Ctrl+Y and Ctrl+A keep their usual text meaning.
- **Seeking from the keyboard:** Alt+Left/Right moves 5 seconds, Alt+Shift+Left/Right a tenth of a second, and the new position is always announced (before, only the two on-screen buttons could seek).
- **Hear the whole montage without a render (roadmap R3):** Ctrl+Shift+Space (also *Timeline → Play the whole montage* and the 🎧 button next to Play) mixes every sound of the timeline — music, ambient sounds, effects, narration and the sound of your own video clips — at its place, in-point, length and volume, using the same rules as the final render. Mixing takes seconds; the mix is cached and reused until the timeline changes. Playback starts where the player stands or at the selected clip; the same key pauses and continues, Ctrl+Space works too, and Alt+arrows seek inside the montage. While it plays, the name of the shot that is on screen at that moment (and its on-screen text) is announced, so a blind editor hears the picture order together with the sound; *Timeline → Announce shots while the montage plays* turns that off. The preview is sound only — the picture area stays empty; selecting a clip goes back to normal clip playback.
- **Ambient sound library from Adobe:** the library is Adobe Audition's free sound effects, which Adobe's licence does not allow to share as a standalone package, so it is not hosted by this project. Instead the installer has an optional task (*Download the ambient sound library from Adobe*, unchecked) and the program has *Help → Download the sound library from Adobe…*. Both run `Tools\DownloadAdobeSounds.ps1`: it downloads the six categories the AI creator uses (Weather, Animals, Human Elements, Liquid and Water, Ambience 1 and 2, about 3.7 GB) straight from Adobe, one at a time, converts every sound to OGG and keeps only those (about 350 MB) in `%LOCALAPPDATA%\UltraVideoEditor\Sounds`. Finished categories are skipped if the download is started again; each step is announced. The AI creator and the sound library read both this folder and `Assets\Sounds` next to the program.
- **Audio description of long clips:** a clip longer than 12 seconds without picture descriptions (for example a whole finished spot put on the timeline) is now described part by part at its shot changes before the script is written — before, it got a single description for the whole clip. Progress is spoken every fifth step.
- **Display modes, quieter and smarter:**
  - What the modes do: in *Accessibility* mode the screen reader speaks the program's messages (clip actions, positions, slider values, render progress) and a banner says the mode is on; *Sighted* is the same program without speech; *Low vision* adds high contrast and enlarged text (Ctrl+Shift+Plus/Minus) without speech.
  - The automatic position announcement while playing is now **off by default** (it spoke every 10 seconds). *View → Announce the position every 30 seconds while playing* turns it on; the choice is remembered. The position is always said when you press K or seek.
  - A screen reader started **after** the program is noticed within about 10 seconds and Accessibility mode is turned on, with an announcement (before, the program stayed silent until Ctrl+Shift+A). If you chose Sighted or Low vision yourself, that choice is respected.
  - Leaving Accessibility or Low vision mode is still said aloud, even though the new mode is a silent one.
  - Leaving Low vision mode gives back the theme you had before (it stayed high contrast, also at the next start).
- **Audio description for viewers (roadmap 4.2):** *AI → Audio description for viewers…* makes a version of the finished video that blind viewers can follow — the picture told in words between the lines of the song.
  1. **Choose the finished video and write the description script:** like audio description on Netflix, the script is made from the finished video itself — it is cut at its real shot changes (FFmpeg scene detection; shots under 1.2 s are joined, shots longer than 8 s get another description about every 8 s if the picture changed), and the shots are described in the order a human describer would: the program knows roughly how long each sentence takes to say (about 2.7 words a second in English, 2.3 in Serbian and German), so it describes the next shot that is still on screen when the previous sentence has finished, and skips only the shots that are already gone. A shot that gives no description is tried once more in its middle. Every shot it describes gets one short, complete sentence written for viewers (Qwen2.5-VL with a viewer prompt: who is there and what happens, titles and credits read out, no camera words), timed at the moment the shot appears. It does not depend on the timeline, so it is right even for an older project or an imported finished spot. (Before, it used the timeline's clip times; with an older project those did not match the rendered video, and only the start and end got descriptions.)
  2. **Read and correct it** in a plain text field, one line per description: `mm:ss.f | text`. Lines can be changed, removed or added; a line without a time continues the previous one.
  3. **Choose the voice** and how much the music goes down under the voice (a little, medium, a lot). Voices, in the program language (since 1.4.6):
     - **Google HD voices** (Google Cloud Chirp 3 HD, a female and a male voice) — the most natural ones. They appear at the top of the list once a Google Cloud API key is saved in the window (*Test and save the key*; the key is tested with one word, then stored encrypted on this computer). The key needs the Cloud Text-to-Speech API turned on; the first million characters a month are free (a 3-minute song with 20–25 descriptions uses about 2,000).
     - **Microsoft natural voices** (the neural voices Microsoft Edge uses for *Read aloud*; Serbian: Sofija and Nikola) — free, no key, no account. This is not an official developer service and may change; the access token is a C# port of the open-source edge-tts project (`EdgeTtsToken.cs`, checked against its output).
     - The plain Google voice (online) and any installed Windows voice (offline).
     Serbian is sent to the natural voices in Cyrillic letters, which they read most reliably. If a natural voice fails for a line, that line is spoken with the plain Google voice and the reason is written to the log.
  4. **Create:** every line is spoken and heard the moment its shot appears; if the previous description is still being spoken it waits; a description that would come more than 2 seconds late, when the next one is already due, is left out (and counted). Sentences are never cut in the middle: since 1.4.6 a description is always a whole sentence (a very long one is shortened only at a comma). Before, sentences were cut to a word count ("A girl walks through the forest with a.") and every slightly late description was dropped, which left long silent stretches while the shots changed. The descriptions are mixed over the finished video with the program sound lowered under the voice (sidechain compression), the picture is copied unchanged.
  - Result, next to the video: `<name> (audio description).mp4`, `<name> (audio description).txt` (timed text for the YouTube description) and `<name> (audio description).vtt` (WebVTT description track). The script stays in the window while the program runs. The finished video from the last render is filled in automatically.
  - **Local model (since 1.4.6):** the shot-by-shot mode prefers Qwen3-VL (`qwen3-vl:4b-instruct` for 4–8 GB of graphics memory, `qwen3-vl:8b-instruct` for 8 GB or more, `qwen3-vl:2b-instruct` without a suitable graphics card), which describes pictures much better than Qwen2.5-VL; the installer pulls the right one, and Qwen2.5-VL, LLaVA and Moondream still work when they are what is installed. The AI creator's vision analysis and the video review use the installed Qwen3-VL too. Qwen3-VL needs a recent Ollama.
  - **Language (since 1.4.6):** descriptions follow the program language. A remembered description is kept per language, so switching from English to Serbian and describing again gives Serbian, not the English text from the first run. The vision model always describes in English (small vision models describe well in English but write poor Serbian: Croatian forms, invented words), and camera words at the start ("Close-up of…") are removed. The English sentence is then translated: with Google Cloud Translation when a Google Cloud key is saved (the Cloud Translation API must be turned on for that key; 500,000 characters a month are free), otherwise with the free Google Translate service, and only if both fail by the local model. Serbian comes back in Latin letters. The English description is remembered, so describing the same video in another language only translates.
  - **Gemini watches the whole video (best mode, since 1.4.6):** with a Gemini key, *How the descriptions are written* offers *Gemini watches the whole video, with sound*. A smaller copy of the video (480p, 2 frames a second, mono sound) is uploaded to the Gemini File API; Gemini watches picture and sound together, the way a human describer works: it sees movement and what happens across shots, keeps characters consistent (names once they are known), reads on-screen text, and puts each description into a pause of the speech or singing, sized to fit (about 2.5 words a second). Long videos (films, series) are described in 10-minute parts at low media resolution; each part is told the last descriptions before it, so names and wording stay consistent. The answer comes back as the usual `mm:ss | text` script (minutes go past 59 for films), and the uploaded copy is deleted afterwards. The stages (preparing, sending with progress at every quarter, watching, part X of Y) are announced. *Shot by shot* remains for videos that should not leave the computer or when there is no key.
  - **How often to describe (Gemini, since 1.4.6):** *Normal* (default) prefers pauses, never covers dialogue in a film, and in a song sung almost all the way through also describes over the singing (the music is lowered under the voice), so the picture is never left undescribed for more than about 12 seconds; *Dense* describes every change of picture, about every 5–8 seconds; *Sparse* speaks only in clear pauses (the first version's behaviour, which left a song with gaps of over a minute). After each part, stretches still longer than 15 seconds (9 for *Dense*) without a description are sent back to Gemini once, asking for descriptions only inside them.
  - **Gemini (optional, since 1.4.6):** with a Gemini API key (made free of charge in Google AI Studio, saved in the audio description window with *Test and save the key*, stored encrypted), Gemini looks at each shot and writes the description directly in the program language — natural Serbian instead of a translation — and also translates when needed. This applies to the clip descriptions in the editor too. The program picks the newest general Gemini Flash model the key offers (so it keeps working when Google renames models); on the free tier's per-minute limit it waits and tries again, and if Gemini fails the local model takes over. Without a key nothing changes. Gemini also works without Ollama installed.
  - **Which video (since 1.4.6):** any video can be described, not only the finished render. The window has a *Video from the timeline* list with every video clip on the timeline; a video clip selected in the clip list is filled in automatically, otherwise the last render. *Choose video…* still picks any file from disk, and the window also opens with an empty timeline, so the editor can be used only for audio description. A timeline clip is described as its whole file (trimming on the timeline is not applied), and the result is saved next to that file.
  - **Working with the window (since 1.4.6):** it opens on the next thing to do (the script if there is one, otherwise *Write the description script* when the video is known, otherwise the video field). After *Choose video…* the focus comes back to this window, straight on *Write the description script*, and the chosen video is announced; Enter in the video field also writes the script. While the work runs, a *Stop* button takes the focus. The window speaks for itself: the start, the progress at every quarter (25, 50, 75 percent, no constant talking) and the end are announced from the window (UI Automation notification and live region), with a short system sound when it finishes or fails. Before, these messages went to the main window's status line, which a screen reader does not read while a dialog is open, so the work started and finished in silence, and after choosing the video the focus could land in the main window.
- **Graphic timeline for sighted editors (roadmap R7):** under the clip list there is now a graphical timeline, a second view of the same montage. Video 2, Video 1, Audio 1 and Audio 2 are lanes; clips are blocks with their first picture (video, photos) or their waveform (sound, and the sound of your own videos), name and length; the ruler shows time, markers are dashed yellow lines and the playhead is red. ∿ marks a clip with a volume curve, 👁 one with picture descriptions.
  - **Mouse:** click a clip to select it and put the playhead there (paused), double-click to play from there, click the ruler or an empty lane to move the playhead, drag a clip to move it (also to the other video or audio track — video stays on video tracks, sound on audio tracks), drag its left or right edge to trim it. Clips snap to clip edges, markers, the playhead and 0; hold Shift to drag freely; right-click during a drag cancels it. Ctrl+mouse wheel zooms (the same zoom as Ctrl+plus/minus).
  - Moving or trimming here is an ordinary edit: it goes into undo (Ctrl+Z), the clip list is updated at once and the change is announced, so a blind and a sighted editor can work on the same project together. Trimming the start of a clip keeps its volume points and picture descriptions on the same material (also for Q).
  - While playing, the view scrolls with the playhead. The splitter between list and timeline changes their heights; *View → Show the graphic timeline* hides it. For screen readers it is one labelled element that never takes the keyboard focus, so the list stays the keyboard way to edit.
  - Pictures and waveforms are made in the background with FFmpeg (two files at a time) and kept while the program runs.
  - **Undo fix:** Ctrl+Z after trimming, a speed change or "lower the music under speech" also threw away the clip's volume points, audio effects and picture descriptions; undo copies now keep them.
- **Safe updates:** the program downloads a new version from GitHub and used to run the installer (with administrator rights) without checking it. It now compares the file's SHA-256 with the one GitHub publishes for the release (the asset digest, or the `.sha256` file the release workflow now uploads next to the installer). If they differ, or no checksum exists, the file is deleted, nothing is run, and the release page opens instead.
- **Third-party licences:** `THIRD-PARTY-NOTICES.md` lists the libraries, tools, AI models and media services the program uses, with their licences. It is installed next to the program and opens from *Help → Third-party licences*. Note: on weaker computers the installer picks the small Qwen2.5 3B model, which is licensed for non-commercial use only.
- **Sound library in OGG:** `ConvertAssetsToOgg_InPlace.ps1` converts the ambient library from WAV to OGG (several times smaller, so it fits a GitHub release). It now finds FFmpeg by itself and also removes the old WAV copies Visual Studio left in the build folder (to the Recycle Bin), so no sound is listed twice. The transition sounds (pop, whoosh) are found in any format.
- **About window with support links:** *Help → About* is now a small window instead of a message box: the version, the author (Demir Ajvazi) and the licence in a read-only text field you can read line by line, and buttons that open GitHub Sponsors, Ko-fi, PayPal and the project page in your browser. Escape or Enter closes it.
- **NVDA and Narrator (roadmap R6, first step):** the program now recognises which screen reader is running. With NVDA or Narrator (and no JAWS), spoken messages are sent as one UI Automation notification, which both read reliably, instead of the two alternating live regions made for JAWS (NVDA could read those twice or not at all). With JAWS nothing changes.
- **Sound editing (roadmap R5, second part):**
  - **Volume over time:** Ctrl+Shift+V (*Timeline → Volume point at the playhead*) sets the volume at the place you stand, in the same volume window as Ctrl+Alt+V. With two or more points the volume moves smoothly from point to point (louder here, quieter there); before the first point it keeps the first value, after the last one the last value. A point within 0.05 s of an existing one changes it. *Read the clip's volume points* speaks them all with their times, *Remove the clip's volume points* goes back to one steady volume. The render, the montage mix (Ctrl+Shift+Space) and the clip preview all follow the curve.
  - **Lower the music under speech** (*Timeline* menu): wherever another audio clip of yours (narration, voice) or the sound of your own video plays, the music drops to 30 % with a 0.4-second fade down and up. It writes ordinary volume points on the music clip (the selected audio clip, or the longest one), so you can hear it in the montage mix, adjust single points with Ctrl+Shift+V, and undo it with Ctrl+Z. AI sound effects and ambience do not lower the music.
  - **Audio effects reach the video:** bass, treble, reverb and compressor in the Effects tab only coloured the preview; nothing was stored or rendered. *Apply effects* (Ctrl+Shift+E) now stores them on the clip together with brightness, contrast and blur, says what was applied, and the render and the montage mix use them.
- **What is in the picture here — for every clip, including your own footage (roadmap R4):**
  - **Ctrl+Shift+F** (*AI → Describe the frame I am on*) describes the exact frame under the playhead with the local vision model (Qwen2.5-VL through Ollama; llava or moondream if that is what is installed): who or what is in the picture, what is happening, where, the shot size and any readable text, in the program language. It works on a clip, on a picture and during the montage mix. Nothing leaves the computer.
  - **Ctrl+Alt+A** opens *AI → Audio description for viewers* directly (since 1.4.6).
  - **Ctrl+Alt+D** (*AI → Describe the selected clip by parts*) finds the shot changes inside the clip with FFmpeg's scene detection, divides it into parts of 2–8 seconds (at most 40) and describes each part in the background while you keep editing. *Describe all my clips by parts* does the same for every video and picture of yours that has no description yet (AI creator clips are skipped); *Stop describing* cancels.
  - The descriptions are saved in the project. While you play, seek, step frames or shuttle through a described clip, the description of each part is announced as the playhead enters it, and during the montage mix every new shot is announced with its description. *AI → Announce picture descriptions while moving through a clip* turns that off.
  - **Songs saved as video:** a song exported as .mp4 often has no picture at all, or only a still cover picture stored as a single frame. Asking for the frame at 0:34 of such a file returned nothing, so every description failed ("Could not extract a frame"). The file is now checked first: a sound-only file is reported as such, and a cover picture is described once for the whole clip.
  - *Describe all clips* now uses the same describer (one description from the middle of each of your clips). A failure is reported and no longer stored as the clip's description; the clip list always reads the clip name first and a real description after it (old error texts and AI tags are not read).
  - **After a clip or the montage ended,** Play, J/K/L, comma/period and Alt+arrows did nothing (the player stays "ended" and ignores seeking — "position 00:00" forever). The clip or mix is now reloaded: Play starts again from the beginning, seeking reloads it paused at the new place.
  - "Position X of Y" now gives the length of the clip, not of its whole file (a 10-second cut part said "of 02:59").
  - *Read audio description*, *Add audio description* and *Auto-describe* in the clip's context menu work for every clip with a picture, not only for pictures ("Select an image first"). Reading also gives the described part under the playhead.
  - Selecting the clip again after a list refresh (describing, trimming, volume…) no longer restarts it from 0:00; playback stays where it was.
  - A J (backward) still running when the montage mix starts no longer jumps the mix to the start.
  - Describing a frame takes a few seconds to half a minute, depending on the computer; the same frame is described only once per session. Clips are described on request, not automatically when they are added, so the vision model never competes with the AI music video creator without you knowing.
- **Precise editing from the keyboard (roadmap R5, first part):**
  - **J / K / L** — shuttle: L plays (press again for 2× and 4×), K stops and announces the exact position, J runs backward (1×, 2×, 4×, 8× — VLC cannot play in reverse, so the playhead steps back four times a second while paused).
  - **Comma / Period** — one frame back / forward (the frame rate is read from the clip, 25 fps if unknown), with the time announced to the hundredth of a second.
  - **Q / W** — trim the start / the end of the clip to the playhead. The clips after it on the same track move up, so no gap is left (ripple). The clip then plays from its new start, or its last two seconds, so the edit is heard at once. Ctrl+Z undoes it.
  - **Ctrl+Alt+S** (also *Timeline → Clip speed…*) — speed of a video clip from 0.25× to 4×, chosen from an accessible list. Clip playback in the editor now runs at that speed too. A clip with a changed speed plays without its own sound, as in the render.
  - These keys work in the clip list and anywhere in the main window except text fields. In the clip list, J, K, L, Q and W no longer jump to clips by their first letter.
  - **Photos:** your own pictures were checked — they never got the AI look, only fitted to the frame. They now also get brightness, contrast and blur from the Effects tab, and phone photos are turned upright from their EXIF orientation (they could come out sideways).
  - **Delete** was already a ripple delete for clips without a fixed position: the following clips on the track move up.
  - Seeking (Alt+arrows, J, comma/period) now stays inside the clip: a cut part or a highlight starts in the middle of its file, and seeking used to run into footage that is not on the timeline.
  - Ctrl+Space, Ctrl+Shift+Space and Alt+arrows also work while the focus is in the clip list (a Windows Forms control whose keys do not always reach the window), and a key that arrives both ways acts only once.
- The menu and the keyboard help said Ctrl+Shift+P for "previous marker", but that key opens Project Templates; both now show the real key, Ctrl+Shift+, (comma).
- *Describe all clips* uses the installed vision model (Qwen2.5-VL first); before it accepted only moondream.
- A few spoken messages that were still Serbian (paused at, playback started, "(deo 1)") follow the program language.

**Stability (roadmap phase 1)**
- **Autosave and crash recovery:** every 2 minutes, if something changed, the project is copied to `%LOCALAPPDATA%\UltraVideoEditor\Autosave`. A normal save or close removes the copy. If the program did not close normally, it offers to restore the project at the next start.
- **Projects can be moved:** each clip also stores its path relative to the project file. When a project is opened from another folder, disk or computer, its media is found again automatically. Anything still missing can be searched for, by file name, in a folder you choose.
- **No more silent errors:** failures that were ignored before (reading keys, Whisper output, beat and motion analysis, loudness, templates, theme, AI answers...) are written to a daily log file and shown in the log window. Unexpected errors also go to the log, and the error message says where the file is. *Help → Open the log folder* opens it.
- **Render errors can be diagnosed:** when an FFmpeg step fails, its command and the end of its output are saved to `Logs\render_last_error.log`. Before, that output was thrown away. The error message names the file instead of reading a stack trace aloud.
- **One place for tools and keys:** FFmpeg and ffprobe are found the same way everywhere (program folder, PATH, usual install folders). There is one Pixabay key for the whole program, the same one the *Media providers* window edits; before, the AI creator, Video Engine and Pixabay search read an older copy. The key can be replaced in the Pixabay search window too. Other keys (Cloudflare and others) go through one encrypted key store.
- **Automated tests:** a test project in the `Tests` folder (see *Building from Source*).

**Fixes after the second real test (1.4)**
- **Most clips failed with FFmpeg 8:** the seasonal colour grade used curve points above 1 (`1/1.08`, `1/1.02`), which FFmpeg 8 rejects ("Invalid key point coordinates"). Every winter, spring and autumn shot failed, so a 3-minute song got about 40 seconds of picture. All curve points are now within 0–1.
- **Gentler colours:** the same warm tint and saturation boost were stacked four times on every clip (about 1.5× saturation, orange skin). Each clip now gets one gentle base grade plus its seasonal grade.
- **Text in videos:** every `drawtext` (intro, outro, subtitles) now names its font file directly (Arial, or Segoe UI / Tahoma), so FFmpeg no longer asks fontconfig and no longer crashes. Serbian letters (č, ć, š, ž, đ) are drawn as they are instead of being simplified, an apostrophe in a lyric ("nek' divan") no longer breaks the whole subtitle step, and `%` is shown correctly. Karaoke subtitles get the Windows font folder too.
- **The outro showed the words "Outro text":** the AI creator's outro is now named `Outro text: <your text>` and the renderer reads the text from it. The default outro follows the program language, and a song file without "Artist - Title" in its name no longer puts the song title in the outro.
- **Sound quality:**
  - The render kept the sound as AAC between its steps and encoded it again at the end (three lossy passes). Every intermediate step is now 32-bit float WAV, and the finished video takes its sound straight from that lossless master: one AAC encode, 256 kbps, 48 kHz.
  - The ambient mix resampled the song to 44.1 kHz with the default resampler and ran it through a limiter with automatic levelling, which pumped the whole song. It now works at 48 kHz with a high-quality resampler and has no limiter; a gentle peak limiter (no levelling) is applied once, at the very end.
  - Pops and whooshes on transitions are off in calm songs (lullaby, sad, love, calm, nature), at most one every 8 seconds elsewhere, and much quieter (25–40 % instead of 55–85 %).
- **Wrong ambient sounds:** the sound library search gave every "Ambience ..." file the same score, so the first file in the folder won (a lullaby could get an air conditioner or an auto repair shop). Generic words now count very little, a file must match at least one specific word, machines, shops and vehicles are filtered out for every song (unless the AI asked for a city sound), and nothing is used rather than a wrong sound.
- **Ambient sounds were one-shot effects on a loop:** besides about 150 continuous background recordings, the sound library holds hundreds of single effects (one bird chirp of half a second, one dog bark, one footstep in snow). Birds, spring, snow, animals and the default category all landed on such one-shots, and the mixer looped them for the whole scene, so the same chirp repeated like a machine gun. Now only recordings of 15 seconds or longer can be a background; every category is mapped to a real bed (birds and spring → "Ambience Nature 180", snow → wind through trees, frogs → nature near a swamp, night → wind with crickets); a file whose name starts with the requested words wins over the synonym search; a lullaby only gets calm beds; and a scene shorter than 8 seconds keeps the background of the scene before it instead of switching.
- **Children's content only (review of "Pesma o šetnji"):** a video review found physiotherapy of an elderly person in a wheelchair, road works with a danger sign, aerial shots of crowds, and a snowy mountain with a ski lift plus a French press for the line "leti kupite sladoled, zimi neki topli čaj, može i topla čokolada". Fixes:
  - The keyword map is written with č, ć, š, ž, đ, but typed lyrics often are not ("caj", "cokolada"), so those words were never found and the line fell back to its season word. Lyrics and keywords are now compared without diacritics.
  - When a line names real things, season-only shots (snowy mountain, sunny meadow) are left out of its montage; hot drinks search for "child drinking hot chocolate mug" instead of "hot drink cup".
  - A line that names something a child can see (ice cream, hot chocolate, scooter, ball, dog...) shows that thing, even when the director planned a mood shot. It is deterministic, so a repeated chorus keeps the same picture.
  - Every director query contains a child; grandparents, mum and dad appear only together with a child. The director prompt says so too.
  - A new filter (`IskraKidsSafeQuery.IsUnsuitableForKids`) rejects care and therapy, wheelchairs, building sites and road works, warning signs, crowds and aerial shots of people, coffee makers and ski lifts, and old people without a child. It is used for Pixabay videos, Pexels and, for the first time, Pixabay **pictures** (they were not checked at all). The vision AI has the same rules.
  - The anti-repetition step no longer adds season words to a search ("+ snow frost winter" is what found ski slopes).
- **Third test – the vision AI never looked at a clip:** every clip scored exactly 6.0/10 with "Motion: Unknown". A downloaded clip was still open (locked, partly unflushed) while FFmpeg tried to read it for the brightness check, the vision AI (Qwen) and the motion analysis, so all three silently failed and the fallback score was used. Downloads are now closed before anything reads them. The log names the analyser for every score (Qwen, ONNX or FFmpeg with its reason).
  - The FFmpeg fallback metrics and the brightness/pink check never got any numbers (signalstats prints only with `metadata=print`, blurdetect prints "blur mean", and signalstats has no RAVG/GAVG). All three are fixed; dark shots below 60/255 are rejected.
  - Each Pixabay clip is downloaded once, in Full HD ("medium"). A rejected clip used to be downloaded again in the next size and rejected again (up to three times, starting with 4K): one test video downloaded 1061 files (30 GB).
  - A finished sub-scene montage is no longer thrown away for a second montage; every montage clip must show a child too, and a montage that NVENC cannot build is retried on the CPU.
  - A line that names its own season ("Kad je zima nosi čizme", "na velikom snegu") only gets clips that clearly show that season (no autumn leaves or season-less clips). Season words are recognised with or without diacritics.
  - The filter also rejects silhouettes against windows, waiting rooms, airports, buildings and columns, parking lots and motorbikes, cooking pots, hair close-ups, and wild animals or insects that the lyric does not name (meerkat, monkeys, ants). The vision AI has the same rules.
- **Fourth test – 3.5 hours for 8 scenes:** with the vision AI finally working, every candidate clip cost a download plus about 30 seconds of analysis, and style rules then threw most of them away (101 "two close shots in a row" and 89 "bridge" rejections; any clip with a child counts as a close shot, and every lyric clip must have a child). One 3-second intro shot took 13 minutes.
  - The two shot-size rules are off; the director's plan and the vision AI already vary the shots.
  - **Candidate budget:** style rules (camera motion, indoor/outdoor, brightness jumps, the vision AI's "could fit better") may reject the first three analysed clips of a search; from the fourth on they are only preferences. Content rules (unsafe content, the vision AI's reject, a season the lyric names) always apply.
  - A season the lyric names is checked from the clip's tags **before** downloading. Winter and autumn lines need a visibly wintry or autumnal clip; spring and summer lines only refuse cold-season clips. Season tags are matched as whole words, so an ice-cream clip is no longer "winter" and a waterfall no longer "autumn".
  - The motion analysis never ran (an invalid FFmpeg option, inputs used four times without split, and no printed numbers), so every clip was "Motion: Unknown". Fixed.
  - Ollama keeps the models loaded for 30 minutes, uses a 4096-token context and at most 400 answer tokens for the vision AI. The log shows the analysis time and the candidate number of every accepted clip.
- **Fifth test – the vision AI was slow and said "7" to everything:** each analysis took 45–95 seconds, and 29 of 31 clips got exactly 7.0. The prompt had 93 lines of partly contradicting rules (about 2000 tokens), and its JSON template contained `"score":7`, which the model copied. It is now a short prompt: a compact reject list, a score scale with meaning (9–10 = a child clearly doing what the line says), and an example without numbers. The three frames sent to it are 336 px wide instead of 448. A "reject" written as the text "null" is no longer taken as a reason.
  - The "camera motion too aggressive" rule is off until the newly working motion measurement is calibrated (most ordinary clips measured 100 of 100, and the rule threw away 37 analysed clips).
- **Sixth test – the vision AI now judges, but rejected clips still slipped in:** the short prompt works (scores from 1 to 10, about 29 s per analysis), but the last two results of a search were accepted even when the AI had rejected them: 11 clips with score 1.0 got into the video, and the quality gate later cut two lyric lines out, leaving holes. A clip scored below 4 is now never used; after six analysed clips a search gives way to the next, simpler query. Instrumental intro and outro shots are judged as instrumental parts (nature without children is fine there) instead of against the last lyric line. Very quiet ambient recordings may be raised up to ×16 (was ×8).
- **Third Gemini review – montage parts and trains:** in the ice-cream line ("leti kupite sladoled, zimi neki topli čaj, može i topla čokolada") every montage part was judged against the WHOLE line, so an ice-cream clip scored 1/10 because it showed no tea or winter; after 14 rejections the search fell back to generic words and brought an icy cliff, a box of brushes and a train by an industrial fence.
  - Each montage part is now judged by what it must show ("this clip is one part of a montage and only needs to show: child eating ice cream").
  - The second try of a search keeps its concrete words ("family buying ice cream" → "buying ice cream child") instead of "first word + children outdoor".
  - A line about tea or hot chocolate may show a cosy home (mug, family, fireplace) even in an outdoor song.
  - Trains, railways, stations, industrial areas, chain-link fences, cooking pots and steam, icy cliffs and glaciers are refused unless the lyric names them (and the vision AI refuses them too).
- **Fourth Gemini review – almost there:** the video was called "a full hit"; two shots stood out. Tigers in the instrumental outro (the vision AI had been told that animals without children are fine in instrumental parts) and a boy looking at a tablet. Wild animals (tiger, lion, wolf, bear, crocodile, shark, snake) and screens (tablet, phone, computer, TV, video games) are now refused unless the lyric names them, by the tag filter and by the vision AI. The quality gate no longer removes lyric scenes (it left a line without its own picture); it only drops weak instrumental shots. The last, safe search of a winter or autumn line keeps its season ("children playing in snow"), so such a line no longer ends up with no picture.
- **Ambient sounds were inaudible:** quiet field recordings got a fixed small gain and were then ducked hard under the music for the whole song. Every recording is now measured (FFmpeg volumedetect) and set to a fixed distance below the song's average loudness (14–20 dB depending on the song), ducking is gentle (at most about 6 dB, only when the singing band is loud), and the background is chosen per part of the song (15 s or more) by majority instead of letting the first line decide for a minute.
- **Downloads no longer fill the disk:** every clip the AI creator tried was kept in the project folder, including all rejected ones (one test project collected more than 1000 clips, 27 GB). At the end of a run every download and temporary file the timeline does not use is deleted. The temporary folder is no longer deleted as a whole after the auto-render, because the timeline still points to the clips in it.
- **Language consistency:** messages that were still in Serbian (progress, announcements, dialogs, reports, log lines) are now translated or follow the program language.
- `-vsync` (deprecated in FFmpeg 8) was replaced with `-fps_mode`, and durations in FFmpeg commands are rounded to milliseconds.

---

## What's New in 1.0.3

- YouTube import: "Just this video" and "Choose specific tracks" now download exactly what you chose (previously a whole playlist could be downloaded). Cancel now works, only files from the current download are added to the timeline, and screen reader announcements are audible.
- Fixed possible freezes during transcription, beat detection, 9:16/square export and other FFmpeg operations on longer videos. Cancelling these now stops FFmpeg/Whisper too.
- Update download no longer times out on slower connections.
- Correct version number in the title bar and About dialog.
- Complete German translation of the YouTube dialog and update messages.

---

## Requirements

| Component | Note |
|---|---|
| Windows | 10 / 11, 64-bit |
| RAM | 8 GB minimum, 16 GB+ recommended |
| GPU | NVIDIA GPU optional (NVENC encoding, faster AI) |
| FFmpeg, VLC, Ollama + models | Installed automatically by the installer |
| Whisper (faster-whisper-xxl) | Optional, installed by the installer on request |
| Pixabay API key | Free, needed for the AI music video creator ([pixabay.com/api/docs](https://pixabay.com/api/docs/)). Enter it under **Tools → Media Providers (API keys)**. |
| yt-dlp | Only for YouTube import; downloaded by the app on first use |

---

## Building from Source

This project lives in the Ultra Creative Suite monorepo:

```bash
git clone https://github.com/demirajvazi10-max/Ultra-Creative-suite.git
cd Ultra-Creative-suite/UltraVideoEditor
dotnet restore
dotnet build -c Release
```

Folders named `Backup_*` (local copies kept before larger changes) are excluded from the build in the project file, so source copies inside them never cause duplicate definitions.

You can also open `UltraVideoEditor.slnx` in Visual Studio 2022 and build there.

### Tests

The `Tests` folder holds an xUnit test project (`UltraVideoEditor.Tests.csproj`, part of the solution). It covers the parts that do not need a window: timeline layout (parallel tracks, pinned clips), Serbian text normalization, lyric alignment, transition names and file type detection. Run it in Visual Studio with *Test → Run All Tests* (Ctrl+R, A), or from the command line:

```bash
dotnet test Tests/UltraVideoEditor.Tests.csproj
```

The main project excludes the `Tests` folder, so the tests never end up in the app.

For a local build, place the external tools next to the built `.exe` (the installer does this for end users):

```
UltraVideoEditor/
├── Ffmpeg/
│   ├── ffmpeg.exe
│   └── ffprobe.exe
├── Whisper/
│   └── faster-whisper-xxl.exe   # or whisper.exe
└── ...
```

Then start Ollama and pull the models, for example:
```bash
ollama pull qwen2.5:7b
ollama pull qwen2.5vl:7b
```

NuGet packages:
```xml
<PackageReference Include="LibVLCSharp" Version="3.9.6" />
<PackageReference Include="LibVLCSharp.WPF" Version="3.9.6" />
<PackageReference Include="Magick.NET-Q16-AnyCPU" Version="14.16.0" />
<PackageReference Include="Microsoft.ML.OnnxRuntime" Version="1.19.0" />
<PackageReference Include="Microsoft.Windows.Compatibility" Version="10.0.6" />
<PackageReference Include="NAudio" Version="2.3.0" />
<PackageReference Include="Newtonsoft.Json" Version="13.0.4" />
<PackageReference Include="SkiaSharp" Version="2.88.6" />
<PackageReference Include="SkiaSharp.Views.WPF" Version="2.88.6" />
<PackageReference Include="VideoLAN.LibVLC.Windows" Version="3.0.23" />
```

### Releases

Releases are built by GitHub Actions (`.github/workflows/build-release-video.yml`) when a tag in the form `video-vX.Y.Z` is pushed. The version from the tag is written into the app automatically, so the version shown in the app always matches the release.

---

## System Architecture

```
Audio file + Lyrics
        │
        ▼
┌─────────────────────┐
│   AITranscription   │  Whisper → timestamped lyrics
└─────────┬───────────┘
          │
          ▼
┌─────────────────────┐
│   BeatDetection     │  FFmpeg RMS energy → beat timestamps
│   + Piano Mode      │  Spectral flux → melodic phrases
└─────────┬───────────┘
          │
          ▼
┌─────────────────────┐
│  AIVideoCreator     │  Main orchestrator
│  ┌───────────────┐  │
│  │ StrictQuery   │  │  LAYER 1: Ollama/Qwen → semantic query
│  │ Engine        │  │  LAYER 2: _actionMap (552+ SR/BA/HR → EN)
│  │               │  │  LAYER 3: SmartFallback
│  └───────────────┘  │
└─────────┬───────────┘
          │
          ▼
┌─────────────────────┐
│  Pixabay API        │  Stock video search + deduplication
└─────────┬───────────┘
          │
          ▼
┌─────────────────────┐
│  VisionAnalyzer     │  Qwen2-VL / ONNX → score, HasChildren,
│                     │  HasSmile, IsOutdoor, season, motion
└─────────┬───────────┘
          │
          ▼
┌─────────────────────┐
│  MotionAnalyzer     │  FFmpeg optical flow → direction matching
└─────────┬───────────┘
          │
          ▼
┌─────────────────────┐
│  RenderEngine       │  FFmpeg filter_complex → final video
│                     │  xfade + color grading + denoise
└─────────────────────┘
```

---

## How the AI Music Video Creator Works

### 1. Query Pipeline (director + 3 fallback layers)

**Layer 0 — Director pass (since 1.4)**
Before any search, the whole song is planned in batches of 16 lines. The model first fixes a visual identity (main character, setting, palette) and then writes, for every line, a 3-6 word search, a simpler fallback and an ambient sound. The identity and the chorus searches are carried from batch to batch. These searches are used directly; the layers below are used only when the director's answer is missing or rejected by the safety filters.

Every lyric line without a usable director search passes through three layers:

**Layer 1 — Ollama/Qwen (primary)**
Qwen receives the lyric line + `LyricTagType` (Action/Atmospheric/Object/Narrative) + `SentimentPolarity` (Positive/Negative/Neutral) + a `needsCloseUp` flag, and generates a 3-5 word English search query.

**Layer 2 — `_actionMap` (552+ entries)**
Direct matching of Serbian/Bosnian/Croatian keywords to an English visual query. Priority scoring favors concrete objects over abstract states — "ice cream" (score 50) always wins over "flies" (score 14) within the same line.

**Layer 3 — SmartFallback**
Contextual fallback based on the detected season and mood — never returns null, never a black screen.

### 2. Beat Detection + Piano Mode

For standard music with drums: RMS energy spikes → beat timestamps → cuts on downbeats.

For piano/melodic music (low confidence or uneven beats):
- **Phrase detection**: smoothed energy profile → spectral flux → melodic phrase boundaries
- **Dynamic pacing**: `NoteDensity` (0-1) mapped to shot duration — quiet phrase → 4.5s, dense passage → 1.8s
- **VibeScore modifier**: high-energy scenes get a 25% shorter shot

Log: `🎹 Piano mode active: 12 melodic phrases, density=0.43 → 3.3s average`

### 3. Vision Analysis

Every downloaded clip is analyzed by **Qwen2-VL** (if available) or **ONNX MobileNetV2** (fallback). Qwen gets a strip of 3 frames (15 %, 50 % and 85 % of the first 6 seconds of the clip, 448 px wide, aspect kept); ONNX and the FFmpeg metrics use a single 224×224 frame.

- `Score` 1-10 (overall visual quality)
- `HasChildren`, `HasFaces`, `HasSmile` — presence of children and emotion
- `IsOutdoor`, `IsWarm` — setting and color temperature
- `RetryNeeded` — Qwen flags that the clip doesn't match the lyric's context
- `Description` — one sentence about what the clip shows, read out in the scene review

**Smile bonus**: if `HasSmile=true` and the lyric is `Positive` sentiment → VisionScore +1.5

### 4. Seasonal Color Grading (per shot)

Every shot gets an FFmpeg `curves` + `eq` filter based on the season of **that specific lyric line**, not the song's global season:

| Season | Effect |
|---|---|
| `winter` | Blue tones, reduced R, slightly boosted B in the mid-tones, -12% desaturation |
| `summer` | Golden tones, boosted R/G, reduced B, +18% saturation |
| `spring` | Fresh greenish tint, slightly boosted G |
| `autumn` | Warm orange, boosted R, reduced B |

### 5. Shot Composition

The system tracks the sequence of shots and avoids:
- Two consecutive `wide` shots without children (PATCH9 30% Rule)
- Two consecutive `medium` shots (shot composition filter)
- An extreme jump from `wide → close` without a bridge shot

### 6. Motion Matching

`MotionAnalyzer` analyzes the optical flow of the first and **last** frame of every clip. The next clip must have a compatible motion direction — eliminating jump-cut problems.

### 7. Query Cooldown

The same visual theme (first 2 keywords of a query) may not repeat within 4 consecutive scenes (~12-16s). If a repeat is detected, the query gets a seasonal variant instead.

### 8. Lyric Alignment (since 1.4)

`LyricAligner` aligns the user's lines with the words Whisper heard: both are normalized (`SerbianText`: Cyrillic→Latin, no diacritics, no punctuation), then a Needleman–Wunsch alignment over words with Levenshtein similarity pairs them. Unmatched words get interpolated times. The alignment is trusted when at least 35 % of the words match; otherwise the old segment mapping is used. The result gives each lyric line its start time and each word its time (used for karaoke).

### 9. Ambient Sound Mix (since 1.4)

Each scene gets an ambient category from its lyric (word-start rules on normalized text; the lyric wins over the AI's suggestion). Neighbouring scenes with the same sound file become one region; each region starts at a random point in the file and overlaps its neighbours by 0.4 s for a crossfade. The regions are shifted by the same `AudioStartSeconds` the render cuts from the music, mixed into one bed, padded to the song length, ducked under the vocal band with `sidechaincompress`, and mixed with the song into a lossless 48 kHz float WAV (no limiter; the render applies one gentle peak limiter at the very end). Only continuous recordings of at least 15 seconds are used as a background (the length is read from the WAV header), and every category is first mapped to a bed that exists in the library (`MapToAmbientBed`). The sound file for a category is chosen from `Assets\Sounds` by its name: a file whose name starts with the requested words wins; otherwise specific words (crickets, creek, rain) count, generic ones (ambience, animal, weather) barely do, and machine, shop and vehicle recordings are filtered out.

### 10. Scene Review (since 1.4)

`SceneReviewDialog` lists every lyric scene with its lyric, the vision description, the score and the search words. *Find another clip* runs the normal search again (the current clip is already marked as used, so a different one comes back), trims it to the scene length and replaces it in place.

---

## Key Classes

| Class | Responsibility |
|---|---|
| `MainWindow` | Timeline editor, menus, keyboard shortcuts, screen reader announcements |
| `AIVideoCreator` | Main orchestrator of the AI music video creator: scene loop, query pipeline, media selection |
| `StrictQueryEngine` | SR/BA/HR → EN keyword map, Ollama prompt builder, ClassifyLyric/Sentiment |
| `BeatDetection` | Audio analysis, beat timestamps, piano mode phrase detection |
| `VisionAnalyzer` | Qwen2-VL / ONNX shot analysis, score, labels, smile |
| `MotionAnalyzer` | FFmpeg optical flow, direction matching |
| `RenderEngine` | FFmpeg filter_complex build, xfade, color grading, denoise |
| `SkiaAnimationEngine` | Skia-based text overlay and title animations |
| `CinematicProcessor` | Ken Burns, zoom/pan effects, Shorts/square export |
| `LocalSoundLibrary` | 1279+ ambient sounds, categorization and matching |
| `AITranscription` | Whisper transcription and lyric alignment |
| `LyricAligner` | Word-level alignment of the user's lyrics to the words Whisper heard |
| `SerbianText` | Serbian text normalization (Latin/Cyrillic, diacritics) and word-start matching |
| `SceneReviewDialog` | Accessible scene review: what each clip shows, replace any clip |
| `TimelineLayout` / `ExportHelpers` | Shared timeline layout (parallel tracks, pinned clips); audio-only and WebM/AVI export; cutting highlight segments |
| `AppPaths` / `KeyStore` / `AppLog` | Where FFmpeg and the app folders are; encrypted key storage; the error log file |
| `YouTubeDownloadDialog` | Accessible YouTube import (yt-dlp), playlist scope and track selection |
| `UpdateChecker` | Checks GitHub Releases for new `video-v*` versions |
| `LanguageManager` | All UI text in English, German and Serbian |
| `XamlTranslator` / `UiTranslations` | Translates the texts written in the XAML of every window (and the screen-reader names) into the interface language |
| `TransitionLibrary` / `TransitionDialog` | The transition library: every FFmpeg transition by category, favourites, apply to one cut or many |
| `TitleTemplates` | Ready-made title templates and styles |
| `ParametricEq` / `TrackAutomationWindow` | Parametric EQ of the track mixer; automation of pan, echo, compressor and EQ |
| `UserSettings` / `SettingsWindow` | The program's settings per Windows user, and the Settings window |
| `ClipNames` | Names the program gives clips, shown in the interface language |
| `NodeGradeWindow` | Node grading: more colour corrections after the clip's own, as an accessible list |
| `PersonMask` | Person outline mask (U²-Net with ONNX Runtime), kept as a grey mask video |
| `StabilizedPreview` | Steadied preview copies for live playback of stabilised clips |
| `BezierEasing` / `CurveEditorWindow` | Free-form keyframe curves, their FFmpeg expressions and spoken description |
| `SpeedAudio` | The sound of a clip at its changed speed (atempo chain) |
| `Keyer` | Key colour and spill for the green / blue screen keyer |
| `VoiceCommands` / `MainWindow.Voice` | Voice commands: the parser (Serbian, English, German), push-to-talk recording, Whisper, the local AI fallback |
| `PrePublishCheck` / `PrePublishWindow` | Check before publishing: subtitles, title contrast, flashes, loudness, licences |
| `ProjectInVideo` / `MainWindow.VideoProject` | The project inside exported MP4/MOV videos (an ISO 'uuid' box), and opening a video again as a project |
| `GamepadRumble` / `MainWindow.Haptics` / `HapticWindow` | Feel the montage: XInput rumble for cuts, beats, markers and loudness |
| `MainWindow.LyricMontage` / `LyricMontageWindow` | Montage by lyric line: a shot per line, chosen by hand, by voice or by the local AI |
| `ProjectCollab` / `MainWindow.Collab` / `VersionHistoryWindow` | Shared projects: lock file, version history with change summaries, notices of newer versions |
| `ProcessExtensions` | Safe handling of external processes (FFmpeg, Whisper): no stalls on full output buffers, killed on cancel |

---

## Configuration

Everything is configured directly in code. Key parameters:

```csharp
// AIVideoCreator.xaml.cs
const int QUERY_COOLDOWN_SCENES = 4;     // Anti-repetition of themes

// BeatDetection.cs
double baseDuration = 4.5 - NoteDensity * 2.7; // Piano pacing: 1.8-4.5s

// RenderEngine.cs
// Pacing-aware fade durations:
"fast"     => 0.25s
"standard" => 0.50s
"slow"     => 0.70s

// hqdn3d=1.5:1.5:6:6  — denoise
// unsharp=3:3:0.4      — sharpening
```

---

## Stability & Diagnostics

The app has a global handler for unexpected errors (`App.xaml.cs`), at three levels:

- `DispatcherUnhandledException`: errors on the main (UI) thread. The user sees a message and the app **keeps running** instead of silently closing. This matters especially for screen reader users, for whom a silent close gives no signal at all that something happened.
- `AppDomain.CurrentDomain.UnhandledException`: more serious errors outside the main thread.
- `TaskScheduler.UnobservedTaskException`: errors from "fire and forget" async tasks that nobody awaited, which would otherwise vanish without a trace.

External tools (FFmpeg, Whisper, yt-dlp) are always run with their output read, so long operations cannot stall on a full output buffer. Cancelling an operation also stops the external process and its child processes.

Since 1.4 every error the program used to ignore silently is written to a daily log file, and the details of a failed FFmpeg render step are kept too:

```
%LOCALAPPDATA%\UltraVideoEditor\Logs\ultra_yyyy-MM-dd.log
%LOCALAPPDATA%\UltraVideoEditor\Logs\render_last_error.log
```

*Help → Open the log folder* opens this folder. The same message within 30 seconds is written only once, so errors inside loops cannot flood the log.

`RenderEngine.cs` additionally logs rare, non-critical errors during processing (filter string building, the post-processing file swap, temp folder cleanup, FFmpeg duration parsing) to:

```
%APPDATA%\UltraVideoEditor\render_errors.log
```

---

## Log Messages (reference)

```
🥁 Beat detection: 120 BPM, 148 beats, confidence=0.72
🎹 Piano mode active: 12 melodic phrases, density=0.43 → 3.3s average
🗓 Season: global=spring, per-line=winter → ✅ Season changed to: winter
🏷 LyricTag: Action | Sentiment: Positive | CloseUp: True
🤖 Ollama query: 'child running park joy sunlight'
😊 Smile bonus +1.5 (sentiment=Positive): 6.0 → 7.5
🎬 Shot composition: two consecutive 'medium' — looking for another type...
📐 PATCH9 30% Rule: wide shot without children — looking for medium/close shot...
🔄 Cooldown variant (theme 'children stream' was scene 3): '...'
🎭 Visual identity: {"main_character":"little girl with pigtails","setting":"sunny park","palette":"warm golden"}
🎬 Director query: 'girl eating ice cream park'
🔤 Lyrics aligned: 24 lines, 131 words, matched 92%
🔊 Mixing ambient sounds: 24 scenes → 7 continuous regions, gain=0.20, offset=2.10s
🎤 Karaoke subtitles rendered (each word lights up as it is sung)
✅ Score 7.5/10 [Qwen] | Motion:Right | Shot:medium | Season:winter | Children:True Smile:True
✨ Cross-dissolve: 45 clips, avg fade 0.50s (pacing-aware)
```

---

## Known Limitations

- **Pixabay pool**: For long songs (3+ minutes), the deduplication pool can run dry for recurring query themes. The system uses a cooldown variant as mitigation.
- **Beat detection on piano**: Piano mode relies on energy flux detection. For solo piano without accompaniment, it may generate fewer phrase boundaries than optimal.
- **GPU encoder**: Uses `h264_nvenc` (NVIDIA). On systems without an NVIDIA GPU, it automatically falls back to `libx264`.
- **Preview**: Ctrl+Shift+Space plays the whole timeline live at a small size; Ken Burns motion and smooth slow motion are only seen in the export (or the Ctrl+Alt+Space preview render). Stabilisation shows live once its steadied preview copy is ready. Fast-forward live (L pressed twice or three times) is silent, at 2× and 4×; backward live playback (J held) is not available — J jumps back two seconds, the arrows move as usual.
- **Layers**: layers are positioned by presets or by percentages, not by dragging on the preview yet. The EDL export carries Video 1 and the first two audio tracks only (CMX 3600 has no more room); the OTIO export carries every track.
- **Some older dialogs** (e.g. *Set image position*, the keyboard help) still have English-only text.
- **YouTube import**: YouTube changes often. The app updates its own copy of yt-dlp weekly, but a download can occasionally fail until yt-dlp publishes a fix.

---

## Development

The project is active. Done so far:

- **Stability:** automated tests (timeline layout, render commands, lyric alignment), no silently ignored errors, autosave and crash recovery, portable projects (relative media paths).
- **Product:** first-run wizard and settings window (FFmpeg, Whisper, Ollama models, API keys), smaller installer with optional sound packs, signed installer, complete translation, user manual, third-party licence and credits file.
- **Big step:** audio mix preview, fast low-resolution timeline preview, a graphical timeline for sighted users that stays in sync with the accessible list.
- **Unique features:** a described timeline (AI tells a blind editor what is in each shot), audio description of the finished video for blind viewers, voice commands, pre-publish checks (subtitle readability, flashing, loudness, licences), shared projects, videos that carry their own project, feeling the montage with a game controller, and montage by lyric line.

---

## Author

Created by **Demir Ajvazi**.

## Support this project

Ultra Video Editor is free and will stay free. If you'd like to support its development:

- **By card on [Ko-fi](https://ko-fi.com/ultracreativesuite)** — no account needed: type an amount, press *Donate* and pay with a Visa or Mastercard (credit or debit) or PayPal. The easiest way from abroad.
- **[GitHub Sponsors](https://github.com/sponsors/demirajvazi10-max)** — monthly or one-time, paid with an ordinary payment card (no PayPal needed); needs a free GitHub account.
- **Bank transfer from Serbia** — recipient Demir Ajvazi, account `265-0000006185877-28`, Raiffeisen banka, purpose *Donacija za Ultra programe*. Meant for domestic transfers; from abroad, Ko-fi costs far less in fees.

The same guide is inside the app: **Help → How to support this project**, in English and Serbian, with buttons to open Ko-fi or GitHub Sponsors and to copy the account number.

Ko-fi, PayPal and GitHub Sponsors links are also under *Help → About*.

## License

Licensed under the **GNU General Public License v3.0**. See [LICENSE](LICENSE).
