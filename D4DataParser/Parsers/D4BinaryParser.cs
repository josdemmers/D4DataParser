using D4DataParser.Entities;
using D4DataParser.Interfaces;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection.PortableExecutable;
using System.Runtime.InteropServices;
using System.Text;

namespace D4DataParser.Parsers
{
    /// <summary>
    /// Reads static data tables from the Diablo IV executable.
    /// </summary>
    public class D4BinaryParser
    {
        // Entry layout of an enum table in .rdata (stride 0x18):
        //   +0x00  char const*  name
        //   +0x08  uint32       hash (padded to 8 bytes)
        //   +0x10  int64        id
        private const int EntrySizeInUInt64 = 3;

        // The exe table starts with "- None -" at id 0, but the game data starts counting at "Weapon".
        // Applied to every id returned by ReadItemLabels, so "- None -" becomes -1 and "Weapon" 0.
        private const int ItemLabelIdOffset = -1;

        // Same for the player classes: "- None -" is id 0 in the exe, "Sorcerer" is the first real class.
        private const int PlayerClassIdOffset = -1;

        // Names of the entries with exe id 0 and 1, used to locate these tables.
        private static readonly (string Zero, string One) ItemLabelsFirstEntries = ("- None -", "Weapon");
        private static readonly (string Zero, string One) PlayerClassesFirstEntries = ("- None -", "Sorcerer");

        private const string GeneratedDirectory = "Generated";

        private readonly ISettingsManager _settingsManager;

        private List<BinaryEnumEntry> _itemLabels = [];
        private List<BinaryEnumTable> _enumTables = [];
        private List<GeneratedFile> _generatedFiles = [];
        private List<BinaryEnumEntry> _playerClasses = [];

        // Start of Constructors region

        #region Constructors

        public D4BinaryParser(ISettingsManager settingsManager)
        {
            _settingsManager = settingsManager;
        }

        #endregion

        // Start of Events region

        #region Events

        #endregion

        // Start of Properties region

        #region Properties

        public string GameDataBinaryFilePath => _settingsManager.Settings.GameDataBinaryFilePath;

        public List<BinaryEnumTable> EnumTables => _enumTables;

        /// <summary>
        /// The files written by the last <see cref="Parse"/>.
        /// </summary>
        public List<GeneratedFile> GeneratedFiles => _generatedFiles;

        public List<BinaryEnumEntry> ItemLabels => _itemLabels;

        public List<BinaryEnumEntry> PlayerClasses => _playerClasses;

        #endregion

        // Start of Event handlers region

        #region Event handlers

        #endregion

        // Start of Methods region

        #region Methods

        /// <summary>
        /// Reads the item label table, the player class table and all other enum tables from the executable
        /// set in the settings and saves them to the Generated folder.
        /// </summary>
        public void Parse()
        {
            if (!File.Exists(GameDataBinaryFilePath))
            {
                throw new FileNotFoundException("Game executable not found.", GameDataBinaryFilePath);
            }

            _generatedFiles = [];

            _itemLabels = ReadItemLabels(GameDataBinaryFilePath);
            SaveItemLabels();

            _playerClasses = ReadPlayerClasses(GameDataBinaryFilePath);
            SavePlayerClasses();

            _enumTables = ReadEnumTables(GameDataBinaryFilePath);
            SaveEnumTables();
        }

        /// <summary>
        /// Saves the item labels as a C# dictionary to Generated\MappingItemLabels.txt.
        /// </summary>
        public void SaveItemLabels()
        {
            _generatedFiles.Add(SaveMapping("ItemLabels", _itemLabels));
        }

        /// <summary>
        /// Saves the player classes as a C# dictionary to Generated\MappingPlayerClasses.txt.
        /// </summary>
        public void SavePlayerClasses()
        {
            _generatedFiles.Add(SaveMapping("PlayerClasses", _playerClasses));
        }

        /// <summary>
        /// Saves every enum table as a C# dictionary to Generated\Mapping[Name].txt.
        /// The ids are the raw ids from the executable.
        /// </summary>
        public void SaveEnumTables()
        {
            foreach (var table in _enumTables)
            {
                _generatedFiles.Add(SaveMapping(table.Name, table.Entries));
            }
        }

        private static GeneratedFile SaveMapping(string name, IReadOnlyList<BinaryEnumEntry> entries)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"public static readonly Dictionary<int, string> {name} = new Dictionary<int, string>");
            sb.AppendLine("{");
            for (int i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                string value = entry.Name.Replace("\\", "\\\\").Replace("\"", "\\\"");
                string separator = i < entries.Count - 1 ? "," : string.Empty;
                sb.AppendLine($"    {{ {entry.Id}, \"{value}\" }}{separator}");
            }
            sb.AppendLine("};");

            string fileName = $"Mapping{name}.txt";
            string path = Path.Combine(GeneratedDirectory, fileName);

            Directory.CreateDirectory(GeneratedDirectory);
            File.WriteAllText(path, sb.ToString());

            return new GeneratedFile(fileName, entries.Count, Path.GetFullPath(path));
        }

        /// <summary>
        /// Finds the item label table in the given executable. The table is located by its first two
        /// entries (exe id 0 "- None -" and exe id 1 "Weapon") so it keeps working when addresses change.
        /// The returned ids include <see cref="ItemLabelIdOffset"/>, so they match the game data.
        /// </summary>
        public static List<BinaryEnumEntry> ReadItemLabels(string exePath)
        {
            return ReadTableByFirstEntries(exePath, ItemLabelsFirstEntries, ItemLabelIdOffset, "Item label");
        }

        /// <summary>
        /// Finds the player class table in the given executable. The table is located by its first two
        /// entries (exe id 0 "- None -" and exe id 1 "Sorcerer") so it keeps working when addresses change.
        /// The returned ids include <see cref="PlayerClassIdOffset"/>, so they match the game data.
        /// The NUM_PLAYER_CLASSES and PLAYER_CLASS_DEFAULT entries are not part of the result.
        /// </summary>
        public static List<BinaryEnumEntry> ReadPlayerClasses(string exePath)
        {
            return ReadTableByFirstEntries(exePath, PlayerClassesFirstEntries, PlayerClassIdOffset, "Player class");
        }

        /// <summary>
        /// Finds the table whose entry with exe id 0 is named first.Item1 and whose entry with exe id 1
        /// is named first.Item2.
        /// </summary>
        private static List<BinaryEnumEntry> ReadTableByFirstEntries(
            string exePath, (string Zero, string One) firstEntries, int idOffset, string tableDescription)
        {
            var image = RdataImage.Load(exePath);
            var u64 = image.UInt64s;

            // Every 8-byte aligned pointer to a string with the first name is a candidate for the first entry.
            for (int i = 0; i + 2 * EntrySizeInUInt64 + 2 < u64.Length; i++)
            {
                if (u64[i + 2] != 0 || u64[i + EntrySizeInUInt64 + 2] != 1)
                {
                    continue;
                }

                if (image.NameAt(u64[i]) != firstEntries.Zero || image.NameAt(u64[i + EntrySizeInUInt64]) != firstEntries.One)
                {
                    continue;
                }

                return ReadEntries(image, i, idOffset)
                    .Where(e => !IsCountName(e.Name))
                    .ToList();
            }

            throw new InvalidOperationException($"{tableDescription} table not found in the executable.");
        }

        /// <summary>
        /// Finds all enum tables (except the item labels and player classes) in the given executable. A table is a run of
        /// entries (name pointer, hash, id) whose names are strings in .rdata. Ids are the raw exe ids.
        /// <para>
        /// A table is named after its NUM_xxx entry (NUM_WEAPON_CLASSES -> WeaponClasses) or xxx_COUNT entry
        /// (QUEST_TYPE_COUNT -> QuestType). Tables without one are named Unnamed_[First]_[Last] after their
        /// first and last entry, so the name stays the same between game versions.
        /// </para>
        /// </summary>
        public static List<BinaryEnumTable> ReadEnumTables(string exePath)
        {
            const int minimumEntries = 3;
            const int maximumId = 100000;

            var image = RdataImage.Load(exePath);
            var u64 = image.UInt64s;
            var result = new List<BinaryEnumTable>();
            var usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "ItemLabels", "PlayerClasses" };

            for (int i = 0; i + 2 < u64.Length; i++)
            {
                if (!image.IsEntry(i) || image.IsEntry(i - EntrySizeInUInt64))
                {
                    continue;
                }

                // Collect the whole run of entries.
                var allNames = new List<string>();
                int end = i;
                while (image.IsEntry(end))
                {
                    allNames.Add(image.NameAt(u64[end])!);
                    end += EntrySizeInUInt64;
                }

                int start = i;
                i = end - 1;

                // The item labels and player classes are handled by their own methods (they need an id offset).
                if (allNames.Count >= 2
                    && (allNames[0], allNames[1]) is var firstTwo
                    && (firstTwo == ItemLabelsFirstEntries || firstTwo == PlayerClassesFirstEntries))
                {
                    continue;
                }

                var entries = ReadEntries(image, start, 0)
                    .Where(e => !IsCountName(e.Name))
                    .ToList();
                if (entries.Count < minimumEntries)
                {
                    continue;
                }

                // Tables keyed by a hash (e.g. the HP_ hardpoint names) are not enums.
                if (entries.Any(e => e.Id > maximumId))
                {
                    continue;
                }

                string name = DeriveTableName(allNames)
                              ?? $"Unnamed_{ToPascalCase(entries[0].Name)}_{ToPascalCase(entries[^1].Name)}";
                string uniqueName = name;
                for (int n = 2; !usedNames.Add(uniqueName); n++)
                {
                    uniqueName = $"{name}_{n}";
                }

                result.Add(new BinaryEnumTable(uniqueName, entries));
            }

            return result;
        }

        /// <summary>
        /// Reads entries starting at the given index until the ids stop increasing (a trailing NUM_xxx entry
        /// has id 0) or the names are no longer valid.
        /// </summary>
        private static List<BinaryEnumEntry> ReadEntries(RdataImage image, int start, int idOffset)
        {
            var u64 = image.UInt64s;
            var result = new List<BinaryEnumEntry>();
            long previousId = -1;

            for (int i = start; i + 2 < u64.Length; i += EntrySizeInUInt64)
            {
                string? name = image.NameAt(u64[i]);
                long id = (long)u64[i + 2];

                if (name == null || id <= previousId)
                {
                    break;
                }

                result.Add(new BinaryEnumEntry(id + idOffset, name));
                previousId = id;
            }

            return result;
        }

        private static bool IsCountName(string name)
        {
            return name.StartsWith("NUM_", StringComparison.Ordinal)
                   || name.EndsWith("_COUNT", StringComparison.Ordinal)
                   || name == "Count";
        }

        private static string? DeriveTableName(IReadOnlyList<string> names)
        {
            // NUM_xxx can be followed by another entry (NUM_PLAYER_CLASSES, PLAYER_CLASS_DEFAULT).
            foreach (string name in names)
            {
                if (name.StartsWith("NUM_", StringComparison.Ordinal) && name.Length > 4)
                {
                    return ToPascalCase(name[4..]);
                }
            }

            // xxx_COUNT only counts as table name when it is the last entry, otherwise a real value
            // like ERROR_xxx_COUNT would name the table.
            string last = names[^1];
            if (last.EndsWith("_COUNT", StringComparison.Ordinal) && last.Length > 6)
            {
                return ToPascalCase(last[..^6]);
            }

            return null;
        }

        /// <summary>
        /// WEAPON_CLASSES -> WeaponClasses, "Loot Focus Dungeon" -> LootFocusDungeon.
        /// </summary>
        private static string ToPascalCase(string text)
        {
            var sb = new StringBuilder();
            foreach (string word in text.Split(' ', '_', '-', ':', '(', ')', ',', '.', '/', '\'', '"'))
            {
                if (word.Length == 0)
                {
                    continue;
                }

                // Keep mixed-case words (NecroOffhand), normalize ALL CAPS and all lower case words.
                bool mixed = word.Any(char.IsUpper) && word.Any(char.IsLower);
                string normalized = mixed ? word : word.ToLowerInvariant();
                sb.Append(char.ToUpperInvariant(normalized[0])).Append(normalized[1..]);
            }

            string result = new string(sb.ToString().Where(c => char.IsAsciiLetterOrDigit(c)).ToArray());
            if (result.Length == 0)
            {
                return "Table";
            }

            return char.IsAsciiDigit(result[0]) ? "_" + result : result;
        }

        /// <summary>
        /// The .rdata section of the executable with helpers to read pointers and strings.
        /// </summary>
        private sealed class RdataImage
        {
            private readonly byte[] _data;
            private readonly ulong _sectionVa;
            private readonly ulong _sectionEnd;

            private RdataImage(byte[] data, ulong sectionVa)
            {
                _data = data;
                _sectionVa = sectionVa;
                _sectionEnd = sectionVa + (ulong)data.Length;
            }

            public ReadOnlySpan<ulong> UInt64s => MemoryMarshal.Cast<byte, ulong>(_data.AsSpan(0, _data.Length & ~7));

            public static RdataImage Load(string exePath)
            {
                using var stream = File.OpenRead(exePath);
                using var pe = new PEReader(stream);

                var headers = pe.PEHeaders;
                ulong imageBase = headers.PEHeader!.ImageBase;
                var section = headers.SectionHeaders.First(s => s.Name == ".rdata");

                byte[] data = pe.GetSectionData(section.VirtualAddress).GetContent().ToArray();
                return new RdataImage(data, imageBase + (ulong)section.VirtualAddress);
            }

            /// <summary>
            /// Reads the printable ASCII string a pointer refers to, or null if it is not one.
            /// </summary>
            public string? NameAt(ulong va)
            {
                if (va < _sectionVa || va >= _sectionEnd)
                {
                    return null;
                }

                int offset = (int)(va - _sectionVa);
                int end = Array.IndexOf(_data, (byte)0, offset);
                if (end < 0 || end - offset < 1 || end - offset > 80)
                {
                    return null;
                }

                for (int i = offset; i < end; i++)
                {
                    if (_data[i] < 32 || _data[i] > 126)
                    {
                        return null;
                    }
                }

                return Encoding.ASCII.GetString(_data, offset, end - offset);
            }

            /// <summary>
            /// True if the three values at the given index look like an entry: a pointer to a string,
            /// a 32 bit hash and a small id.
            /// </summary>
            public bool IsEntry(int index)
            {
                var u64 = UInt64s;
                return index >= 0
                       && index + 2 < u64.Length
                       && u64[index + 1] <= uint.MaxValue
                       && u64[index + 2] < int.MaxValue
                       && NameAt(u64[index]) != null;
            }
        }

        #endregion

    }
}
