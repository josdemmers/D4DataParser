using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace D4DataParser.Entities.Json
{
    public class AffixMeta
    {
        [JsonPropertyName("__fileName__")]
        public string FileName { get; set; }

        [JsonPropertyName("__snoID__")]
        public int SnoId { get; set; }

        [JsonPropertyName("__type__")]
        public string Type { get; set; }

        [JsonPropertyName("__typeHash__")]
        public long TypeHash { get; set; }

        [JsonPropertyName("dwFlags")]
        public int DwFlags { get; set; }

        [JsonPropertyName("eMagicType")]
        public int EMagicType { get; set; }

        [JsonPropertyName("eCategory")]
        public int ECategory { get; set; }

        [JsonPropertyName("nItemPowerMin")]
        public int NItemPowerMin { get; set; }

        [JsonPropertyName("nItemPowerMax")]
        public int NItemPowerMax { get; set; }

        [JsonPropertyName("tCost")]
        public TCost TCost { get; set; }

        [JsonPropertyName("nWeight")]
        public int NWeight { get; set; }

        [JsonPropertyName("flGreaterAffixPowerBonus")]
        public double FlGreaterAffixPowerBonus { get; set; }

        [JsonPropertyName("snoRareNamePrefixStringList")]
        public SnoRareNamePrefixStringList SnoRareNamePrefixStringList { get; set; }

        [JsonPropertyName("snoRareNameSuffixStringList")]
        public SnoRareNameSuffixStringList SnoRareNameSuffixStringList { get; set; }

        [JsonPropertyName("gbidAffixFamily")]
        public GbidAffixFamily GbidAffixFamily { get; set; }

        [JsonPropertyName("fAllowedForPlayerClass")]
        public List<int> AllowedForPlayerClass { get; set; }

        [JsonPropertyName("arAllowedItemLabels")]
        public List<int> ArAllowedItemLabels { get; set; }

        [JsonPropertyName("dwAllowedQualityLevels")]
        public int DwAllowedQualityLevels { get; set; }

        [JsonPropertyName("eAffixType")]
        public int EAffixType { get; set; }

        [JsonPropertyName("arMaxLegendaryRanks")]
        public List<int> ArMaxLegendaryRanks { get; set; }

        [JsonPropertyName("ptItemAffixAttributes")]
        public List<PtItemAffixAttribute> PtItemAffixAttributes { get; set; }

        [JsonPropertyName("arStaticValues")]
        public List<double> ArStaticValues { get; set; }

        [JsonPropertyName("snoPassivePower")]
        public SnoPassivePower SnoPassivePower { get; set; }

        [JsonPropertyName("snoClassRequirement")]
        public SnoClassRequirement SnoClassRequirement { get; set; }

        [JsonPropertyName("arAffixSkillTags")]
        public List<ArAffixSkillTag> ArAffixSkillTags { get; set; }

        [JsonPropertyName("arPowerToModify")]
        public List<ArPowerToModify> ArPowerToModify { get; set; }

        [JsonPropertyName("arSkillTagsToAdd")]
        public List<ArSkillTagsToAdd> ArSkillTagsToAdd { get; set; }

        [JsonPropertyName("arSkillTagsToRemove")]
        public List<ArSkillTagsToRemove> ArSkillTagsToRemove { get; set; }

        //arConditionalSkillTags
        [JsonPropertyName("gbidMalignantColor")]
        public GbidMalignantColor GbidMalignantColor { get; set; }

        [JsonPropertyName("bIsTemperedAffix")]
        public int IsTemperedAffix { get; set; }
    }

    public class ArAffixSkillTag
    {
        //public object __raw__ { get; set; }
        //public string __type__ { get; set; }
        //public object __typeHash__ { get; set; }
        [JsonPropertyName("group")]
        public int Group { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; }
    }

    public class ArPowerToModify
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

    public class ArSkillTagsToAdd
    {
        [JsonPropertyName("__raw__")]
        public long Raw { get; set; }

        [JsonPropertyName("__type__")]
        public string Type { get; set; }

        [JsonPropertyName("__typeHash__")]
        public long TypeHash { get; set; }

        [JsonPropertyName("group")]
        public int Group { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; }
    }

    public class ArSkillTagsToRemove
    {
        [JsonPropertyName("__raw__")]
        public long Raw { get; set; }

        [JsonPropertyName("__type__")]
        public string Type { get; set; }

        [JsonPropertyName("__typeHash__")]
        public long TypeHash { get; set; }

        [JsonPropertyName("group")]
        public int Group { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; }
    }

    public class GbidAffixFamily
    {
        [JsonPropertyName("__raw__")]
        public long Raw { get; set; }

        [JsonPropertyName("__type__")]
        public string Type { get; set; }

        [JsonPropertyName("__typeHash__")]
        public long TypeHash { get; set; }

        [JsonPropertyName("group")]
        public int Group { get; set; }
    }

    public class GbidFormula
    {
        [JsonPropertyName("__raw__")]
        public long Raw { get; set; }

        [JsonPropertyName("__type__")]
        public string Type { get; set; }

        [JsonPropertyName("__typeHash__")]
        public long TypeHash { get; set; }

        [JsonPropertyName("group")]
        public int Group { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; }
    }

    public class GbidMalignantColor
    {
        [JsonPropertyName("__raw__")]
        public long Raw { get; set; }

        [JsonPropertyName("__type__")]
        public string Type { get; set; }

        [JsonPropertyName("__typeHash__")]
        public long TypeHash { get; set; }

        [JsonPropertyName("group")]
        public int Group { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; }
    }

    public class PtItemAffixAttribute
    {
        [JsonPropertyName("__type__")]
        public string Type { get; set; }

        [JsonPropertyName("__typeHash__")]
        public long TypeHash { get; set; }

        [JsonPropertyName("bIgnoreLegendaryScaling")]
        public int BIgnoreLegendaryScaling { get; set; }

        [JsonPropertyName("tAttribute")]
        public TAttribute TAttribute { get; set; }
    }

    public class SnoClassRequirement
    {
        [JsonPropertyName("__raw__")]
        public long Raw { get; set; }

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

    public class SnoPassivePower
    {
        [JsonPropertyName("__raw__")]
        public long Raw { get; set; }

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

    public class SnoRareNamePrefixStringList
    {
        [JsonPropertyName("__raw__")]
        public long Raw { get; set; }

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

    public class SnoRareNameSuffixStringList
    {
        [JsonPropertyName("__raw__")]
        public long Raw { get; set; }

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

    public class SzAttributeFormula
    {
        [JsonPropertyName("value")]
        public string Value { get; set; }

        [JsonPropertyName("compiled")]
        public string Compiled { get; set; }
    }

    public class TAttribute
    {
        [JsonPropertyName("__type__")]
        public string Type { get; set; }

        [JsonPropertyName("__typeHash__")]
        public long TypeHash { get; set; }

        [JsonPropertyName("eAttribute")]
        public int EAttribute { get; set; }

        [JsonPropertyName("__eAttribute_name__")]
        public string EAttributeName { get; set; }

        [JsonPropertyName("nParam")]
        public uint NParam { get; set; } // Keep this at uint, need to automatic fix overflowed values.

        [JsonPropertyName("szAttributeFormula")]
        public SzAttributeFormula SzAttributeFormula { get; set; }

        [JsonPropertyName("gbidFormula")]
        public GbidFormula GbidFormula { get; set; }
    }

    public class TCost
    {
        [JsonPropertyName("value")]
        public string Value { get; set; }

        [JsonPropertyName("compiled")]
        public string Compiled { get; set; }
    }
}
