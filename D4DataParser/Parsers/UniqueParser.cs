using D4DataParser.Entities.Json;
using D4DataParser.Entities.Output;
using D4DataParser.Helpers;
using D4DataParser.Interfaces;
using D4DataParser.Messages;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.Json;

namespace D4DataParser.Parsers
{
    public class UniqueParser
    {
        private readonly ILanguageManager _languageManager;
        private readonly ISettingsManager _settingsManager;

        private string _languageId = string.Empty;
        private Dictionary<string, List<UniqueInfo>> _uniqueInfoDictionary = new Dictionary<string, List<UniqueInfo>>();

        // D4Data repo data
        private List<AffixMeta> _affixMetaJsonList = new List<AffixMeta>();
        private List<ItemMeta> _itemMetaJsonList = new List<ItemMeta>();
        private Dictionary<long, string> _uniqueItemDictionary = new Dictionary<long, string>();

        // Start of Constructors region

        #region Constructors

        public UniqueParser(ILanguageManager languageManager, ISettingsManager settingsManager)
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

            // Parse CoreTOC.dat.json -- Sigils
            string coreTOCPath = $"{GameDataJsonPath}\\base\\CoreTOC.dat.json";
            int coreTocGroupIndex = 42;
            var jsonAsText = File.ReadAllText(coreTOCPath);
            var coreTocDictionary =
                System.Text.Json.JsonSerializer.Deserialize<Dictionary<long, Dictionary<long, string>>>(jsonAsText) ??
                new Dictionary<long, Dictionary<long, string>>();
            var uniqueDictionary = coreTocDictionary.ContainsKey(coreTocGroupIndex)
                ? coreTocDictionary[coreTocGroupIndex]
                : new Dictionary<long, string>();

            foreach (var item in uniqueDictionary.Where(kvp =>
                         !kvp.Value.StartsWith("Item_", StringComparison.InvariantCultureIgnoreCase) ||
                         !kvp.Value.Contains("_Unique_", StringComparison.InvariantCultureIgnoreCase) ||
                         kvp.Value.Contains("_TEST_", StringComparison.InvariantCultureIgnoreCase) ||
                         kvp.Value.Contains("_NoPowers", StringComparison.InvariantCultureIgnoreCase) ||
                         kvp.Value.Contains("Item_S10", StringComparison.InvariantCultureIgnoreCase)).ToList())
                // Item_S10: From season 10 unique feature where unique aspects could be found on other item slots.
            {
                uniqueDictionary.Remove(item.Key);
            }

            _uniqueItemDictionary = uniqueDictionary;

            // Register the parser converters
            var options = new JsonSerializerOptions();
            options.Converters.Add(new BoolConverter());
            options.Converters.Add(new UIntConverter());

            // Parse .\base\meta\Item\
            _itemMetaJsonList = new List<ItemMeta>();
            var directory = $"{GameDataJsonPath}\\base\\meta\\Item\\";
            if (Directory.Exists(directory))
            {
                var fileEntries = Directory.EnumerateFiles(directory)
                    .Where(file => file.EndsWith(".json", StringComparison.OrdinalIgnoreCase));
                foreach (var fileName in fileEntries)
                {
                    using (FileStream stream = File.OpenRead(fileName))
                    {
                        var itemMetaJson = JsonSerializer.Deserialize<ItemMeta>(stream, options) ?? new ItemMeta();
                        _itemMetaJsonList.Add(itemMetaJson);
                    }
                }
            }

            // Parse .\base\meta\Affix\
            _affixMetaJsonList = new List<AffixMeta>();
            directory = $"{GameDataJsonPath}\\base\\meta\\Affix\\";
            if (Directory.Exists(directory))
            {
                var fileEntries = Directory.EnumerateFiles(directory)
                    .Where(file => file.EndsWith(".json", StringComparison.OrdinalIgnoreCase));
                foreach (string fileName in fileEntries)
                {
                    using (FileStream stream = File.OpenRead(fileName))
                    {
                        var affixMetaJson = JsonSerializer.Deserialize<AffixMeta>(stream, options) ?? new AffixMeta();
                        _affixMetaJsonList.Add(affixMetaJson);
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
                        BasicNotifier.Info($"{MethodBase.GetCurrentMethod()?.Name}: {language.Name} ({language.Id})",
                            false);
                        ParseByLanguage(language.Id);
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

            var uniqueInfoList = new List<UniqueInfo>();
            _uniqueInfoDictionary[languageId] = uniqueInfoList;
            foreach (var item in _uniqueItemDictionary)
            {
                string idNameItem = item.Value.Substring(5);
                var itemMeta = _itemMetaJsonList.FirstOrDefault(i => i.FileName.EndsWith($"{idNameItem}.itm"));

                Debug.WriteLine($"{MethodBase.GetCurrentMethod()?.Name}: Validating ({item.Key}) {item.Value}");

                if (itemMeta == null)
                {
                    Debug.WriteLine($"{MethodBase.GetCurrentMethod()?.Name}: Skipped. Item file not found: {idNameItem}.itm");
                    BasicNotifier.Warn($"{MethodBase.GetCurrentMethod()?.Name}: Skipped. Item file not found: {idNameItem}.itm. {item.Key} {item.Value}", false);
                    continue;
                }

                // Find affix with a snoPassivePower
                foreach (var forcedAffix in itemMeta.ArForcedAffixes)
                {
                    int idSno = forcedAffix.Raw;
                    string idName = forcedAffix.Name;
                    var affixMeta = _affixMetaJsonList.FirstOrDefault(a => a.SnoId == idSno);

                    if (affixMeta == null)
                    {
                        Debug.WriteLine($"{MethodBase.GetCurrentMethod()?.Name}: Skipped. Affix not found. {idSno} {idName}");
                        BasicNotifier.Warn($"{MethodBase.GetCurrentMethod()?.Name}: Skipped. Affix not found. {idSno} {idName}", false);
                        continue;
                    }

                    // Skip all normal affixes. Only need the aspect.
                    if (affixMeta.SnoPassivePower == null && affixMeta.EMagicType == 0) continue;

                    string idNameItemActor = itemMeta.SnoActor.Name;
                    uniqueInfoList.Add(new UniqueInfo
                    {
                        IdSno = idSno.ToString(),
                        IdName = idName,
                        IdNameItem = idNameItem,
                        IdNameItemActor = idNameItemActor,
                        AllowedForPlayerClass = affixMeta.AllowedForPlayerClass,
                        AllowedItemLabels = affixMeta.ArAllowedItemLabels,
                        MagicType = affixMeta.EMagicType
                    });
                }
            }

            // Update unique class
            // - Localisation data
            foreach (var unique in uniqueInfoList)
            {
                Debug.WriteLine($"{MethodBase.GetCurrentMethod()?.Name}: Processing ({unique.IdSno}) {unique.IdName} {unique.IdNameItem}");

                // Find localisation data
                string directory = $"{GameDataJsonPath}\\{languageId}_Text\\meta\\StringList\\";
                string fileNameAffix = $"Affix_{unique.IdName}.stl.json";
                string fileNameItem = $"Item_{unique.IdNameItem}.stl.json";

                if (!File.Exists($"{directory}{fileNameItem}") || !File.Exists($"{directory}{fileNameAffix}"))
                {
                    Debug.WriteLine($"{MethodBase.GetCurrentMethod()?.Name}: Skipped");
                    BasicNotifier.Warn($"{MethodBase.GetCurrentMethod()?.Name}: Skipped. ({unique.IdSno}) {unique.IdName} {unique.IdNameItem}", false);
                    continue;
                }

                // Get item localisation              
                var jsonAsText = File.ReadAllText($"{directory}{fileNameItem}");
                var localisation = JsonSerializer.Deserialize<Localisation>(jsonAsText);
                if (localisation != null)
                {
                    var localisationName = localisation.ArStrings.FirstOrDefault(l => l.SzLabel.Equals("name", StringComparison.OrdinalIgnoreCase));
                    if (localisationName != null)
                    {
                        // Remove variants (no idea where to get the correct form, so using the first one for now)
                        var names = localisationName.SzText.Contains("]") ? localisationName.SzText.Split(new char[] { '[', ']' }, StringSplitOptions.RemoveEmptyEntries) : [];
                        unique.Name = names.Count() > 1 ? names[1] : localisationName.SzText;
                        unique.Name = unique.Name.Trim();
                    }
                }

                // Get affix/aspect localisation
                jsonAsText = File.ReadAllText($"{directory}{fileNameAffix}");
                localisation = JsonSerializer.Deserialize<Localisation>(jsonAsText);
                if (localisation != null)
                {
                    var localisationDesc = localisation.ArStrings.FirstOrDefault(l => l.SzLabel.Equals("desc", StringComparison.OrdinalIgnoreCase));
                    if (localisationDesc != null)
                    {
                        unique.Localisation = localisationDesc.SzText;
                        unique.Description = localisationDesc.SzText;

                        unique.Description = ParserHelpers.RemoveTextStyling(unique.Description);
                        unique.Description = ParserHelpers.ReplaceNumericPlaceholders(unique.Description);
                        unique.Description = ParserHelpers.ApplyStringPlaceholderMappings(unique.Description);
                        unique.DescriptionClean = ParserHelpers.CleanupDescription(unique.Description);
                    }
                }
            }

            // Remove - Skipped
            uniqueInfoList.RemoveAll(u => string.IsNullOrWhiteSpace(u.Localisation) || string.IsNullOrWhiteSpace(u.Name));

            // Remove - Not implemented
            uniqueInfoList.RemoveAll(u => u.Localisation.Length < 20); // For most languages set as TBD.
            uniqueInfoList.RemoveAll(u => u.Name.StartsWith("PH"));
            uniqueInfoList.RemoveAll(u => u.Name.StartsWith("(PH)"));
            uniqueInfoList.RemoveAll(u => u.Name.StartsWith("[PH]"));
            uniqueInfoList.RemoveAll(u => u.Name.StartsWith("[ph_"));

            // Remove - Test items
            uniqueInfoList.RemoveAll(u =>
                u.IdNameItem.Equals("Gloves_Unique_Barbarian_099") ||
                u.IdNameItem.Equals("Gloves_Unique_Druid_95") ||
                u.IdNameItem.Equals("Gloves_Unique_Druid_97") ||
                u.IdNameItem.Equals("Gloves_Unique_Necromancer_99") ||
                u.IdNameItem.Equals("Helm_Unique_Druid_95") ||
                u.IdNameItem.Equals("Helm_Unique_Generic_125") ||
                u.IdNameItem.Equals("Helm_Unique_Necro_95") ||
                u.IdNameItem.Equals("Helm_Unique_Necro_98") ||
                u.IdNameItem.Equals("Helm_Unique_Rogue_95") ||
                u.IdNameItem.Equals("Pants_Unique_Barbarian_099")
            );

            // Sort
            uniqueInfoList.Sort((x, y) =>
            {
                return string.Compare(x.Name, y.Name, StringComparison.Ordinal);
            });

            // Combine similar uniques - Create lists
            foreach (var uniqueInfo in uniqueInfoList)
            {
                var uniqueInfoDuplicates = uniqueInfoList.FindAll(a => a.DescriptionClean.Equals(uniqueInfo.DescriptionClean));
                foreach (var uniqueInfoDuplicate in uniqueInfoDuplicates)
                {
                    if (!uniqueInfo.IdSnoList.Any(u => u.Equals(uniqueInfoDuplicate.IdSno)))
                    {
                        uniqueInfo.IdSnoList.Add(uniqueInfoDuplicate.IdSno);
                    }
                    if (!uniqueInfo.IdNameList.Any(u => u.Equals(uniqueInfoDuplicate.IdName)))
                    {
                        uniqueInfo.IdNameList.Add(uniqueInfoDuplicate.IdName);
                    }
                    if (!uniqueInfo.IdNameItemList.Any(u => u.Equals(uniqueInfoDuplicate.IdNameItem)))
                    {
                        uniqueInfo.IdNameItemList.Add(uniqueInfoDuplicate.IdNameItem);
                    }
                }
            }

            // Combine similar uniques - Sort. To keep output files consistent across versions.
            foreach (var uniqueInfo in uniqueInfoList)
            {
                uniqueInfo.IdSnoList.Sort((x, y) =>
                {
                    return string.Compare(x, y, StringComparison.Ordinal);
                });
                uniqueInfo.IdNameList.Sort((x, y) =>
                {
                    return string.Compare(x, y, StringComparison.Ordinal);
                });
                uniqueInfo.IdNameItemList.Sort((x, y) =>
                {
                    return string.Compare(x, y, StringComparison.Ordinal);
                });
            }

            // Combine similar uniques - Update sno/name
            foreach (var uniqueInfo in uniqueInfoList)
            {
                uniqueInfo.IdSno = string.Join(";", uniqueInfo.IdSnoList);
                uniqueInfo.IdName = string.Join(";", uniqueInfo.IdNameList);
                uniqueInfo.IdNameItem = string.Join(";", uniqueInfo.IdNameItemList);
            }

            SaveUniques(languageId);
            ValidateUniques(languageId);
        }

        public List<UniqueInfo> GetUniques(string languageId)
        {
            return _uniqueInfoDictionary[languageId];
        }

        private void SaveUniques(string languageId)
        {
            // Create export list without any duplicates
            var uniqueInfoList = _uniqueInfoDictionary[languageId];
            var uniqueInfoListExport = new List<UniqueInfo>();
            foreach (var uniqueInfo in uniqueInfoList)
            {
                if (uniqueInfoListExport.Any(a => a.DescriptionClean.Equals(uniqueInfo.DescriptionClean))) continue;

                uniqueInfoListExport.Add(uniqueInfo);
            }

            string fileName = $"Data/Uniques.{languageId}.json";
            string path = Path.GetDirectoryName(fileName) ?? string.Empty;
            Directory.CreateDirectory(path);

            using FileStream stream = File.Create(fileName);
            var options = new JsonSerializerOptions { WriteIndented = true };
            options.Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping;
            JsonSerializer.Serialize(stream, uniqueInfoListExport, options);
        }

        private void ValidateUniques(string languageId)
        {
            var uniqueInfoList = _uniqueInfoDictionary[languageId];
            foreach (var uniqueInfo in uniqueInfoList)
            {
                if (uniqueInfo.Description.Contains("{") || uniqueInfo.Description.Contains("}") ||
                    uniqueInfo.Description.Contains("[") || uniqueInfo.Description.Contains("]") ||
                    uniqueInfo.Description.Contains("|4"))
                {
                    Debug.WriteLine($"{MethodBase.GetCurrentMethod()?.Name}: {uniqueInfo.IdName}: missed formatting.");
                    BasicNotifier.Warn($"{MethodBase.GetCurrentMethod()?.Name}: {uniqueInfo.IdName}: missed formatting.", false);
                }
            }
        }

        #endregion
    }
}
