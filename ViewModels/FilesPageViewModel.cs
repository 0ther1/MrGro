using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using MrGro.Core;
using MrGro.Extensions;
using MrGro.Resources;
using MrGro.Views.Dialogs;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Data;

namespace MrGro.ViewModels
{
    /// <summary>
    /// Files page view model.
    /// </summary>
    public partial class FilesPageViewModel : ObservableObject
    {
        public partial class ResourceFileViewModel : ObservableObject
        {
            public ResourceFile ResourceFile { get; private set; }
            public string Path => ResourceFile.Path;

            [ObservableProperty]
            private bool isIncluded;

            [ObservableProperty]
            private string source;

            public bool IsMissing => ResourceFile.DiskPath == null && ResourceFile.GroEntry == null;

            public ResourceFileViewModel(ResourceFile resourceFile, bool ignoreExclude = false)
            {
                ResourceFile = resourceFile;
                IsIncluded = (ignoreExclude || resourceFile.GroEntry?.Archive.ExcludeArchive != true) && !resourceFile.Path.EndsWith(".module");

                if (resourceFile.DiskPath != null)
                    Source = Strings.FilesPage_SourceDisk;
                else if (resourceFile.GroEntry != null)
                    Source = $"[{(resourceFile.GroEntry.Archive.ExcludeArchive ? '-' : '+')}] {resourceFile.GroEntry.Archive.Path}";
                else
                    Source = Strings.FilesPage_SourceMissing;
            }
        }

        private DependencyCrawler crawler;

        public ObservableCollection<ResourceFileViewModel> AllFiles { get; private set; } = new();

        private ICollectionView filteredFiles;

        public ICollectionView Files
        {
            get => filteredFiles;
            private set => SetProperty(ref filteredFiles, value);
        }

        [ObservableProperty]
        private string fileCounter = string.Empty;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(HasSelectedItems))]
        [NotifyCanExecuteChangedFor(nameof(RemoveFilesCommand))]
        [NotifyCanExecuteChangedFor(nameof(CheckAllCommand))]
        [NotifyCanExecuteChangedFor(nameof(UncheckAllCommand))]
        private ObservableCollection<object> selectedItems = new();

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(HasSearchText))]
        [NotifyCanExecuteChangedFor(nameof(ClearFilterCommand))]
        private string searchText = string.Empty;

        public bool HasSearchText => !string.IsNullOrEmpty(SearchText);
        public bool HasSelectedItems => SelectedItems?.Count > 0;
        private bool multipleCheck = false;

        private int checkedCount = 0;
        private int displayedCount = 0;

        public ConflictResolvePolicy ConflictResolvePolicy
        {
            get => crawler.ConflictResolvePolicy;
            set
            {
                crawler.ConflictResolvePolicy = value;
                OnPropertyChanged();
            }
        }

        public FilesPageViewModel(DependencyCrawler crawler)
        {
            this.crawler = crawler;
            filteredFiles = CollectionViewSource.GetDefaultView(AllFiles);
            filteredFiles.Filter = FilterFiles;
        }

        public void Reset()
        {
            AllFiles.Clear();
            checkedCount = 0;
            displayedCount = 0;
            UpdateFileCounter(false);
        }

        public void UpdateFileCounter(bool reCount)
        {
            if (reCount)
            {
                displayedCount = Files.Cast<ResourceFileViewModel>().Count();
                checkedCount = AllFiles.Where(vm => vm.IsIncluded).Count();
            }
            FileCounter = string.Format(Strings.FilesPage_CounterText, displayedCount, AllFiles.Count, checkedCount);
        }

        public List<ResourceFile> GetIncludedFiles()
        {
            return AllFiles.Where(f => f.IsIncluded && !f.IsMissing).Select(f => f.ResourceFile).ToList();
        }

        partial void OnSearchTextChanged(string value)
        {
            Files.Refresh();
            UpdateFileCounter(true);
        }

        public void NotifySelectionChanged()
        {
            RemoveFilesCommand.NotifyCanExecuteChanged();
            CheckAllCommand.NotifyCanExecuteChanged();
            UncheckAllCommand.NotifyCanExecuteChanged();
        }

        private bool FilterFiles(object obj)
        {
            if (obj is not ResourceFileViewModel file)
                return false;

            if (string.IsNullOrWhiteSpace(SearchText))
                return true;

            var searchLower = SearchText.ToLower();

            return file.Path.ToLower().Contains(searchLower);
        }

        [RelayCommand(CanExecute = nameof(HasSearchText))]
        private void ClearFilter()
        {
            SearchText = string.Empty;
        }

        [RelayCommand]
        private void AddFiles()
        {
            OpenFileDialog ofd = new OpenFileDialog
            {
                Multiselect = true,
                Filter = Strings.Common_FilterAllFiles,
                InitialDirectory = crawler.GameDir.Replace('/', '\\'),
            };
            if (ofd.ShowDialog() != true) return;

            HashSet<string> current = new();
            foreach (var rf in AllFiles)
                current.Add(rf.Path);

            List<string> filesToAdd = new();

            foreach (string path in ofd.FileNames)
            {
                string p = path.Replace('\\', '/');
                if (!p.StartsWith(crawler.GameDir)) continue;

                p = p.Substring(crawler.GameDir.Length + 1);

                if (current.Contains(p)) continue;

                filesToAdd.Add(p);
            }

            CrawlFiles(filesToAdd);
        }

        [RelayCommand]
        private void AddFolders()
        {
            OpenFolderDialog ofd = new OpenFolderDialog
            {
                Multiselect = true,
                InitialDirectory = crawler.GameDir.Replace('/', '\\'),
            };
            if (ofd.ShowDialog() != true) return;

            HashSet<string> current = new();
            foreach (var rf in AllFiles)
                current.Add(rf.Path);

            List<string> filesToAdd = new();

            foreach (string folder in ofd.FolderNames)
            {
                foreach (string path in Directory.EnumerateFiles(folder, "*.*", SearchOption.AllDirectories))
                {
                    string p = path.Replace('\\', '/');
                    if (!p.StartsWith(crawler.GameDir)) continue;

                    p = p.Substring(crawler.GameDir.Length + 1);

                    if (current.Contains(p)) continue;

                    filesToAdd.Add(p);
                }
            }

            CrawlFiles(filesToAdd);
        }

        private void CrawlFiles(List<string> files, bool ignoreExclude = false)
        {
            List<ResourceFile> addedFiles = new();

            crawler.Files.Clear();
            foreach (var vm in AllFiles)
                crawler.Files.Add(vm.ResourceFile);

            while (true)
            {
                CrawlProgressDialog dialog = new(crawler, files, ignoreExclude)
                {
                    Owner = Application.Current.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive),
                };
                if (dialog.ShowDialog() != true) return;

                addedFiles.AddRange(dialog.Result);

                if (crawler.Conflicts.Count == 0)
                    break;

                CrawlConflictsDialog conflictsDialog = new(crawler.Conflicts)
                {
                    Owner = Application.Current.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive),
                };
                if (conflictsDialog.ShowDialog() != true) return;

                files.Clear();
                foreach (var rf in crawler.Conflicts)
                    files.Add(rf.Path);
            }

            foreach (var rf in addedFiles)
            {
                var vm = new ResourceFileViewModel(rf, ignoreExclude);
                vm.PropertyChanged += ResourceFile_PropertyChanged;
                AllFiles.Add(vm);
            }

            Files.Refresh();

            UpdateFileCounter(true);
        }

        private void ResourceFile_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(ResourceFileViewModel.IsIncluded) && !multipleCheck && sender is ResourceFileViewModel vm)
            {
                if (vm.IsIncluded && !vm.ResourceFile.DependenciesCollected)
                    CrawlFiles([vm.Path], true);
                else
                    checkedCount += vm.IsIncluded ? 1 : -1;

                UpdateFileCounter(false);
            }
        }

        [RelayCommand(CanExecute = nameof(HasSelectedItems))]
        private void RemoveFiles()
        {
            List<ResourceFileViewModel> toRemove = new(SelectedItems.Count);
            foreach (var obj in SelectedItems)
            {
                if (obj is not ResourceFileViewModel vm) continue;
                if (vm.IsIncluded)
                    checkedCount--;
                toRemove.Add(vm);
            }

            AllFiles.RemoveMany(toRemove);

            UpdateFileCounter(true);
        }

        [RelayCommand(CanExecute = nameof(HasSelectedItems))]
        private void CheckAll()
        {
            multipleCheck = true;
            List<string> toCrawl = new();

            foreach (var obj in SelectedItems)
            {
                if (obj is not ResourceFileViewModel vm) continue;
                if (!vm.IsIncluded)
                {
                    if (!vm.ResourceFile.DependenciesCollected)
                        toCrawl.Add(vm.Path);
                    checkedCount++;
                }
                vm.IsIncluded = true;
            }

            multipleCheck = false;

            if (toCrawl.Count > 0)
                CrawlFiles(toCrawl, true);
            else
                UpdateFileCounter(false);
        }

        [RelayCommand(CanExecute = nameof(HasSelectedItems))]
        private void UncheckAll()
        {
            multipleCheck = true;

            foreach (var obj in SelectedItems)
            {
                if (obj is not ResourceFileViewModel vm) continue;
                if (vm.IsIncluded)
                    checkedCount--;
                vm.IsIncluded = false;
            }

            multipleCheck = false;

            UpdateFileCounter(false);
        }
    }
}
