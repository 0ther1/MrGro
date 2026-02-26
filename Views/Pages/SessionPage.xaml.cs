using MrGro.Core;
using MrGro.Resources;
using MrGro.ViewModels;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace MrGro.Views.Pages
{
    /// <summary>
    /// Interaction logic for SessionPage.xaml
    /// </summary>
    public partial class SessionPage : Page
    {
        public SessionPageViewModel ViewModel { get; private set; }

        public event EventHandler? NextClicked;

        public SessionPage(IEnumerable<Profile> profiles)
        {
            InitializeComponent();

            ViewModel = new(profiles);

            DataContext = ViewModel;
        }

        private void OnNextClick(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(ViewModel.GameDir))
            {
                MessageBox.Show(
                    Window.GetWindow(this),
                    Strings.SessionPage_EmptyGameDirError,
                    Strings.Common_Error,
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
                return;
            }

            NextClicked?.Invoke(this, EventArgs.Empty);
        }

        private void DataGrid_PreviewMouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            ViewModel.ProfilesViewModel.LoadProfile();
            e.Handled = true;
        }
    }
}
