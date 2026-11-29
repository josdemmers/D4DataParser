using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using D4DataParser.Entities;
using D4DataParser.Interfaces;

namespace D4DataParser.Services
{
    public class LanguageManager : ILanguageManager
    {
        private List<Language> _languages = new List<Language>();

        // Start of Constructors region

        #region Constructors

        public LanguageManager()
        {
            // Init data
            LoadLanguages();
        }

        #endregion

        // Start of Events region

        #region Events

        #endregion

        // Start of Properties region

        #region Properties

        public List<Language> Languages
        {
            get => _languages;
            set => _languages = value;
        }

        #endregion

        // Start of Event handlers region

        #region Event handlers

        #endregion

        // Start of Methods region

        #region Methods

        private void InitLanguages()
        {
            Languages.Clear();
            Languages.Add(new Language { Id = "deDE", Name = "German", IsEnabled = true });
            Languages.Add(new Language { Id = "enUS", Name = "English", IsEnabled = true });
            Languages.Add(new Language { Id = "esES", Name = "Spanish (EU)", IsEnabled = true });
            Languages.Add(new Language { Id = "esMX", Name = "Spanish (LA)", IsEnabled = true });
            Languages.Add(new Language { Id = "frFR", Name = "French", IsEnabled = true });
            Languages.Add(new Language { Id = "itIT", Name = "Italian", IsEnabled = true });
            Languages.Add(new Language { Id = "jaJP", Name = "Japanese", IsEnabled = true });
            Languages.Add(new Language { Id = "koKR", Name = "Korean", IsEnabled = true });
            Languages.Add(new Language { Id = "plPL", Name = "Polish", IsEnabled = true });
            Languages.Add(new Language { Id = "ptBR", Name = "Portuguese", IsEnabled = true });
            Languages.Add(new Language { Id = "ruRU", Name = "Russian", IsEnabled = true });
            Languages.Add(new Language { Id = "trTR", Name = "Turkish", IsEnabled = true });
            Languages.Add(new Language { Id = "zhCN", Name = "Chinese (Simplified)", IsEnabled = true });
            Languages.Add(new Language { Id = "zhTW", Name = "Chinese (Traditional)", IsEnabled = true });
        }

        private void LoadLanguages()
        {
            Languages.Clear();

            string fileName = "Config/Languages.json";
            if (File.Exists(fileName))
            {
                using FileStream stream = File.OpenRead(fileName);
                Languages = JsonSerializer.Deserialize<List<Language>>(stream) ?? new List<Language>();
            }

            // Sort list
            Languages.Sort((x, y) => { return string.Compare(x.Id, y.Id, StringComparison.Ordinal); });

            if (Languages.Count == 0)
            {
                InitLanguages();
            }

            SaveLanguages();
        }

        public void SaveLanguages()
        {
            // Sort list
            Languages.Sort((x, y) =>
            {
                return string.Compare(x.Id, y.Id, StringComparison.Ordinal);
            });

            string fileName = "Config/Languages.json";
            string path = Path.GetDirectoryName(fileName) ?? string.Empty;
            Directory.CreateDirectory(path);

            using FileStream stream = File.Create(fileName);
            var options = new JsonSerializerOptions { WriteIndented = true };
            JsonSerializer.Serialize(stream, Languages, options);
        }

        #endregion

    }
}
