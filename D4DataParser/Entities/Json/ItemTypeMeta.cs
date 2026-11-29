using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace D4DataParser.Entities.Json
{
    /// <summary>
    /// GroupId: 98
    /// GroupName: ItemType
    /// </summary>
    public class ItemTypeMeta
    {
        [JsonPropertyName("__fileName__")]
        public string FileName { get; set; } = string.Empty;

        [JsonPropertyName("__snoID__")]
        public int SnoId { get; set; }

        [JsonPropertyName("__type__")]
        public string Type { get; set; } = string.Empty;

        [JsonPropertyName("arItemLabels")]
        public List<int> ItemLabels { get; set; } = [];

        [JsonPropertyName("fUsableByClass")]
        public List<int> UsableByClass { get; set; } = [];
    }
}
