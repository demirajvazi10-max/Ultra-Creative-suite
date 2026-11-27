# Ultra Creative Suite

**Creative tools that start with the keyboard, not the mouse.**

A family of creative apps for Windows — video, audio, photo, captions and more — designed from the first line for keyboard and screen reader use, and equally comfortable with a mouse. Made by Demir Ajvazi, who uses them every day with JAWS for Windows.

**[Download an app](#download)** · **[Support the project](#support-the-project)** · **[Read the articles](#read-more)**

[![Ultra Video Editor on AlternativeTo](https://alternativeto.net/static/badges/badge-compact-color.svg)](https://alternativeto.net/software/ultra-video-editor/about/)

Also on AlternativeTo: [Ultra Audio Editor](https://alternativeto.net/software/ultra-audio-editor/about/) · [Ultra Studio](https://alternativeto.net/software/ultra-studio/about/) · [Ultra Composer](https://alternativeto.net/software/ultra-composer/about/) · [Ultra Captions](https://alternativeto.net/software/ultra-captions/about/)

---

## Download

Every app has a ready-made Windows installer — no building, no programming knowledge needed. Download it, run it, and Windows will ask for administrator permission (that's normal). The installer sets up everything the app needs (FFmpeg, AI models and so on) by itself.

| App | What it does | Installer |
|---|---|---|
| **Ultra Video Editor** | Timeline video editing, AI audio description, subtitles, colour, export | [Download v2.0.1](https://github.com/demirajvazi10-max/Ultra-Creative-suite/releases/download/video-v2.0.1/UltraVideoEditorSetup-v2.0.1.exe) · [release notes](https://github.com/demirajvazi10-max/Ultra-Creative-suite/releases/tag/video-v2.0.1) |
| **Ultra Audio Editor** | Audio editing with the same keyboard-first approach | [Download v2.0.1](https://github.com/demirajvazi10-max/Ultra-Creative-suite/releases/download/audio-v2.0.1/UltraAudioEditorSetup-v2.0.1.exe) · [release notes](https://github.com/demirajvazi10-max/Ultra-Creative-suite/releases/tag/audio-v2.0.1) |
| **Ultra Studio** | Photo editing, graphic design and page layout | [Download v2.0.1](https://github.com/demirajvazi10-max/Ultra-Creative-suite/releases/download/studio-v2.0.1/UltraStudioSetup-v2.0.1.exe) · [release notes](https://github.com/demirajvazi10-max/Ultra-Creative-suite/releases/tag/studio-v2.0.1) |
| **Ultra Composer** | Music making — a keyboard-first DAW | [Download v2.2.0](https://github.com/demirajvazi10-max/Ultra-Creative-suite/releases/download/composer-v2.2.0/UltraComposer-Setup-2.2.0.exe) · [release notes](https://github.com/demirajvazi10-max/Ultra-Creative-suite/releases/tag/composer-v2.2.0) |
| **Ultra Captions** | Subtitles: Whisper transcription plus manual timing | [Download v1.0.0](https://github.com/demirajvazi10-max/Ultra-Creative-suite/releases/download/captions-v1.0.0/UltraCaptionsSetup-v1.0.0.exe) · [release notes](https://github.com/demirajvazi10-max/Ultra-Creative-suite/releases/tag/captions-v1.0.0) |
| **Ultra Cast** | Screen recording for tutorials and demos | [Download v1.0.0](https://github.com/demirajvazi10-max/Ultra-Creative-suite/releases/download/cast-v1.0.0/UltraCastSetup-v1.0.0.exe) · [release notes](https://github.com/demirajvazi10-max/Ultra-Creative-suite/releases/tag/cast-v1.0.0) |
| **Ultra Record** | Multi-track audio recording with audio clipping alerts | [Download v1.0.0](https://github.com/demirajvazi10-max/Ultra-Creative-suite/releases/download/record-v1.0.0/UltraRecordSetup-v1.0.0.exe) · [release notes](https://github.com/demirajvazi10-max/Ultra-Creative-suite/releases/tag/record-v1.0.0) |
| **Ultra Player** | Podcast and audiobook player with speed control and sleep timer | [Download v1.0.0](https://github.com/demirajvazi10-max/Ultra-Creative-suite/releases/download/player-v1.0.0/UltraPlayerSetup-v1.0.0.exe) · [release notes](https://github.com/demirajvazi10-max/Ultra-Creative-suite/releases/tag/player-v1.0.0) |

All versions, including older ones, are on the [Releases](https://github.com/demirajvazi10-max/Ultra-Creative-suite/releases) page. Requirements: Windows 10/11, 64-bit.

---

## Demo

This video was made entirely by the author, with Ultra Creative Suite and JAWS for Windows.

[![Ultra Creative Suite Demo](https://img.youtube.com/vi/K1mXPN4hEFs/maxresdefault.jpg)](https://www.youtube.com/watch?v=K1mXPN4hEFs)

> A children's song video: lyrics analyzed by AI, stock footage automatically selected and downloaded, mood-based color grading applied, ambient sounds mixed, rendered to 4K.

---

## What is this?

Ultra Creative Suite is a family of creative and productivity apps for Windows, built from the ground up with full accessibility as a core requirement — not an afterthought. It started with an AI-assisted video editor and has grown into a full suite: video editing, audio editing, photo editing, captioning, screen recording, multi-track audio recording, podcast/audiobook playback, and an accessible DAW, with more apps added over time.

Every app works for blind, low-vision, and sighted users equally: edit timelines, apply AI effects, transcribe audio, compose music and produce finished work, with the same features for everyone — no stripped-down "accessible mode" that hides things.

> "I use JAWS every day, and I wanted creative tools where the keyboard and the screen reader come first, not as an afterthought."
> — Demir Ajvazi

---

## Repository Structure

This repository hosts the full Ultra Creative Suite as a monorepo. Every app lives in its own sibling subfolder — none of them is "the root project":

- **`/UltraVideoEditor`** — Ultra Video Editor, the flagship AI-assisted video editor
- **`/UltraAudioEditor`** — Ultra Audio Editor, a companion audio editor with the same accessibility standard
- **`/UltraStudio`** — Ultra Studio, a photo editor, graphic design and page layout tool with the same accessibility standard: selections (including AI subject selection), adjustments and looks, filters, retouching, AI background tools, layers with blend modes and styles, a spoken design check, multi-page documents with text frames and PDF export (real, readable text), and Serbian typography and proofreading tools
- **`/UltraCaptions`** — Ultra Captions, an accessible subtitle/caption editor combining Whisper auto-transcription with manual keyboard-driven timing
- **`/UltraCast`** — Ultra Cast, an accessible screen recorder for tutorials, demos, and walkthroughs
- **`/UltraRecord`** — Ultra Record, a multi-track audio recorder with audio-based clipping alerts instead of visual VU meters
- **`/UltraPlayer`** — Ultra Player, an accessible podcast/audiobook player with adjustable playback speed and sleep timer
- **`/UltraComposer`** — Ultra Composer, an accessible keyboard-first DAW (FL Studio-style architecture) built from the ground up for screen reader users

Each app has its own README with full details.

All apps share this repository's single [GPL-3.0 license](./LICENSE).

**Related, separately-repo'd Ultra apps:** [Ultra Audio Description Maker](https://github.com/demirajvazi10-max/Ultra-AudioDescription-Maker) (audio description for any video — Windows, browser extension and Android), [Ultra YouTube Downloader](https://github.com/demirajvazi10-max/ultraYoutubeDownloader) (standalone video/audio downloader), [Ultra iDevice](https://github.com/demirajvazi10-max/UltraIDevice) (iPhone restore, update and file management), [Ultra Uninstaller](https://github.com/demirajvazi10-max/Ultra-Uninstaller), [Ultra Shield](https://github.com/demirajvazi10-max/UltraShield), [Ultra Bridge](https://github.com/demirajvazi10-max/Ultra-Bridge) (JAWS ↔ NVDA commands), [Ultra Talking Pulse](https://github.com/demirajvazi10-max/UltraTalkingPulse) (camera pulse and breathing, Android), [Ultra Keyboard](https://github.com/demirajvazi10-max/Ultra-Keyboard) and the Ultra Accessible Kit — same brand and accessibility standard, kept in their own repos rather than this monorepo.

---

## Current Status

**Fully functional.** Source code is provided as-is — the apps work and are actively used in real-world production by the author. Individual apps are at different stages of maturity; each app's own README says exactly where it stands.

**Want to try it?** Grab an installer from the [Download](#download) table above. If you find a problem or have an idea, [open an issue](https://github.com/demirajvazi10-max/Ultra-Creative-suite/issues) — feedback from real users shapes what gets built next.

---

## Shared Accessibility Foundation

Every app in the suite is built on the same accessibility principles, mostly via the shared Ultra Accessible Kit:

**Native Windows controls** — Win32 ListViews, standard WPF controls, and other real, native controls throughout, rather than custom-drawn UI that screen readers can't parse. Where an app has a specialized surface (e.g. a native ListView timeline instead of a drag-and-drop track view), JAWS and NVDA read it directly, with no plugins or workarounds.

**Live region status** — actions, progress, errors, and confirmations are announced automatically, without needing to navigate to find out what happened.

**Full keyboard control** — every feature in every app is reachable without a mouse. No drag-and-drop is required for any core workflow.

**Consistent theming** — Light / Dark / High-Contrast themes shared across the suite, with automatic screen-reader detection so an app can start directly in the right mode.

**Screen-reader-optimized dialogs** — proper focus management, labeled controls, and logical tab order throughout.

Beyond this shared foundation, several apps add their own deeper accessibility features specific to what they do — AI-generated audio descriptions and an exportable accessibility report in Ultra Video Editor, a dual JAWS Mode/Visual Mode in Ultra Studio, audio-based clipping alerts instead of visual VU meters in Ultra Record, and so on. See each app's own README for its specifics.

---

## Building from source

Just want to use the apps? See [Download](#download) — the installers are all you need. This section is for developers.

Each app is self-contained, with its own requirements and build steps. Clone the whole monorepo, then follow the README inside the specific app's subfolder:

```bash
git clone https://github.com/demirajvazi10-max/Ultra-Creative-suite.git
cd Ultra-Creative-suite/<AppFolder>
```

All apps target Windows 10/11 (64-bit) and .NET 8, and most either bundle or auto-download their own external tools (FFmpeg, yt-dlp, etc.) — see each app's README for the exact list.

---

## Why This Matters

Blind creators already do great work with tools like Reaper (with OSARA), Pro Tools, Logic and others, and some video editors can be used with a screen reader too. But most creative software was designed for the mouse first and made accessible later, so getting good with it often takes many workarounds, scripts and a lot of patience — and in video and photo editing the choice is still small.

Ultra Creative Suite takes the other road: keyboard and screen reader first, from the very first design decision, with the same features for sighted users. On top of that it adds things that help everyone, like AI audio description written and mixed into a video automatically.

---

## Support the project

Ultra Creative Suite is made by one developer, in his own time, and every app is free and will stay free. Support pays for development time, test devices and the AI services some features use (audio description, transcription, voices).

- **By card on [Ko-fi](https://ko-fi.com/ultracreativesuite)** — no account needed: type an amount, press *Donate* and pay with a Visa or Mastercard (credit or debit) or PayPal. The easiest way from abroad.
- **[GitHub Sponsors](https://github.com/sponsors/demirajvazi10-max)** — monthly or one-time, from $3, paid with an ordinary payment card; needs a free GitHub account.
- **[PayPal](https://paypal.me/demirajvazi10)** — a one-time gift straight to PayPal.
- **Bank transfer from Serbia** — recipient Demir Ajvazi, account `265-0000006185877-28`, Raiffeisen banka, purpose *Donacija za Ultra programe*. Meant for domestic transfers; from abroad, Ko-fi costs far less in fees.

Can't donate? That helps too: **star the repository**, try an app and tell someone who makes videos, music or podcasts about it, or [report a bug](https://github.com/demirajvazi10-max/Ultra-Creative-suite/issues).

We have also applied for a grant from the [NLnet Foundation](https://nlnet.nl) (NGI0 Commons Fund); the results have not been announced yet.

---

## Read more

Articles about how the suite is built and why, on [DEV](https://dev.to/demirajvazi10max):

- [Creative Tools That Start With the Keyboard: Why I Built My Own Video Editor](https://dev.to/demirajvazi10max/im-blind-i-built-a-professional-video-editor-heres-why-3681)
- [Ultra Video Editor 2.0: a professional video editor you can use with the keyboard alone](https://dev.to/demirajvazi10max/ultra-video-editor-20-a-professional-video-editor-you-can-use-with-the-keyboard-alone-blf)
- [My Video Editor Now Writes Audio Description for Your Videos](https://dev.to/demirajvazi10max/my-video-editor-now-writes-audio-description-for-your-videos-299c)
- [20 Years with a Screen Reader: What Developers Still Get Wrong](https://dev.to/demirajvazi10max/20-years-with-a-screen-reader-what-developers-still-get-wrong-328e)

---

## Contributing

See [CONTRIBUTING.md](./CONTRIBUTING.md) for guidelines.

## Code of Conduct

See [CODE_OF_CONDUCT.md](./CODE_OF_CONDUCT.md).

## License

GPL-3.0 License — see [LICENSE](./LICENSE) file.

---

*Ultra Creative Suite — Because creativity has no boundaries.*
