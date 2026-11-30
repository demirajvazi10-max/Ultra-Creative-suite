using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using UltraAccessibleKit.Mvvm;
using UltraRecord.Models;
using UltraRecord.Services;

namespace UltraRecord.ViewModels
{
    public class MainViewModel : ViewModelBase
    {
        public ObservableCollection<RecordingTrack> Tracks { get; } = new();

        public List<DeviceOption> InputDevices { get; }

        private RecordingTrack? _selectedTrack;
        public RecordingTrack? SelectedTrack
        {
            get => _selectedTrack;
            set => SetField(ref _selectedTrack, value);
        }

        private bool _isRecording;
        public bool IsRecording
        {
            get => _isRecording;
            set => SetField(ref _isRecording, value);
        }

        // Ready to record at once: Music\Ultra Record, until the user picks another folder.
        private string _outputFolder = System.IO.Path.Combine(
            System.Environment.GetFolderPath(System.Environment.SpecialFolder.MyMusic), "Ultra Record");
        public string OutputFolder
        {
            get => _outputFolder;
            set => SetField(ref _outputFolder, value);
        }

        private string _statusMessage = L.T("Ready. Add tracks if you need more, then start recording.");
        public string StatusMessage
        {
            get => _statusMessage;
            set => SetField(ref _statusMessage, value);
        }

        public RelayCommand AddTrackCommand { get; }
        public RelayCommand RemoveTrackCommand { get; }
        public RelayCommand StartCommand { get; }
        public RelayCommand StopCommand { get; }

        public MainViewModel()
        {
            InputDevices = AudioDeviceService.GetInputDevices();

            AddTrackCommand = new RelayCommand(_ => AddTrack());
            RemoveTrackCommand = new RelayCommand(_ => RemoveSelected(), _ => SelectedTrack != null && !IsRecording);
            StartCommand = new RelayCommand(_ => StartAll(), _ => CanStart());
            StopCommand = new RelayCommand(_ => StopAll(), _ => IsRecording);

            AddTrack();
        }

        private bool CanStart() =>
            !IsRecording && Tracks.Any(t => t.IsArmed) && !string.IsNullOrWhiteSpace(OutputFolder);

        public void AddTrack()
        {
            var track = new RecordingTrack { Name = L.F("Track {0}", Tracks.Count + 1) };
            Tracks.Add(track);
            SelectedTrack = track;
        }

        private void RemoveSelected()
        {
            if (SelectedTrack == null) return;
            Tracks.Remove(SelectedTrack);
            SelectedTrack = Tracks.FirstOrDefault();
        }

        private void StartAll()
        {
            foreach (var track in Tracks.Where(t => t.IsArmed))
                track.StartRecording(OutputFolder);

            IsRecording = true;
            StatusMessage = L.T("Recording all selected tracks...");
        }

        private void StopAll()
        {
            foreach (var track in Tracks)
                track.StopRecording();

            IsRecording = false;
            StatusMessage = L.F("Stopped. Files saved to: {0}", OutputFolder);
        }
    }
}
