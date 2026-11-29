using System.Text.Json.Serialization;

namespace D4DataParser.Entities.Json
{
    public class PowerMeta
    {
        [JsonPropertyName("__fileName__")]
        public string FileName { get; set; } = string.Empty;
        
        [JsonPropertyName("__snoID__")]
        public int SnoId { get; set; }
    }
}
