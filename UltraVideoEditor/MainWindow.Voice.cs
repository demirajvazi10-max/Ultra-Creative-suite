using System.IO;
using System.Windows;
using NAudio.Wave;
using Newtonsoft.Json.Linq;

namespace UltraVideoEditor
{
    /// <summary>
    /// v2.1 — voice commands. F9 starts listening (a beep), you say a command, and listening
    /// stops by itself after a short pause (or press F9 again). Whisper (on this computer) writes
    /// down what was said, VoiceCommands understands it, and the editor does it and says what it
    /// did. What the rules do not understand goes to the local AI model (Ollama), if it runs,
    /// which may only answer with one of the known commands. "Pomoć" / "help" lists them.
    /// </summary>
    public partial class MainWindow
    {
        private WaveInEvent _voiceIn;
        private WaveFileWriter _voiceWriter;
        private string _voicePath;
        private bool _voiceListening, _voiceBusy, _voiceHeardSpeech;
        private DateTime _voiceStarted, _voiceLastLoud;

        private void VoiceCommand_Click(object sender, RoutedEventArgs e) => ToggleVoiceCommand();

        /// <summary>v2.1 phase 5 shortcuts: F9 voice, Ctrl+Alt+Shift+F check before publishing,
        /// Ctrl+Alt+Shift+W who has the shared project, Ctrl+Alt+Shift+H its version history.</summary>
        partial void RegisterV21Keys(Dictionary<(System.Windows.Input.Key, System.Windows.Input.ModifierKeys), Action> keys)
        {
            var CAS = System.Windows.Input.ModifierKeys.Control | System.Windows.Input.ModifierKeys.Alt | System.Windows.Input.ModifierKeys.Shift;
            keys[(System.Windows.Input.Key.F9, System.Windows.Input.ModifierKeys.None)] = ToggleVoiceCommand;
            keys[(System.Windows.Input.Key.F, CAS)] = () => PrePublishCheck_Click(null, null);
            keys[(System.Windows.Input.Key.W, CAS)] = () => WhoHasProject_Click(null, null);
            keys[(System.Windows.Input.Key.H, CAS)] = () => VersionHistory_Click(null, null);
            keys[(System.Windows.Input.Key.U, CAS)] = ToggleHaptics;                          // feel the montage
            keys[(System.Windows.Input.Key.Y, CAS)] = () => LyricMontage_Click(null, null);   // montage by lyric line
        }

        private void ToggleVoiceCommand()
        {
            if (_voiceListening) { StopVoiceListening(); return; }
            if (_voiceBusy) { LogMessage(L("vc_busy"), true); return; }
            if (!AITranscription.IsWhisperAvailable()) { LogMessage(L("vc_no_whisper"), true); return; }
            if (WaveInEvent.DeviceCount == 0) { LogMessage(L("vc_no_mic"), true); return; }

            _voicePath = Path.Combine(Path.GetTempPath(), $"uve_voice_{Guid.NewGuid():N}.wav");
            try
            {
                _voiceIn = new WaveInEvent { WaveFormat = new WaveFormat(16000, 16, 1), BufferMilliseconds = 100 };
                _voiceWriter = new WaveFileWriter(_voicePath, _voiceIn.WaveFormat);
                _voiceHeardSpeech = false;
                _voiceStarted = _voiceLastLoud = DateTime.UtcNow;
                _voiceIn.DataAvailable += VoiceDataAvailable;
                _voiceIn.RecordingStopped += (s, a) => Dispatcher.InvokeAsync(VoiceRecordingStopped);
                _voiceIn.StartRecording();
                _voiceListening = true;
                PlayBeep();
                LogMessage(L("vc_listening"), true);
            }
            catch (Exception ex)
            {
                AppLog.Error("Voice command: starting the microphone", ex);
                LogMessage(LF("vc_mic_error", ex.Message), true);
                CleanupVoice();
            }
        }

        /// <summary>Writes the sound and stops after 0.9 s of quiet once speech was heard (at most 8 s in all).</summary>
        private void VoiceDataAvailable(object sender, WaveInEventArgs a)
        {
            try
            {
                _voiceWriter?.Write(a.Buffer, 0, a.BytesRecorded);
                double sum = 0; int n = a.BytesRecorded / 2;
                for (int i = 0; i + 1 < a.BytesRecorded; i += 2) { double v = BitConverter.ToInt16(a.Buffer, i) / 32768.0; sum += v * v; }
                double rms = n > 0 ? Math.Sqrt(sum / n) : 0;
                var now = DateTime.UtcNow;
                if (rms > 0.03) { _voiceHeardSpeech = true; _voiceLastLoud = now; }
                bool quietAfterSpeech = _voiceHeardSpeech && (now - _voiceLastLoud).TotalMilliseconds > 900;
                bool tooLong = (now - _voiceStarted).TotalSeconds > 8;
                bool nothing = !_voiceHeardSpeech && (now - _voiceStarted).TotalSeconds > 5;
                if (quietAfterSpeech || tooLong || nothing) Dispatcher.BeginInvoke(new Action(StopVoiceListening));
            }
            catch (Exception ex) { AppLog.Info("Voice command: " + ex.Message); }
        }

        private void StopVoiceListening()
        {
            if (!_voiceListening) return;
            _voiceListening = false;
            try { _voiceIn?.StopRecording(); } catch (Exception ex) { AppLog.Info("Voice command stop: " + ex.Message); }
        }

        private void CleanupVoice()
        {
            _voiceListening = false;
            try { _voiceWriter?.Dispose(); } catch { }
            _voiceWriter = null;
            try { _voiceIn?.Dispose(); } catch { }
            _voiceIn = null;
        }

        private async Task VoiceRecordingStopped()
        {
            bool heard = _voiceHeardSpeech;
            CleanupVoice();
            if (!heard) { LogMessage(L("vc_heard_nothing"), true); TryDelete(_voicePath); return; }
            _voiceBusy = true;
            PlayBeep();
            try
            {
                string lang = _currentLanguage is "sr" or "de" ? _currentLanguage : "en";
                var result = await AITranscription.TranscribeAsync(_voicePath, lang, AppPaths.FFmpeg, "small");
                string text = (result?.FullText ?? "").Trim();
                if (text.Length == 0 && result?.Lines != null) text = string.Join(" ", result.Lines.Select(l => l.Text)).Trim();
                if (text.Length == 0)
                {
                    LogMessage(result?.ErrorMessage is { Length: > 0 } err ? LF("vc_failed", err) : L("vc_heard_nothing"), true);
                    return;
                }
                AppLog.Info("Voice command heard: " + text);
                var cmd = VoiceCommands.Parse(text);
                if (cmd.Kind == VoiceCommands.Kind.None) cmd = await AskAiForCommandAsync(text);
                if (cmd.Kind == VoiceCommands.Kind.None) { LogMessage(LF("vc_not_understood", text), true); return; }
                RunVoiceCommand(cmd, text);
            }
            catch (Exception ex)
            {
                AppLog.Error("Voice command", ex);
                LogMessage(LF("vc_failed", ex.Message), true);
            }
            finally
            {
                _voiceBusy = false;
                TryDelete(_voicePath);
            }
        }

        private static void TryDelete(string path)
        {
            try { if (!string.IsNullOrEmpty(path) && File.Exists(path)) File.Delete(path); }
            catch (Exception ex) { AppLog.Info("Voice command cleanup: " + ex.Message); }
        }

        /// <summary>The local AI picks one of the known commands for words the rules did not understand.</summary>
        private async Task<VoiceCommands.Command> AskAiForCommandAsync(string heard)
        {
            var none = new VoiceCommands.Command();
            try
            {
                var ai = new OllamaClient();
                if (!await ai.IsOllamaRunning()) return none;
                string prompt =
                    "You turn a spoken command for a video editor into JSON. The command may be in Serbian, English or German.\n" +
                    "Answer with JSON only: {\"kind\": one of [" + string.Join(", ", VoiceCommands.AiKinds) + ", none], " +
                    "\"number\": a clip, verse or chorus number or 0, \"seconds\": a time in seconds or 0, " +
                    "\"target\": for playfrom, moveto or lyricshot, the place or lyric line spoken (for example \"refren\", \"drugi stih\", a lyric line), else \"\", " +
                    "\"shot\": for lyricshot, the clip or shot to put on that line (for example \"kadar ulice\", \"klip 4\"), else \"\"}.\n" +
                    "If it is not a command for the editor, answer {\"kind\":\"none\"}.\n" +
                    "Spoken: " + heard;
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(25));
                string answer = await ai.GenerateAsync(prompt, OllamaClient.QueryModel, cts.Token);
                int a = answer?.IndexOf('{') ?? -1, b = answer?.LastIndexOf('}') ?? -1;
                if (a < 0 || b <= a) return none;
                var j = JObject.Parse(answer.Substring(a, b - a + 1));
                string kind = j["kind"]?.ToString() ?? "none";
                if (!Enum.TryParse(kind, true, out VoiceCommands.Kind k) || k == VoiceCommands.Kind.None) return none;
                return new VoiceCommands.Command
                {
                    Kind = k,
                    Number = j["number"]?.Type == JTokenType.Integer ? (int)j["number"] : 0,
                    Seconds = j["seconds"]?.Type is JTokenType.Integer or JTokenType.Float ? (double)j["seconds"] : 0,
                    Target = j["target"]?.ToString() ?? "",
                    Shot = j["shot"]?.ToString() ?? "",
                };
            }
            catch (Exception ex) { AppLog.Info("Voice command AI: " + ex.Message); return none; }
        }

        /// <summary>Picture clips in timeline order (what "clip 3" means).</summary>
        private List<TimelineItem> VoiceOrderedClips() =>
            timelineItems.Where(i => !(i.IsAudio || i.Type == "Audio")).OrderBy(i => i.Start).ThenBy(i => i.TrackIndex).ToList();

        private void RunVoiceCommand(VoiceCommands.Command c, string heard)
        {
            var clips = VoiceOrderedClips();
            switch (c.Kind)
            {
                case VoiceCommands.Kind.Help: LogMessage(L("vc_help"), true); return;
                case VoiceCommands.Kind.Play:
                    if (!_mediaPlayer.IsPlaying) TogglePlay_Click(null, null);
                    return;
                case VoiceCommands.Kind.Pause:
                    if (_mediaPlayer.IsPlaying || LiveActive) TogglePlay_Click(null, null);
                    LogMessage(L("vc_paused"), true);
                    return;
                case VoiceCommands.Kind.PlayMix: PlayMix_Click(null, null); return;
                case VoiceCommands.Kind.Cut: CutClip_Click(null, null); return;
                case VoiceCommands.Kind.Undo: Undo_Click(null, null); return;
                case VoiceCommands.Kind.Redo: Redo_Click(null, null); return;
                case VoiceCommands.Kind.Save: SaveProject_Click(null, null); return;
                case VoiceCommands.Kind.Marker: AddMarker_Click(null, null); return;
                case VoiceCommands.Kind.Delete: RemoveFromTimeline_Click(null, null); return;
                case VoiceCommands.Kind.WhereAmI: WhereAmI_Click(null, null); return;
                case VoiceCommands.Kind.Describe: DescribeFrameHere_Click(null, null); return;
                case VoiceCommands.Kind.Export: FinalRender_Click(null, null); return;
                case VoiceCommands.Kind.Check: PrePublishCheck_Click(null, null); return;
                case VoiceCommands.Kind.GoToStart: SeekAndSay(0, play: false); return;
                case VoiceCommands.Kind.GoToEnd:
                    if (clips.Count > 0) SeekAndSay(Math.Max(0, clips.Max(i => i.End) - 0.5), play: false);
                    return;
                case VoiceCommands.Kind.GoToTime: SeekAndSay(c.Seconds, play: c.Target == "play"); return;
                case VoiceCommands.Kind.GoToClip:
                    if (c.Number < 1 || c.Number > clips.Count) { LogMessage(LF("vc_no_such_clip", c.Number, clips.Count), true); return; }
                    SelectClipInList(clips[c.Number - 1]);
                    LogMessage(LF("vc_on_clip", c.Number, ClipNames.Display(clips[c.Number - 1].Name)), true);
                    return;
                case VoiceCommands.Kind.NextClip:
                case VoiceCommands.Kind.PreviousClip:
                {
                    var cur = SelectedClip();
                    int i = cur == null ? -1 : clips.IndexOf(cur);
                    int j = c.Kind == VoiceCommands.Kind.NextClip ? i + 1 : i - 1;
                    if (j < 0 || j >= clips.Count) { LogMessage(L(c.Kind == VoiceCommands.Kind.NextClip ? "vc_last_clip" : "vc_first_clip"), true); return; }
                    SelectClipInList(clips[j]);
                    LogMessage(LF("vc_on_clip", j + 1, ClipNames.Display(clips[j].Name)), true);
                    return;
                }
                case VoiceCommands.Kind.PlayFrom:
                {
                    var t = VoiceCommands.FindTarget(c.Target, clips);
                    if (t == null) { LogMessage(LF("vc_place_not_found", c.Target), true); return; }
                    SeekAndSay(t.Start, play: true);
                    return;
                }
                case VoiceCommands.Kind.MoveTo: VoiceMoveSelected(c, clips); return;
                case VoiceCommands.Kind.LyricShot: VoiceLyricShot(c); return;   // v2.1: montage by lyric line
                case VoiceCommands.Kind.LyricAuto: VoiceLyricAuto(); return;
                case VoiceCommands.Kind.Louder:
                case VoiceCommands.Kind.Quieter:
                {
                    var cur = SelectedClip();
                    if (cur == null) { LogMessage(L("msg_select_a_clip_first"), true); return; }
                    if (RefuseLocked(cur)) return;
                    SaveState();
                    cur.Volume = Math.Clamp(cur.Volume + (c.Kind == VoiceCommands.Kind.Louder ? 10 : -10), 0, 200);
                    UpdateTimelineDisplay();
                    LogMessage(LF("vc_volume", ClipNames.Display(cur.Name), Math.Round(cur.Volume)), true);
                    return;
                }
            }
        }

        internal void PlayFromLyricLine(LyricLine line) => SeekAndSay(line.Start, play: true);

        private void SeekAndSay(double t, bool play)
        {
            SeekToTimeline(Math.Max(0, t));
            if (play && !_mediaPlayer.IsPlaying) _mediaPlayer.Play();
            LogMessage(LF("vc_at_time", FormatTimeDetailed(Math.Max(0, t))), true);
        }

        /// <summary>"Pomeri ovaj klip na refren": the selected picture clip goes right before the target, in the order of its track.</summary>
        private void VoiceMoveSelected(VoiceCommands.Command c, List<TimelineItem> clips)
        {
            var cur = SelectedClip();
            if (cur == null) { LogMessage(L("msg_select_a_clip_first"), true); return; }
            if (RefuseLocked(cur)) return;
            var target = VoiceCommands.FindTarget(c.Target, clips);
            if (target == null || ReferenceEquals(target, cur)) { LogMessage(LF("vc_place_not_found", c.Target), true); return; }
            if (target.TrackIndex != cur.TrackIndex || cur.UseFixedPosition)
            {
                // a clip placed freely (or on another track) goes to the target's time
                SaveState();
                cur.TrackIndex = target.TrackIndex;
                cur.UseFixedPosition = true;
                cur.FixedPosition = target.Start;
            }
            else
            {
                SaveState();
                timelineItems.Remove(cur);
                int at = timelineItems.IndexOf(target);
                timelineItems.Insert(Math.Max(0, at), cur);
            }
            RecalculatePositions();
            UpdateTimelineDisplay();
            SelectClipInList(cur);
            LogMessage(LF("vc_moved", ClipNames.Display(cur.Name), ClipNames.Display(target.Name), FormatTimeDetailed(cur.Start)), true);
        }
    }
}
