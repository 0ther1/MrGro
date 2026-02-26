using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using MrGro.Core;
using MrGro.Extensions;
using MrGro.Resources;
using System.Collections.ObjectModel;
using System.IO;
using System.Windows;

namespace MrGro.ViewModels
{
    /// <summary>
    /// View model for SessionPage
    /// </summary>
    public partial class SessionPageViewModel : ObservableObject
    {
        /// <summary>
        /// Gro list view model.
        /// </summary>
        public partial class GroListViewModel : ObservableObject
        {
            public ObservableCollection<string> Gros { get; private set; } = new();

            [ObservableProperty]
            [NotifyPropertyChangedFor(nameof(HasSelectedGros))]
            [NotifyCanExecuteChangedFor(nameof(RemoveGrosCommand))]
            private ObservableCollection<object> selectedItems = new();

            [ObservableProperty]
            private string gameDir = string.Empty;

            public bool HasSelectedGros => SelectedItems?.Count > 0;

            public void NotifySelectionChanged()
            {
                RemoveGrosCommand.NotifyCanExecuteChanged();
            }

            public void SetGros(IEnumerable<string> gros)
            {
                Gros.Clear();
                Gros.AddUnique(gros);
            }

            [RelayCommand]
            private void AddGros()
            {
                OpenFileDialog ofd = new OpenFileDialog
                {
                    Multiselect = true,
                    Filter = Strings.Common_GroFilter,
                    InitialDirectory = GameDir.Replace('/', '\\'),
                };
                if (ofd.ShowDialog() != true) return;

                HashSet<string> current = new(Gros);

                foreach (string fn in ofd.FileNames)
                {
                    string path = fn.Replace('\\', '/');

                    if (current.Contains(path)) continue;

                    Gros.Add(path);
                }
            }

            [RelayCommand(CanExecute = nameof(HasSelectedGros))]
            private void RemoveGros()
            {
                List<string> toRemove = new(SelectedItems.Count);
                foreach (var obj in SelectedItems)
                {
                    if (obj is not string path) continue;
                    toRemove.Add(path);
                }

                Gros.RemoveMany(toRemove);
            }
        }

        /// <summary>
        /// Profile list view model.
        /// </summary>
        public partial class ProfileListViewModel : ObservableObject
        {
            public partial class ProfileViewModel : ObservableObject
            {
                public Profile Profile { get; set; }

                public string Name
                {
                    get => Profile.Name;
                    set
                    {
                        if (Profile.Name == value) return;
                        Profile.Name = value;
                        OnPropertyChanged();
                        profileListViewModel.SetModified();
                    }
                }

                private ProfileListViewModel profileListViewModel;

                public ProfileViewModel(ProfileListViewModel profileListViewModel, Profile profile)
                {
                    this.profileListViewModel = profileListViewModel;
                    Profile = profile;
                }
            }

            private SessionPageViewModel sessionPageViewModel;

            public ObservableCollection<ProfileViewModel> Profiles { get; private set; } = new();
            public bool ProfileListModified { get; private set; }

            [ObservableProperty]
            [NotifyPropertyChangedFor(nameof(HasSelectedProfile))]
            [NotifyCanExecuteChangedFor(nameof(RemoveProfileCommand))]
            [NotifyCanExecuteChangedFor(nameof(SaveProfileCommand))]
            [NotifyCanExecuteChangedFor(nameof(LoadProfileCommand))]
            private ProfileViewModel? selected;

            public bool HasSelectedProfile => Selected != null;

            public ProfileListViewModel(SessionPageViewModel sessionPageViewModel, IEnumerable<Profile> profiles)
            {
                this.sessionPageViewModel = sessionPageViewModel;
                foreach (var p in profiles)
                    Profiles.Add(new ProfileViewModel(this, p));
            }

            public void SetModified()
            {
                ProfileListModified = true;
            }

            public List<Profile> GetProfiles()
            {
                List<Profile> profiles = new List<Profile>(Profiles.Count);
                foreach (var vm in Profiles)
                    profiles.Add(vm.Profile);
                return profiles;
            }

            [RelayCommand]
            public void CreateProfile()
            {
                Profile p = new Profile
                {
                    Name = Strings.SessionPage_NewProfileName,
                    GameDir = sessionPageViewModel.GameDir,
                    ExcludeGros = new(sessionPageViewModel.ExcludeGrosViewModel.Gros),
                    IncludeGros = new(sessionPageViewModel.IncludeGrosViewModel.Gros),
                };
                ProfileViewModel item = new ProfileViewModel(this, p);
                Profiles.Add(item);

                ProfileListModified = true;
            }

            [RelayCommand(CanExecute = nameof(HasSelectedProfile))]
            public void RemoveProfile()
            {
                if (Selected != null)
                    Profiles.Remove(Selected);

                ProfileListModified = true;
            }

            [RelayCommand(CanExecute = nameof(HasSelectedProfile))]
            public void SaveProfile()
            {
                if (Selected != null)
                {
                    Selected.Profile.GameDir = sessionPageViewModel.GameDir;
                    Selected.Profile.ExcludeGros = new(sessionPageViewModel.ExcludeGrosViewModel.Gros);
                    Selected.Profile.IncludeGros = new(sessionPageViewModel.IncludeGrosViewModel.Gros);
                }

                ProfileListModified = true;
            }

            [RelayCommand(CanExecute = nameof(HasSelectedProfile))]
            public void LoadProfile()
            {
                if (Selected != null)
                {
                    sessionPageViewModel.GameDir = Selected.Profile.GameDir;
                    sessionPageViewModel.ExcludeGrosViewModel.SetGros(Selected.Profile.ExcludeGros);
                    sessionPageViewModel.IncludeGrosViewModel.SetGros(Selected.Profile.IncludeGros);
                }
            }
        }

        [ObservableProperty]
        private string gameDir = string.Empty;

        public GroListViewModel ExcludeGrosViewModel { get; private set; } = new();
        public GroListViewModel IncludeGrosViewModel { get; private set; } = new();
        public ProfileListViewModel ProfilesViewModel { get; private set; }

        public SessionPageViewModel(IEnumerable<Profile> profiles)
        {
            ProfilesViewModel = new(this, profiles);
        }

        [RelayCommand]
        private void BrowseGameDir()
        {
            OpenFolderDialog dialog = new OpenFolderDialog();
            if (dialog.ShowDialog() != true) return;

            string? dir = dialog.FolderName;
            while (dir != null && !Directory.Exists(Path.Combine(dir, "Content")))
            {
                dir = Path.GetDirectoryName(dir);
            }

            if (dir == null)
            {
                MessageBox.Show(
                    Strings.SessionPage_InvalidGameDirError,
                    Strings.Common_Error,
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
                return;
            }

            GameDir = dir.Replace('\\', '/');
            IncludeGrosViewModel.GameDir = GameDir;
            ExcludeGrosViewModel.GameDir = GameDir;
        }
    }
}
