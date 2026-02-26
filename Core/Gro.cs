using SeResResaver.Core;
using System.IO;
using System.IO.Compression;

namespace MrGro.Core
{
    /// <summary>
    /// GRO archive
    /// </summary>
    public class GroArchive
    {
        /// <summary>
        /// GRO archive entry
        /// </summary>
        public class Entry
        {
            public string Name { get; set; } = string.Empty;
            public int Index { get; set; }
            public DateTimeOffset LastWriteTime { get; set; }
            public int ExternalAttributes { get; set; }
            public GroArchive Archive { get; set; } = null!;
            
            /// <summary>
            /// Extracts the entry into a temporary file.
            /// </summary>
            /// <returns>A temporary file stream.</returns>
            public Stream OpenTempEntryStream()
            {
                return Archive.OpenTempEntry(Index);
            }

            /// <summary>
            /// Opens the entry stream.
            /// </summary>
            /// <returns>A archive entry stream.</returns>
            public Stream OpenEntryStream()
            {
                return Archive.OpenEntry(Index);
            }
        }

        public string Path { get; private set; }
        public List<Entry> Entries { get; private set; } = new();
        public bool ExcludeArchive { get; set; }

        private ZipArchive? openedArchive;
        private object lockObject = new();

        /// <summary>
        /// Creates a new GRO archive.
        /// </summary>
        /// <param name="path">Archive file path.</param>
        public GroArchive(string path) 
        { 
            Path = path;

            using (var arch = ZipFile.OpenRead(Path)) 
            {
                Entries.Capacity = arch.Entries.Count;
                for (int i = 0; i < arch.Entries.Count; i++)
                {
                    var etr = arch.Entries[i];
                    Entries.Add(new Entry { 
                        Name = etr.FullName,
                        LastWriteTime = etr.LastWriteTime,
                        ExternalAttributes = etr.ExternalAttributes,
                        Index = i,
                        Archive = this,
                    });
                }
            }
        }

        /// <summary>
        /// Opens this archive for future reading and leaves it open.
        /// </summary>
        public void Open()
        {
            Close();
            openedArchive = ZipFile.OpenRead(Path);
        }

        /// <summary>
        /// Closes opened archive.
        /// </summary>
        public void Close()
        {
            openedArchive?.Dispose();
            openedArchive = null;
        }

        /// <summary>
        /// Extracts a entry into a temporary file.
        /// </summary>
        /// <param name="index">Entry index.</param>
        /// <returns>A temporary file stream.</returns>
        public Stream OpenTempEntry(int index)
        {
            if (openedArchive == null)
                Open();

            Stream stream = new TempFileStream(System.IO.Path.GetTempFileName());
            lock (lockObject)
            {
                using (var etr = openedArchive!.Entries[index].Open())
                {
                    etr.CopyTo(stream);
                }
            }

            stream.Position = 0;

            return stream;
        }

        /// <summary>
        /// Opens a entry stream.
        /// </summary>
        /// <param name="index">Entry index.</param>
        /// <returns>A archive entry stream.</returns>
        public Stream OpenEntry(int index)
        {
            if (openedArchive == null)
                Open();

            return openedArchive!.Entries[index].Open();
        }
    }

    /// <summary>
    /// GRO Packer for resource files.
    /// </summary>
    public class GroPacker
    {
        public List<ResourceFile> Files { get; set; } = new();

        public event EventHandler<int>? ProgressUpdated;
        public event EventHandler? Finished;
        public event EventHandler<Exception>? Failed;

        /// <summary>
        /// Pack files into a GRO archive.
        /// </summary>
        /// <param name="path">Output GRO file path.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        public void Pack(string path, CancellationToken cancellationToken)
        {
            int counter = 0;

            try
            {
                using (var stream = File.Create(path))
                using (var arch = new ZipArchive(stream, ZipArchiveMode.Create))
                {
                    foreach (var rf in Files)
                    {
                        if (cancellationToken.IsCancellationRequested) return;

                        if (rf.DiskPath != null)
                            arch.CreateEntryFromFile(rf.DiskPath, rf.Path);
                        else if (rf.GroEntry != null)
                        {
                            var etr = arch.CreateEntry(rf.Path);
                            etr.LastWriteTime = rf.GroEntry.LastWriteTime;
                            etr.ExternalAttributes = rf.GroEntry.ExternalAttributes;

                            using (var src = rf.GroEntry.OpenEntryStream())
                            using (var dst = etr.Open())
                            {
                                src.CopyTo(dst);
                            }
                        }

                        ProgressUpdated?.Invoke(this, ++counter);
                    }
                }
            }
            catch (Exception ex)
            {
                Failed?.Invoke(this, ex);
                return;
            }

            Finished?.Invoke(this, EventArgs.Empty);
        }
    }
}
