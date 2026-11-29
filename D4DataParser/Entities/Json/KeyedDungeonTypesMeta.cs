using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace D4DataParser.Entities.Json
{
    public class KeyedDungeonTypesMeta
    {
        [JsonPropertyName("ptData")]
        public List<PtData> PtData { get; set; }
    }

    public class PtData
    {
        [JsonPropertyName("tEntries")]
        public List<TEntries> TEntries { get; set; }
    }

    public class TEntries
    {
        [JsonPropertyName("tHeader")]
        public THeader THeader { get; set; }

        [JsonPropertyName("arDungeons")]
        public List<ArDungeons> ArDungeons { get; set; }
    }

    public class THeader
    {
        [JsonPropertyName("szName")]
        public string SzName { get; set; }
    }

    public class ArDungeons
    {
        [JsonPropertyName("name")]
        public string Name { get; set; }
    }
}