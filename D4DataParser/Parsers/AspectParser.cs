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
using System.Xml;

namespace D4DataParser.Parsers
{
    public class AspectParser
    {
        private readonly ILanguageManager _languageManager;
        private readonly ISettingsManager _settingsManager;

        private Dictionary<string, List<AspectInfo>> _aspectInfoDictionary = new Dictionary<string, List<AspectInfo>>();
        private string _languageId = string.Empty;

        // D4Data repo data
        private Dictionary<long, string> _affixDictionary = new Dictionary<long, string>();
        private Dictionary<long, string> _aspectDictionary = new Dictionary<long, string>();
        private List<AffixMeta> _affixMetaJsonList = new List<AffixMeta>();
        private List<AspectMeta> _aspectMetaJsonList = new List<AspectMeta>();

        // Start of Constructors region

        #region Constructors

        public AspectParser(ILanguageManager languageManager, ISettingsManager settingsManager)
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

            // Register the parser converters
            var options = new JsonSerializerOptions();
            options.Converters.Add(new BoolConverter());
            options.Converters.Add(new UIntConverter());

            // Parse CoreTOC.dat.json -- Affixes
            string coreTOCPath = $"{GameDataJsonPath}\\base\\CoreTOC.dat.json";
            int coreTocGroupIndex = 104;
            var jsonAsText = File.ReadAllText(coreTOCPath);
            var coreTocDictionary =
                System.Text.Json.JsonSerializer.Deserialize<Dictionary<long, Dictionary<long, string>>>(jsonAsText) ??
                new Dictionary<long, Dictionary<long, string>>();
            _affixDictionary = coreTocDictionary.ContainsKey(coreTocGroupIndex)
                ? coreTocDictionary[coreTocGroupIndex]
                : new Dictionary<long, string>();

            // Parse CoreTOC.dat.json -- Aspects
            coreTocGroupIndex = 128;
            jsonAsText = File.ReadAllText(coreTOCPath);
            coreTocDictionary =
                System.Text.Json.JsonSerializer.Deserialize<Dictionary<long, Dictionary<long, string>>>(jsonAsText) ??
                new Dictionary<long, Dictionary<long, string>>();
            _aspectDictionary = coreTocDictionary.ContainsKey(coreTocGroupIndex)
                ? coreTocDictionary[coreTocGroupIndex]
                : new Dictionary<long, string>();

            // Parse .\base\meta\Affix\
            _affixMetaJsonList = new List<AffixMeta>();
            string directory = $"{GameDataJsonPath}\\base\\meta\\Affix\\";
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

            // Parse .\base\meta\Aspect\
            _aspectMetaJsonList = new List<AspectMeta>();
            directory = $"{Path.GetDirectoryName(coreTOCPath)}\\meta\\Aspect\\";
            if (Directory.Exists(directory))
            {
                var fileEntries = Directory.EnumerateFiles(directory).Where(file =>
                    Path.GetFileName(file).StartsWith("Asp_Legendary_", StringComparison.OrdinalIgnoreCase) ||
                    Path.GetFileName(file).StartsWith("Asp_x1_Legendary_", StringComparison.OrdinalIgnoreCase) ||
                    Path.GetFileName(file).StartsWith("Asp_S05_BSK_", StringComparison.OrdinalIgnoreCase));
                foreach (string fileName in fileEntries)
                {
                    using (FileStream stream = File.OpenRead(fileName))
                    {
                        var aspectMetaJson =
                            JsonSerializer.Deserialize<AspectMeta>(stream, options) ?? new AspectMeta();
                        _aspectMetaJsonList.Add(aspectMetaJson);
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

            var aspectInfoList = new List<AspectInfo>();
            _aspectInfoDictionary[languageId] = aspectInfoList;
            foreach (var aspectEntry in _aspectDictionary)
            {
                var aspectMeta = _aspectMetaJsonList.FirstOrDefault(aspect => aspect.SnoId == aspectEntry.Key);
                if (aspectMeta != null)
                {
                    aspectInfoList.Add(new AspectInfo
                    {
                        IdSno = aspectMeta.SnoAffix.Raw.ToString(),
                        IdName = aspectMeta.SnoAffix.Name,
                    });
                }
                else
                {
                    Debug.WriteLine($"{MethodBase.GetCurrentMethod()?.Name}: Missing aspect meta. ({aspectEntry.Key}) {aspectEntry.Value}");
                    BasicNotifier.Warn($"{MethodBase.GetCurrentMethod()?.Name}: Missing aspect meta. ({aspectEntry.Key}) {aspectEntry.Value}", false);
                }
            }

            // Cleanup aspects
            // - Disabled aspects
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("Legendary_Druid_118", StringComparison.OrdinalIgnoreCase)); // (REDESIGN) of Metamorphic Stone
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("legendary_sorc_034", StringComparison.OrdinalIgnoreCase)); // (PH) of Ensnaring Current (added by coreTOCAspects)
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("legendary_sorc_105", StringComparison.OrdinalIgnoreCase)); // Flamewalker's
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("legendary_sorc_119", StringComparison.OrdinalIgnoreCase)); // Gravitational
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("x1_legendary_druid_124", StringComparison.OrdinalIgnoreCase)); // of the Agile Wolf
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("x1_legendary_druid_126", StringComparison.OrdinalIgnoreCase)); // Stormcrow's

            // Cleanup aspects
            // - Old aspects (With same name but different description)
            // Note: Filter logic x2 does not work for all cases.
            //       For example: Aspect of Vocalized Empowerment: legendary_​barb_​007
            //                    Raid Leader's Aspect: legendary_​barb_​007_​x2
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("legendary_barb_006", StringComparison.OrdinalIgnoreCase)); // Battle-Mad --- legendary_barb_058_x2
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("legendary_barb_055", StringComparison.OrdinalIgnoreCase)); // Steadfast Berserker's --- legendary_barb_055_x2
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("legendary_barb_104", StringComparison.OrdinalIgnoreCase)); // Earthstriker's aspect from v0.8.0.39319
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("legendary_druid_010", StringComparison.OrdinalIgnoreCase)); // of the Calm Breeze --- legendary_druid_010_X2
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("legendary_druid_028", StringComparison.OrdinalIgnoreCase)); // Overcharged --- legendary_druid_028_x2
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("legendary_druid_106", StringComparison.OrdinalIgnoreCase)); // of the Wildrage --- legendary_druid_106_x2
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("legendary_druid_122", StringComparison.OrdinalIgnoreCase)); // Raw Might --- legendary_druid_122_x2
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("legendary_generic_038", StringComparison.OrdinalIgnoreCase)); // of Retribution --- legendary_generic_038_x2
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("legendary_generic_123", StringComparison.OrdinalIgnoreCase)); // Blood Boiling --- legendary_generic_123_x2
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("legendary_generic_126", StringComparison.OrdinalIgnoreCase)); // of Apogeic Furor --- legendary_generic_126_x2
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("legendary_necro_003", StringComparison.OrdinalIgnoreCase)); // of Hewed Flesh --- legendary_necro_003_x2
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("legendary_necro_022", StringComparison.OrdinalIgnoreCase)); // of Debilitating Darkness --- legendary_necro_022_x2
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("legendary_necro_054", StringComparison.OrdinalIgnoreCase)); // of Shielding Bones --- legendary_necro_054_x2
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("legendary_necro_120", StringComparison.OrdinalIgnoreCase)); // of the Embalmer: legendary_necro_120_x2
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("legendary_paladin_008", StringComparison.OrdinalIgnoreCase)); // Bulwark's --- legendary_paladin_008_x2
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("legendary_paladin_009", StringComparison.OrdinalIgnoreCase)); // Lord of Blood's --- legendary_paladin_009_x2
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("legendary_paladin_053", StringComparison.OrdinalIgnoreCase)); // of Dominance --- legendary_paladin_053_x2
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("legendary_paladin_059", StringComparison.OrdinalIgnoreCase)); // of the Disciple --- legendary_paladin_059_x2
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("legendary_paladin_063", StringComparison.OrdinalIgnoreCase)); // of the Light's Mending --- legendary_paladin_063_x2
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("legendary_paladin_076", StringComparison.OrdinalIgnoreCase)); // of Excellence --- legendary_paladin_076_x2
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("legendary_rogue_019", StringComparison.OrdinalIgnoreCase)); // Trickster's aspect from v0.8.0.39319
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("legendary_rogue_024", StringComparison.OrdinalIgnoreCase)); // Icy Alchemist's --- legendary_rogue_024_x2
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("legendary_rogue_101", StringComparison.OrdinalIgnoreCase)); // Blast-Trapper's --- legendary_rogue_101_x2
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("legendary_rogue_102", StringComparison.OrdinalIgnoreCase)); // of Explosive Verve --- legendary_rogue_102_x2
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("legendary_rogue_119", StringComparison.OrdinalIgnoreCase)); // of Synergy --- legendary_rogue_119_x2
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("legendary_rogue_121", StringComparison.OrdinalIgnoreCase)); // of Elusive Menace --- legendary_rogue_121_x2
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("legendary_rogue_133", StringComparison.OrdinalIgnoreCase)); // of Iron Rain aspect from v1.5.0.55146
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("legendary_sorc_012", StringComparison.OrdinalIgnoreCase)); // of Piercing Static --- legendary_sorc_012_x2
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("legendary_sorc_043", StringComparison.OrdinalIgnoreCase)); // of Armageddon --- legendary_sorc_043_x2 
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("legendary_sorc_101", StringComparison.OrdinalIgnoreCase)); // of Ancient Flame --- legendary_sorc_101_x2
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("legendary_sorc_108", StringComparison.OrdinalIgnoreCase)); // Snowveiled --- legendary_sorc_108_x2
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("legendary_sorc_109", StringComparison.OrdinalIgnoreCase)); // of the Frozen Wake --- legendary_sorc_109_x2
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("legendary_sorc_110", StringComparison.OrdinalIgnoreCase)); // of Piercing Cold --- legendary_sorc_110_x2
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("legendary_sorc_111", StringComparison.OrdinalIgnoreCase)); // Encased aspect from v0.8.0.39319
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("legendary_sorc_113", StringComparison.OrdinalIgnoreCase)); // of Biting Cold aspect from v0.8.0.39319
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("legendary_sorc_117", StringComparison.OrdinalIgnoreCase)); // of Overwhelming Currents --- legendary_sorc_117_x2
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("legendary_sorc_118", StringComparison.OrdinalIgnoreCase)); // Recharging --- legendary_sorc_118_x2
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("legendary_sorc_120", StringComparison.OrdinalIgnoreCase)); // Mage-Lord's --- legendary_sorc_120_x2
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("legendary_sorc_121", StringComparison.OrdinalIgnoreCase)); // of Splintering Energy --- legendary_sorc_121_x2
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("legendary_sorc_131", StringComparison.OrdinalIgnoreCase)); // Everliving aspect from v0.8.0.39319
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("Legendary_Sorc_135", StringComparison.OrdinalIgnoreCase)); // Shattered --- legendary_sorc_135_x2
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("legendary_sorc_137", StringComparison.OrdinalIgnoreCase)); // Battle Caster's --- legendary_sorc_137_x2
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("legendary_sorc_138", StringComparison.OrdinalIgnoreCase)); // of Shredding Blades --- legendary_sorc_138_x2
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("Legendary_Sorc_133", StringComparison.OrdinalIgnoreCase)); // of Frozen Memories aspect from v0.8.0.39319           
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("legendary_sorc_143", StringComparison.OrdinalIgnoreCase)); // of the Orange Herald aspect from v1.5.0.55146
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("legendary_sorc_145", StringComparison.OrdinalIgnoreCase)); // Lightning Rod aspect from v1.5.0.55146
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("legendary_spiritborn_010_x1", StringComparison.OrdinalIgnoreCase)); // of Falling Feathers aspect from v2.0.1.57456 --- legendary_spiritborn_010_x2
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("legendary_spiritborn_013_x1", StringComparison.OrdinalIgnoreCase)); // Duelist's aspect from v2.0.1.57456
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("legendary_spiritborn_025_x1", StringComparison.OrdinalIgnoreCase)); // of Recalling Feathers aspect from v2.0.1.57456 --- legendary_spiritborn_025_x2
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("legendary_spiritborn_034_x1", StringComparison.OrdinalIgnoreCase)); // of Interdiction --- legendary_spiritborn_034_x2
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("S05_BSK_Barbarian_001", StringComparison.OrdinalIgnoreCase)); // of Anger Management --- S05_BSK_Barbarian_001_x2
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("x1_legendary_rogue_129", StringComparison.OrdinalIgnoreCase)); // of Poisonous Clouds aspect from v2.0.1.57456 --- legendary_rogue_129_x2
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("x1_legendary_sorc_141", StringComparison.OrdinalIgnoreCase)); // of Elemental Constellation --- x1_legendary_sorc_141_x2

            // Cleanup aspects
            // - Bugged aspects?
            // legendary_rogue_100 (High Velocity) previous (of Branching Volleys)
            // legendary_rogue_129 (High Velocity)
            aspectInfoList.RemoveAll(aspect => aspect.IdName.Equals("legendary_rogue_100", StringComparison.OrdinalIgnoreCase));

            // Update AspectInfo
            // - Allowed classes
            // - Allowed item labels
            // - MagicType (affix, aspect)
            // - Localisation data
            foreach (var aspect in aspectInfoList)
            {
                Debug.WriteLine($"{MethodBase.GetCurrentMethod()?.Name}: Processing ({aspect.IdSno}) {aspect.IdName}");

                var affixMeta = _affixMetaJsonList.FirstOrDefault(a => a.SnoId.ToString().Equals(aspect.IdSno));

                List<int> allowedForPlayerClass = affixMeta.AllowedForPlayerClass ?? new List<int>();
                List<int> allowedItemLabels = affixMeta.ArAllowedItemLabels ?? new List<int>();
                int magicType = affixMeta.EMagicType;

                aspect.AllowedForPlayerClass = allowedForPlayerClass;
                aspect.AllowedItemLabels = allowedItemLabels;
                aspect.Category = GetAspectCategory(affixMeta);
                aspect.MagicType = magicType;

                // Find localisation data
                string directory = $"{GameDataJsonPath}\\{languageId}_Text\\meta\\StringList\\";
                string fileName = affixMeta.FileName;
                string fileNameLocalisation = $"{directory}Affix_{Path.GetFileNameWithoutExtension(fileName)}.stl.json";
                if (!File.Exists(fileNameLocalisation))
                {
                    Debug.WriteLine($"{MethodBase.GetCurrentMethod()?.Name}: Skipped. Missing localisation file: {fileNameLocalisation}");
                    BasicNotifier.Warn($"{MethodBase.GetCurrentMethod()?.Name}: Skipped. Missing localisation file: {fileNameLocalisation}", false);
                    continue;
                }

                var jsonAsText = File.ReadAllText(fileNameLocalisation);
                var localisation = JsonSerializer.Deserialize<Localisation>(jsonAsText);
                if (localisation != null)
                {
                    var aspectInfo = localisation.ArStrings.FirstOrDefault(l => l.SzLabel.Equals("name", StringComparison.OrdinalIgnoreCase));
                    if (aspectInfo != null)
                    {
                        // Remove variants (no idea where to get the correct form, so using the first one for now)
                        aspect.Name = ParserHelpers.GetGenderTextFirst(aspectInfo.SzText);
                    }
                    aspectInfo = localisation.ArStrings.FirstOrDefault(l => l.SzLabel.Equals("desc", StringComparison.OrdinalIgnoreCase));
                    if (aspectInfo != null)
                    {
                        aspect.Localisation = aspectInfo.SzText;
                        aspect.Description = aspectInfo.SzText;

                        aspect.Description = ParserHelpers.RemoveTextStyling(aspect.Description);
                        aspect.Description = ParserHelpers.ReplaceNumericPlaceholders(aspect.Description);
                        aspect.Description = ParserHelpers.ApplyStringPlaceholderMappings(aspect.Description);
                        aspect.DescriptionClean = ParserHelpers.CleanupDescription(aspect.Description);
                    }
                }
            }

            // Sort
            aspectInfoList.Sort((x, y) =>
            {
                return string.Compare(x.Name, y.Name, StringComparison.Ordinal);
            });

            // Combine similar aspects - Create lists
            foreach (var aspectInfo in aspectInfoList)
            {
                var aspectInfoDuplicates = aspectInfoList.FindAll(a => a.DescriptionClean.Equals(aspectInfo.DescriptionClean));
                foreach (var aspectInfoDuplicate in aspectInfoDuplicates)
                {
                    aspectInfo.IdSnoList.Add(aspectInfoDuplicate.IdSno);
                    aspectInfo.IdNameList.Add(aspectInfoDuplicate.IdName);
                }
            }

            // Combine similar aspects - Sort. To keep output files consistent across versions.
            foreach (var aspectInfo in aspectInfoList)
            {
                aspectInfo.IdSnoList.Sort((x, y) =>
                {
                    return string.Compare(x, y, StringComparison.Ordinal);
                });
                aspectInfo.IdNameList.Sort((x, y) =>
                {
                    return string.Compare(x, y, StringComparison.Ordinal);
                });
            }

            // Combine similar aspects - Update sno/name
            foreach (var aspectInfo in aspectInfoList)
            {
                aspectInfo.IdSno = string.Join(";", aspectInfo.IdSnoList);
                aspectInfo.IdName = string.Join(";", aspectInfo.IdNameList);
            }

            SaveAspects(languageId);
            ValidateAspects(languageId);
        }

        private string GetAspectCategory(AffixMeta affixMeta)
        {
            var arAffixSkillTags = affixMeta.ArAffixSkillTags;
            var arAffixSkillTag = arAffixSkillTags.FirstOrDefault(c => c != null && c.Name.Contains("FILTER_Legendary_"));
            return arAffixSkillTag?.Name ?? string.Empty;
        }

        public List<AspectInfo> GetAspects(string languageId)
        {
            return _aspectInfoDictionary[languageId];
        }

        private void SaveAspects(string languageId)
        {
            // Create export list without any duplicates
            var aspectInfoList = _aspectInfoDictionary[languageId];
            var aspectInfoListExport = new List<AspectInfo>();
            foreach (var aspectInfo in aspectInfoList)
            {
                // Skip duplicates
                if (aspectInfoListExport.Any(a => a.DescriptionClean.Equals(aspectInfo.DescriptionClean))) continue;
                // Skip inactive aspects                
                if (aspectInfo.Name.Contains("(DNS)", StringComparison.OrdinalIgnoreCase)) continue;
                if (aspectInfo.Name.Contains("（DNS）", StringComparison.OrdinalIgnoreCase)) continue; // Variant of jaJP, zhCN
                if (aspectInfo.Name.Contains("(PH)", StringComparison.OrdinalIgnoreCase)) continue;

                aspectInfoListExport.Add(aspectInfo);
            }

            string fileName = $"Data/Aspects.{languageId}.json";
            string path = Path.GetDirectoryName(fileName) ?? string.Empty;
            Directory.CreateDirectory(path);

            using FileStream stream = File.Create(fileName);
            var options = new JsonSerializerOptions { WriteIndented = true };
            options.Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping;
            JsonSerializer.Serialize(stream, aspectInfoListExport, options);
        }

        private void ValidateAspects(string languageId)
        {
            var aspectInfoList = _aspectInfoDictionary[languageId];
            foreach (var aspectInfo in aspectInfoList)
            {
                if (aspectInfo.Description.Contains("{") || aspectInfo.Description.Contains("}") ||
                    aspectInfo.Description.Contains("[") || aspectInfo.Description.Contains("]") ||
                    aspectInfo.Description.Contains("|4"))
                {
                    Debug.WriteLine($"{MethodBase.GetCurrentMethod()?.Name}: {aspectInfo.IdName}: missed formatting.");
                    BasicNotifier.Warn($"{MethodBase.GetCurrentMethod()?.Name}: {aspectInfo.IdName}: missed formatting.", false);
                }
            }
        }

        #endregion

    }
}