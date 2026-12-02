# Ultra Captions

An accessible subtitle/caption editor — part of the [Ultra suite](https://github.com/demirajvazi10-max). Built because every existing captioning tool (Aegisub, Premiere's captions panel, Subtitle Edit) is built around a visual waveform timeline and drag-to-sync editing, neither of which works with a screen reader.
## Screenshots

![Ultra Captions: the caption list with start, end and text, the transcription language and engine choice](screenshots/ultra-captions-1-main.png)

## What it does (v0.1 skeleton)

Two ways to build a caption list, both producing the same editable lines:

- **Auto-transcription** — open a media file and press **Transcribe with Whisper**. Whisper runs inside the app (whisper.cpp through Whisper.net): no Python, no API key, nothing is sent anywhere. Choose the language of the speech next to the button (Serbian, Croatian, Bosnian, English, German, or let Whisper detect it); naming the language gives clearly better results than detection. The first time, the speech model (the full large-v3, compressed, about 1.1 GB — the most accurate Whisper model) is downloaded once; after that it works offline. It runs on the processor, so it works on any Windows PC, but a few minutes per song are normal; music under the voice (songs) is the hardest case for any speech recognition, plain speech comes out much better. The result is a full first-draft caption list with times already filled in. Progress (download, preparing the audio, transcribing in steps of 10 %) is read out by the screen reader without moving the focus. Serbian that Whisper writes in Cyrillic is turned into the Latin script. Whisper's typical mistakes on music are filtered out: the same line repeated over and over becomes one line, and long instrumental stretches with a word or two "heard" in them are dropped. Sentences Whisper is known to invent on silence ("Thanks for watching", "Hvala vam na pozornosti"...) are removed too, and so are lines that are only Whisper's label for a sound ("Muzika", "Music", "Applause"...) and a lone "Hvala vam!" or "Thank you" stretched over several seconds of music (a real, spoken one takes about a second and is kept). With Groq, Whisper's own reliability scores are also used, and the last raw answer is kept in `%LOCALAPPDATA%\UltraCaptions\last-groq-response.json` for checking odd results.
- **Optional: Groq (online)** — choose *Groq (online, faster)* next to the button to transcribe with whisper-large-v3 on Groq's servers: the same top accuracy in seconds instead of minutes. Free with a Groq key (sign in at console.groq.com, *API Keys*), entered once under **Groq key...** and stored on the computer encrypted for the current Windows user. Only the sound is sent, compressed (about 0.5 MB a minute, up to roughly 50 minutes per recording). Local transcription stays the default.
  Whisper listens in 30-second windows, and when a window starts with music it sometimes writes a single word (e.g. "Muzika") and skips the rest of that window, so up to half a minute of singing or speech can be missing from Groq's answer (often at the very start of a song). Ultra Captions now finds every stretch of four seconds or more that Groq left empty and sends just that part again on its own (plus three seconds past its end, so a line sung across the edge is heard to the end), so Whisper starts listening right where the text is missing; whatever it hears there is put back in place with the right times, and a line that only repeats the one right after the gap is not added twice. At most ten such parts are checked per recording, to stay within Groq's free limit; if the limit is reached, the captions found so far are kept. The answers for these parts are saved in `%LOCALAPPDATA%\UltraCaptions\last-groq-gaps.json`, next to `last-groq-response.json`.
- **Manual, keyboard-driven timing** — listen to the media and mark exact start/end points as you go, no mouse or waveform required.

Either path lands in the same list, so a Whisper draft can be manually corrected, or a fully manual list can be built from scratch — whichever fits the moment.

### Keyboard shortcuts

| Key | Action |
|---|---|
| `Space` | Play / pause |
| `[` | Mark start of the selected line at the current playback position (creates a new line if none is selected) |
| `]` | Mark end of the selected line at the current playback position |
| `Ctrl+N` | New caption line at the current playback position |
| `Delete` | Delete the selected line (when not typing in a text box) |

All shortcuts are disabled while typing in the text box, so they never interfere with writing caption text.

### Import / export

Reads and writes standard `.srt` files — the format most video editors (including Ultra Video Editor) expect.

**Import .srt / .txt** also reads plain text files:

- lines with a time in front — `00:31.0 | text` (the script format of Ultra Audio Description Maker), `01:02:03.5 | text`, `[00:31] text` or `00:31 text`. Each line ends just before the next one starts, but is never longer than the time needed to read it;
- lines without times — every line becomes a caption line with no time yet, ready to be timed by hand with `[` and `]` while the media plays.

## Requirements

- Windows, .NET 8
- For local auto-transcription: an internet connection the first time only, to download the speech model (about 1.1 GB). For Groq: an internet connection and a free Groq key. Media is read with Windows' own decoders (MP4, MOV, MP3, M4A, WAV).

## Built with

[UltraAccessibleKit](https://github.com/demirajvazi10-max/Ultra-Accessible-Kit) 2.0 — screen-reader detection, automatic label filling, the MVVM foundation, and the Light / Dark / High Contrast / Same as Windows themes, which restyle every standard control (lists, menus, combo boxes, tabs) so text is always readable. The theme you pick in the toolbar is remembered for next time.

## Status

Early skeleton — core loop (open media, transcribe or manually time, edit, export) works end to end. Not yet built/verified locally; review before first release.

## Language

The app is available in **English** and **Serbian** (Latin script). The **Srpski / English** button in the toolbar, next to About, switches the whole interface instantly, no restart needed, and the choice is remembered (`%LOCALAPPDATA%\UltraCaptions\language.txt`). Until you choose, the app starts in English, like the other Ultra apps. The "How to support" guide follows the same choice.

## Supporting the project

Ultra Captions is free and will stay free. If you'd like to support its development:

- **By card on [Ko-fi](https://ko-fi.com/ultracreativesuite)** — no account needed: type an amount, press *Donate* and pay with a Visa or Mastercard (credit or debit) or PayPal. The easiest way from abroad.
- **[GitHub Sponsors](https://github.com/sponsors/demirajvazi10-max)** — monthly or one-time, paid with an ordinary payment card (no PayPal needed); needs a free GitHub account.
- **Bank transfer from Serbia** — recipient Demir Ajvazi, account `265-0000006185877-28`, Raiffeisen banka, purpose *Donacija za Ultra programe*. Meant for domestic transfers; from abroad, Ko-fi costs far less in fees.

The same guide is inside the app: **About > How to support**, in English and Serbian, with buttons to open Ko-fi or GitHub Sponsors and to copy the account number.

## Author

Built by [Demir Ajvazi](https://github.com/demirajvazi10-max).

## License

GPL-3.0 — same as the rest of the Ultra suite.
