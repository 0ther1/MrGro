using CommunityToolkit.Mvvm.ComponentModel;
using MrGro.Core;
using MrGro.Resources;

namespace MrGro.ViewModels
{
    /// <summary>
    /// Resource file conflict view model.
    /// </summary>
    public partial class ResourceFileConflictViewModel : ObservableObject
    {
        public ResourceFile ResourceFile { get; private set; }

        public string Path => ResourceFile.Path;

        public List<string> AvailableSources
        {
            get
            {
                List<string> sources = new();
                if (ResourceFile.DiskPath != null)
                    sources.Add(Strings.FilesPage_SourceDisk);
                if (ResourceFile.PossibleGroEntries != null)
                {
                    foreach (var etr in ResourceFile.PossibleGroEntries)
                        sources.Add($"[{(etr.Archive.ExcludeArchive ? '-' : '+')}] {etr.Archive.Path}");
                }
                return sources;
            }
        }

        public string SourceText
        {
            get
            {
                if (SelectedIndex == -1) return "";
                int index = SelectedIndex;
                if (ResourceFile.DiskPath != null)
                {
                    if (SelectedIndex == 0) return Strings.FilesPage_SourceDisk;
                    index--;
                }
                
                var etr = ResourceFile.PossibleGroEntries![index];
                return $"[{(etr.Archive.ExcludeArchive ? '-' : '+')}] {etr.Archive.Path}";
            }
        }

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(SourceText))]
        private int selectedIndex = -1;

        public ResourceFileConflictViewModel(ResourceFile resourceFile)
        {
            ResourceFile = resourceFile;
        }
    }
}
