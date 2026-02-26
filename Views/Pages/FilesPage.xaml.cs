using MrGro.Core;
using MrGro.Resources;
using MrGro.ViewModels;
using System.Windows;
using System.Windows.Controls;

namespace MrGro.Views.Pages
{
    /// <summary>
    /// Interaction logic for FilesPage.xaml
    /// </summary>
    public partial class FilesPage : Page
    {
        public FilesPageViewModel ViewModel { get; private set; }

        public event EventHandler? BackClicked;
        public event EventHandler? NextClicked;

        public FilesPage(DependencyCrawler crawler)
        {
            InitializeComponent();

            ViewModel = new FilesPageViewModel(crawler);
            DataContext = ViewModel;
        }

        public void Reset()
        {
            ViewModel.Reset();
        }

        private void OnBackClick(object sender, RoutedEventArgs e)
        {
            BackClicked?.Invoke(this, EventArgs.Empty);
        }

        private void OnNextClick(object sender, RoutedEventArgs e)
        {
            if (ViewModel.AllFiles.Count < 1)
            {
                MessageBox.Show(
                    Window.GetWindow(this),
                    Strings.FilesPage_NoFilesError,
                    Strings.Common_Error,
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
                return;
            }

            int missingCount = 0;
            bool hasIncluded = false;
            foreach (var vm in ViewModel.AllFiles)
            {
                if (vm.IsIncluded)
                {
                    hasIncluded = true;
                    if (vm.IsMissing)
                        missingCount++;
                }
            }

            if (!hasIncluded)
            {
                MessageBox.Show(
                    Window.GetWindow(this),
                    Strings.FilesPage_NoIncludedFilesError,
                    Strings.Common_Error,
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
                return;
            }

            if (missingCount > 0)
            {
                var res = MessageBox.Show(
                    Window.GetWindow(this),
                    string.Format(Strings.FilesPage_MissingFilesIncludedMessage, missingCount),
                    Strings.Common_Warning,
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question
                );

                if (res == MessageBoxResult.No) return;
            }

            NextClicked?.Invoke(this, EventArgs.Empty);
        }
    }
}
