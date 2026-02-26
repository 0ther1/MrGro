using System.IO;
using System.Text.RegularExpressions;

namespace SeResResaver.Core
{
    /// <summary>
    /// Interface for searching reference files.
    /// </summary>
    public interface IReferenceParser
    {
        /// <summary>
        /// Searches for file references in the stream.
        /// </summary>
        /// <param name="stream">The stream to search for references.</param>
        /// <returns>A list of file references.</returns>
        List<string> FindReferences(Stream stream);
    }

    /// <summary>
    /// Functions for creating parsers.
    /// </summary>
    public class ReferenceParserFactory
    {
        /// <summary>
        /// Creates a parser appropriate for the given stream.
        /// </summary>
        /// <param name="stream">The stream.</param>
        /// <param name="path">File path used to open file stream.</param>
        /// <returns>A reference parser or <c>null</c> if no parser for this stream.</returns>
        public static IReferenceParser? GetParser(Stream stream, string path)
        {
            byte[] buffer = new byte[8];
            StreamUtils.Peek(stream, buffer, 0, buffer.Length);

            if (buffer.SequenceEqual(BitConverter.GetBytes(BinaryMetaParser.MAGIC)))
                return new BinaryMetaReferenceParser();
            if (buffer.SequenceEqual(TextMetaReferenceParser.MAGIC))
                return new TextMetaReferenceParser();

            int offset = 0;
            if (buffer.AsSpan(0, 3).SequenceEqual(NfoReferenceParser.BOM))
                offset = 3;

            if (buffer.AsSpan(offset, NfoReferenceParser.MAGIC.Length).SequenceEqual(NfoReferenceParser.MAGIC))
                return new NfoReferenceParser();

            if (path.EndsWith(".lua", StringComparison.OrdinalIgnoreCase))
                return new LuaReferenceParser();

            return null;
        }
    }

    /// <summary>
    /// Reference parser for binary meta files.
    /// </summary>
    public class BinaryMetaReferenceParser : IReferenceParser
    {
        public List<string> FindReferences(Stream stream)
        {
            List<string> references = new();

            using (BinaryMetaParser parser = new BinaryMetaParser(stream))
            {
                if (parser.Version > 9)
                {
                    parser.BeginBlock(BinaryMetaParser.BLOCK_MESSAGES);
                    parser.SkipString();
                }

                parser.BeginBlock(BinaryMetaParser.BLOCK_INFO);
                int skipLength = 16;
                if (parser.Version > 7)
                    skipLength += 4;
                parser.Skip(skipLength);

                int referencedFileCount = parser.BeginList(BinaryMetaParser.BLOCK_EXTERNAL_FILES);
                references.Capacity = referencedFileCount;
                for (int i = 0; i < referencedFileCount; i++)
                {
                    parser.Skip(8);
                    string path = parser.ReadString();

                    references.Add(path);
                }
            }

            return references;
        }
    }

    /// <summary>
    /// Reference parser for text meta files.
    /// </summary>
    public class TextMetaReferenceParser : IReferenceParser
    {
        public static readonly byte[] MAGIC = { 0x4D, 0x65, 0x74, 0x61, 0x54, 0x65, 0x78, 0x74 };

        public List<string> FindReferences(Stream stream)
        {
            List<string> references = new();

            using (StreamReader reader = new StreamReader(stream))
            {
                string? line;
                while ((line = reader.ReadLine()) != null)
                {
                    string[] split = line.Split('=', 2);
                    if (split.Length == 2)
                    {
                        if (split[1].Contains("@'"))
                        {
                            int start = split[1].IndexOf('\'') + 1;
                            int end = split[1].IndexOf('\'', start);
                            string path = split[1].Substring(start, end - start);

                            references.Add(path);
                        }
                    }
                }
            }

            return references;
        }
    }

    /// <summary>
    /// Reference parser for *.nfo files.
    /// </summary>
    public class NfoReferenceParser : IReferenceParser
    {
        public static readonly byte[] BOM = { 0xEF, 0xBB, 0xBF };
        public static readonly byte[] MAGIC = { 0x4C, 0x45, 0x56, 0x45, 0x4C };

        private static readonly HashSet<string> KEYS = new()
        {
            "LOADING_SCREEN",
            "THUMBNAIL",
            "INTRO_CUTSCENE_WORLD",
            "NETRICSA"
        };

        public List<string> FindReferences(Stream stream)
        {
            byte[] buffer = new byte[3];
            StreamUtils.Peek(stream, buffer, 0, 3);
            if (buffer.SequenceEqual(BOM))
                StreamUtils.Skip(stream, 3);

            List<string> references = new();

            using (StreamReader reader = new StreamReader(stream))
            {
                string? line;
                while ((line = reader.ReadLine()) != null)
                {
                    string[] split = line.Split('=', 2);
                    if (split.Length == 2)
                    {
                        if (KEYS.Contains(split[0]))
                        {
                            int start = split[1].IndexOf('"') + 1;
                            int end = split[1].IndexOf('"', start);
                            string path = split[1].Substring(start, end - start);

                            references.Add(path);
                        }
                    }
                }
            }

            return references;
        }
    }

    /// <summary>
    /// Reference parser for *.lua files.
    /// </summary>
    public partial class LuaReferenceParser : IReferenceParser
    {
        [GeneratedRegex(@"(?<function>LoadResource|dofile)\s*\(\s*[""']?(?<path>[^""')]+)[""']?\s*\)")]
        public static partial Regex FuncPattern();

        public List<string> FindReferences(Stream stream)
        {
            byte[] buffer = new byte[3];
            StreamUtils.Peek(stream, buffer, 0, 3);
            if (buffer.SequenceEqual(NfoReferenceParser.BOM))
                StreamUtils.Skip(stream, 3);

            List<string> references = new();

            using (StreamReader reader = new StreamReader(stream))
            {
                string? line;
                while ((line = reader.ReadLine()) != null)
                {
                    var matches = FuncPattern().Matches(line);
                    foreach (Match match in matches)
                    {
                        if (match.Groups.Count > 1)
                        {
                            string path = match.Groups["path"].Value.Trim();

                            references.Add(path);
                        }
                    }
                }
            }

            return references;
        }
    }
}
