using System.IO;

namespace MrGro.Core
{
    /// <summary>
    /// Useful path functions.
    /// </summary>
    public static class PathUtils
    {
        /// <summary>
        /// Converts a file path into a game-local path (relative to game directory).
        /// </summary>
        /// <param name="gameDir">Game directory.</param>
        /// <param name="path">File path.</param>
        /// <returns>File path relative to game directory.</returns>
        public static string ToGameLocalPath(string gameDir, string path)
        {
            string p = path.Replace('\\', '/');
            if (p.StartsWith(gameDir))
                p = p.Substring(gameDir.Length);

            return p;
        }

        /// <summary>
        /// Converts a game-local file path into an absolute path.
        /// </summary>
        /// <param name="gameDir">A game directory.</param>
        /// <param name="path">File path/</param>
        /// <returns>Absolute file path.</returns>
        public static string ToAbsolutePath(string gameDir, string path)
        {
            string p = Path.Join(gameDir, path);
            return p.Replace('/', '\\');
        }
    }
}
