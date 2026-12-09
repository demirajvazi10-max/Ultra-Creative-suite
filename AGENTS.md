# AGENTS.md: rules for AI coding agents working on Ultra Creative Suite

These rules apply to every app in this repository (Ultra Video Editor, Ultra Audio Editor, Ultra Studio, Ultra Captions, Ultra Cast, Ultra Player, Ultra Record, Ultra Composer) and to every agent working on them (Claude, Antigravity, Codex, Copilot, anything else). Read this file before changing code.

## Who builds this and how

- Author: Demir Ajvazi. Commits carry only his name: no "Co-Authored-By" lines, no agent or session trailers.
- He commits and tags himself with GitHub Desktop. Do not commit, push or tag unless he asks.
- He tests every change from his Visual Studio folder, `C:\Users\Ajvazi\source\repos\<App>`, and copies it into this repository afterwards. Copying does not delete files: when you remove a file, say so, so it is also deleted here.
- He uses a screen reader (JAWS, also NVDA). Report results as plain text he can read in order. Do not rely on colours, screenshots or layout to explain something.
- Never create `Backup_*` folders or copies of files. Git history is the backup.
- When two agents work at the same time, each one changes only the files it owns. If you need a change in a file you do not own, write it down as a request instead of editing it.

## Every app works equally for blind and sighted users

This is a hard requirement, not a feature:

- Every control has a screen-reader name (`AutomationProperties.Name`, or its label as `Label.Target`) and an access key where it makes sense.
- Everything can be done with the keyboard. Everything a sighted user sees (state, progress, selection) can also be heard or read.
- Status messages go through UI Automation notifications or live regions (see `UiKit.Announce` in the Windows apps), not only into a text box.
- The app does not talk on its own all the time. AI descriptions and similar run when the user asks.
- Do not pile up shortcuts. A new shortcut must not clash with an existing one: search the code for the key before you take it, and put every command in a menu too.
- Lists are readable as lists: an item reads as its text, never as a class name.
- Sighted users get the same quality: themes (dark, light, high contrast), clear visuals, mouse support.

## Languages

- Every user-visible text exists in Serbian (Latin script), English and German. Every app is at least bilingual (English and Serbian).
- German addresses the user formally ("Sie").
- No hard-coded user-visible strings. Use the app's language manager (in Ultra Video Editor: `T(key, en, sr, de)` in a `LanguageManager.*.cs` partial file).
- Code comments, README files and other documentation are in English.

## Code (Windows apps: .NET 8, WPF)

- Projects use `ImplicitUsings` with both WPF and Windows Forms. Consequences:
  - `System.IO` is not imported by default: write `using System.IO;` explicitly.
  - `Clipboard`, `MessageBox`, `Application`, `Color`, `Point`, `Brush` and similar names are ambiguous: write the full name (`System.Windows.Clipboard`).
- Nullable reference types are disabled. Do not use `string?` and other nullable reference annotations.
- Windows built in code use the shared helpers (`UiKit`: `Btn`, `Labelled`, `Combo`, `Check`, `Text`, `Status`, `Announce`) and the theme resources (`ControlBg`, `PanelBg`, `TextPrimary`).
- Keep each file's encoding and line endings (UTF-8, often with BOM, CRLF). Do not reformat files you only touch.
- Every new XAML `Click` handler must exist in the code-behind before the XAML is saved.
- Local AI runs through Ollama (models are chosen in Settings), speech recognition through Whisper (faster-whisper), media through the bundled FFmpeg. Prefer local processing over online services.
- Swallowed exceptions are logged (`AppLog`), never silently ignored.

## With every change

- Update the app's `README.md` in the same change (what's new, key classes, shortcuts).
- Update the app's plan file (`PLAN_RAZVOJA.md` where it exists) and the help manual in all three languages when behaviour or shortcuts change.
- New third-party code, models or services go into `THIRD-PARTY-NOTICES.md` with their licence. Everything here is GPL-3.0.
- Credit: Demir Ajvazi in the About window, the project metadata and the README "Author" section.
- Finish with a short test list: what to try, in what order, and what should happen.

## Public text

- Lead with what the app does. Accessibility is part of it, not the headline, and the author's blindness is mentioned at most in passing.
- Never claim an app is "the only" one of its kind, and do not compare it by name with commercial editors in public text.
- Tagline: "Creative tools that start with the keyboard, not the mouse."
