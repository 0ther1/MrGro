using SeResResaver.Core;
using System.Collections.Concurrent;
using System.IO;
using System.Threading.Tasks.Dataflow;

namespace MrGro.Core
{
    /// <summary>
    /// Multiple source conflict resolve policies
    /// </summary>
    public enum ConflictResolvePolicy
    {
        /// <summary>
        /// Ask user to set sources
        /// </summary>
        Manual,
        /// <summary>
        /// Prefer disk source over GRO
        /// </summary>
        PreferDisk,
        /// <summary>
        /// Prefer GRO source over disk
        /// </summary>
        PreferGro,
    }

    /// <summary>
    /// Resource file dependency crawler
    /// </summary>
    public class DependencyCrawler
    {
        public string GameDir { get; set; } = string.Empty;
        public List<GroArchive> GroArchives { get; set; } = new();
        public ConflictResolvePolicy ConflictResolvePolicy { get; set; } = ConflictResolvePolicy.PreferDisk;

        public List<ResourceFile> Files { get; set; } = new();
        public Dictionary<string, Exception> Errors { get; private set; } = new();
        public List<ResourceFile> Conflicts { get; private set; } = new();

        /// <summary>
        /// Searches for dependencies for the given input resource files.
        /// </summary>
        /// <param name="inputs">Input resource files.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <param name="ignoreExclude">Ignore exclude GROs.</param>
        /// <returns>A list of resource files.</returns>
        public List<ResourceFile> Crawl(List<string> inputs, CancellationToken cancellationToken, bool ignoreExclude = false)
        {
            ConcurrentDictionary<string, ResourceFile> crawled = new();
            ConcurrentBag<ResourceFile> newlyAdded = new ();
            ConcurrentBag<ResourceFile> conflicts = new();
            ConcurrentDictionary<string, Exception> errors = new();

            HashSet<string> inputFiles = new();

            Dictionary<string, List<GroArchive.Entry>> groEntries = new();

            foreach (var arch in GroArchives)
            {
                foreach (var etr in arch.Entries)
                {
                    List<GroArchive.Entry>? entries;
                    if (!groEntries.TryGetValue(etr.Name, out entries))
                    {
                        entries = new List<GroArchive.Entry>();
                        groEntries.Add(etr.Name, entries);
                    }

                    entries.Add(etr);
                }
            }

            Errors.Clear();
            Conflicts.Clear();

            foreach (ResourceFile rf in Files)
            {
                crawled.TryAdd(rf.Path, rf);
            }

            int counter = 0;

            BufferBlock<string> buffer = new();
            TransformManyBlock<string, string> transformBlock = new TransformManyBlock<string, string>(path =>
            {
                Interlocked.Increment(ref counter);

                try
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    ResourceFile? rf = null;
                    if (crawled.TryGetValue(path, out rf))
                    {
                        if (rf.DependenciesCollected) return Array.Empty<string>();

                        Stream? stream = null;
                        if (rf.DiskPath != null)
                            stream = StreamFactory.OpenRead(rf.DiskPath);
                        else if (rf.GroEntry != null && (ignoreExclude || !rf.GroEntry.Archive.ExcludeArchive))
                        {
                            stream = rf.GroEntry.OpenTempEntryStream();
                        }

                        if (stream != null)
                        {
                            rf.DependenciesCollected = true;
                            using (stream)
                            {
                                IReferenceParser? parser = ReferenceParserFactory.GetParser(stream, path);
                                if (parser != null)
                                    return parser.FindReferences(stream);
                            }
                        }
                    }
                    else
                    {
                        rf = new ResourceFile
                        {
                            Path = path,
                        };
                        if (!crawled.TryAdd(path, rf)) return Array.Empty<string>();

                        newlyAdded.Add(rf);

                        List<GroArchive.Entry>? possibleGroEntries;
                        if (groEntries.TryGetValue(path, out possibleGroEntries))
                            rf.PossibleGroEntries = possibleGroEntries;

                        string absPath = PathUtils.ToAbsolutePath(GameDir, path);
                        if (File.Exists(absPath))
                            rf.DiskPath = absPath;

                        bool isConflict = !inputFiles.Contains(path) && rf.DiskPath != null && possibleGroEntries != null;

                        if (isConflict && ConflictResolvePolicy != ConflictResolvePolicy.Manual)
                        {
                            switch (ConflictResolvePolicy)
                            {
                                case ConflictResolvePolicy.PreferDisk:
                                    rf.PossibleGroEntries = null;
                                    break;
                                case ConflictResolvePolicy.PreferGro:
                                    rf.DiskPath = null;
                                    break;
                            }

                            isConflict = false;
                        }

                        if (!isConflict && possibleGroEntries?.Count > 1)
                        {
                            bool hasIncludes = false;
                            bool hasExcludes = false;
                            foreach (var etr in possibleGroEntries)
                            {
                                hasIncludes = hasIncludes || !etr.Archive.ExcludeArchive;
                                hasExcludes = hasExcludes || etr.Archive.ExcludeArchive;

                                if (hasIncludes && hasExcludes)
                                {
                                    isConflict = true;
                                    break;
                                }
                            }
                        }

                        if (isConflict)
                            conflicts.Add(rf);
                        else
                        {
                            Stream? stream = null;
                            if (rf.DiskPath != null)
                                stream = StreamFactory.OpenRead(rf.DiskPath);
                            else if (rf.PossibleGroEntries != null)
                            {
                                rf.GroEntry = rf.PossibleGroEntries[0];
                                if (ignoreExclude || !rf.GroEntry.Archive.ExcludeArchive)
                                    stream = StreamFactory.OpenRead(rf.GroEntry.OpenTempEntryStream());
                            }

                            if (stream != null)
                            {
                                rf.DependenciesCollected = true;
                                using (stream)
                                {
                                    IReferenceParser? parser = ReferenceParserFactory.GetParser(stream, path);
                                    if (parser != null)
                                        return parser.FindReferences(stream);
                                }
                            }
                        }
                    }                    
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception e)
                {
                    errors.TryAdd(path, e);
                }
                finally
                {
                    Interlocked.Decrement(ref counter);
                }

                return Array.Empty<string>();
            }, new ExecutionDataflowBlockOptions { MaxDegreeOfParallelism = Environment.ProcessorCount, CancellationToken = cancellationToken });

            ActionBlock<string> enqueueBlock = new(path =>
            {
                buffer.Post(path);
            });

            buffer.LinkTo(transformBlock);
            transformBlock.LinkTo(enqueueBlock);

            foreach (string path in inputs)
            {
                string relPath = PathUtils.ToGameLocalPath(GameDir, path);
                inputFiles.Add(relPath);
                buffer.Post(relPath);
            }

            Task.Run(() =>
            {
                while (!cancellationToken.IsCancellationRequested)
                {
                    cancellationToken.WaitHandle.WaitOne(100);

                    if (buffer.Count == 0 && Volatile.Read(ref counter) == 0)
                    {
                        buffer.Complete();
                        transformBlock.Complete();
                        enqueueBlock.Complete();
                        break;
                    }
                }
            }, cancellationToken);

            try
            {
                transformBlock.Completion.Wait(cancellationToken);
            }
            catch (OperationCanceledException)
            {
                throw;
            }

            List<ResourceFile> newlyAddedList = new (newlyAdded);
            Files.AddRange(newlyAddedList);

            Errors = new(errors);
            Conflicts = new(conflicts);

            return newlyAddedList;
        }
    }
}
