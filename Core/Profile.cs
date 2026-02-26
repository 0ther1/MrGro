using System.IO;

namespace MrGro.Core
{
    /// <summary>
    /// Saved session parameters.
    /// </summary>
    public class Profile
    {
        public string Name { get; set; } = string.Empty;
        public string GameDir { get; set; } = string.Empty;
        public List<string> ExcludeGros { get; set; } = new();
        public List<string> IncludeGros { get; set; } = new();


        private const uint MAGIC = 0x4650474D;

        /// <summary>
        /// Saves profile list into a file.
        /// </summary>
        /// <param name="filename">Output file path.</param>
        /// <param name="profiles">Profile list.</param>
        public static void SaveProfiles(string filename, List<Profile> profiles)
        {
            using (var file = File.Create(filename))
            using (var writer = new BinaryWriter(file))
            {
                writer.Write(MAGIC);
                writer.Write(profiles.Count);
                foreach (var pr in profiles)
                    pr.Save(writer);
            }
        }

        /// <summary>
        /// Loads profile list from a file.
        /// </summary>
        /// <param name="filename">Input file path.</param>
        /// <returns>A list of profiles.</returns>
        public static List<Profile> LoadProfiles(string filename)
        {
            List<Profile> profiles = new();
            if (!File.Exists(filename)) return profiles;

            using (var file = File.OpenRead(filename))
            using (var reader = new BinaryReader(file))
            {
                uint magic = reader.ReadUInt32();
                if (magic != MAGIC)
                    throw new Exception("Invalid profiles file");

                int profileCount = reader.ReadInt32();
                profiles.Capacity = profileCount;

                for (int i = 0; i < profileCount; i++)
                {
                    Profile pr = new Profile();
                    pr.Load(reader);
                    profiles.Add(pr);
                }
            }

            return profiles;
        }

        /// <summary>
        /// Saves profile into a writer.
        /// </summary>
        /// <param name="writer">A writer.</param>
        public void Save(BinaryWriter writer)
        {
            writer.Write(Name);
            writer.Write(GameDir);

            writer.Write(ExcludeGros.Count);
            foreach (string path in ExcludeGros)
                writer.Write(path);

            writer.Write(IncludeGros.Count);
            foreach (string path in IncludeGros)
                writer.Write(path);
        }

        /// <summary>
        /// Loads profile from a reader.
        /// </summary>
        /// <param name="reader">A reader.</param>
        public void Load(BinaryReader reader)
        {
            Name = reader.ReadString();
            GameDir = reader.ReadString();

            int groCount = reader.ReadInt32();
            ExcludeGros.Clear();
            ExcludeGros.Capacity = groCount;
            for (int i = 0; i < groCount; i++)
                ExcludeGros.Add(reader.ReadString());

            groCount = reader.ReadInt32();
            IncludeGros.Clear();
            IncludeGros.Capacity = groCount;
            for (int i = 0; i < groCount; i++)
                IncludeGros.Add(reader.ReadString());
        }
    }
}
