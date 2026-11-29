using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using D4DataParser.Entities;
using D4DataParser.Entities.Output;
using D4DataParser.Extensions;
using D4DataParser.Mappings;
using D4DataParser.Messages;
using D4DataParser.Parsers;
using D4DataParser.ViewModels.Entities;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Data;
using System.Windows.Input;

namespace D4DataParser.ViewModels
{
    public class ParserViewModel : ObservableObject
    {
        private ObservableCollection<GeneratedFile> _generatedFiles = [];
        private GeneratedFile? _selectedGeneratedFile;
        private string _selectedGeneratedFileContent = string.Empty;
        private ObservableCollection<LabelFilterVM> _itemLabelIdFilters = [];
        private ObservableCollection<LabelFilterVM> _itemLabelNameFilters = [];
        private ObservableCollection<AffixDetailsVM> _affixes = [];
        private ObservableCollection<AspectDetailsVM> _aspects = [];
        private ObservableCollection<ItemTypeDetailsVM> _itemTypes = [];
        private ObservableCollection<ParagonBoardDetailsVM> _paragonBoards = [];
        private ObservableCollection<ParagonGlyphDetailsVM> _paragonGlyphs = [];
        private ObservableCollection<RuneDetailsVM> _runes = [];
        private ObservableCollection<SigilDetailsVM> _sigils = [];
        private ObservableCollection<UniqueDetailsVM> _uniques = [];

        // The selected item label of the "Item labels" and "Item label names" column filter, null is all.
        private int? _selectedItemLabelIdFilter;
        private int? _selectedItemLabelNameFilter;

        private readonly D4BinaryParser _d4BinaryParser;
        private readonly AffixParser _affixParser;
        private readonly AspectParser _aspectParser;
        private readonly ItemTypeParser _itemTypeParser;
        private readonly ParagonParser _paragonParser;
        private readonly RuneParser _runeParser;
        private readonly SigilParser _sigilParser;
        private readonly UniqueParser _uniqueParser;

        /// <summary>
        /// A parser run: Parse reads the game data (runs on a background thread), Load fills the table (UI thread).
        /// </summary>
        private readonly record struct ParserStep(string Name, Action Parse, Action Load);

        private readonly List<ParserStep> _parserSteps;
        private readonly List<IRelayCommand> _busyCommands = [];
        private bool _isBusy;
        private string _statusText = string.Empty;

        // Start of Constructors region

        #region Constructors

        public ParserViewModel(D4BinaryParser d4BinaryParser, AffixParser affixParser, AspectParser aspectParser, ItemTypeParser itemTypeParser, ParagonParser paragonParser, RuneParser runeParser, SigilParser sigilParser, UniqueParser uniqueParser)
        {
            // Init messages
            WeakReferenceMessenger.Default.Register<NotificationMessage>(this, HandleNotificationMessage);

            // Init parsers
            _d4BinaryParser = d4BinaryParser;
            _affixParser = affixParser;
            _aspectParser = aspectParser;
            _itemTypeParser = itemTypeParser;
            _paragonParser = paragonParser;
            _runeParser = runeParser;
            _sigilParser = sigilParser;
            _uniqueParser = uniqueParser;

            // The parsers in the order "Run all parsers" starts them.
            _parserSteps =
            [
                new ParserStep("Binary", ParseBinary, LoadBinary),
                new ParserStep("Affixes", _affixParser.Parse, LoadAffixes),
                new ParserStep("Aspects", _aspectParser.Parse, LoadAspects),
                new ParserStep("Item Types", _itemTypeParser.Parse, LoadItemTypes),
                new ParserStep("Paragon", _paragonParser.Parse, LoadParagon),
                new ParserStep("Runes", _runeParser.Parse, LoadRunes),
                new ParserStep("Sigils", _sigilParser.Parse, LoadSigils),
                new ParserStep("Uniques", _uniqueParser.Parse, LoadUniques)
            ];

            // Init view commands. The tab header commands can not start while a parser is running.
            AffixesClickedCommand = CreateTabCommand(AffixesClickedExecute);
            AspectsClickedCommand = CreateTabCommand(AspectsClickedExecute);
            BinaryClickedCommand = CreateTabCommand(BinaryClickedExecute);
            ItemTypesClickedCommand = CreateTabCommand(ItemTypesClickedExecute);
            ParagonClickedCommand = CreateTabCommand(ParagonClickedCommandExecute);
            RunesClickedCommand = CreateTabCommand(RunesClickedExecute);
            SigilsClickedCommand = CreateTabCommand(SigilsClickedExecute);
            UniquesClickedCommand = CreateTabCommand(UniquesClickedExecute);

            RunParserCommand = new AsyncRelayCommand<string>(RunParserAsync, _ => !IsBusy);
            RunAllParsersCommand = new AsyncRelayCommand(RunAllParsersAsync, () => !IsBusy);
            _busyCommands.Add(RunParserCommand);
            _busyCommands.Add(RunAllParsersCommand);

            SelectItemLabelIdFilterCommand = new RelayCommand<LabelFilterVM>(SelectItemLabelIdFilterExecute);
            SelectItemLabelNameFilterCommand = new RelayCommand<LabelFilterVM>(SelectItemLabelNameFilterExecute);

            // Init item type filtering
            InitItemLabelFilters();
            ItemTypesView = CollectionViewSource.GetDefaultView(_itemTypes);
            ItemTypesView.Filter = FilterItemType;
        }

        #endregion

        // Start of Events region

        #region Events

        #endregion

        // Start of Properties region

        #region Properties

        public ICommand AffixesClickedCommand { get; }
        public ICommand AspectsClickedCommand { get; }
        public ICommand BinaryClickedCommand { get; }
        public ICommand ItemTypesClickedCommand { get; }
        public ICommand ParagonClickedCommand { get; }
        public ICommand RunesClickedCommand { get; }
        public ICommand SigilsClickedCommand { get; }
        public ICommand UniquesClickedCommand { get; }
        public ICommand SelectItemLabelIdFilterCommand { get; }
        public ICommand SelectItemLabelNameFilterCommand { get; }

        /// <summary>
        /// Runs one parser, the command parameter is its name (Binary, Affixes, Aspects, Item Types, Paragon,
        /// Runes, Sigils or Uniques).
        /// </summary>
        public IRelayCommand RunParserCommand { get; }

        /// <summary>
        /// Runs all parsers, one after the other.
        /// </summary>
        public IRelayCommand RunAllParsersCommand { get; }

        /// <summary>
        /// True while a parser is running. Only one parser runs at a time.
        /// </summary>
        public bool IsBusy
        {
            get => _isBusy;
            private set
            {
                if (SetProperty(ref _isBusy, value))
                {
                    foreach (var command in _busyCommands)
                    {
                        command.NotifyCanExecuteChanged();
                    }
                }
            }
        }

        /// <summary>
        /// What is running at the moment, empty when idle.
        /// </summary>
        public string StatusText
        {
            get => _statusText;
            private set => SetProperty(ref _statusText, value);
        }

        public ObservableCollection<GeneratedFile> GeneratedFiles => _generatedFiles;
        public ObservableCollection<Notification> Notifications { get; set; } = [];

        /// <summary>
        /// The file selected in the Binary tab. Setting it loads <see cref="SelectedGeneratedFileContent"/>.
        /// </summary>
        public GeneratedFile? SelectedGeneratedFile
        {
            get => _selectedGeneratedFile;
            set
            {
                if (SetProperty(ref _selectedGeneratedFile, value))
                {
                    LoadSelectedGeneratedFileContent();
                }
            }
        }

        /// <summary>
        /// The text of the selected generated file, shown on the right side of the Binary tab.
        /// </summary>
        public string SelectedGeneratedFileContent
        {
            get => _selectedGeneratedFileContent;
            private set => SetProperty(ref _selectedGeneratedFileContent, value);
        }

        /// <summary>
        /// The choices of the "Item labels" column filter menu: "(All)" followed by every item label number.
        /// </summary>
        public ObservableCollection<LabelFilterVM> ItemLabelIdFilters => _itemLabelIdFilters;

        /// <summary>
        /// The choices of the "Item label names" column filter menu: "(All)" followed by every item label name.
        /// </summary>
        public ObservableCollection<LabelFilterVM> ItemLabelNameFilters => _itemLabelNameFilters;

        public ObservableCollection<AffixDetailsVM> Affixes => _affixes;
        public ObservableCollection<AspectDetailsVM> Aspects => _aspects;
        public ObservableCollection<ItemTypeDetailsVM> ItemTypes => _itemTypes;
        public ObservableCollection<ParagonBoardDetailsVM> ParagonBoards => _paragonBoards;
        public ObservableCollection<ParagonGlyphDetailsVM> ParagonGlyphs => _paragonGlyphs;
        public ObservableCollection<RuneDetailsVM> Runes => _runes;
        public ObservableCollection<SigilDetailsVM> Sigils => _sigils;
        public ObservableCollection<UniqueDetailsVM> Uniques => _uniques;

        /// <summary>
        /// True while the "Item labels" column is filtered.
        /// </summary>
        public bool IsItemLabelIdFilterActive => _selectedItemLabelIdFilter != null;

        /// <summary>
        /// True while the "Item label names" column is filtered.
        /// </summary>
        public bool IsItemLabelNameFilterActive => _selectedItemLabelNameFilter != null;

        /// <summary>
        /// Tooltip text for the "Item labels" column header.
        /// </summary>
        public string ItemLabelIdFilterText => GetFilterText(ItemLabelIdFilters, IsItemLabelIdFilterActive);

        /// <summary>
        /// Tooltip text for the "Item label names" column header.
        /// </summary>
        public string ItemLabelNameFilterText => GetFilterText(ItemLabelNameFilters, IsItemLabelNameFilterActive);

        /// <summary>
        /// The item types with the column filters applied. Bind the grid to this.
        /// </summary>
        public ICollectionView ItemTypesView { get; }

        public int? BadgeCount { get; set; } = null;

        #endregion

        // Start of Event handlers region

        #region Event handlers

        // The tab header commands run a parser on the UI thread.

        private void AffixesClickedExecute()
        {
            _affixParser.Parse();
            LoadAffixes();
        }

        private void AspectsClickedExecute()
        {
            _aspectParser.Parse();
            LoadAspects();
        }

        private void BinaryClickedExecute()
        {
            try
            {
                ParseBinary();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
            {
                MessageBox.Show(ex.Message, "Binary parser", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            LoadBinary();
        }

        private void ItemTypesClickedExecute()
        {
            _itemTypeParser.Parse();
            LoadItemTypes();
        }

        private void ParagonClickedCommandExecute()
        {
            _paragonParser.Parse();
            LoadParagon();
        }

        private void RunesClickedExecute()
        {
            _runeParser.Parse();
            LoadRunes();
        }

        private void SigilsClickedExecute()
        {
            _sigilParser.Parse();
            LoadSigils();
        }

        private void UniquesClickedExecute()
        {
            _uniqueParser.Parse();
            LoadUniques();
        }

        private void HandleNotificationMessage(object recipient, NotificationMessage message)
        {
            var notificationMessageParams = message.Value;

            Application.Current?.Dispatcher?.Invoke(() =>
            {
                Notification previousNotification = Notifications.Any() ? Notifications.Last() : new Notification();
                if (!previousNotification.Message.Equals(notificationMessageParams.Notification.Message))
                {
                    Notifications.Add(notificationMessageParams.Notification);

                    if (notificationMessageParams.Notification.ShowAsDialog)
                    {
                        // Ignore for now. No dialog needed to inform the user.
                    }
                }
            });
        }

        private void SelectItemLabelIdFilterExecute(LabelFilterVM? filter)
        {
            if (filter == null)
            {
                return;
            }

            _selectedItemLabelIdFilter = filter.Id;
            SelectFilter(ItemLabelIdFilters, filter);
            OnPropertyChanged(nameof(IsItemLabelIdFilterActive));
            OnPropertyChanged(nameof(ItemLabelIdFilterText));
        }

        private void SelectItemLabelNameFilterExecute(LabelFilterVM? filter)
        {
            if (filter == null)
            {
                return;
            }

            _selectedItemLabelNameFilter = filter.Id;
            SelectFilter(ItemLabelNameFilters, filter);
            OnPropertyChanged(nameof(IsItemLabelNameFilterActive));
            OnPropertyChanged(nameof(ItemLabelNameFilterText));
        }

        #endregion

        // Start of Methods region

        #region Methods

        private IRelayCommand CreateTabCommand(Action execute)
        {
            var command = new RelayCommand(execute, () => !IsBusy);
            _busyCommands.Add(command);
            return command;
        }

        private async Task RunParserAsync(string? name)
        {
            var step = _parserSteps.FirstOrDefault(s => s.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
            if (step.Name == null)
            {
                return;
            }

            await RunStepsAsync([step]);
        }

        private Task RunAllParsersAsync()
        {
            return RunStepsAsync(_parserSteps);
        }

        /// <summary>
        /// Runs the steps one after the other. The parsing happens on a background thread so the window stays
        /// responsive and the notifications show up while it runs. A failing parser is reported as an error
        /// notification, the next one still runs.
        /// </summary>
        private async Task RunStepsAsync(IReadOnlyList<ParserStep> steps)
        {
            IsBusy = true;
            try
            {
                foreach (var step in steps)
                {
                    StatusText = $"Running {step.Name}...";
                    try
                    {
                        await Task.Run(step.Parse);
                        step.Load();
                        BasicNotifier.Info($"{step.Name} finished.", false);
                    }
                    catch (Exception ex)
                    {
                        BasicNotifier.Error($"{step.Name} failed: {ex.Message}", false);
                    }
                }
            }
            finally
            {
                StatusText = string.Empty;
                IsBusy = false;
            }
        }

        private void ParseBinary() => _d4BinaryParser.Parse();

        private void LoadAffixes()
        {
            Affixes.Clear();
            Affixes.AddRange(_affixParser.GetAffixes("enUS").Select(p => new AffixDetailsVM(p)));
        }

        private void LoadAspects()
        {
            Aspects.Clear();
            Aspects.AddRange(_aspectParser.GetAspects("enUS").Select(p => new AspectDetailsVM(p)));
        }

        private void LoadBinary()
        {
            GeneratedFiles.Clear();
            GeneratedFiles.AddRange(_d4BinaryParser.GeneratedFiles);
            SelectedGeneratedFile = GeneratedFiles.FirstOrDefault();
        }

        private void LoadItemTypes()
        {
            ItemTypes.Clear();
            ItemTypes.AddRange(_itemTypeParser.ItemTypes.Select(i => new ItemTypeDetailsVM(i)));
        }

        private void LoadParagon()
        {
            ParagonBoards.Clear();
            ParagonGlyphs.Clear();
            ParagonBoards.AddRange(_paragonParser.GetParagonBoards("enUS").Select(p => new ParagonBoardDetailsVM(p)));
            ParagonGlyphs.AddRange(_paragonParser.GetParagonGlyphs("enUS").Select(p => new ParagonGlyphDetailsVM(p)));
        }

        private void LoadRunes()
        {
            Runes.Clear();
            Runes.AddRange(_runeParser.GetRunes("enUS").Select(p => new RuneDetailsVM(p)));
        }

        private void LoadSigils()
        {
            Sigils.Clear();
            Sigils.AddRange(_sigilParser.GetSigils("enUS").Select(p => new SigilDetailsVM(p)));
        }

        private void LoadUniques()
        {
            Uniques.Clear();
            Uniques.AddRange(_uniqueParser.GetUniques("enUS").Select(p => new UniqueDetailsVM(p)));
        }

        /// <summary>
        /// An item type is shown when it passes every column filter that is active.
        /// </summary>
        private bool FilterItemType(object item)
        {
            if (item is not ItemTypeDetailsVM itemType)
            {
                return false;
            }

            return (_selectedItemLabelIdFilter == null || itemType.ItemLabels.Contains(_selectedItemLabelIdFilter.Value))
                   && (_selectedItemLabelNameFilter == null || itemType.ItemLabels.Contains(_selectedItemLabelNameFilter.Value));
        }

        private void LoadSelectedGeneratedFileContent()
        {
            if (SelectedGeneratedFile == null)
            {
                SelectedGeneratedFileContent = string.Empty;
                return;
            }

            try
            {
                SelectedGeneratedFileContent = File.ReadAllText(SelectedGeneratedFile.FullPath);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                SelectedGeneratedFileContent = $"Cannot read {SelectedGeneratedFile.FullPath}:{Environment.NewLine}{ex.Message}";
            }
        }

        private static string GetFilterText(IEnumerable<LabelFilterVM> filters, bool isActive)
        {
            return isActive
                ? $"Filtered on: {filters.FirstOrDefault(f => f.IsSelected)?.Name}. Right click to change."
                : "Right click to filter on an item label.";
        }

        private void InitItemLabelFilters()
        {
            ItemLabelIdFilters.Add(new LabelFilterVM(null, "(All)") { IsSelected = true });
            ItemLabelNameFilters.Add(new LabelFilterVM(null, "(All)") { IsSelected = true });
            foreach (var label in GeneratedMappings.ItemLabels.OrderBy(l => l.Key))
            {
                ItemLabelIdFilters.Add(new LabelFilterVM(label.Key, label.Key.ToString()));
                ItemLabelNameFilters.Add(new LabelFilterVM(label.Key, label.Value));
            }
        }

        /// <summary>
        /// Marks the chosen entry of a filter menu and applies the filters to the grid.
        /// </summary>
        private void SelectFilter(IEnumerable<LabelFilterVM> filters, LabelFilterVM selected)
        {
            foreach (var filter in filters)
            {
                filter.IsSelected = filter == selected;
            }

            ItemTypesView.Refresh();
        }

        #endregion

    }
}
