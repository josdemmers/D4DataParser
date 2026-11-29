using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace D4DataParser.Entities.Json
{
    public class Localisation
    {
        [JsonPropertyName("__fileName__")]
        public string FileName { get; set; } = string.Empty;

        [JsonPropertyName("__snoID__")]
        public int SnoId { get; set; }

        [JsonPropertyName("__type__")]
        public string Type { get; set; } = string.Empty;

        [JsonPropertyName("arStrings")] 
        public List<ArString> ArStrings { get; set; } = [];
    }

    public class ArString
    {
        [JsonPropertyName("__type__")]
        public string Type { get; set; } = string.Empty;

        [JsonPropertyName("szLabel")]
        public string SzLabel { get; set; } = string.Empty;

        [JsonPropertyName("szText")]
        public string SzText { get; set; } = string.Empty;

        [JsonPropertyName("hLabel")]
        public long HLabel { get; set; }
    }
}
