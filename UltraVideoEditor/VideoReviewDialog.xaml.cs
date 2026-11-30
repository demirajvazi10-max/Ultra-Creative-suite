using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using WpfMessageBox  = System.Windows.MessageBox;
using WpfApplication = System.Windows.Application;
using WpfButton      = System.Windows.Controls.Button;
using Brush          = System.Windows.Media.Brush;
using SolidColorBrush = System.Windows.Media.SolidColorBrush;
using Color          = System.Windows.Media.Color;
using ColorConverter = System.Windows.Media.ColorConverter;

namespace UltraVideoEditor
{
    public partial class VideoReviewDialog : Window
    {
        // ── Language helper ───────────────────────────────────────────────────
        private string _lang => LanguageManager.CurrentLanguage ?? "en";
        private string L(string key) => LanguageManager.GetText(key, _lang);

        // ── State ─────────────────────────────────────────────────────────────
        private CancellationTokenSource _cts;
        private OllamaClient _ollama;
        private string _videoPath;
        private readonly string _ffmpegPath;
        private readonly string _feedbackFile;

        // ETA tracking
        private DateTime  _analysisStartTime;
        private int       _totalFrames;
        private int       _processedFrames;

        private ObservableCollection<FindingItem> _findings = new();

        // ── Konstruktor ───────────────────────────────────────────────────────
        public VideoReviewDialog()
        {
            InitializeComponent();
            UiScaling.Register(this);

            // Non-modal window (opened with Show), so IsCancel can't be used —
            // handle Escape directly instead so JAWS/NVDA users can close it easily.
            this.PreviewKeyDown += (s, e) =>
            {
                if (e.Key == System.Windows.Input.Key.Escape) { Close(); e.Handled = true; }
            };

            _ffmpegPath  = FindFfmpegPath();
            _feedbackFile = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "UltraVideoEditor", "review_feedback.txt");

            lstFindings.ItemsSource = _findings;

            chkTeachMode.Checked   += (s, e) => borderTeach.Visibility = Visibility.Visible;
            chkTeachMode.Unchecked += (s, e) => borderTeach.Visibility = Visibility.Collapsed;

            // Fire-and-forget — do not wait, executes as soon as dispatcher starts
            Dispatcher.BeginInvoke(new Action(async () => await InitOllamaAsync()),
                System.Windows.Threading.DispatcherPriority.Loaded);
        }

        // ── Finding ffmpeg.exe ───────────────────────────────────────────
        // v1.4: the same search (program folder, PATH, usual install folders) is now shared by
        // the whole program in AppPaths.
        private static string FindFfmpegPath() => AppPaths.FFmpeg;

        // ── Inicijalizacija Ollama ────────────────────────────────────────────
        private async Task InitOllamaAsync()
        {
            // Prikazi ffmpeg status odmah na startu
            bool ffmpegOk = File.Exists(_ffmpegPath);
            // The report only lists problems; normal start-up progress goes to the status line,
            // so the report stays empty and clean until an analysis actually runs.
            if (!ffmpegOk)
                AddFinding(FindingItem.Info("—", $"❌ FFmpeg not found! Expected location: {_ffmpegPath}"));

            SetStatus(LanguageManager.T("lx_checking_ollama_1bbf8"), "#FF9800");

            _ollama = new OllamaClient();

            bool running = false;
            try { running = await _ollama.IsOllamaRunning(); }
            catch (Exception ex)
            {
                AddFinding(FindingItem.Info("—", $"❌ Ollama error: {ex.Message}"));
            }

            if (!running)
            {
                AddFinding(FindingItem.Info("—", "❌ Ollama is not running — start the Ollama desktop app"));
                SetStatus(LanguageManager.T("lx_ollama_is_not_running_the_a9f30"), "#FF5722");
                // Do NOT block the button — user can try anyway
                return;
            }

            // v1.4.5: the installed Qwen3-VL (exact name) is preferred
            string best = await FrameDescriber.FindModelAsync();
            string detectedModel = best != null && best.StartsWith("qwen", StringComparison.OrdinalIgnoreCase) ? best : null;
            foreach (string name in new[] { "qwen2.5vl", "qwen2-vl", "qwen2.5-vl", "qwen2.5vl:latest", "qwen2-vl:latest" })
            {
                if (detectedModel != null) break;
                try
                {
                    bool found = await _ollama.IsModelAvailable(name);
                    if (found && detectedModel == null)
                        detectedModel = name;
                }
                catch
                {
                    // A model that can't be queried simply counts as not installed.
                }
            }

            if (detectedModel != null)
            {
                SetStatus(LanguageManager.F("lx_is_on_choose_a_video_32c80", detectedModel), "#00E676");
            }
            else
            {
                AddFinding(FindingItem.Info("—", "⚠️ Qwen model not found. Check: ollama list"));
                SetStatus(LanguageManager.T("lx_qwen_is_not_confirmed_you_55b5c"), "#FF9800");
            }
        }

        // ── UI eventi ─────────────────────────────────────────────────────────
        private void btnBrowse_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new Microsoft.Win32.OpenFileDialog
            {
                Title  = LanguageManager.T("lx_choose_the_video_to_analyse_9f632"),
                Filter = "Video files|*.mp4;*.avi;*.mkv;*.mov;*.wmv;*.webm|All files|*.*"
            };
            if (dlg.ShowDialog() == true)
                LoadVideo(dlg.FileName);
        }

        private void btnFromTimeline_Click(object sender, RoutedEventArgs e)
        {
            // Try to find the last exported video from MainWindow
            var main = WpfApplication.Current.MainWindow as MainWindow;
            if (main == null) return;

            // v1.4: prefer the last rendered video (the button promises the export), and
            // only fall back to the newest video clip on the timeline.
            string lastExport = main.LastRenderedVideoPath;
            if (string.IsNullOrEmpty(lastExport) || !File.Exists(lastExport))
                lastExport = main.timelineItems
                    .Where(t => t.IsVideo && File.Exists(t.Path))
                    .OrderByDescending(t => File.GetLastWriteTime(t.Path))
                    .Select(t => t.Path)
                    .FirstOrDefault();

            if (!string.IsNullOrEmpty(lastExport))
            {
                LoadVideo(lastExport);
            }
            else
            {
                SetStatus(LanguageManager.T("lx_there_are_no_video_files_922e2"), "#FF9800");
            }
        }

        private void LoadVideo(string path)
        {
            _videoPath       = path;
            txtVideoPath.Text = path;
            _findings.Clear();
            badgeProblems.Visibility = Visibility.Collapsed;
            badgeScore.Visibility    = Visibility.Collapsed;
            btnExport.IsEnabled      = false;
            SetStatus(LanguageManager.F("lx_video_loaded_70de0", Path.GetFileName(path)), "#00E676");
        }

        private async void btnAnalyze_Click(object sender, RoutedEventArgs e)
        {
            // DEBUG — check if click is received at all
            AddFinding(FindingItem.Info("—", $"▶ Klik primljen. Video: '{_videoPath}'"));
            AddFinding(FindingItem.Info("—", $"   FFmpeg: {(_ffmpegPath != null && File.Exists(_ffmpegPath) ? "✅ " + _ffmpegPath : "❌ not found: " + _ffmpegPath)}"));

            if (string.IsNullOrEmpty(_videoPath) || !File.Exists(_videoPath))
            {
                SetStatus(LanguageManager.T("lx_choose_a_video_file_before_ac2e4"), "#FF9800");
                AddFinding(FindingItem.Info("—", "❌ Video file does not exist or was not selected."));
                return;
            }
            if (!File.Exists(_ffmpegPath))
            {
                SetStatus(LanguageManager.T("lx_ffmpeg_was_not_found_check_aa09e"), "#FF5722");
                AddFinding(FindingItem.Info("—", $"❌ FFmpeg not found at: {_ffmpegPath}"));
                return;
            }


            _cts       = new CancellationTokenSource();
            btnAnalyze.IsEnabled = false;
            btnStop.IsEnabled    = true;
            btnExport.IsEnabled  = false;
            _findings.Clear();
            badgeProblems.Visibility = Visibility.Collapsed;
            badgeScore.Visibility    = Visibility.Collapsed;
            _analysisStartTime = DateTime.Now;
            _processedFrames   = 0;
            _totalFrames       = 0;
            txtFrameCounter.Text = "";
            txtETA.Text          = "";
            txtPct.Text          = "";

            // Read all UI values BEFORE await — cannot be read from async context
            var opts = new ReviewOptions
            {
                CheckCuts    = chkCuts.IsChecked    == true,
                CheckQuality = chkQuality.IsChecked == true,
                CheckLogic   = chkLogic.IsChecked   == true,
                CheckRepeat  = chkRepeat.IsChecked  == true,
                CheckFreeze  = chkFreeze.IsChecked  == true,
                IntervalSec  = int.Parse(((cmbInterval.SelectedItem as ComboBoxItem)?.Tag as string) ?? "5"),
                ReadText     = chkReadText.IsChecked == true
            };

            try
            {
                await RunAnalysisAsync(_cts.Token, opts);
            }
            catch (OperationCanceledException)
            {
                SetStatus(LanguageManager.T("lx_the_analysis_was_cancelled_a40a8"), "#FF9800");
                AddFinding(FindingItem.Info("—", "Analysis cancelled by the user."));
            }
            catch (Exception ex)
            {
                SetStatus(LanguageManager.F("lx_error_f93e6", ex.Message), "#FF5722");
            }
            finally
            {

                btnAnalyze.IsEnabled = true;
                btnStop.IsEnabled    = false;
                btnExport.IsEnabled  = _findings.Count > 0;
            }
        }

        private void btnStop_Click(object sender, RoutedEventArgs e)
        {
            _cts?.Cancel();
        }

        private void btnGoToTimestamp_Click(object sender, RoutedEventArgs e)
        {
            if (sender is WpfButton btn && btn.Tag is double seconds)
            {
                var main = WpfApplication.Current.MainWindow as MainWindow;
                main?.SeekToPosition(seconds);
            }
        }

        private void btnExport_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new Microsoft.Win32.SaveFileDialog
            {
                Title      = LanguageManager.T("lx_save_the_report_d54bd"),
                Filter     = "Text file|*.txt",
                FileName   = $"VideoReview_{Path.GetFileNameWithoutExtension(_videoPath)}_{DateTime.Now:yyyyMMdd_HHmm}.txt"
            };
            if (dlg.ShowDialog() != true) return;

            var sb = new StringBuilder();
            sb.AppendLine($"AI PREGLED VIDEA — {Path.GetFileName(_videoPath)}");
            sb.AppendLine($"Datum: {DateTime.Now:dd.MM.yyyy HH:mm}");
            sb.AppendLine(new string('─', 60));
            sb.AppendLine();
            foreach (var f in _findings)
            {
                sb.AppendLine($"[{f.Timestamp}] {f.Icon} {f.Title}");
                if (!string.IsNullOrEmpty(f.Description))
                    sb.AppendLine($"    {f.Description}");
                sb.AppendLine();
            }
            File.WriteAllText(dlg.FileName, sb.ToString(), Encoding.UTF8);
            SetStatus(LanguageManager.F("lx_report_saved_c29eb", dlg.FileName), "#00E676");
        }

        private void btnSaveFeedback_Click(object sender, RoutedEventArgs e)
        {
            string feedback = txtTeachFeedback.Text.Trim();
            if (string.IsNullOrEmpty(feedback)) return;

            Directory.CreateDirectory(Path.GetDirectoryName(_feedbackFile)!);
            File.AppendAllText(_feedbackFile,
                $"[{DateTime.Now:dd.MM.yyyy HH:mm}] {Path.GetFileName(_videoPath ?? "")}\n{feedback}\n\n",
                Encoding.UTF8);

            SetStatus(LanguageManager.T("lx_comment_saved_for_learning_2636b"), "#FFD54F");
            txtTeachFeedback.Text = "";
        }

        private void btnClose_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        protected override void OnClosed(EventArgs e)
        {
            // v1.4: the window now lives on the main UI thread — just stop any running analysis
            // (the old Dispatcher.InvokeShutdown() here would now close the whole program).
            _cts?.Cancel();
            base.OnClosed(e);
        }

        // ── Glavna analiza ────────────────────────────────────────────────────
        private async Task RunAnalysisAsync(CancellationToken ct, ReviewOptions opts)
        {
            double duration = await GetVideoDurationAsync(_videoPath, ct);

            if (duration <= 0)
            {
                SetStatus(LanguageManager.T("lx_the_video_length_cannot_be_7aedd"), "#FF5722");
                AddFinding(FindingItem.Info("—", "❌ Duration is 0 — ffprobe/ffmpeg failed to read video."));
                return;
            }

            // Every frame is one call to the vision model, which takes several seconds on a
            // normal graphics card. A 10-minute video at 2 s would be 300 calls (well over half
            // an hour), so long videos are sampled more sparsely: at most MaxFrames frames.
            const int MaxFrames = 120;
            if (duration / opts.IntervalSec > MaxFrames)
                opts.IntervalSec = (int)Math.Ceiling(duration / MaxFrames);
            _totalFrames = (int)(duration / opts.IntervalSec);

            SetStatus(LanguageManager.F("lx_analysing_f_s_frames_4a7e9", Path.GetFileName(_videoPath), duration, _totalFrames), "#FF9800");
            AddFinding(FindingItem.Info("00:00", $"Video: {Path.GetFileName(_videoPath)} | Duration: {FormatTime(duration)} | Interval: {opts.IntervalSec}s"));

            string model = await DetectQwenModelAsync();

            if (string.IsNullOrEmpty(model))
            {
                SetStatus(LanguageManager.T("lx_qwen_vl_is_not_available_4e018"), "#FF5722");
                return;
            }

            string tempDir = Path.Combine(Path.GetTempPath(), $"UVE_Review_{Guid.NewGuid():N}");
            Directory.CreateDirectory(tempDir);

            // Warm-up ping — Qwen model se ucitava u VRAM pri prvom pozivu.
            // Saljemo prazan tekstualni zahtjev da model bude spreman prije petlje.
            try
            {
                using var warmCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                warmCts.CancelAfter(TimeSpan.FromMinutes(5)); // model load moze trajati dugo
                await _ollama.VisionAsync(null, "hi", model, warmCts.Token); // null path -> brz fail, ali model se ucita
            }
            catch { }

            // Struktura za cuvanje rezultata svakog frejma
            var frameResults = new List<(double ts, string desc, string raw, ReviewFrame parsed)>();

            try
            {
                string prevDesc  = null;
                int scoredFrames  = 0;
                double totalScore = 0;

                for (int i = 0; i <= _totalFrames; i++)
                {
                    ct.ThrowIfCancellationRequested();

                    double timestamp = i * opts.IntervalSec;
                    if (timestamp > duration) break;

                    _processedFrames = i;
                    int pct = (int)((double)i / Math.Max(_totalFrames, 1) * 100);
                    UpdateProgress(pct, timestamp, duration);

                    string framePath = Path.Combine(tempDir, $"frame_{i:D4}.jpg");
                    bool extracted = await ExtractFrameAtAsync(_videoPath, timestamp, framePath, ct);
                    if (!extracted) continue;

                    long frameKb = new System.IO.FileInfo(framePath).Length / 1024;
                    // Crni kadar (< 2KB) — preskacemo tiho, ne zagadjujemo log
                    if (frameKb < 2)
                    {
                        try { File.Delete(framePath); } catch { }
                        continue;
                    }

                    // Qwen analiza
                    SetStatus(LanguageManager.F("lx_analysing_the_frame_at_d8852", FormatTime(timestamp), i + 1, _totalFrames), "#FF9800");
                    string prompt = BuildReviewPrompt(opts.CheckCuts, opts.CheckQuality, opts.CheckLogic,
                                                      opts.CheckRepeat, opts.CheckFreeze, prevDesc);
                    string raw = null;
                    using var qwenTimeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
                    qwenTimeout.CancelAfter(TimeSpan.FromSeconds(180));
                    try
                    {
                        var (qwenResponse, qwenError) = await _ollama.VisionAsyncEx(framePath, prompt, model, qwenTimeout.Token);
                        raw = qwenResponse;
                        if (!string.IsNullOrEmpty(qwenError) && qwenError != "User cancelled the analysis")
                            AddFinding(FindingItem.Info("—", $"   ⚠ Frame {FormatTime(timestamp)}: {qwenError}"));
                    }
                    catch (OperationCanceledException)
                    {
                        ct.ThrowIfCancellationRequested();
                    }

                    try { File.Delete(framePath); } catch { }
                    if (string.IsNullOrWhiteSpace(raw)) continue;

                    var parsed = ParseReviewResponse(raw, timestamp);
                    if (parsed != null)
                    {
                        totalScore += parsed.ScoreValue;
                        scoredFrames++;
                        prevDesc = parsed.SceneDescription;
                        frameResults.Add((timestamp, parsed.SceneDescription, raw, parsed));
                    }
                }

                // ── Grupisi frameove u scene i prikazi ih ────────────────────
                SetProgress(90, LanguageManager.T("loc_grouping_scenes"));
                var sceneGroups = GroupIntoScenes(frameResults);

                int problemCount = 0;
                foreach (var group in sceneGroups)
                {
                    // Formati timestamp opseg: "00:04 – 00:12"
                    string tsRange = group.Count == 1
                        ? FormatTime(group[0].ts)
                        : $"{FormatTime(group[0].ts)} – {FormatTime(group[^1].ts)}";

                    // Opis scene — uzmi najduzi / najkonkretniji
                    string sceneDesc = group
                        .Where(f => !string.IsNullOrEmpty(f.desc))
                        .OrderByDescending(f => f.desc?.Length ?? 0)
                        .FirstOrDefault().desc ?? "—";

                    // Problemi iz svih frameova u grupi — deduplikacija po tipu
                    var allProblems = group
                        .Where(f => f.parsed?.HasProblems == true)
                        .SelectMany(f => f.parsed.Problems)
                        .GroupBy(p => p.type)
                        .Select(g => g.OrderByDescending(p => p.severity == "high" ? 2 : p.severity == "medium" ? 1 : 0).First())
                        .ToList();

                    // Prikaz grupe — uvek pokazujemo sta se vidi, cak i ako nema problema
                    double avgGroupScore = group
                        .Where(f => f.parsed != null)
                        .Average(f => f.parsed.ScoreValue);
                    string scoreIcon = avgGroupScore >= 8 ? "🟢" : avgGroupScore >= 6 ? "🟡" : "🔴";

                    int frameCount = group.Count;
                    string frameLabel = frameCount == 1 ? "1 frame" : $"{frameCount} frames";

                    if (allProblems.Count == 0)
                    {
                        // Scena OK — kratki info zapis
                        AddFinding(FindingItem.Info(tsRange,
                            $"{scoreIcon} {sceneDesc} ({frameLabel}, score {avgGroupScore:F0}/10)"));
                    }
                    else
                    {
                        // Scena ima probleme — detaljni prikaz
                        problemCount++;
                        string icon = allProblems[0].type switch
                        {
                            "cut"         => "✂️",
                            "quality"     => "🔍",
                            "logic"       => "🤔",
                            "repeat"      => "🔁",
                            "freeze"      => "🧊",
                            "composition" => "📐",
                            "color"       => "🎨",
                            _             => "⚠️"
                        };
                        string title = allProblems[0].type switch
                        {
                            "cut"         => "Cut / jump cut",
                            "quality"     => "Frame quality",
                            "logic"       => "Illogical transition",
                            "repeat"      => "Repetition",
                            "freeze"      => "Frozen frame",
                            "composition" => "Poor composition",
                            "color"       => "Inconsistent colors",
                            _             => "Problem"
                        };

                        string problemDesc = string.Join("\n",
                            allProblems.Select(p =>
                            {
                                string sev = p.severity == "high" ? "🔴 Serious" :
                                             p.severity == "medium" ? "🟡 Noticeable" : "🟢 Minor";
                                return $"{sev}: {p.desc}";
                            }));

                        string severity = allProblems.Any(p => p.severity == "high") ? "high" :
                                          allProblems.Any(p => p.severity == "medium") ? "medium" : "low";

                        AddFinding(new FindingItem
                        {
                            Timestamp      = tsRange,
                            TimestampAcc   = $"Frames {tsRange}",
                            TimeSeconds    = group[0].ts,
                            Icon           = icon,
                            Title          = $"{title} — {sceneDesc} ({frameLabel})",
                            Description    = problemDesc,
                            Severity       = severity,
                            CanNavigate    = Visibility.Visible,
                            GoToAcc        = $"Go to {FormatTime(group[0].ts)}",
                            BackgroundColor = new SolidColorBrush(severity == "high"
                                ? Color.FromArgb(80, 183, 28, 28)
                                : severity == "medium"
                                ? Color.FromArgb(80, 230, 81, 0)
                                : Color.FromArgb(60, 33, 33, 33))
                        });
                    }

                    // Freeze provera za grupu
                    if (opts.CheckFreeze && group.Count >= 2)
                    {
                        bool frozen = await CheckFreezeAsync(_videoPath, group[^1].ts, opts.IntervalSec, ct);
                        if (frozen)
                        {
                            problemCount++;
                            AddFinding(FindingItem.Problem(tsRange, group[0].ts,
                                "🧊 Frozen frame",
                                $"Frames {tsRange} look identical — possible frozen frame error."));
                        }
                    }
                }

                // Ponavljanja
                var forRepeat = frameResults.Select(f => (f.ts, f.desc, f.raw)).ToList();
                if (opts.CheckRepeat)
                    DetectRepetitions(forRepeat, ref problemCount);

                // Zakljucak
                SetProgress(100, "Analysis complete.");
                double avgScore = scoredFrames > 0 ? totalScore / scoredFrames : 0;
                string grade    = LanguageManager.T(avgScore >= 8 ? "lx_grade_excellent" : avgScore >= 6 ? "lx_grade_good" : avgScore >= 4 ? "lx_grade_average" : "lx_grade_poor");
                string gradeIcon = avgScore >= 8 ? "🏆" : avgScore >= 6 ? "👍" : avgScore >= 4 ? "⚠️" : "❌";

                AddFinding(FindingItem.Summary(FormatTime(duration),
                    $"{gradeIcon} Analysis complete — {problemCount} problems in {sceneGroups.Count} scenes\n" +
                    $"   Average score: {avgScore:F1}/10 ({grade}) | Analyzed: {scoredFrames}/{_totalFrames} frames"));

                // Ekstrakcija teksta iz videa putem Qwen OCR
                // A second full pass over the video, so only when asked for.
                if (opts.ReadText)
                    await TryExtractLyricsWithQwen(_videoPath, model, duration, ct);

                txtProblemCount.Text       = LanguageManager.F("lx_problems_223c8", problemCount);
                badgeProblems.Visibility   = problemCount > 0 ? Visibility.Visible : Visibility.Collapsed;
                txtScoreLabel.Text         = LanguageManager.F("lx_score_f_10455", avgScore);
                badgeScore.Visibility      = Visibility.Visible;
                badgeScore.Background      =
                    avgScore >= 7 ? ThemeBrushes.ApplyBrush :
                    avgScore >= 5 ? ThemeBrushes.WarningBrush :
                                    ThemeBrushes.CancelBrush;
                txtScoreLabel.Foreground   = ThemeBrushes.ButtonTextBrush;

                SetStatus(
                    LanguageManager.F("lx_done_problems_score_f_6bc92", problemCount, avgScore, grade),
                    avgScore >= 7 ? "#00E676" : avgScore >= 5 ? "#FF9800" : "#FF5722");
            }
            finally
            {
                try { Directory.Delete(tempDir, true); } catch { }
            }
        }

        // ── Prompt za Qwen2-VL ────────────────────────────────────────────────
        private static string BuildReviewPrompt(
            bool checkCuts, bool checkQuality, bool checkLogic,
            bool checkRepeat, bool checkFreeze, string prevSceneDesc)
        {
            var sb = new StringBuilder();
            sb.AppendLine("You are an experienced video editor. You are analyzing one frame from a video.");
            sb.AppendLine("Respond EXCLUSIVELY in this JSON format (no markdown, no text outside JSON):\n");
            sb.AppendLine("{");
            sb.AppendLine("  \"score\": 7,");
            sb.AppendLine("  \"scene\": \"Child runs through a sunny park\",");
            sb.AppendLine("  \"problems\": [");
            sb.AppendLine("    {\"type\": \"quality\", \"severity\": \"high\", \"description\": \"Frame is too dark, faces are barely distinguishable from the background\"},");
            sb.AppendLine("    {\"type\": \"cut\", \"severity\": \"medium\", \"description\": \"Abrupt scene change with no visual logic\"}");
            sb.AppendLine("  ]");
            sb.AppendLine("}\n");
            sb.AppendLine("REQUIRED for the \"scene\" field:");
            sb.AppendLine("- Describe WHO or WHAT is visible in the frame (e.g. 'Child sits on a bench in the park')");
            sb.AppendLine("- Mention the lighting and mood (e.g. 'sunny', 'dark', 'hazy')");
            sb.AppendLine("- If the frame is empty/black/technical, state it clearly (e.g. 'Black frame — intro')");
            sb.AppendLine("- Write in English, clearly and concretely, 5-10 words");
            sb.AppendLine("\nProblems to check:");
            if (checkCuts)    sb.AppendLine("- cut: abrupt or illogical frame change, jump cut, disconnected motion");
            if (checkQuality) sb.AppendLine("- quality: blurriness, overexposure, darkness, poor focus, compression artifacts");
            if (checkLogic)   sb.AppendLine("- logic: the scene makes no sense in context (e.g. indoors then outdoors with no transition)");
            if (checkRepeat)  sb.AppendLine("- repeat: visually identical or nearly identical to the previous scene");
            if (checkFreeze)  sb.AppendLine("- freeze: static image for too long — looks like a frozen frame error");
            sb.AppendLine("- composition: poor framing, face/body cut off, tilted horizon");
            sb.AppendLine("- color: inconsistent color correction compared to surrounding frames");
            sb.AppendLine("\nFor \"description\" of each problem: write in English, concretely explain WHAT the problem is in this frame.");
            sb.AppendLine("Examples of good descriptions:");
            sb.AppendLine("  ✅ 'Subject is cut off on the right side of the frame, head not visible'");
            sb.AppendLine("  ✅ 'Scene is too dark, subject\'s face barely visible'");
            sb.AppendLine("  ✅ 'Identical frame as 4 seconds earlier — repetition'");
            sb.AppendLine("  ❌ 'Frame is too dark' (too generic)");
            sb.AppendLine("  ❌ 'Poor quality' (too generic)");

            if (!string.IsNullOrEmpty(prevSceneDesc))
                sb.AppendLine($"\nThe previous frame was: \"{prevSceneDesc}\". Flag logical errors if this frame is not consistent.");

            sb.AppendLine("\nIf there are no problems, return an empty array: \"problems\": []");
            sb.AppendLine("Problem severity: low (minor) / medium (noticeable) / high (serious problem)");
            sb.AppendLine("score: 1-10 (overall frame quality for a music video)");

            return sb.ToString();
        }

        // ── Parsiranje odgovora ───────────────────────────────────────────────
        private static ReviewFrame ParseReviewResponse(string json, double timestamp)
        {
            try
            {
                json = System.Text.RegularExpressions.Regex.Replace(json, @"```json?\s*|\s*```", "").Trim();

                double score = 5;
                var sm = System.Text.RegularExpressions.Regex.Match(json, @"""score""\s*:\s*([\d.]+)");
                if (sm.Success) double.TryParse(sm.Groups[1].Value,
                    System.Globalization.NumberStyles.Any,
                    System.Globalization.CultureInfo.InvariantCulture, out score);

                string scene = "";
                var scm = System.Text.RegularExpressions.Regex.Match(json, @"""scene""\s*:\s*""([^""]+)""");
                if (scm.Success) scene = scm.Groups[1].Value;

                // Izvuci sve probleme iz array-a
                var problems = new List<(string type, string severity, string desc)>();
                var probBlock = System.Text.RegularExpressions.Regex.Match(
                    json, @"""problems""\s*:\s*\[(.*?)\]",
                    System.Text.RegularExpressions.RegexOptions.Singleline);

                if (probBlock.Success && probBlock.Groups[1].Value.Trim().Length > 2)
                {
                    var typeMatches = System.Text.RegularExpressions.Regex.Matches(
                        probBlock.Groups[1].Value, @"""type""\s*:\s*""([^""]+)""");
                    var sevMatches  = System.Text.RegularExpressions.Regex.Matches(
                        probBlock.Groups[1].Value, @"""severity""\s*:\s*""([^""]+)""");
                    var descMatches = System.Text.RegularExpressions.Regex.Matches(
                        probBlock.Groups[1].Value, @"""description""\s*:\s*""([^""]+)""");

                    int n = Math.Min(typeMatches.Count, Math.Min(sevMatches.Count, descMatches.Count));
                    for (int i = 0; i < n; i++)
                        problems.Add((typeMatches[i].Groups[1].Value,
                                      sevMatches[i].Groups[1].Value,
                                      descMatches[i].Groups[1].Value));
                }

                return new ReviewFrame
                {
                    Timestamp        = timestamp,
                    ScoreValue       = score,
                    SceneDescription = scene,
                    Problems         = problems
                };
            }
            catch { return null; }
        }

        // ── Freeze detekcija (pixel diff dva uzastopna frejma) ────────────────
        private async Task<bool> CheckFreezeAsync(
            string videoPath, double timestamp, int interval, CancellationToken ct)
        {
            if (timestamp < interval) return false;
            string f1 = Path.Combine(Path.GetTempPath(), $"freeze_a_{Guid.NewGuid():N}.png");
            string f2 = Path.Combine(Path.GetTempPath(), $"freeze_b_{Guid.NewGuid():N}.png");
            try
            {
                bool ok1 = await ExtractFrameAtAsync(videoPath, timestamp - interval, f1, ct);
                bool ok2 = await ExtractFrameAtAsync(videoPath, timestamp, f2, ct);
                if (!ok1 || !ok2) return false;

                long sz1 = new FileInfo(f1).Length;
                long sz2 = new FileInfo(f2).Length;
                // Heuristic: if PNG files are identical sizes +/- 2%, probably the same frame
                double diff = Math.Abs(sz1 - sz2) / (double)Math.Max(sz1, 1);
                return diff < 0.02;
            }
            catch { return false; }
            finally
            {
                try { File.Delete(f1); } catch { }
                try { File.Delete(f2); } catch { }
            }
        }

        // ── Detekcija ponavljanja scena ───────────────────────────────────────
        // Ekstrakcija teksta iz videa putem Qwen2-VL
        // Qwen cita tekst direktno iz frameova — ne treba spoljni SRT fajl
        private async Task TryExtractLyricsWithQwen(string videoPath, string model, double duration, CancellationToken ct)
        {
            AddFinding(FindingItem.Info("—", "📝 Extracting text from video (Qwen reads lyrics from frames)..."));

            string tempDir2 = Path.Combine(Path.GetTempPath(), $"UVE_Lyrics_{Guid.NewGuid():N}");
            Directory.CreateDirectory(tempDir2);

            try
            {
                // Uzimamo frame na svakih 5 sekundi — dovoljno za tekst koji stoji par sekundi
                double interval = 5.0;
                int total = (int)(duration / interval);
                var detectedLines = new List<string>();
                string lastText = "";

                for (int i = 0; i <= total; i++)
                {
                    ct.ThrowIfCancellationRequested();

                    double ts = i * interval;
                    if (ts > duration) break;

                    string framePath = Path.Combine(tempDir2, $"lyric_{i:D4}.jpg");
                    bool ok = await ExtractFrameAtAsync(videoPath, ts, framePath, ct);
                    if (!ok || !File.Exists(framePath) || new FileInfo(framePath).Length < 1000) continue;

                    string prompt =
                        "Look at this video frame. Is there any text visible (lyrics, subtitles, captions)? " +
                        "If yes, respond with ONLY the text you see, exactly as written, nothing else. " +
                        "If no text is visible, respond with exactly: NONE";

                    string raw = null;
                    try
                    {
                        using var lyrCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                        lyrCts.CancelAfter(TimeSpan.FromSeconds(60));
                        (raw, _) = await _ollama.VisionAsyncEx(framePath, prompt, model, lyrCts.Token);
                    }
                    catch (Exception swallowed) { AppLog.Error("Video review: vision AI on a frame", swallowed); }   // v1.4: was silent

                    try { File.Delete(framePath); } catch { }

                    if (string.IsNullOrWhiteSpace(raw) || raw.Trim() == "NONE") continue;

                    string line = raw.Trim();
                    // Deduplikacija — ne dodaj isti tekst dva puta za redom
                    if (line != lastText && line.Length > 2)
                    {
                        detectedLines.Add($"[{FormatTime(ts)}] {line}");
                        lastText = line;
                    }
                }

                if (detectedLines.Count == 0)
                {
                    AddFinding(FindingItem.Info("—",
                        "ℹ Qwen did not find any text in the frame. The video may not have on-screen captions/lyrics."));
                    return;
                }

                AddFinding(FindingItem.Info("—", $"📝 Found text in {detectedLines.Count} frames:"));
                foreach (string line in detectedLines)
                    AddFinding(FindingItem.Info("—", $"   {line}"));
            }
            finally
            {
                try { Directory.Delete(tempDir2, true); } catch { }
            }
        }

        // Grupisanje uzastopnih frameova koji vizuelno cine istu scenu
        private static List<List<(double ts, string desc, string raw, ReviewFrame parsed)>> GroupIntoScenes(
            List<(double ts, string desc, string raw, ReviewFrame parsed)> frames)
        {
            var groups = new List<List<(double ts, string desc, string raw, ReviewFrame parsed)>>();
            if (frames.Count == 0) return groups;

            var current = new List<(double ts, string desc, string raw, ReviewFrame parsed)> { frames[0] };

            for (int i = 1; i < frames.Count; i++)
            {
                string prevDesc = frames[i - 1].desc ?? "";
                string currDesc = frames[i].desc ?? "";

                // Scena je "ista" ako su opisi vizuelno slicni (jaccard slicnost > 0.45)
                // ili ako je razmak manji od 4 sekunde i nema problema u prethodnom
                double sim = SceneSimilarity(prevDesc, currDesc);
                double gap = frames[i].ts - frames[i - 1].ts;
                bool sameScene = sim > 0.45 || (gap <= 4.0 && sim > 0.25);

                // Ako je novi kadar crni/prazan ili tehnicki, pripoji prethodnoj grupi
                bool isEmpty = string.IsNullOrWhiteSpace(currDesc) ||
                               currDesc.ToLower().Contains("crni kadar") ||
                               currDesc.ToLower().Contains("black frame") ||
                               currDesc.ToLower().Contains("no visible");
                if (isEmpty) sameScene = true;

                // Grupa ne sme biti veca od 6 kadra (max ~12 sekundi)
                if (sameScene && current.Count < 6)
                    current.Add(frames[i]);
                else
                {
                    groups.Add(current);
                    current = new List<(double ts, string desc, string raw, ReviewFrame parsed)> { frames[i] };
                }
            }
            groups.Add(current);
            return groups;
        }

        /// <summary>
        /// A scene counts as repeated when it comes BACK: frame j looks like an earlier frame i
        /// (at least 20 s before), and something different was shown in between. Each repeat
        /// is reported once, and neighbouring frames of the same returning scene are joined into
        /// one finding. Before, every similar pair was reported, so a long meadow shot gave
        /// dozens of "Repeated scene" lines (98 "problems" for a 10-minute film).
        /// </summary>
        private void DetectRepetitions(
            List<(double ts, string desc, string raw)> frames, ref int problemCount)
        {
            const double MinGap = 20;
            int groupStart = -1, groupEnd = -1, groupRef = -1;

            void Flush(ref int count)
            {
                if (groupStart < 0) return;
                count++;
                string range = groupStart == groupEnd
                    ? FormatTime(frames[groupStart].ts)
                    : $"{FormatTime(frames[groupStart].ts)} – {FormatTime(frames[groupEnd].ts)}";
                AddFinding(FindingItem.Problem(
                    range, frames[groupStart].ts,
                    LanguageManager.T("loc_scene_repeat"),
                    $"Looks like the scene at {FormatTime(frames[groupRef].ts)} — the same kind of shot comes back."));
                groupStart = groupEnd = groupRef = -1;
            }

            for (int j = 0; j < frames.Count; j++)
            {
                int match = -1;
                if (!string.IsNullOrEmpty(frames[j].desc))
                {
                    for (int i = 0; i < j - 1; i++)
                    {
                        if (frames[j].ts - frames[i].ts < MinGap) break;
                        if (string.IsNullOrEmpty(frames[i].desc)) continue;
                        if (SceneSimilarity(frames[i].desc, frames[j].desc) <= 0.75) continue;
                        // something different must have been shown in between
                        bool leftAndCameBack = false;
                        for (int k = i + 1; k < j && !leftAndCameBack; k++)
                            leftAndCameBack = SceneSimilarity(frames[k].desc, frames[j].desc) <= 0.5;
                        if (leftAndCameBack) { match = i; break; }
                    }
                }

                if (match >= 0 && groupStart >= 0 && groupEnd == j - 1)
                    groupEnd = j;                       // the same returning scene continues
                else
                {
                    Flush(ref problemCount);
                    if (match >= 0) { groupStart = groupEnd = j; groupRef = match; }
                }
            }
            Flush(ref problemCount);
        }

        private static double SceneSimilarity(string a, string b)
        {
            if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b)) return 0;
            var wa = a.ToLower().Split(' ', StringSplitOptions.RemoveEmptyEntries).ToHashSet();
            var wb = b.ToLower().Split(' ', StringSplitOptions.RemoveEmptyEntries).ToHashSet();
            int common = wa.Intersect(wb).Count();
            return (double)common / Math.Max(Math.Max(wa.Count, wb.Count), 1);
        }

        // ── FFmpeg helpers ────────────────────────────────────────────────────
        private async Task<bool> ExtractFrameAtAsync(
            string videoPath, double timestamp, string outputPath, CancellationToken ct)
        {
            try
            {
                // Brisi stari output ako postoji
                if (File.Exists(outputPath)) File.Delete(outputPath);

                // -ss PRIJE -i = input seeking (brzo, bez dekodiranja cijelog videa)
                // Za timestamp=0 koristimo 0 direktno — novije verzije FFmpeg-a to podrzavaju
                string tsStr = timestamp.ToString("F3", System.Globalization.CultureInfo.InvariantCulture);

                string args = $"-nostdin -y -ss {tsStr} -i \"{videoPath}\" " +
                              $"-vframes 1 -vf scale=640:360 -q:v 2 \"{outputPath}\"";

                var psi = new ProcessStartInfo(_ffmpegPath, args)
                {
                    CreateNoWindow         = true,
                    UseShellExecute        = false,
                    RedirectStandardError  = true,   // MORA se citati asinhrono — inace deadlock
                    RedirectStandardOutput = true
                };

                using var proc = Process.Start(psi);
                if (proc == null)
                {
                    AddFinding(FindingItem.Info("—", "   ❌ Process.Start returned null — ffmpeg did not start"));
                    return false;
                }

                // CRITICAL: read stderr ASYNCHRONOUSLY before WaitForExit
                // Bez ovoga, ako FFmpeg ispise vise od ~4KB na stderr, buffer se blokira
                // i WaitForExit nikad ne vraca — beskonacni deadlock!
                var stderrTask = proc.StandardError.ReadToEndAsync();
                var stdoutTask = proc.StandardOutput.ReadToEndAsync();

                // Timeout 15s
                using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                timeoutCts.CancelAfter(TimeSpan.FromSeconds(15));
                try
                {
                    await proc.WaitForExitAsync(timeoutCts.Token);
                }
                catch (OperationCanceledException)
                {
                    try { proc.Kill(entireProcessTree: true); } catch { }
                    ct.ThrowIfCancellationRequested(); // propagiraj samo ako je korisnik otkazao
                    AddFinding(FindingItem.Info("—", $"   ⏱ FFmpeg timeout (15s) na {tsStr}s"));
                    return false;
                }

                string stderr = await stderrTask;

                // Log stderr samo ako ima gresaka (FFmpeg uvijek nesto pise na stderr — normalno)
                if (proc.ExitCode != 0 && !string.IsNullOrWhiteSpace(stderr))
                {
                    // Uzmi zadnju liniju — tamo je obicno kljucna greska
                    string lastLine = stderr.Trim().Split('\n').LastOrDefault(l => l.Contains("Error") || l.Contains("Invalid") || l.Contains("error")) ?? "";
                    if (!string.IsNullOrEmpty(lastLine))
                        AddFinding(FindingItem.Info("—", $"   FFmpeg stderr: {lastLine.Trim()}"));
                }

                bool valid = proc.ExitCode == 0
                             && File.Exists(outputPath)
                             && new FileInfo(outputPath).Length > 512; // JPG < 512B = prazan/korumpiran

                if (!valid && proc.ExitCode == 0 && File.Exists(outputPath))
                    AddFinding(FindingItem.Info("—", $"   ⚠ File exists but is too small ({new FileInfo(outputPath).Length}B) — ignoring"));

                return valid;
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex)
            {
                AddFinding(FindingItem.Info("—", $"   ❌ ExtractFrame error: {ex.Message}"));
                return false;
            }
        }

        private async Task<double> GetVideoDurationAsync(string videoPath, CancellationToken ct)
        {
            try
            {
                string ffprobeDir = Path.GetDirectoryName(_ffmpegPath)!;
                string ffprobe    = Path.Combine(ffprobeDir, "ffprobe.exe");
                if (!File.Exists(ffprobe))
                    ffprobe = Path.Combine(ffprobeDir, "ffprobe");  // Linux fallback

                if (!File.Exists(ffprobe))
                    return await GetDurationViaffmpegAsync(videoPath, ct);

                string args = $"-v error -show_entries format=duration " +
                              $"-of default=noprint_wrappers=1:nokey=1 \"{videoPath}\"";

                var psi = new ProcessStartInfo(ffprobe, args)
                {
                    CreateNoWindow         = true,
                    UseShellExecute        = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError  = true
                };
                using var proc  = Process.Start(psi);
                // ASINHRONO citanje — sprjecava deadlock
                var stdoutTask  = proc!.StandardOutput.ReadToEndAsync();
                var stderrTask  = proc.StandardError.ReadToEndAsync();
                await proc.WaitForExitAsync(ct);
                string output   = await stdoutTask;

                if (double.TryParse(output.Trim(),
                    System.Globalization.NumberStyles.Any,
                    System.Globalization.CultureInfo.InvariantCulture, out double d))
                    return d;
            }
            catch (Exception swallowed) { AppLog.Error("Video review: reading the video length", swallowed); }   // v1.4: was silent
            return await GetDurationViaffmpegAsync(videoPath, ct);
        }

        private async Task<double> GetDurationViaffmpegAsync(string videoPath, CancellationToken ct)
        {
            try
            {
                // -i bez outputa vraca gresku ali Duration je u stderr
                var psi = new ProcessStartInfo(_ffmpegPath, $"-i \"{videoPath}\"")
                {
                    CreateNoWindow         = true,
                    UseShellExecute        = false,
                    RedirectStandardError  = true,
                    RedirectStandardOutput = true
                };
                using var proc   = Process.Start(psi);
                // Citaj stderr ASINHRONO — sprjecava deadlock
                var stderrTask   = proc!.StandardError.ReadToEndAsync();
                var stdoutTask   = proc.StandardOutput.ReadToEndAsync();
                await proc.WaitForExitAsync(ct);
                string stderr    = await stderrTask;
                var m = System.Text.RegularExpressions.Regex.Match(
                    stderr, @"Duration:\s*(\d+):(\d+):(\d+)\.(\d+)");
                if (m.Success)
                    return int.Parse(m.Groups[1].Value) * 3600
                         + int.Parse(m.Groups[2].Value) * 60
                         + int.Parse(m.Groups[3].Value)
                         + int.Parse(m.Groups[4].Value) / 100.0;
            }
            catch (Exception swallowed) { AppLog.Error("Video review: reading a timestamp", swallowed); }   // v1.4: was silent
            return 0;
        }

        private async Task<string> DetectQwenModelAsync()
        {
            string best = await FrameDescriber.FindModelAsync();
            if (best != null && best.StartsWith("qwen", StringComparison.OrdinalIgnoreCase)) return best;
            foreach (string name in new[] { "qwen2.5vl", "qwen2-vl", "qwen2.5-vl" })
                if (await _ollama.IsModelAvailable(name)) return name;
            return null;
        }

        // ── UI helpers ────────────────────────────────────────────────────────
        private void SetStatus(string msg, string hex = "#FF9800")
        {
            txtStatus.Text       = msg;
            txtStatus.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        }

        private void UpdateProgress(int pct, double currentTs, double totalDuration)
        {
            pbProgress.Value = pct;
            txtPct.Text      = $"{pct}%";

            txtFrameCounter.Text = LanguageManager.F("lx_frame_a1bdc", _processedFrames, _totalFrames, FormatTime(currentTs), FormatTime(totalDuration));

            if (_processedFrames >= 2)
            {
                double elapsed  = (DateTime.Now - _analysisStartTime).TotalSeconds;
                double perFrame = elapsed / _processedFrames;
                int remaining   = _totalFrames - _processedFrames;
                double etaSec   = perFrame * remaining;

                txtETA.Text = etaSec > 60
                    ? LanguageManager.F("lx_eta_min", (int)(etaSec / 60), (int)(etaSec % 60))
                    : LanguageManager.F("lx_eta_sec", (int)etaSec);
            }
            else
            {
                txtETA.Text = LanguageManager.T("lx_reading_the_length_7cfb8");
            }

            txtStatus.Text = LanguageManager.F("lx_analysing_the_frame_at_27c1d", FormatTime(currentTs));
        }

        private void SetProgress(int pct, string statusMsg = null)
        {
            pbProgress.Value = pct;
            txtPct.Text      = $"{pct}%";
            if (statusMsg != null) SetStatus(statusMsg);
        }

        private void AddFinding(FindingItem item)
        {
            _findings.Add(item);
        }

        private static string FormatTime(double seconds)
        {
            var ts = TimeSpan.FromSeconds(seconds);
            return ts.Hours > 0
                ? $"{ts.Hours:D2}:{ts.Minutes:D2}:{ts.Seconds:D2}"
                : $"{ts.Minutes:D2}:{ts.Seconds:D2}";
        }
    }

    // ── Data modeli ───────────────────────────────────────────────────────────

    internal class ReviewFrame
    {
        public double   Timestamp        { get; set; }
        public double   ScoreValue       { get; set; }
        public string   SceneDescription { get; set; }
        public List<(string type, string severity, string desc)> Problems { get; set; } = new();
        public bool     HasProblems      => Problems?.Count > 0;

        public FindingItem ToFinding()
        {
            if (!HasProblems) return null;
            var p    = Problems[0]; // prvi problem kao glavni
            string icon = p.type switch
            {
                "cut"         => "✂️",
                "quality"     => "🔍",
                "logic"       => "🤔",
                "repeat"      => "🔁",
                "freeze"      => "🧊",
                "composition" => "📐",
                "color"       => "🎨",
                _             => "⚠️"
            };
            string title = p.type switch
            {
                "cut"         => "Cut / jump cut",
                "quality"     => "Frame quality",
                "logic"       => "Illogical transition",
                "repeat"      => "Repetition",
                "freeze"      => "Frozen frame",
                "composition" => "Poor composition",
                "color"       => "Inconsistent colors",
                _             => "Problem"
            };

            // Naslov: tip problema + opis scene u zagradi
            string sceneCtx = !string.IsNullOrWhiteSpace(SceneDescription)
                ? $" — {SceneDescription}"
                : "";

            // Each problem on a separate line, with severity
            string allDesc = string.Join("\n",
                Problems.Select(x =>
                {
                    string sev = x.severity switch
                    {
                        "high"   => "🔴 Serious",
                        "medium" => "🟡 Noticeable",
                        "low"    => "🟢 Minor",
                        _        => "⚪"
                    };
                    return $"{sev}: {x.desc}";
                }));

            return new FindingItem
            {
                Timestamp      = FormatTime(Timestamp),
                TimestampAcc   = $"Timestamp {FormatTime(Timestamp)}",
                TimeSeconds    = Timestamp,
                Icon           = icon,
                Title          = title + sceneCtx,
                Description    = allDesc,
                Severity       = p.severity,
                CanNavigate    = Visibility.Visible,
                GoToAcc        = $"Go to {FormatTime(Timestamp)}",
                BackgroundColor = new SolidColorBrush(p.severity == "high"
                    ? Color.FromArgb(80, 183, 28, 28)
                    : p.severity == "medium"
                    ? Color.FromArgb(80, 230, 81, 0)
                    : Color.FromArgb(60, 33, 33, 33))
            };
        }

        private static string FormatTime(double s)
        {
            var ts = TimeSpan.FromSeconds(s);
            return ts.Hours > 0
                ? $"{ts.Hours:D2}:{ts.Minutes:D2}:{ts.Seconds:D2}"
                : $"{ts.Minutes:D2}:{ts.Seconds:D2}";
        }
    }

    internal class ReviewOptions
    {
        public bool CheckCuts    { get; set; }
        public bool CheckQuality { get; set; }
        public bool CheckLogic   { get; set; }
        public bool CheckRepeat  { get; set; }
        public bool CheckFreeze  { get; set; }
        public int  IntervalSec  { get; set; } = 5;
        public bool ReadText     { get; set; }
    }

    public class FindingItem
    {
        public string  Timestamp       { get; set; }
        public string  TimestampAcc    { get; set; }
        public double  TimeSeconds     { get; set; }
        public string  Icon            { get; set; }
        public string  Title           { get; set; }
        public string  Description     { get; set; }
        public string  Severity        { get; set; }
        public Visibility CanNavigate  { get; set; } = Visibility.Collapsed;
        public string  GoToAcc         { get; set; }
        public Brush   BackgroundColor { get; set; }

        // v1.4: list items use ToString() as their screen-reader name (otherwise the class name is read)
        public override string ToString() =>
            string.Join(", ", new[] { TimestampAcc, Title, Description }.Where(s => !string.IsNullOrWhiteSpace(s)));

        public static FindingItem Problem(string ts, double seconds, string title, string desc) => new()
        {
            Timestamp       = ts,
            TimestampAcc    = $"Problem at {ts}",
            TimeSeconds     = seconds,
            Icon            = "⚠️",
            Title           = title,
            Description     = desc,
            Severity        = "medium",
            CanNavigate     = Visibility.Visible,
            GoToAcc         = $"Go to {ts}",
            BackgroundColor = new SolidColorBrush(Color.FromArgb(80, 183, 28, 28))
        };

        public static FindingItem Info(string ts, string msg) => new()
        {
            Timestamp       = ts,
            TimestampAcc    = $"Info {ts}",
            TimeSeconds     = 0,
            Icon            = "ℹ️",
            Title           = msg,
            Description     = "",
            CanNavigate     = Visibility.Collapsed,
            BackgroundColor = new SolidColorBrush(Color.FromArgb(60, 20, 20, 40))
        };

        public static FindingItem Summary(string ts, string msg) => new()
        {
            Timestamp       = ts,
            TimestampAcc    = $"Conclusion {ts}",
            TimeSeconds     = 0,
            Icon            = "📋",
            Title           = msg,
            Description     = "",
            CanNavigate     = Visibility.Collapsed,
            BackgroundColor = new SolidColorBrush(Color.FromArgb(80, 0, 80, 0))
        };
    }
}
