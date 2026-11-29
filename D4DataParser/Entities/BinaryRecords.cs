using System.Collections.Generic;

namespace D4DataParser.Entities
{
    /// <summary>
    /// One entry of a name/id enum table read from the game executable.
    /// </summary>
    public record BinaryEnumEntry(long Id, string Name);

    /// <summary>
    /// A named enum table read from the game executable.
    /// </summary>
    public record BinaryEnumTable(string Name, List<BinaryEnumEntry> Entries);

    /// <summary>
    /// A file written to the Generated folder.
    /// </summary>
    public record GeneratedFile(string FileName, int EntryCount, string FullPath);
}
