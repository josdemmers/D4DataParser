using D4DataParser.Constants;
using D4DataParser.Entities;
using D4DataParser.Entities.Json;
using D4DataParser.Entities.Output;
using D4DataParser.Interfaces;
using D4DataParser.Messages;
using D4DataParser.ViewModels.Entities;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.Json;

namespace D4DataParser.Parsers
{
    public class SigilParser
    {
        private readonly ILanguageManager _languageManager;
        private readonly ISettingsManager _settingsManager;

        private string _languageId = string.Empty;
        private Dictionary<string, List<SigilInfo>> _sigilInfoDictionary = new();

        // D4Data repo data
        private KeyedDungeonTypesMeta _keyedDungeonTypesMeta = new();
        private Dictionary<long, string> _sigilDictionary = new();
        private Localisation _uiToolTips = new();
        private Localisation _zoneMetaList = new();

        // Start of Constructors region

        #region Constructors

        public SigilParser(ILanguageManager languageManager, ISettingsManager settingsManager)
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

            // Reset
            _sigilDictionary.Clear();
            _sigilInfoDictionary.Clear();

            // Parse CoreTOC.dat.json -- Sigils
            string coreTOCPath = $"{GameDataJsonPath}\\base\\CoreTOC.dat.json";
            int coreTocGroupIndex = 42;
            var jsonAsText = File.ReadAllText(coreTOCPath);
            var coreTocDictionary = System.Text.Json.JsonSerializer.Deserialize<Dictionary<long, Dictionary<long, string>>>(jsonAsText) ?? new Dictionary<long, Dictionary<long, string>>();
            _sigilDictionary = coreTocDictionary.ContainsKey(coreTocGroupIndex) ? coreTocDictionary[coreTocGroupIndex] : new Dictionary<long, string>();

            // Parse KeyedDungeonTypes.gam.json
            jsonAsText = File.ReadAllText($"{GameDataJsonPath}\\base\\meta\\GameBalance\\KeyedDungeonTypes.gam.json");
            _keyedDungeonTypesMeta = System.Text.Json.JsonSerializer.Deserialize<KeyedDungeonTypesMeta>(jsonAsText) ?? new KeyedDungeonTypesMeta();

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

            // Initialise RuneInfo
            var sigilInfoList = new List<SigilInfo>();
            _sigilInfoDictionary[languageId] = sigilInfoList;

            // Parse "UIToolTips.stl.json"
            string directory = $"{GameDataJsonPath}\\{languageId}_Text\\meta\\StringList\\";
            string jsonAsText = File.ReadAllText($"{directory}UIToolTips.stl.json");
            _uiToolTips = System.Text.Json.JsonSerializer.Deserialize<Localisation>(jsonAsText) ?? new Localisation();

            // Parse "Zones.stl.json"
            string fileNameLoc = $"{directory}Zones.stl.json";
            jsonAsText = File.ReadAllText(fileNameLoc);
            _zoneMetaList = JsonSerializer.Deserialize<Localisation>(jsonAsText) ?? new Localisation();

            // Get sigil info - dungeons
            var fileEntries = Directory.EnumerateFiles(directory).Where(file =>
                Path.GetFileName(file).StartsWith("World_DGN_", StringComparison.OrdinalIgnoreCase));
            foreach (string fileName in fileEntries)
            {
                sigilInfoList.Add(GetSigilInfoFromDungeonId(fileName));
            }

            // Get sigil info - positive, minor, and major affixes.
            // "DungeonAffix_Positive_AttackMoveSpeedOnKill.stl.json"
            // "DungeonAffix_Minor_Monster_AntiCC.stl.json"
            // "DungeonAffix_Major_Avenger.stl.json"
            fileEntries = Directory.EnumerateFiles($"{GameDataJsonPath}\\{languageId}_Text\\meta\\StringList\\", "*.*",
                    SearchOption.TopDirectoryOnly)
                .Where(s =>
                    s.Contains("DungeonAffix_Positive_", StringComparison.OrdinalIgnoreCase) ||
                    s.Contains("DungeonAffix_Minor_", StringComparison.OrdinalIgnoreCase) ||
                    s.Contains("DungeonAffix_Major_", StringComparison.OrdinalIgnoreCase)).ToList();
            foreach (string fileName in fileEntries)
            {
                sigilInfoList.Add(GetSigilInfoFromAffixLocalisation(fileName));
            }

            // Get sigil info - custom
            // - MonsterLevel, e.g. "Monster Level:"
            // - ItemDungeonAffixResses, e.g. "Revives Allowed:"
            sigilInfoList.Add(GetCustomSigilInfoFromUiTooltips("MonsterLevel"));
            sigilInfoList.Add(GetCustomSigilInfoFromUiTooltips("ItemDungeonAffixResses"));

            // Update sigil info - dungeons, affixes
            foreach (var sigilInfo in sigilInfoList)
            {
                if (_sigilDictionary.ContainsKey(long.Parse(sigilInfo.IdSno)))
                {
                    sigilInfo.IdName = _sigilDictionary[long.Parse(sigilInfo.IdSno)];
                }
                else
                {
                    if (string.IsNullOrEmpty(sigilInfo.IdName))
                    {
                        Debug.WriteLine(
                            $"{MethodBase.GetCurrentMethod()?.Name}: Missing IdName for Sigil with IdSno {sigilInfo.IdSno}");
                        BasicNotifier.Warn(
                            $"{MethodBase.GetCurrentMethod()?.Name}: Missing IdName for Sigil with IdSno {sigilInfo.IdSno}",
                            false);
                    }
                }
            }

            // Update sigil info - dungeons
            foreach (var sigilInfo in sigilInfoList.Where(s => s.Type.Equals("Dungeon")))
            {
                sigilInfo.DungeonZoneInfo =
                    $"{GetSigilDungeonZoneInfoPrefix()} {GetSigilDungeonZoneInfo(sigilInfo.IdName)}";
            }

            // Cleanup names and descriptions
            foreach (var sigilInfo in sigilInfoList)
            {
                sigilInfo.Name = ParserHelpers.RemoveTextStyling(sigilInfo.Name);
                sigilInfo.Description = ParserHelpers.RemoveTextStyling(sigilInfo.Description);
            }

            // Sort
            sigilInfoList.Sort((x, y) =>
            {
                return string.Compare(x.Name, y.Name, StringComparison.Ordinal);
            });

            // Remove sigils with no Name
            sigilInfoList.RemoveAll(s => string.IsNullOrWhiteSpace(s.Name));

            // Combine similar sigils - Create lists
            foreach (var sigilInfo in sigilInfoList)
            {
                var sigilInfoDuplicates = sigilInfoList.FindAll(s => s.Name.Equals(sigilInfo.Name));
                foreach (var sigilInfoDuplicate in sigilInfoDuplicates)
                {
                    sigilInfo.IdSnoList.Add(sigilInfoDuplicate.IdSno);
                    sigilInfo.IdNameList.Add(sigilInfoDuplicate.IdName);
                }
            }

            // Combine similar sigils - Sort. To keep output files consistent across versions.
            foreach (var sigilInfo in sigilInfoList)
            {
                sigilInfo.IdSnoList.Sort((x, y) =>
                {
                    return string.Compare(x, y, StringComparison.Ordinal);
                });
                sigilInfo.IdNameList.Sort((x, y) =>
                {
                    return string.Compare(x, y, StringComparison.Ordinal);
                });
            }

            // Combine similar sigils - Update sno/name
            foreach (var sigilInfo in sigilInfoList)
            {
                sigilInfo.IdSno = string.Join(";", sigilInfo.IdSnoList);
                sigilInfo.IdName = string.Join(";", sigilInfo.IdNameList);
            }

            SaveSigils(languageId);
            ValidateSigils(languageId);
        }

        private SigilInfo GetCustomSigilInfoFromUiTooltips(string idName)
        {
            SigilInfo sigilInfo = new SigilInfo();

            var localisationInfo = _uiToolTips.ArStrings.FirstOrDefault(l => l.SzLabel.Equals(idName, StringComparison.CurrentCultureIgnoreCase));
            if (localisationInfo != null)
            {
                sigilInfo.IdSno = localisationInfo.HLabel.ToString();
                sigilInfo.IdName = localisationInfo.SzLabel;
                sigilInfo.Name = localisationInfo.SzText;
                sigilInfo.Description = string.Empty;
                sigilInfo.Type = "Misc";

                sigilInfo.Name = sigilInfo.Name.Replace("{s1}", string.Empty);
                sigilInfo.Name = sigilInfo.Name.Trim();
            }

            return sigilInfo;
        }

        private string GetSigilDungeonZoneInfo(string idName)
        {
            switch (idName)
            {
                case var _ when idName.Contains("_Frac_", StringComparison.OrdinalIgnoreCase):
                    return _zoneMetaList.ArStrings.FirstOrDefault(z => z.SzLabel.Equals("ZONE_FRACTURED_PEAKS", StringComparison.OrdinalIgnoreCase))?.SzText ?? string.Empty;
                case var _ when idName.Contains("_Jakarta_", StringComparison.OrdinalIgnoreCase):
                    return _zoneMetaList.ArStrings.FirstOrDefault(z => z.SzLabel.Equals("ZONE_NONE", StringComparison.OrdinalIgnoreCase))?.SzText ?? string.Empty;
                case var _ when idName.Contains("_Hawe_", StringComparison.OrdinalIgnoreCase):
                    return _zoneMetaList.ArStrings.FirstOrDefault(z => z.SzLabel.Equals("ZONE_HAWAZAR_SWAMPS", StringComparison.OrdinalIgnoreCase))?.SzText ?? string.Empty;
                case var _ when idName.Contains("_Kehj_", StringComparison.OrdinalIgnoreCase):
                    return _zoneMetaList.ArStrings.FirstOrDefault(z => z.SzLabel.Equals("ZONE_KEHJISTAN", StringComparison.OrdinalIgnoreCase))?.SzText ?? string.Empty;
                case var _ when idName.Contains("_Naha_", StringComparison.OrdinalIgnoreCase):
                    return _zoneMetaList.ArStrings.FirstOrDefault(z => z.SzLabel.Equals("ZONE_NAHANTU", StringComparison.OrdinalIgnoreCase))?.SzText ?? string.Empty;
                case var _ when idName.Contains("_Scos_", StringComparison.OrdinalIgnoreCase):
                    return _zoneMetaList.ArStrings.FirstOrDefault(z => z.SzLabel.Equals("ZONE_SCOSGLEN", StringComparison.OrdinalIgnoreCase))?.SzText ?? string.Empty;
                case var _ when idName.Contains("_Step_", StringComparison.OrdinalIgnoreCase):
                    return _zoneMetaList.ArStrings.FirstOrDefault(z => z.SzLabel.Equals("ZONE_DRY_STEPPES", StringComparison.OrdinalIgnoreCase))?.SzText ?? string.Empty;
                case var _ when idName.Contains("_Skov_", StringComparison.OrdinalIgnoreCase):
                    return _zoneMetaList.ArStrings.FirstOrDefault(z => z.SzLabel.Equals("ZONE_SKOVOS", StringComparison.OrdinalIgnoreCase))?.SzText ?? string.Empty;
                default:
                    Debug.WriteLine($"{MethodBase.GetCurrentMethod()?.Name}: Zone not found for {idName}");
                    BasicNotifier.Warn($"{MethodBase.GetCurrentMethod()?.Name}: Zone not found for {idName}", false);
                    break;
            }

            return string.Empty;
        }

        private string GetSigilDungeonZoneInfoPrefix()
        {
            string prefix = _uiToolTips.ArStrings.FirstOrDefault(l => l.SzLabel.Equals("ItemDungeonZoneInfo", StringComparison.CurrentCultureIgnoreCase))?.SzText ?? string.Empty;
            prefix = ParserHelpers.RemoveTextStyling(prefix);
            prefix = prefix.Replace("{s1}", string.Empty);
            prefix = prefix.Replace("{s2}", string.Empty);
            prefix = prefix.Trim();

            return prefix;
        }

        private SigilInfo GetSigilInfoFromDungeonId(string fileName)
        {
            SigilInfo sigilInfo = new SigilInfo();

            // e.g. World_DGN_Frac_AnicasClaim.stl.json
            var jsonAsText = File.ReadAllText(fileName);
            var localisation = System.Text.Json.JsonSerializer.Deserialize<Localisation>(jsonAsText) ?? new Localisation();

            string name = localisation.ArStrings.FirstOrDefault(s => s.SzLabel.Equals("Name", StringComparison.OrdinalIgnoreCase))?.SzText ?? "missing name";
            string description = localisation.ArStrings.FirstOrDefault(s => s.SzLabel.Equals("Desc", StringComparison.OrdinalIgnoreCase))?.SzText ?? "missing description";

            sigilInfo.IdSno = localisation.SnoId.ToString();
            sigilInfo.Name = name.Trim();
            sigilInfo.Description = description;
            sigilInfo.Type = "Dungeon";
            sigilInfo.IsSeasonal = IsDungeonActive(Path.GetFileNameWithoutExtension(localisation.FileName));

            return sigilInfo;
        }

        private SigilInfo GetSigilInfoFromAffixLocalisation(string fileName)
        {
            SigilInfo sigilInfo = new SigilInfo();

            var jsonAsText = File.ReadAllText(fileName);
            var localisation = System.Text.Json.JsonSerializer.Deserialize<Localisation>(jsonAsText) ?? new Localisation();

            string name = string.Empty;
            string description = string.Empty;
            if (fileName.Contains("_Positive_"))
            {
                name = localisation.ArStrings.FirstOrDefault(s => s.SzLabel.Equals("AffixName", StringComparison.OrdinalIgnoreCase))?.SzText ?? string.Empty;
                description = localisation.ArStrings.FirstOrDefault(s => s.SzLabel.Equals("AffixDesc", StringComparison.OrdinalIgnoreCase))?.SzText ?? string.Empty;
                if (string.IsNullOrWhiteSpace(description))
                {
                    description = localisation.ArStrings.FirstOrDefault(s => s.SzLabel.Equals("AffixDesc_Legendary", StringComparison.OrdinalIgnoreCase))?.SzText ?? string.Empty;
                }
                sigilInfo.Type = "Positive";
            }
            else if (fileName.Contains("_Minor_"))
            {
                name = localisation.ArStrings.FirstOrDefault(s => s.SzLabel.Equals("AffixName", StringComparison.OrdinalIgnoreCase))?.SzText ?? string.Empty;
                description = localisation.ArStrings.FirstOrDefault(s => s.SzLabel.Equals("AffixDesc_Legendary", StringComparison.OrdinalIgnoreCase))?.SzText ?? string.Empty;
                sigilInfo.Type = "Minor";
            }
            else if (fileName.Contains("_Major_"))
            {
                name = localisation.ArStrings.FirstOrDefault(s => s.SzLabel.Equals("AffixName", StringComparison.OrdinalIgnoreCase))?.SzText ?? string.Empty;
                description = localisation.ArStrings.FirstOrDefault(s => s.SzLabel.StartsWith("AffixDesc", StringComparison.OrdinalIgnoreCase))?.SzText ?? string.Empty;
                sigilInfo.Type = "Major";
            }

            sigilInfo.IdSno = localisation.SnoId.ToString();
            sigilInfo.Name = name;
            sigilInfo.Description = description;

            return sigilInfo;
        }

        /// <summary>
        /// Check for active seasonal dungeons
        /// </summary>
        /// <param name="dungeonName"></param>
        /// <returns></returns>
        bool IsDungeonActive(string dungeonName)
        {
            dungeonName = dungeonName.Replace("World_", string.Empty);

            var dungeonEntry = _keyedDungeonTypesMeta.PtData[0].TEntries.FirstOrDefault(t => t.THeader.SzName.Equals("NightmareDungeon"));
            if (dungeonEntry != null)
            {
                bool isSeasonal = dungeonEntry.ArDungeons.Any(d => d.Name.Equals(dungeonName, StringComparison.OrdinalIgnoreCase));
                if (isSeasonal) return true;
            }

            return false;
        }

        public List<SigilInfo> GetSigils(string languageId)
        {
            return _sigilInfoDictionary[languageId];
        }

        private void SaveSigils(string languageId)
        {
            // Create export list without any duplicates
            var sigilInfoList = _sigilInfoDictionary[languageId];
            var sigilInfoListExport = new List<SigilInfo>();
            foreach (var sigilInfo in sigilInfoList)
            {
                // Skip duplicates
                if (sigilInfoListExport.Any(s => s.Name.Equals(sigilInfo.Name))) continue;

                sigilInfoListExport.Add(sigilInfo);
            }

            string fileName = $"Data/Sigils.{languageId}.json";
            string path = Path.GetDirectoryName(fileName) ?? string.Empty;
            Directory.CreateDirectory(path);

            using FileStream stream = File.Create(fileName);
            var options = new JsonSerializerOptions { WriteIndented = true };
            options.Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping;
            JsonSerializer.Serialize(stream, sigilInfoListExport, options);
        }

        private void ValidateSigils(string languageId)
        {
            
        }

        #endregion

    }
}
