using MrGro.Core;
using MrGro.Resources;
using MrGro.ViewModels;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Shell;

namespace MrGro.Views.Pages
{
    /// <summary>
    /// Interaction logic for PackPage.xaml
    /// </summary>
    public partial class PackPage : Page
    {
        private PackPageViewModel viewModel;

        public event EventHandler? BackClicked;
        public event EventHandler? BackToStartClicked;

        public PackPage(Action<double> setTaskbarProgressValue, Action<TaskbarItemProgressState> setTaskbarProgressState)
        {
            InitializeComponent();

            viewModel = new(setTaskbarProgressValue, setTaskbarProgressState);

            DataContext = viewModel;
        }

        public void Reset(List<ResourceFile> filesToPack)
        {
            viewModel.Progress = 0;
            viewModel.MaxProgress = 1;
            viewModel.Status = Strings.PackPage_StatusStart;
            viewModel.IsWorking = false;
            viewModel.IsFinished = false;
            viewModel.OutputGroPath = string.Empty;
            viewModel.FilesToPack = filesToPack;
        }

        private void OnBackClick(object sender, RoutedEventArgs e)
        {
            viewModel.Abort();
            BackClicked?.Invoke(this, EventArgs.Empty);
        }

        private void OnBackToStartClick(object sender, RoutedEventArgs e)
        {
            viewModel.Abort();
            BackToStartClicked?.Invoke(this, EventArgs.Empty);
        }
    }
}
