using System.IO;
using System.Windows;
using NAudio.Wave;

namespace UltraVideoEditor
{
    /// <summary>
    /// v2.1 — feel the montage. With a game controller in hand, the timeline is felt while it
    /// plays and while you move through it:
    ///   • a cut between two picture clips — a short, sharp tap (right motor);
    ///   • a beat of the music — a soft pulse, the first beat of a bar a stronger one (left motor);
    ///   • a marker — a double tap;
    ///   • the loudness of the mix — a steady rumble that follows it (off by default).
    /// Moving with the keyboard feels every cut and beat you pass; jumping somewhere taps once
    /// if you land on a cut or a marker. Beats and loudness come from the same mix the montage
    /// preview plays; they are worked out again when the timeline changes.
    /// Tools → Feel the montage (Ctrl+Alt+Shift+U switches it on and off).
    /// </summary>
    public partial class MainWindow
    {
        private bool _hapticOn;
        private System.Windows.Threading.DispatcherTimer _hapticTimer;
        private double _hapticLast = double.NaN;
        private long _hapticSignature;
        private DateTime _hapticSigChecked, _hapticAudioDue = DateTime.MaxValue;
        private List<double> _hapticCuts = new(), _hapticBeats = new(), _hapticDownBeats = new(), _hapticMarkers = new();
        private float[] _hapticRms;            // loudness every 20 ms, 0..1
        private const double RmsStep = 0.02;
        private CancellationTokenSource _hapticCts;

        // what the motors are doing now
        private DateTime _pulseLeftUntil, _pulseRightUntil;
        private double _pulseLeft, _pulseRight;
        private readonly Queue<(double Delay, double Right)> _pattern = new();
        private DateTime _patternNext;

        private static double HapticGain => Math.Clamp(UserSettings.Current.HapticStrength, 10, 100) / 100.0;

        private void ToggleHaptics_Click(object sender, RoutedEventArgs e) => ToggleHaptics();

        private void HapticSettings_Click(object sender, RoutedEventArgs e)
        {
            var w = new HapticWindow(this, _hapticOn, () => HapticTest());
            w.ShowDialog();
            UserSettings.Save();
            if (w.TurnOn != _hapticOn) ToggleHaptics();
            else if (_hapticOn) RefreshHapticData(audioToo: true);
        }

        private void ToggleHaptics()
        {
            if (_hapticOn)
            {
                _hapticOn = false;
                _hapticTimer?.Stop();
                _hapticCts?.Cancel();
                GamepadRumble.Stop();
                LogMessage(L("hap_off"), true);
                return;
            }
            if (!GamepadRumble.Find()) { LogMessage(L("hap_no_controller"), true); return; }
            _hapticOn = true;
            _hapticLast = double.NaN;
            RefreshHapticData(audioToo: true);
            if (_hapticTimer == null)
            {
                _hapticTimer = new System.Windows.Threading.DispatcherTimer(System.Windows.Threading.DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(15) };
                _hapticTimer.Tick += (_, _) => HapticTick();
            }
            _hapticTimer.Start();
            PulseRight(0.9, 90);
            LogMessage(L("hap_on"), true);
        }

        /// <summary>The settings window's Test button: cut, beat, marker, one after another.</summary>
        private void HapticTest()
        {
            if (!GamepadRumble.Connected && !GamepadRumble.Find()) { LogMessage(L("hap_no_controller"), true); return; }
            if (_hapticTimer == null)
            {
                _hapticTimer = new System.Windows.Threading.DispatcherTimer(System.Windows.Threading.DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(15) };
                _hapticTimer.Tick += (_, _) => HapticTick();
            }
            _hapticTimer.Start();
            _pattern.Clear();
            _pattern.Enqueue((0, -1));          // a cut
            _pattern.Enqueue((0.5, -2));        // a beat
            _pattern.Enqueue((0.5, -3));        // a down beat
            _pattern.Enqueue((0.5, 0.8));       // a marker: two taps
            _pattern.Enqueue((0.12, 0.8));
            _patternNext = DateTime.UtcNow;
        }

        private double PlayheadNow() => _mixPreviewActive ? currentPlaybackPosition : TimelinePosition;

        private void HapticTick()
        {
            var now = DateTime.UtcNow;

            // queued taps (markers, test)
            while (_pattern.Count > 0 && now >= _patternNext)
            {
                var (_, right) = _pattern.Dequeue();
                if (right == -1) PulseRight(0.95, 70);
                else if (right == -2) PulseLeft(0.45, 45);
                else if (right == -3) PulseLeft(0.8, 60);
                else PulseRight(right, 55);
                if (_pattern.Count > 0) _patternNext = now.AddSeconds(_pattern.Peek().Delay);
            }

            if (_hapticOn)
            {
                if ((now - _hapticSigChecked).TotalSeconds > 1)
                {
                    _hapticSigChecked = now;
                    long sig = HapticSignature();
                    if (sig != _hapticSignature) RefreshHapticData(audioToo: false, delayAudio: true);
                }
                if (now >= _hapticAudioDue) { _hapticAudioDue = DateTime.MaxValue; _ = AnalyseHapticAudioAsync(); }

                double t = PlayheadNow();
                if (!double.IsNaN(_hapticLast))
                {
                    double d = t - _hapticLast;
                    if (d > 0 && d <= 0.6) FireBetween(_hapticLast, t);          // playing or stepping forward
                    else if (d < 0 && d >= -0.6) FireBetween(t, _hapticLast);    // stepping back
                    else if (Math.Abs(d) > 0.6) LandedOn(t);                     // a jump
                }
                _hapticLast = t;
            }
            else if (_pattern.Count == 0 && now > _pulseLeftUntil && now > _pulseRightUntil)
            {
                GamepadRumble.Stop();
                _hapticTimer?.Stop();
                return;
            }

            // motors
            double g = HapticGain;
            double left = now < _pulseLeftUntil ? _pulseLeft : 0;
            if (_hapticOn && UserSettings.Current.HapticLoudness && _hapticRms != null && IsAnythingPlaying())
            {
                int i = (int)(PlayheadNow() / RmsStep);
                if (i >= 0 && i < _hapticRms.Length) left = Math.Max(left, _hapticRms[i] * 0.55);
            }
            double rightNow = now < _pulseRightUntil ? _pulseRight : 0;
            GamepadRumble.Set(left * g, rightNow * g);
        }

        private bool IsAnythingPlaying() => _mediaPlayer.IsPlaying || (LiveActive && _liveTimer?.IsEnabled == true);

        private void FireBetween(double from, double to)
        {
            var s = UserSettings.Current;
            if (s.HapticCuts && Crosses(_hapticCuts, from, to)) PulseRight(0.95, 70);
            if (s.HapticBeats)
            {
                if (Crosses(_hapticDownBeats, from, to)) PulseLeft(0.8, 60);
                else if (Crosses(_hapticBeats, from, to)) PulseLeft(0.45, 45);
            }
            if (s.HapticMarkers && Crosses(_hapticMarkers, from, to)) DoubleTap();
        }

        private void LandedOn(double t)
        {
            var s = UserSettings.Current;
            if (s.HapticMarkers && Near(_hapticMarkers, t)) DoubleTap();
            else if (s.HapticCuts && Near(_hapticCuts, t)) PulseRight(0.95, 70);
        }

        private static bool Crosses(List<double> sorted, double from, double to)
        {
            int i = sorted.BinarySearch(from);
            if (i < 0) i = ~i; else i++;   // strictly after "from"
            return i < sorted.Count && sorted[i] <= to;
        }

        private static bool Near(List<double> sorted, double t)
        {
            int i = sorted.BinarySearch(t);
            if (i >= 0) return true;
            i = ~i;
            return (i < sorted.Count && sorted[i] - t < 0.05) || (i > 0 && t - sorted[i - 1] < 0.05);
        }

        private void PulseLeft(double level, int ms) { _pulseLeft = level; _pulseLeftUntil = DateTime.UtcNow.AddMilliseconds(ms); }
        private void PulseRight(double level, int ms) { _pulseRight = level; _pulseRightUntil = DateTime.UtcNow.AddMilliseconds(ms); }

        private void DoubleTap()
        {
            _pattern.Enqueue((0, 0.8));
            _pattern.Enqueue((0.12, 0.8));
            _patternNext = DateTime.UtcNow;
        }

        // ── what there is to feel ─────────────────────────────────────────────

        private long HapticSignature()
        {
            unchecked
            {
                long h = timelineItems.Count * 31 + markers.Count;
                foreach (var i in timelineItems)
                    h = h * 1000003 + (long)(i.Start * 1000) * 7 + (long)(i.Duration * 1000) + (long)i.Volume + i.TrackIndex;
                foreach (var m in markers) h = h * 31 + (long)(m * 1000);
                return h;
            }
        }

        /// <summary>Cuts and markers at once; beats and loudness (from the mix) now or a little later.</summary>
        private void RefreshHapticData(bool audioToo, bool delayAudio = false)
        {
            _hapticSignature = HapticSignature();
            var pics = timelineItems.Where(i => !i.IsAudio && !TrackSet.IsAudio(i.TrackIndex) && !TrackSet.IsHidden(i.TrackIndex)).ToList();
            _hapticCuts = pics.SelectMany(i => new[] { i.Start, i.End }).Where(x => x > 0.05)
                              .Select(x => Math.Round(x, 3)).Distinct().OrderBy(x => x).ToList();
            double end = pics.Count > 0 ? pics.Max(i => i.End) : 0;
            _hapticCuts.RemoveAll(x => Math.Abs(x - end) < 0.01);   // the end of the film is not a cut
            _hapticMarkers = markers.OrderBy(x => x).ToList();
            if (audioToo) _ = AnalyseHapticAudioAsync();
            else if (delayAudio) _hapticAudioDue = DateTime.UtcNow.AddSeconds(3);   // wait until editing pauses
        }

        private async Task AnalyseHapticAudioAsync()
        {
            _hapticCts?.Cancel();
            var cts = _hapticCts = new CancellationTokenSource();
            try
            {
                var (wav, count) = await TimelineMixPreview.BuildAsync(timelineItems.ToList(), cts.Token);
                if (cts.IsCancellationRequested) return;
                if (wav == null || count == 0) { _hapticBeats = new(); _hapticDownBeats = new(); _hapticRms = null; return; }

                var beatTask = BeatDetection.AnalyzeAudio(wav, AppPaths.FFmpeg, cts.Token);
                var rms = await Task.Run(() => Envelope(wav), cts.Token);
                var beats = await beatTask;
                if (cts.IsCancellationRequested) return;
                _hapticRms = rms;
                if (beats != null && beats.IsValid && beats.Confidence > 0)
                {
                    _hapticBeats = beats.BeatTimes.OrderBy(x => x).ToList();
                    _hapticDownBeats = (beats.DownBeats ?? new List<double>()).OrderBy(x => x).ToList();
                }
                else { _hapticBeats = new(); _hapticDownBeats = new(); }
            }
            catch (OperationCanceledException) { }
            catch (Exception ex) { AppLog.Error("Feel the montage: analysing the sound", ex); }
        }

        /// <summary>Loudness every 20 ms, scaled so the loudest moment is 1.</summary>
        private static float[] Envelope(string wav)
        {
            using var reader = new AudioFileReader(wav);
            int ch = reader.WaveFormat.Channels;
            int perStep = Math.Max(1, (int)(reader.WaveFormat.SampleRate * RmsStep) * ch);
            var list = new List<float>();
            var buf = new float[perStep];
            int n;
            while ((n = reader.Read(buf, 0, perStep)) > 0)
            {
                double s = 0;
                for (int i = 0; i < n; i++) s += buf[i] * buf[i];
                list.Add((float)Math.Sqrt(s / n));
            }
            float max = list.Count > 0 ? list.Max() : 0;
            if (max <= 0) return list.ToArray();
            return list.Select(v => (float)Math.Pow(v / max, 1.5)).ToArray();   // quiet parts stay quiet
        }
    }
}
