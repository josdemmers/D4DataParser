using D4DataParser.Entities;
using D4DataParser.Interfaces;
using D4DataParser.ViewModels.Entities;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;

namespace D4DataParser.Services
{
    public class GameDataManager : IGameDataManager
    {
        private GameData _gameData = new GameData();

        // Start of Constructors region

        #region Constructors

        public GameDataManager()
        {
            // Init data
            LoadGameData();
        }

        #endregion

        // Start of Events region

        #region Events

        #endregion

        // Start of Properties region

        #region Properties

        public List<string> Binaries => _gameData.Binaries;
        public List<string> Json => _gameData.Json;

        #endregion

        // Start of Event handlers region

        #region Event handlers

        #endregion

        // Start of Methods region

        #region Methods

        private void LoadGameData()
        {
            string fileName = "Config/GameData.json";
            if (File.Exists(fileName))
            {
                using FileStream stream = File.OpenRead(fileName);
                _gameData = JsonSerializer.Deserialize<GameData>(stream) ?? new GameData();
            }

            // Sort lists
            _gameData.Binaries.Sort((x, y) => { return string.Compare(x, y, StringComparison.Ordinal); });
            _gameData.Json.Sort((x, y) => { return string.Compare(x, y, StringComparison.Ordinal); });

            SaveGameData();
        }

        public void SaveGameData()
        {
            // Sort list
            _gameData.Binaries.Sort((x, y) => { return string.Compare(x, y, StringComparison.Ordinal); });
            _gameData.Json.Sort((x, y) => { return string.Compare(x, y, StringComparison.Ordinal); });

            string fileName = "Config/GameData.json";
            string path = Path.GetDirectoryName(fileName) ?? string.Empty;
            Directory.CreateDirectory(path);

            using FileStream stream = File.Create(fileName);
            var options = new JsonSerializerOptions { WriteIndented = true };
            JsonSerializer.Serialize(stream, _gameData, options);
        }

        #endregion

    }
}
