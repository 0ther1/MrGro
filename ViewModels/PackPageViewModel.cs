using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using MrGro.Core;
using MrGro.Resources;
using System.Media;
using System.Windows;
using System.Windows.Shell;

namespace MrGro.ViewModels
{
    /// <summary>
    /// Pack page view model.
    /// </summary>
    public partial class PackPageViewModel : ObservableObject
    {
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(CanStartStop))]
        [NotifyCanExecuteChangedFor(nameof(StartStopPackCommand))]
        private string outputGroPath = string.Empty;

        [ObservableProperty]
        private string status = string.Empty;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(ButtonText))]
        [NotifyPropertyChangedFor(nameof(CanGoBack))]
        [NotifyPropertyChangedFor(nameof(CanBrowseOutputGroPath))]
        [NotifyCanExecuteChangedFor(nameof(BrowseOutputGroPathCommand))]
        private bool isWorking = false;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(CanStartStop))]
        [NotifyPropertyChangedFor(nameof(CanBrowseOutputGroPath))]
        [NotifyPropertyChangedFor(nameof(CanGoBack))]
        [NotifyCanExecuteChangedFor(nameof(StartStopPackCommand))]
        [NotifyCanExecuteChangedFor(nameof(BrowseOutputGroPathCommand))]
        private bool isFinished = false;

        [ObservableProperty]
        private int progress = 0;

        [ObservableProperty]
        private int maxProgress = 0;

        public string ButtonText => IsWorking ? Strings.PackPage_AbortButton : Strings.PackPage_StartButton;

        private CancellationTokenSource? cancellationTokenSource;
        private Action<double> setTaskbarProgressValue;
        private Action<TaskbarItemProgressState> setTaskbarProgressState;

        public bool CanGoBack => !IsWorking && !IsFinished;

        public List<ResourceFile> FilesToPack
        {
            set
            {
                packer.Files = value;
            }
        }

        private GroPacker packer = new();

        private bool CanStartStop => !IsFinished && !string.IsNullOrWhiteSpace(OutputGroPath);
        public bool CanBrowseOutputGroPath => !IsWorking && !IsFinished;

        public PackPageViewModel(Action<double> setTaskbarProgressValue, Action<TaskbarItemProgressState> setTaskbarProgressState)
        {
            packer.ProgressUpdated += Packer_ProgressUpdated;
            packer.Finished += Packer_Finished;
            packer.Failed += Packer_Failed;

            this.setTaskbarProgressState = setTaskbarProgressState;
            this.setTaskbarProgressValue = setTaskbarProgressValue;
        }

        public void Abort()
        {
            cancellationTokenSource?.Cancel();
            cancellationTokenSource?.Dispose();
            cancellationTokenSource = null;

            setTaskbarProgressState(TaskbarItemProgressState.None);

            Status = Strings.PackPage_StatusAborted;

            CloseGros();
        }

        private void CloseGros()
        {
            foreach (var rf in packer.Files)
            {
                rf.GroEntry?.Archive.Close();
            }
        }

        private void Packer_Failed(object? sender, Exception e)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                IsWorking = false;
                setTaskbarProgressState(TaskbarItemProgressState.None);

                cancellationTokenSource?.Dispose();
                cancellationTokenSource = null;

                SystemSounds.Beep.Play();

                Status = string.Format(Strings.PackPage_StatusFailed, e.Message);

                CloseGros();
            });
        }

        private void Packer_Finished(object? sender, EventArgs e)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                IsWorking = false;
                IsFinished = true;
                setTaskbarProgressState(TaskbarItemProgressState.None);

                cancellationTokenSource?.Dispose();
                cancellationTokenSource = null;

                SystemSounds.Beep.Play();

                Status = Strings.PackPage_StatusFinished;

                CloseGros();
            });
        }

        private void Packer_ProgressUpdated(object? sender, int e)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                if (!IsWorking) return;

                Progress = e + 1;
                setTaskbarProgressValue((double)Progress / MaxProgress);
                Status = string.Format(Strings.PackPage_StatusPacking, Progress, packer.Files.Count);
            });
        }

        [RelayCommand(CanExecute = nameof(CanBrowseOutputGroPath))]
        private void BrowseOutputGroPath()
        {
            SaveFileDialog sfd = new()
            {
                Filter = Strings.Common_GroFilter,
            };
            if (sfd.ShowDialog() != true) return;

            OutputGroPath = sfd.FileName;
        }

        [RelayCommand(CanExecute = nameof(CanStartStop))]
        private void StartStopPack()
        {
            if (IsWorking)
            {
                Abort();
            }
            else
            {
                cancellationTokenSource?.Cancel();
                cancellationTokenSource?.Dispose();
                cancellationTokenSource = new();

                setTaskbarProgressValue(0);
                setTaskbarProgressState(TaskbarItemProgressState.Normal);

                Progress = 0;
                MaxProgress = packer.Files.Count;

                Task.Run(() => packer.Pack(OutputGroPath, cancellationTokenSource.Token));
            }

            IsWorking = !IsWorking;
        }
    }
}
