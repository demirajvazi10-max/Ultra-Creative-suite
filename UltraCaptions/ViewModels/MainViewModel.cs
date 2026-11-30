using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using UltraAccessibleKit.Mvvm;
using UltraCaptions.Models;
using UltraCaptions.Services;

namespace UltraCaptions.ViewModels
{
    public class MainViewModel : ViewModelBase
    {
        public ObservableCollection<CaptionEntry> Captions { get; } = new();

        private CaptionEntry? _selectedCaption;
        public CaptionEntry? SelectedCaption
        {
            get => _selectedCaption;
            set => SetField(ref _selectedCaption, value);
        }

        private string _mediaPath = "";
        public string MediaPath
        {
            get => _mediaPath;
            set => SetField(ref _mediaPath, value);
        }

        private string _statusMessage = L.T("Ready.");
        public string StatusMessage
        {
            get => _statusMessage;
            set => SetField(ref _statusMessage, value);
        }

        /// <summary>Whisper language code ("auto", "sr", "en"...).</summary>
        public string TranscribeLanguage { get; set; } = "auto";

        /// <summary>"local" (Whisper on this computer) or "groq" (online, whisper-large-v3).</summary>
        public string TranscribeEngine { get; set; } = "local";

        private bool _isBusy;
        public bool IsBusy
        {
            get => _isBusy;
            set => SetField(ref _isBusy, value);
        }

        public RelayCommand TranscribeCommand { get; }
        public RelayCommand NewCaptionCommand { get; }
        public RelayCommand DeleteCaptionCommand { get; }

        public MainViewModel()
        {
            TranscribeCommand = new RelayCommand(async _ => await TranscribeAsync(), _ => !IsBusy && !string.IsNullOrEmpty(MediaPath));
            NewCaptionCommand = new RelayCommand(_ => AddNewCaption());
            DeleteCaptionCommand = new RelayCommand(_ => DeleteSelected(), _ => SelectedCaption != null);
        }

        public void AddNewCaption(TimeSpan? start = null, TimeSpan? end = null)
        {
            var entry = new CaptionEntry
            {
                Start = start ?? TimeSpan.Zero,
                End = end ?? TimeSpan.Zero,
                Text = ""
            };
            Captions.Add(entry);
            SelectedCaption = entry;
        }

        private void DeleteSelected()
        {
            if (SelectedCaption == null) return;
            Captions.Remove(SelectedCaption);
            SelectedCaption = null;
        }

        private async Task TranscribeAsync()
        {
            if (string.IsNullOrEmpty(MediaPath)) return;

            IsBusy = true;
            StatusMessage = L.T("Transcribing with Whisper — this can take a while for longer files...");
            try
            {
                var progress = new Progress<string>(m => StatusMessage = m);   // raised on the UI thread
                var lines = TranscribeEngine == "groq"
                    ? await GroqTranscription.TranscribeAsync(MediaPath, progress, TranscribeLanguage)
                    : await AITranscription.TranscribeAsync(MediaPath, progress, TranscribeLanguage);
                Captions.Clear();
                foreach (var line in lines)
                    Captions.Add(line);

                StatusMessage = L.F("Transcription complete: {0} lines. Review and adjust timing as needed.", Captions.Count);
            }
            catch (Exception ex)
            {
                StatusMessage = L.F("Transcription failed: {0}", ex.Message);
            }
            finally
            {
                IsBusy = false;
            }
        }

        /// <summary>Imports an .srt file, or a .txt file with or without times (see TextScriptService).</summary>
        public void ImportFile(string path)
        {
            bool isSrt = path.EndsWith(".srt", StringComparison.OrdinalIgnoreCase)
                         || System.IO.File.ReadAllText(path).Contains("-->");
            bool hadTimes = true;
            var lines = isSrt ? SrtService.Import(path) : TextScriptService.Import(path, out hadTimes);

            Captions.Clear();
            foreach (var line in lines)
                Captions.Add(line);
            string name = System.IO.Path.GetFileName(path);
            StatusMessage = hadTimes
                ? L.F("Imported {0} lines from {1}.", Captions.Count, name)
                : L.F("Imported {0} lines from {1}. They have no times yet: play the media and mark each line with [ and ].", Captions.Count, name);
        }

        public void ExportSrt(string path)
        {
            SrtService.Export(path, Captions);
            StatusMessage = L.F("Exported {0} lines to {1}.", Captions.Count, System.IO.Path.GetFileName(path));
        }
    }
}
