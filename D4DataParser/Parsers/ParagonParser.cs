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
    public class ParagonParser
    {
        private readonly ILanguageManager _languageManager;
        private readonly ISettingsManager _settingsManager;

        private string _languageId = string.Empty;
        private Dictionary<string, List<ParagonBoardInfo>> _paragonBoardInfo = new Dictionary<string, List<ParagonBoardInfo>>();
        private Dictionary<string, List<ParagonGlyphInfo>> _paragonGlyphInfo = new Dictionary<string, List<ParagonGlyphInfo>>();

        // Start of Constructors region

        #region Constructors

        public ParagonParser(ILanguageManager languageManager, ISettingsManager settingsManager)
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
                        SaveParagonBoards(language.Id);
                        SaveParagonGlyphs(language.Id);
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

            // ParagonBoardInfo
            var paragonBoardInfoList = new List<ParagonBoardInfo>();
            _paragonBoardInfo[languageId] = paragonBoardInfoList;

            string directory = $"{GameDataJsonPath}\\{languageId}_Text\\meta\\StringList\\";
            var fileEntries = Directory.EnumerateFiles(directory).Where(filePath => Path.GetFileNameWithoutExtension(filePath).StartsWith("ParagonBoard_Paragon_", StringComparison.OrdinalIgnoreCase));
            foreach (var fileEntry in fileEntries)
            {
                string fileNameLocalisation = fileEntry;
                var jsonAsText = File.ReadAllText(fileNameLocalisation);
                var localisation = JsonSerializer.Deserialize<Localisation>(jsonAsText);
                if (localisation != null)
                {
                    ParagonBoardInfo paragonBoardInfo = new ParagonBoardInfo();
                    paragonBoardInfo.IdName = localisation.FileName.Split("/")[3]
                        .Replace("ParagonBoard_", string.Empty, StringComparison.OrdinalIgnoreCase)
                        .Replace(".stl", string.Empty, StringComparison.OrdinalIgnoreCase);
                    var localisationName = localisation.ArStrings.FirstOrDefault(l => l.SzLabel.Equals("Name", StringComparison.OrdinalIgnoreCase));
                    paragonBoardInfo.Name = localisationName?.SzText ?? string.Empty;
                    paragonBoardInfoList.Add(paragonBoardInfo);
                }
            }

            // ParagonGlyphInfo
            var paragonGlyphInfoList = new List<ParagonGlyphInfo>();
            _paragonGlyphInfo[languageId] = paragonGlyphInfoList;

            fileEntries = Directory.EnumerateFiles(directory).Where(filePath => Path.GetFileNameWithoutExtension(filePath).StartsWith("ParagonGlyph_", StringComparison.OrdinalIgnoreCase));
            foreach (var fileEntry in fileEntries)
            {
                string fileNameLocalisation = fileEntry;
                var jsonAsText = File.ReadAllText(fileNameLocalisation);
                var localisation = JsonSerializer.Deserialize<Localisation>(jsonAsText);
                if (localisation != null)
                {
                    ParagonGlyphInfo paragonGlyphInfo = new ParagonGlyphInfo();
                    paragonGlyphInfo.IdName = localisation.FileName.Split("/")[3]
                        .Replace("ParagonGlyph_", string.Empty, StringComparison.OrdinalIgnoreCase)
                        .Replace(".stl", string.Empty, StringComparison.OrdinalIgnoreCase);
                    var localisationName = localisation.ArStrings.FirstOrDefault(l => l.SzLabel.Equals("Name", StringComparison.OrdinalIgnoreCase));
                    paragonGlyphInfo.Name = localisationName?.SzText ?? string.Empty;
                    paragonGlyphInfoList.Add(paragonGlyphInfo);
                }
            }
        }

        public List<ParagonBoardInfo> GetParagonBoards(string languageId)
        {
            return _paragonBoardInfo[languageId];
        }

        public List<ParagonGlyphInfo> GetParagonGlyphs(string languageId)
        {
            return _paragonGlyphInfo[languageId];
        }

        private void SaveParagonBoards(string languageId)
        {
            string fileName = $"Data/ParagonBoards.{languageId}.json";
            string path = Path.GetDirectoryName(fileName) ?? string.Empty;
            Directory.CreateDirectory(path);

            using FileStream stream = File.Create(fileName);
            var options = new JsonSerializerOptions { WriteIndented = true };
            options.Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping;
            JsonSerializer.Serialize(stream, _paragonBoardInfo[languageId], options);
        }

        private void SaveParagonGlyphs(string languageId)
        {
            string fileName = $"Data/ParagonGlyphs.{languageId}.json";
            string path = Path.GetDirectoryName(fileName) ?? string.Empty;
            Directory.CreateDirectory(path);

            using FileStream stream = File.Create(fileName);
            var options = new JsonSerializerOptions { WriteIndented = true };
            options.Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping;
            JsonSerializer.Serialize(stream, _paragonGlyphInfo[languageId], options);
        }

        #endregion

    }
}
