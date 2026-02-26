using MrGro.Core;
using MrGro.Resources;
using MrGro.ViewModels;
using MrGro.Views.Pages;
using System.IO;
using System.Windows;

namespace MrGro.Views
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private MainViewModel viewModel;
        private SessionPage sessionPage;
        private FilesPage filesPage;
        private PackPage packPage;

        private DependencyCrawler crawler = new();

        private const string PROFILES_FILE = "profiles.bin";

        public MainWindow()
        {
            InitializeComponent();

            List<Profile> profiles = new();
            try
            {
                profiles = Profile.LoadProfiles(Path.Join(AppContext.BaseDirectory, PROFILES_FILE));
            }
            catch (Exception) { }

            viewModel = new();
            sessionPage = new(profiles);
            filesPage = new(crawler);
            packPage = new(viewModel.SetProgressValue, viewModel.SetProgressState);

            sessionPage.NextClicked += SessionPage_NextClicked;
            filesPage.BackClicked += (sender, e) => viewModel.CurrentPage = sessionPage;
            filesPage.NextClicked += FilesPage_NextClicked;
            packPage.BackClicked += (sender, e) => viewModel.CurrentPage = filesPage;
            packPage.BackToStartClicked += (sender, e) => viewModel.CurrentPage = sessionPage;

            viewModel.CurrentPage = sessionPage;

            DataContext = viewModel;
        }

        private void FilesPage_NextClicked(object? sender, EventArgs e)
        {
            packPage.Reset(filesPage.ViewModel.GetIncludedFiles());
            viewModel.CurrentPage = packPage;
        }

        private void SessionPage_NextClicked(object? sender, EventArgs e)
        {
            crawler.GameDir = sessionPage.ViewModel.GameDir;
            List<GroArchive> archives = new();

            List<string> badArchives = new();

            foreach (var path in sessionPage.ViewModel.ExcludeGrosViewModel.Gros)
            {
                try
                {
                    archives.Add(new GroArchive(path) { ExcludeArchive = true });
                }
                catch (Exception) 
                { 
                    badArchives.Add(path);
                }
            }

            foreach (var path in sessionPage.ViewModel.IncludeGrosViewModel.Gros)
            {
                try
                {
                    archives.Add(new GroArchive(path));
                }
                catch (Exception)
                {
                    badArchives.Add(path);
                }
            }

            if (badArchives.Count > 0)
            {
                MessageBox.Show(
                    this,
                    string.Format(Strings.MainWindow_GroLoadErrors, string.Join("\n", badArchives)),
                    Strings.Common_Warning,
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning
                );
            }

            foreach (var arch in crawler.GroArchives)
                arch.Close();

            crawler.GroArchives = archives;

            filesPage.Reset();
            viewModel.CurrentPage = filesPage;
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (sessionPage.ViewModel.ProfilesViewModel.ProfileListModified)
            {
                try
                {
                    Profile.SaveProfiles(Path.Join(AppContext.BaseDirectory, PROFILES_FILE), sessionPage.ViewModel.ProfilesViewModel.GetProfiles());
                }
                catch (Exception) { }
            }
        }
    }
}