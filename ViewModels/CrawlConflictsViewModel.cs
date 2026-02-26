using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MrGro.Core;
using System.Collections.ObjectModel;

namespace MrGro.ViewModels
{
    /// <summary>
    /// Crawl conflicts dialog view model.
    /// </summary>
    public partial class CrawlConflictsViewModel : ObservableObject
    {
        public List<ResourceFileConflictViewModel> Files { get; private set; } = new();

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(HasSelectedItems))]
        [NotifyCanExecuteChangedFor(nameof(SetDiskCommand))]
        [NotifyCanExecuteChangedFor(nameof(SetFirstExcludeCommand))]
        [NotifyCanExecuteChangedFor(nameof(SetFirstIncludeCommand))]
        private ObservableCollection<object> selectedItems = new();

        public bool HasSelectedItems => SelectedItems?.Count > 0;

        public CrawlConflictsViewModel(List<ResourceFile> conflictFiles)
        {
            foreach (var rf in conflictFiles)
                Files.Add(new ResourceFileConflictViewModel(rf));
        }

        public void NotifySelectionChanged()
        {
            SetDiskCommand.NotifyCanExecuteChanged();
            SetFirstExcludeCommand.NotifyCanExecuteChanged();
            SetFirstIncludeCommand.NotifyCanExecuteChanged();
        }

        [RelayCommand(CanExecute = nameof(HasSelectedItems))]
        private void SetDisk()
        {
            foreach (var obj in SelectedItems)
            {
                if (obj is not ResourceFileConflictViewModel vm) continue;

                if (vm.ResourceFile.DiskPath != null)
                    vm.SelectedIndex = 0;
            }
        }

        [RelayCommand(CanExecute = nameof(HasSelectedItems))]
        private void SetFirstExclude()
        {
            foreach (var obj in SelectedItems)
            {
                if (obj is not ResourceFileConflictViewModel vm) continue;

                if (vm.ResourceFile.PossibleGroEntries != null)
                {
                    int index = 0;
                    foreach (var etr in vm.ResourceFile.PossibleGroEntries)
                    {
                        index++;
                        if (etr.Archive.ExcludeArchive)
                        {
                            vm.SelectedIndex = index;
                            break;
                        }
                    }
                }
            }
        }

        [RelayCommand(CanExecute = nameof(HasSelectedItems))]
        private void SetFirstInclude()
        {
            foreach (var obj in SelectedItems)
            {
                if (obj is not ResourceFileConflictViewModel vm) continue;

                if (vm.ResourceFile.PossibleGroEntries != null)
                {
                    int index = 0;
                    foreach (var etr in vm.ResourceFile.PossibleGroEntries)
                    {
                        index++;
                        if (!etr.Archive.ExcludeArchive)
                        {
                            vm.SelectedIndex = index;
                            break;
                        }
                    }
                }
            }
        }
    }
}
