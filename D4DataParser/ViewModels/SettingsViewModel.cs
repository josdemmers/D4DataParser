using CommunityToolkit.Mvvm.ComponentModel;
using D4DataParser.Entities;
using D4DataParser.Extensions;
using D4DataParser.Interfaces;
using D4DataParser.ViewModels.Entities;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Text;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;

namespace D4DataParser.ViewModels
{
    public class SettingsViewModel : ObservableObject
    {
        private readonly IGameDataManager _gameDataManager;
        private readonly ILanguageManager _languageManager;
        private readonly ISettingsManager _settingsManager;
        private ObservableCollection<string> _gameDataBinaryFilePaths = [];
        private ObservableCollection<string> _gameDataJsonPaths = [];
        private ObservableCollection<LanguageVM> _languages = [];
        private string _selectedGameDataBinaryFilePath = string.Empty;
        private string _selectedGameDataJsonPath = string.Empty;

        // Start of Constructors region

        #region Constructors

        public SettingsViewModel(IGameDataManager gameDataManager, ILanguageManager languageManager, ISettingsManager settingsManager)
        {
            // Init services
            _gameDataManager = gameDataManager;
            _languageManager = languageManager;
            _settingsManager = settingsManager;

            // Init view commands
            AddBinaryPathCommand = new RelayCommand(AddBinaryPathExecute, CanAddBinaryPathExecute);
            AddJsonPathCommand = new RelayCommand(AddJsonPathExecute, CanAddJsonPathExecute);
            RemoveBinaryPathCommand = new RelayCommand(RemoveBinaryPathExecute, CanRemoveBinaryPathExecute);
            RemoveJsonPathCommand = new RelayCommand(RemoveJsonPathExecute, CanRemoveJsonPathExecute);

            // Init
            InitGameData();
            InitLanguages();
        }

        #endregion

        // Start of Events region

        #region Events

        #endregion

        // Start of Properties region

        #region Properties

        public ObservableCollection<string> GameDataBinaryFilePaths => _gameDataBinaryFilePaths;
        public ObservableCollection<string> GameDataJsonPaths => _gameDataJsonPaths;
        public ObservableCollection<LanguageVM> Languages => _languages;

        public ICommand AddBinaryPathCommand { get; }
        public ICommand AddJsonPathCommand { get; }
        public ICommand RemoveBinaryPathCommand { get; }
        public ICommand RemoveJsonPathCommand { get; }

        public int? BadgeCount { get; set; } = null;

        public string SelectedGameDataBinaryFilePath
        {
            get => _selectedGameDataBinaryFilePath;
            set
            {
                _selectedGameDataBinaryFilePath = value;
                OnPropertyChanged();

                ((RelayCommand)AddBinaryPathCommand).NotifyCanExecuteChanged();
                ((RelayCommand)RemoveBinaryPathCommand).NotifyCanExecuteChanged();

                _settingsManager.Settings.GameDataBinaryFilePath = _selectedGameDataBinaryFilePath;
                _settingsManager.SaveSettings();
            }
        }

        public string SelectedGameDataJsonPath
        {
            get => _selectedGameDataJsonPath;
            set
            {
                _selectedGameDataJsonPath = value;
                OnPropertyChanged();

                ((RelayCommand)AddJsonPathCommand).NotifyCanExecuteChanged();
                ((RelayCommand)RemoveJsonPathCommand).NotifyCanExecuteChanged();

                _settingsManager.Settings.GameDataJsonPath = _selectedGameDataJsonPath;
                _settingsManager.SaveSettings();
            }
        }

        #endregion

        // Start of Event handlers region

        #region Event handlers

        private bool CanAddBinaryPathExecute()
        {
            return !string.IsNullOrWhiteSpace(SelectedGameDataBinaryFilePath) &&
                   !GameDataBinaryFilePaths.Any(p => p.Equals(SelectedGameDataBinaryFilePath));
        }

        private void AddBinaryPathExecute()
        {
            GameDataBinaryFilePaths.Add(SelectedGameDataBinaryFilePath);
            _gameDataManager.Binaries.Add(SelectedGameDataBinaryFilePath);
            _gameDataManager.SaveGameData();
        }

        private bool CanAddJsonPathExecute()
        {
            return !string.IsNullOrWhiteSpace(SelectedGameDataJsonPath) &&
                   !GameDataJsonPaths.Any(p => p.Equals(SelectedGameDataJsonPath));
        }

        private void AddJsonPathExecute()
        {
            GameDataJsonPaths.Add(SelectedGameDataJsonPath);
            _gameDataManager.Json.Add(SelectedGameDataJsonPath);
            _gameDataManager.SaveGameData();
        }

        private bool CanRemoveBinaryPathExecute()
        {
            return !string.IsNullOrWhiteSpace(SelectedGameDataBinaryFilePath);
        }

        private void RemoveBinaryPathExecute()
        {
            string pathToRemove = SelectedGameDataBinaryFilePath;

            GameDataBinaryFilePaths.Remove(pathToRemove);
            _gameDataManager.Binaries.Remove(pathToRemove);
            _gameDataManager.SaveGameData();
        }

        private bool CanRemoveJsonPathExecute()
        {
            return !string.IsNullOrWhiteSpace(SelectedGameDataJsonPath);
        }

        private void RemoveJsonPathExecute()
        {
            string pathToRemove = SelectedGameDataJsonPath;

            GameDataJsonPaths.Remove(pathToRemove);
            _gameDataManager.Json.Remove(pathToRemove);
            _gameDataManager.SaveGameData();
        }

        private void LanguageOnPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(LanguageVM.IsEnabled))
            {
                try
                {
                    _languageManager.SaveLanguages();
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    System.Diagnostics.Debug.WriteLine($"Failed to save languages: {ex.Message}");
                }
            }
        }

        #endregion

        // Start of Methods region

        #region Methods

        private void InitGameData()
        {
            GameDataBinaryFilePaths.AddRange(_gameDataManager.Binaries);
            GameDataJsonPaths.AddRange(_gameDataManager.Json);

            SelectedGameDataBinaryFilePath = _settingsManager.Settings.GameDataBinaryFilePath;
            SelectedGameDataJsonPath = _settingsManager.Settings.GameDataJsonPath;
        }

        private void InitLanguages()
        {
            foreach (var language in Languages)
            {
                language.PropertyChanged -= LanguageOnPropertyChanged;
            }

            Languages.Clear();
            Languages.AddRange(_languageManager.Languages.Select(l => new LanguageVM(l)));

            foreach (var language in Languages)
            {
                language.PropertyChanged += LanguageOnPropertyChanged;
            }
        }

        #endregion

    }
}
