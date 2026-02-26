namespace MrGro.Core
{
    /// <summary>
    /// Resource file.
    /// </summary>
    public class ResourceFile
    {
        public string Path { get; set; } = string.Empty;
        public string? DiskPath { get; set; }
        public GroArchive.Entry? GroEntry { get; set; }
        public List<GroArchive.Entry>? PossibleGroEntries { get; set; }
        public bool DependenciesCollected { get; set; }
    }
}
