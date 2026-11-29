using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace D4DataParser.Entities.Json
{
    public class ItemMeta
    {
        [JsonPropertyName("__fileName__")]
        public string FileName { get; set; }

        [JsonPropertyName("__snoID__")]
        public int SnoId { get; set; }

        [JsonPropertyName("__type__")] 
        public string Type { get; set; }
        
        [JsonPropertyName("__typeHash__")] 
        public long TypeHash { get; set; }

        [JsonPropertyName("snoActor")]
        public SnoActor SnoActor { get; set; }

        [JsonPropertyName("snoItemType")]
        public SnoItemType SnoItemType {  get; set; }

        [JsonPropertyName("eMagicType")]
        public int EMagicType { get; set; }

        [JsonPropertyName("arInherentAffixes")]
        public List<ArInherentAffix> ArInherentAffixes { get; set; }

        [JsonPropertyName("arForcedAffixes")]
        public List<ArForcedAffix> ArForcedAffixes { get; set; }

        [JsonPropertyName("fUsableByClass")]
        public List<int> UsableByClass { get; set; }
    }

    public class SnoActor
    {
        [JsonPropertyName("groupName")]
        public string GroupName { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; }
    }

    public class SnoItemType
    {
        [JsonPropertyName("groupName")]
        public string GroupName { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; }
    }

    public class ArInherentAffix
    {
        [JsonPropertyName("__raw__")]
        public int Raw { get; set; }

        [JsonPropertyName("__targetFileName__")]
        public string TargetFileName { get; set; }

        [JsonPropertyName("groupName")]
        public string GroupName { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; }
    }

    public class ArForcedAffix
    {
        [JsonPropertyName("__raw__")]
        public int Raw { get; set; }

        [JsonPropertyName("__targetFileName__")]
        public string TargetFileName { get; set; }

        [JsonPropertyName("groupName")]
        public string GroupName { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; }
    }
}
