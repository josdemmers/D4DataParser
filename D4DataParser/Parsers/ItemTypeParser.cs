using D4DataParser.Constants;
using D4DataParser.Entities;
using D4DataParser.Entities.Json;
using D4DataParser.Entities.Output;
using D4DataParser.Helpers;
using D4DataParser.Interfaces;
using D4DataParser.Mappings;
using D4DataParser.ViewModels.Entities;
using Microsoft.VisualBasic;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.Json;
using D4DataParser.Messages;

namespace D4DataParser.Parsers
{
    public class ItemTypeParser
    {
        private readonly ILanguageManager _languageManager;
        private readonly ISettingsManager _settingsManager;

        // Languages that put the item type before the quality and rarity text ("Yelmo legendario"), all the other
        // languages put it after ("Legendary Helm"). Taken from the ItemType label in ModalTradeItem.stl.json, the
        // game data has no format for it.
        private static readonly HashSet<string> ItemTypeFirstLanguageIds =
            new(StringComparer.OrdinalIgnoreCase) { "esES", "esMX", "frFR", "itIT", "ptBR" };

        // Languages that write the item name without spaces between the parts ("レジェンダリー兜", "传奇盔").
        private static readonly HashSet<string> NoSpaceLanguageIds =
            new(StringComparer.OrdinalIgnoreCase) { "jaJP", "zhCN", "zhHM", "zhTW" };

        private Dictionary<string, List<ItemTypeInfo>> _itemTypeInfoDictionary = [];
        // String format for the quality rarity info.
        private string _formatString = string.Empty;
        private Localisation _itemQuality = new();
        private string _languageId = string.Empty;
        private List<ArString> _qualities = [];
        private List<ArString> _rarities = [];

        // D4Data repo data
        private List<ItemTypeDetails> _itemTypeDetailsList = [];

        // Start of Constructors region

        #region Constructors

        public ItemTypeParser(ILanguageManager languageManager, ISettingsManager settingsManager)
        {
            _languageManager = languageManager;
            _settingsManager = settingsManager;
        }

        #endregion

        // Start of Events region

        #region Events

        #endregion

        // Start of Properties region

        #region Properties

        public string GameDataJsonPath => _settingsManager.Settings.GameDataJsonPath;

        public List<ItemTypeDetails> ItemTypes { get => _itemTypeDetailsList; set => _itemTypeDetailsList = value; }

        #endregion

        // Start of Event handlers region

        #region Event handlers

        #endregion

        // Start of Methods region

        #region Methods

        public void Parse()
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            var elapsedMs = watch.ElapsedMilliseconds;

            // First parse files that are not language specific.
            // Parse .\base\meta\ItemType\
            _itemTypeDetailsList.Clear();

            // The StringList folders of the enabled languages, used to check if a localisation file exists.
            var localisationDirectories = _languageManager.Languages
                .Where(l => l.IsEnabled)
                .Select(l => $"{GameDataJsonPath}\\{l.Id}_Text\\meta\\StringList\\")
                .Where(Directory.Exists)
                .ToList();

            var directory = $"{GameDataJsonPath}\\base\\meta\\ItemType\\";
            if (Directory.Exists(directory))
            {
                var fileEntries = Directory.EnumerateFiles(directory)
                    .Where(file => file.EndsWith(".json", StringComparison.OrdinalIgnoreCase));
                foreach (string fileName in fileEntries)
                {
                    using (FileStream stream = File.OpenRead(fileName))
                    {
                        // Register the converters
                        var options = new JsonSerializerOptions();
                        options.Converters.Add(new BoolConverter());
                        options.Converters.Add(new UIntConverter());

                        var itemTypeMetaJson = JsonSerializer.Deserialize<ItemTypeMeta>(stream, options) ?? new ItemTypeMeta();
                        var itemTypeDetails = new ItemTypeDetails(itemTypeMetaJson);

                        // Only set the localisation file name when it exists in an enabled language.
                        string fileNameLocalisation = ItemTypeDetails.GetFileNameLocalisation(itemTypeMetaJson.FileName);
                        if (localisationDirectories.Any(d => File.Exists(Path.Combine(d, fileNameLocalisation))))
                        {
                            itemTypeDetails.FileNameLocalisation = fileNameLocalisation;
                        }

                        _itemTypeDetailsList.Add(itemTypeDetails);
                    }
                }
            }

            // Parse language specific files.
            foreach (var language in _languageManager.Languages)
            {
                if (language.IsEnabled)
                {
                    if (Directory.Exists($"{GameDataJsonPath}\\{language.Id}_Text\\meta\\StringList\\"))
                    {
                        Debug.WriteLine($"{MethodBase.GetCurrentMethod()?.Name}: {language.Name} ({language.Id})");
                        BasicNotifier.Info($"{MethodBase.GetCurrentMethod()?.Name}: {language.Name} ({language.Id})", false);
                        ParseByLanguage(language.Id);
                        SaveItemTypes(language.Id);
                    }
                    else
                    {
                        Debug.WriteLine(
                            $"{MethodBase.GetCurrentMethod()?.Name}: Skipped {language.Name} ({language.Id}), not available.");
                    }
                }
                else
                {
                    Debug.WriteLine(
                        $"{MethodBase.GetCurrentMethod()?.Name}: Skipped {language.Name} ({language.Id}), not enabled.");
                }
            }

            watch.Stop();
            Debug.WriteLine($"{MethodBase.GetCurrentMethod()?.Name}: Elapsed time: {watch.ElapsedMilliseconds}");
        }

        private void ParseByLanguage(string languageId)
        {
            _languageId = languageId;

            // Initialise ItemTypeInfo
            var itemTypeInfoList = new List<ItemTypeInfo>();
            _itemTypeInfoDictionary[languageId] = itemTypeInfoList;

            // ItemQuality - ".\enUS_Text\meta\StringList\ItemQuality.stl.json"
            var fileLocation = $"{GameDataJsonPath}\\{languageId}_Text\\meta\\StringList\\ItemQuality.stl.json";
            var jsonAsText = File.ReadAllText(fileLocation);
            _itemQuality = System.Text.Json.JsonSerializer.Deserialize<Localisation>(jsonAsText) ?? new Localisation();

            // FormatString
            _formatString = _itemQuality.ArStrings.FirstOrDefault(s => s.SzLabel.Equals("FormatString", StringComparison.OrdinalIgnoreCase))?.SzText ?? string.Empty;

            // List quality
            _qualities = new List<ArString>
            {
                new(),
                _itemQuality.ArStrings.FirstOrDefault(s => s.SzLabel.Equals(ItemQualityConstants.Ancestral, StringComparison.OrdinalIgnoreCase)) ?? new()
            };

            // List rarerity
            _rarities = new List<ArString>
            {
                _itemQuality.ArStrings.FirstOrDefault(s => s.SzLabel.Equals(ItemRarityConstants.Normal, StringComparison.OrdinalIgnoreCase)) ?? new(),
                _itemQuality.ArStrings.FirstOrDefault(s => s.SzLabel.Equals(ItemRarityConstants.Magic, StringComparison.OrdinalIgnoreCase)) ?? new(),
                _itemQuality.ArStrings.FirstOrDefault(s => s.SzLabel.Equals(ItemRarityConstants.Rare, StringComparison.OrdinalIgnoreCase)) ?? new(),
                _itemQuality.ArStrings.FirstOrDefault(s => s.SzLabel.Equals(ItemRarityConstants.Legendary, StringComparison.OrdinalIgnoreCase)) ?? new(),
                _itemQuality.ArStrings.FirstOrDefault(s => s.SzLabel.Equals(ItemRarityConstants.Unique, StringComparison.OrdinalIgnoreCase)) ?? new(),
                _itemQuality.ArStrings.FirstOrDefault(s => s.SzLabel.Equals(ItemRarityConstants.Set, StringComparison.OrdinalIgnoreCase)) ?? new(),
                _itemQuality.ArStrings.FirstOrDefault(s => s.SzLabel.Equals(ItemRarityConstants.Mythic, StringComparison.OrdinalIgnoreCase)) ?? new()
            };

            foreach (var itemTypeDetails in _itemTypeDetailsList)
            {
                if (itemTypeDetails.FileNameLocalisation.Length == 0)
                {
                    continue;
                }

                // ".\enUS_Text\meta\StringList\ItemType_Amulet.stl.json"
                var itemTypeFile = $"{GameDataJsonPath}\\{languageId}_Text\\meta\\StringList\\{itemTypeDetails.FileNameLocalisation}";
                if (!File.Exists(itemTypeFile))
                {
                    continue;
                }

                var itemTypeLocalisation = System.Text.Json.JsonSerializer.Deserialize<Localisation>(File.ReadAllText(itemTypeFile)) ?? new Localisation();
                var name = itemTypeLocalisation.ArStrings.FirstOrDefault(s => s.SzLabel.Equals("Name", StringComparison.OrdinalIgnoreCase))?.SzText ?? string.Empty;
                var barbarianArsenalOverrideName = itemTypeLocalisation.ArStrings.FirstOrDefault(s => s.SzLabel.Equals("BarbarianArsenalOverrideName", StringComparison.OrdinalIgnoreCase))?.SzText ?? string.Empty;
                if (!string.IsNullOrWhiteSpace(name))
                {
                    // Add the display name for the GUI, only the English localisation file is used.
                    if (languageId.Equals("enUS"))
                    {
                        itemTypeDetails.DisplayName = name;
                    }
                }

                // Create the ItemTypeInfo objects needed to generate the output files.
                // 54: PlayerEquippable
                if (itemTypeDetails.ItemLabels.Contains(54))
                {
                    AddItemType(itemTypeInfoList, itemTypeDetails, name, barbarianArsenalOverrideName);
                    AddItemTypeSeasonal16(itemTypeInfoList, itemTypeDetails, name, barbarianArsenalOverrideName);
                }

                // 70, 71: Talisman Seal / Charm
                if (itemTypeDetails.ItemLabels.Contains(70) ||
                    itemTypeDetails.ItemLabels.Contains(71))
                {
                    AddItemTypeTalisman(itemTypeInfoList, itemTypeDetails, name);
                }

                // 41, 42: ConditionRune / EffectRune
                if (itemTypeDetails.ItemLabels.Contains(41) ||
                    itemTypeDetails.ItemLabels.Contains(42))
                {
                    AddItemTypeRune(itemTypeInfoList, itemTypeDetails, name);
                }

                // 38: DungeonKey
                if (itemTypeDetails.ItemLabels.Contains(38))
                {
                    AddItemTypeDungeonKey(itemTypeInfoList, itemTypeDetails, name);
                }
            }
        }

        private void AddItemType(List<ItemTypeInfo> itemTypeInfoList, ItemTypeDetails itemTypeDetails, string name, string barbarianArsenalOverrideName)
        {
            string itemTypeConstant = GetItemTypeConstant(itemTypeDetails);
            string genderTag = ParserHelpers.GetGenderTag(name);
            string rarityWithGenderUnique = ParserHelpers.GetGenderText(genderTag,
                _rarities.First(r => r.SzLabel.Equals(ItemRarityConstants.Unique, StringComparison.OrdinalIgnoreCase)).SzText);
            string rarityWithGenderMythic = ParserHelpers.GetGenderText(genderTag,
                _rarities.First(r => r.SzLabel.Equals(ItemRarityConstants.Mythic, StringComparison.OrdinalIgnoreCase)).SzText);
            string rarityWithGenderMythicUnique = $"{rarityWithGenderMythic} {rarityWithGenderUnique}";

            foreach (var quality in _qualities)
            {
                foreach (var rarity in _rarities)
                {
                    if (rarity.SzLabel.Equals(ItemRarityConstants.Set)) continue;

                    string qualityWithGender = ParserHelpers.GetGenderText(genderTag, quality.SzText);
                    string rarityWithGender = ParserHelpers.GetGenderText(genderTag, rarity.SzText);

                    // Add item type
                    string itemType = ParserHelpers.GetGenderText(genderTag, name);
                    string itemName = GetItemName(qualityWithGender, rarityWithGender, itemType);
                    AddItemTypeToList(itemTypeInfoList, itemName, rarity.SzLabel, itemTypeConstant);

                    // Add item type (Mythic Unique)
                    if (rarity.SzLabel.Equals(ItemRarityConstants.Mythic))
                    {
                        itemName = GetItemName(qualityWithGender, rarityWithGenderMythicUnique, itemType);
                        AddItemTypeToList(itemTypeInfoList, itemName, $"{ItemRarityConstants.Mythic}{ItemRarityConstants.Unique}", itemTypeConstant);
                    }

                    // Add item type - barbarianArsenalOverrideName
                    if (!string.IsNullOrWhiteSpace(barbarianArsenalOverrideName))
                    {
                        itemType = ParserHelpers.GetGenderText(genderTag, barbarianArsenalOverrideName);
                        itemName = GetItemName(qualityWithGender, rarityWithGender, itemType);
                        AddItemTypeToList(itemTypeInfoList, itemName, rarity.SzLabel, itemTypeConstant);

                        // Add item type - barbarianArsenalOverrideName (Mythic Unique)
                        if (rarity.SzLabel.Equals(ItemRarityConstants.Mythic))
                        {
                            itemName = GetItemName(qualityWithGender, rarityWithGenderMythicUnique, itemType);
                            AddItemTypeToList(itemTypeInfoList, itemName, rarity.SzLabel, itemTypeConstant);
                        }
                    }
                }
            }
        }

        private void AddItemTypeSeasonal16(List<ItemTypeInfo> itemTypeInfoList, ItemTypeDetails itemTypeDetails, string name, string barbarianArsenalOverrideName)
        {
            string itemTypeConstant = GetItemTypeConstant(itemTypeDetails);
            string genderTag = ParserHelpers.GetGenderTag(name);
            string rarityWithGenderHoradric = ParserHelpers.GetGenderText(genderTag,
                _itemQuality.ArStrings.FirstOrDefault(r => r.SzLabel.Equals("Ullo Sar", StringComparison.OrdinalIgnoreCase))?.SzText ?? string.Empty);

            if (string.IsNullOrWhiteSpace(rarityWithGenderHoradric)) return;

            foreach (var quality in _qualities)
            {
                foreach (var rarity in _rarities)
                {
                    if (rarity.SzLabel.Equals(ItemRarityConstants.Normal)) continue;
                    if (rarity.SzLabel.Equals(ItemRarityConstants.Magic)) continue;
                    if (rarity.SzLabel.Equals(ItemRarityConstants.Rare)) continue;
                    if (rarity.SzLabel.Equals(ItemRarityConstants.Unique)) continue;
                    if (rarity.SzLabel.Equals(ItemRarityConstants.Set)) continue;
                    if (rarity.SzLabel.Equals(ItemRarityConstants.Mythic)) continue;

                    string qualityWithGender = ParserHelpers.GetGenderText(genderTag, quality.SzText);
                    string rarityWithGender = ParserHelpers.GetGenderText(genderTag, rarity.SzText);

                    // Add item type
                    string itemType = ParserHelpers.GetGenderText(genderTag, name);
                    string itemName = GetItemName(qualityWithGender, $"{rarityWithGenderHoradric} {rarityWithGender}", itemType);
                    AddItemTypeToList(itemTypeInfoList, itemName, rarity.SzLabel, itemTypeConstant);

                    // Add item type - barbarianArsenalOverrideName
                    if (!string.IsNullOrWhiteSpace(barbarianArsenalOverrideName))
                    {
                        itemType = ParserHelpers.GetGenderText(genderTag, barbarianArsenalOverrideName);
                        itemName = GetItemName(qualityWithGender, $"{rarityWithGenderHoradric} {rarityWithGender}", itemType);
                        AddItemTypeToList(itemTypeInfoList, itemName, rarity.SzLabel, itemTypeConstant);
                    }
                }
            }
        }

        private void AddItemTypeTalisman(List<ItemTypeInfo> itemTypeInfoList, ItemTypeDetails itemTypeDetails, string name)
        {
            string itemTypeConstant = GetItemTypeConstant(itemTypeDetails);
            string genderTag = ParserHelpers.GetGenderTag(name);
            string rarityWithGenderUnique = ParserHelpers.GetGenderText(genderTag,
                _rarities.First(r => r.SzLabel.Equals(ItemRarityConstants.Unique, StringComparison.OrdinalIgnoreCase)).SzText);
            string rarityWithGenderMythic = ParserHelpers.GetGenderText(genderTag,
                _rarities.First(r => r.SzLabel.Equals(ItemRarityConstants.Mythic, StringComparison.OrdinalIgnoreCase)).SzText);
            string rarityWithGenderMythicUnique = $"{rarityWithGenderMythic} {rarityWithGenderUnique}";

            foreach (var quality in _qualities)
            {
                foreach (var rarity in _rarities)
                {
                    if (rarity.SzLabel.Equals(ItemRarityConstants.Normal)) continue;
                    if (rarity.SzLabel.Equals(ItemRarityConstants.Set) && itemTypeDetails.ItemLabels.Contains(70)) continue;

                    string qualityWithGender = ParserHelpers.GetGenderText(genderTag, quality.SzText);
                    string rarityWithGender = ParserHelpers.GetGenderText(genderTag, rarity.SzText);

                    // Add item type
                    string itemType = ParserHelpers.GetGenderText(genderTag, name);
                    string itemName = GetItemName(qualityWithGender, rarityWithGender, itemType);
                    AddItemTypeToList(itemTypeInfoList, itemName, rarity.SzLabel, itemTypeConstant);

                    // Add item type (Mythic Unique)
                    if (rarity.SzLabel.Equals(ItemRarityConstants.Mythic))
                    {
                        itemName = GetItemName(qualityWithGender, rarityWithGenderMythicUnique, itemType);
                        AddItemTypeToList(itemTypeInfoList, itemName, $"{ItemRarityConstants.Mythic}{ItemRarityConstants.Unique}", itemTypeConstant);
                    }
                }
            }
        }

        private void AddItemTypeRune(List<ItemTypeInfo> itemTypeInfoList, ItemTypeDetails itemTypeDetails, string name)
        {
            string itemTypeConstant = GetItemTypeConstant(itemTypeDetails);
            string genderTag = ParserHelpers.GetGenderTag(name);

            foreach (var quality in _qualities)
            {
                foreach (var rarity in _rarities)
                {
                    if (rarity.SzLabel.Equals(ItemRarityConstants.Normal)) continue;
                    if (rarity.SzLabel.Equals(ItemRarityConstants.Unique)) continue;
                    if (rarity.SzLabel.Equals(ItemRarityConstants.Set)) continue;
                    if (rarity.SzLabel.Equals(ItemRarityConstants.Mythic)) continue;

                    string qualityWithGender = ParserHelpers.GetGenderText(genderTag, quality.SzText);
                    string rarityWithGender = ParserHelpers.GetGenderText(genderTag, rarity.SzText);

                    // Add item type
                    string itemType = ParserHelpers.GetGenderText(genderTag, name);
                    string itemName = GetItemName(qualityWithGender, rarityWithGender, itemType);
                    AddItemTypeToList(itemTypeInfoList, itemName, rarity.SzLabel, itemTypeConstant);
                }
            }
        }

        private void AddItemTypeDungeonKey(List<ItemTypeInfo> itemTypeInfoList, ItemTypeDetails itemTypeDetails, string name)
        {
            if (itemTypeDetails.FileNameLocalisation.Equals("ItemType_DungeonKey_Bloodied.stl.json")) return;
            if (itemTypeDetails.FileNameLocalisation.Equals("ItemType_DungeonKey_BloodiedLair.stl.json")) return;
            if (itemTypeDetails.FileNameLocalisation.Equals("ItemType_DungeonKey_Slaughterhouse.stl.json")) return;

            string itemTypeConstant = string.Empty;
            string genderTag = ParserHelpers.GetGenderTag(name);
            if (itemTypeDetails.FileNameLocalisation.Equals("ItemType_DungeonKey.stl.json"))
            {
                itemTypeConstant = ItemTypeConstants.Sigil;
            }
            else if (itemTypeDetails.FileNameLocalisation.Equals("ItemType_DungeonKey_DungeonEscalation.stl.json"))
            {
                itemTypeConstant = ItemTypeConstants.DungeonEscalation;
            }

            // Add item type
            string itemType = ParserHelpers.GetGenderText(genderTag, name);
            AddItemTypeToList(itemTypeInfoList, itemType, string.Empty, itemTypeConstant);
        }

        private void AddItemTypeToList(List<ItemTypeInfo> itemTypeInfoList, string itemName, string rarity, string itemTypeConstant)
        {
            if (!itemTypeInfoList.Any(t => t.Name.Equals(itemName)))
            {
                itemTypeInfoList.Add(new ItemTypeInfo
                {
                    Name = itemName,
                    Rarerity = rarity,
                    Type = itemTypeConstant
                });
            }
        }

        /// <summary>
        /// True when the language puts the item type before the quality and rarity text.
        /// </summary>
        private static bool IsItemTypeFirst(string languageId)
        {
            return ItemTypeFirstLanguageIds.Contains(languageId);
        }

        /// <summary>
        /// Combines quality, rarity and item type, e.g. "Ancestral Legendary Helm" (enUS) or
        /// "Heaume ancestral légendaire" (frFR). The order of quality and rarity comes from the FormatString
        /// of the language, only the position of the item type is set by <see cref="IsItemTypeFirst"/>.
        /// </summary>
        private string GetItemName(string quality, string rarity, string itemType)
        {
            string qualityAndRarity = _formatString
                .Replace("{s1}", quality)
                .Replace("{s2}", rarity)
                .Trim();

            string separator = NoSpaceLanguageIds.Contains(_languageId) ? string.Empty : " ";

            return IsItemTypeFirst(_languageId)
                ? $"{itemType}{separator}{qualityAndRarity}".Trim()
                : $"{qualityAndRarity}{separator}{itemType}".Trim();
        }

        private string GetItemTypeConstant(ItemTypeDetails itemTypeDetails)
        {
            string itemTypeConstant;
            // PlayerEquippable
            if (itemTypeDetails.ItemLabels.Contains(0) &&
                !itemTypeDetails.ItemLabels.Contains(10) &&
                !itemTypeDetails.ItemLabels.Contains(11) &&
                !itemTypeDetails.ItemLabels.Contains(23))
            {
                itemTypeConstant = ItemTypeConstants.Weapon;
            }
            else if (itemTypeDetails.ItemLabels.Contains(10) ||
                     itemTypeDetails.ItemLabels.Contains(11))
            {
                itemTypeConstant = ItemTypeConstants.Ranged;
            }
            else if (itemTypeDetails.ItemLabels.Contains(16))
            {
                itemTypeConstant = ItemTypeConstants.Helm;
            }
            else if (itemTypeDetails.ItemLabels.Contains(17))
            {
                itemTypeConstant = ItemTypeConstants.Chest;
            }
            else if (itemTypeDetails.ItemLabels.Contains(19))
            {
                itemTypeConstant = ItemTypeConstants.Ring;
            }
            else if (itemTypeDetails.ItemLabels.Contains(23))
            {
                itemTypeConstant = ItemTypeConstants.Offhand;
            }
            else if (itemTypeDetails.ItemLabels.Contains(26))
            {
                itemTypeConstant = ItemTypeConstants.Amulet;
            }
            else if (itemTypeDetails.ItemLabels.Contains(28))
            {
                itemTypeConstant = ItemTypeConstants.Gloves;
            }
            else if (itemTypeDetails.ItemLabels.Contains(29))
            {
                itemTypeConstant = ItemTypeConstants.Boots;
            }
            else if (itemTypeDetails.ItemLabels.Contains(30))
            {
                itemTypeConstant = ItemTypeConstants.Pants;
            } // Talisman Seal / Charm 
            else if (itemTypeDetails.ItemLabels.Contains(70))
            {
                itemTypeConstant = ItemTypeConstants.HoradricSeal;
            }
            else if (itemTypeDetails.ItemLabels.Contains(71))
            {
                itemTypeConstant = ItemTypeConstants.Charm;
            } // ConditionRune / EffectRune
            else if (itemTypeDetails.ItemLabels.Contains(41) ||
                     itemTypeDetails.ItemLabels.Contains(42))
            {
                itemTypeConstant = ItemTypeConstants.Rune;
            }
            else
            {
                throw new NotImplementedException($"No matching ItemTypeConstants found: {string.Join(", ", itemTypeDetails.ItemLabels)}");
            }

            return itemTypeConstant;
        }

        private void SaveItemTypes(string languageId)
        {
            string fileName = $"Data/ItemTypes.{languageId}.json";
            string path = Path.GetDirectoryName(fileName) ?? string.Empty;
            Directory.CreateDirectory(path);

            using FileStream stream = File.Create(fileName);
            var options = new JsonSerializerOptions { WriteIndented = true };
            options.Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping;
            JsonSerializer.Serialize(stream, _itemTypeInfoDictionary[languageId], options);
        }

        #endregion

    }
}
