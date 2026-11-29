using System.Text.Json.Serialization;

namespace D4DataParser.Entities.Json
{
    public class AspectMeta
    {
        [JsonPropertyName("__fileName__")]
        public string FileName { get; set; }

        [JsonPropertyName("__snoID__")]
        public int SnoId { get; set; }

        [JsonPropertyName("__type__")]
        public string Type { get; set; }

        [JsonPropertyName("__typeHash__")]
        public long TypeHash { get; set; }

        [JsonPropertyName("snoAffix")]
        public SnoAffix SnoAffix { get; set; }
    }

    public class SnoAffix
    {
        [JsonPropertyName("__raw__")]
        public int Raw { get; set; }

        [JsonPropertyName("__group__")]
        public int Group { get; set; }

        [JsonPropertyName("__type__")]
        public string Type { get; set; }

        [JsonPropertyName("__typeHash__")]
        public long TypeHash { get; set; }

        [JsonPropertyName("__targetFileName__")]
        public string TargetFileName { get; set; }

        [JsonPropertyName("groupName")]
        public string GroupName { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; }
    }
}
