using D4DataParser.Constants;
using D4DataParser.Entities.Json;
using D4DataParser.Entities.Output;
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
    public class RuneParser
    {
        private readonly ILanguageManager _languageManager;
        private readonly ISettingsManager _settingsManager;

        private string _languageId = string.Empty;
        private Dictionary<string, List<RuneInfo>> _runeInfoDictionary = new Dictionary<string, List<RuneInfo>>();

        // D4Data repo data
        private Dictionary<long, string> _runeDictionary = new();

        // Start of Constructors region

        #region Constructors

        public RuneParser(ILanguageManager languageManager, ISettingsManager settingsManager)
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
            _runeDictionary.Clear();
            _runeInfoDictionary.Clear();

            // Parse CoreTOC.dat.json -- Runes
            string coreTOCPath = $"{GameDataJsonPath}\\base\\CoreTOC.dat.json";
            int coreTocGroupIndex = 42;
            var jsonAsText = File.ReadAllText(coreTOCPath);
            var coreTocDictionary = System.Text.Json.JsonSerializer.Deserialize<Dictionary<long, Dictionary<long, string>>>(jsonAsText) ?? new Dictionary<long, Dictionary<long, string>>();
            _runeDictionary = coreTocDictionary.ContainsKey(coreTocGroupIndex) ? coreTocDictionary[coreTocGroupIndex] : new Dictionary<long, string>();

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
            var runeInfoList = new List<RuneInfo>();
            _runeInfoDictionary[languageId] = runeInfoList;

            foreach (var runeEntry in _runeDictionary)
            {
                if (runeEntry.Value.StartsWith("Item_Rune_Condition", StringComparison.OrdinalIgnoreCase) ||
                    runeEntry.Value.StartsWith("Item_Rune_Effect", StringComparison.OrdinalIgnoreCase))
                {
                    runeInfoList.Add(new RuneInfo
                    {
                        IdSno = runeEntry.Key.ToString(),
                        IdName = runeEntry.Value,
                        RuneType = runeEntry.Value.Contains(RuneTypeConstants.Condition, StringComparison.OrdinalIgnoreCase) ? RuneTypeConstants.Condition : RuneTypeConstants.Effect
                    });
                }
            }

            // Remove test runes
            runeInfoList.RemoveAll(r => r.IdName.Equals("Item_Rune_Condition_OncePerXSeconds"));
            runeInfoList.RemoveAll(r => r.IdName.Equals("Item_Rune_Condition_OncePerSecond"));

            // Update localisation
            foreach (var runeInfo in runeInfoList)
            {
                // Find localisation data
                string directory = $"{GameDataJsonPath}\\{languageId}_Text\\meta\\StringList\\";
                string fileNameLocalisation = $"{directory}{runeInfo.IdName}.stl.json";

                string jsonAsText = string.Empty;
                if (!File.Exists(fileNameLocalisation))
                {
                    // Set default values if localisation file is missing.
                    // Often happens during PTR when not all translations are available yet.
                    runeInfo.Description = runeInfo.IdName;
                    runeInfo.Name = runeInfo.IdName;
                    runeInfo.RuneDescription = runeInfo.IdName;
                    runeInfo.RuneOverflowBehavior = runeInfo.IdName;
                }
                else
                {
                    jsonAsText = File.ReadAllText(fileNameLocalisation);
                }

                var localisation = string.IsNullOrWhiteSpace(jsonAsText) ? null : JsonSerializer.Deserialize<Localisation>(jsonAsText);
                if (localisation != null)
                {
                    var localisationName = localisation.ArStrings.FirstOrDefault(l => l.SzLabel.Equals("Name", StringComparison.OrdinalIgnoreCase));
                    var localisationRuneDescription = localisation.ArStrings.FirstOrDefault(l => l.SzLabel.Equals("RuneDescription", StringComparison.OrdinalIgnoreCase));
                    var localisationRuneOverflowBehavior = localisation.ArStrings.FirstOrDefault(l => l.SzLabel.Equals("RuneOverflowBehavior", StringComparison.OrdinalIgnoreCase));

                    if (localisationName != null)
                    {
                        runeInfo.Name = ParserHelpers.GetGenderTextFirst(localisationName.SzText);
                    }

                    if (localisationRuneDescription != null)
                    {
                        runeInfo.Description = localisationRuneDescription.SzText;
                        runeInfo.RuneDescription = localisationRuneDescription.SzText;

                        runeInfo.Description = ParserHelpers.RemoveTextStyling(runeInfo.Description);
                        runeInfo.Description = ParserHelpers.RemoveTextNumericValuePlaceholders(runeInfo.Description);
                        runeInfo.Description = ParserHelpers.ApplyStringPlaceholderMappings(runeInfo.Description);
                        runeInfo.DescriptionClean = ParserHelpers.CleanupDescription(runeInfo.Description);
                    }

                    if (localisationRuneOverflowBehavior != null)
                    {
                        runeInfo.RuneOverflowBehavior = localisationRuneOverflowBehavior.SzText;
                    }
                }
            }

            // Sort
            runeInfoList.Sort((x, y) =>
            {
                return string.Compare(x.Name, y.Name, StringComparison.Ordinal);
            });

            SaveRunes(languageId);
            ValidateRunes(languageId);
        }

        public List<RuneInfo> GetRunes(string languageId)
        {
            return _runeInfoDictionary[languageId];
        }

        private void SaveRunes(string language)
        {
            // Create export list without any duplicates
            // Note: Removing duplicates is a workaround for bugged localisations of some languages, e.g. German.
            var runeInfoList = _runeInfoDictionary[language];
            var runeInfoListExport = new List<RuneInfo>();
            foreach (var runeInfo in runeInfoList)
            {
                if (runeInfoListExport.Any(r => r.Name.Equals(runeInfo.Name))) continue;
                if (runeInfoListExport.Any(r => r.DescriptionClean.Equals(runeInfo.DescriptionClean))) continue;

                runeInfoListExport.Add(runeInfo);
            }

            string fileName = $"Data/Runes.{language}.json";
            string path = Path.GetDirectoryName(fileName) ?? string.Empty;
            Directory.CreateDirectory(path);

            using FileStream stream = File.Create(fileName);
            var options = new JsonSerializerOptions { WriteIndented = true };
            options.Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping;
            JsonSerializer.Serialize(stream, runeInfoListExport, options);
        }

        private void ValidateRunes(string language)
        {
            var runeInfoList = _runeInfoDictionary[language];
            foreach (var runeInfo in runeInfoList)
            {
                if (runeInfo.Description.Contains("{") || runeInfo.Description.Contains("}") ||
                    runeInfo.Description.Contains("[") || runeInfo.Description.Contains("]") ||
                    runeInfo.Description.Contains("|4"))
                {
                    Debug.WriteLine($"{MethodBase.GetCurrentMethod()?.Name}: {runeInfo.IdName}: missed formatting.");
                    BasicNotifier.Warn($"{MethodBase.GetCurrentMethod()?.Name}: {runeInfo.IdName}: missed formatting.", false);
                }
            }
        }

        #endregion

    }
}
