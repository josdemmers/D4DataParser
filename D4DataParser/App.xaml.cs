using Microsoft.Extensions.DependencyInjection;
using System.Configuration;
using System.Data;
using System.Windows;
using D4DataParser.Interfaces;
using D4DataParser.Parsers;
using D4DataParser.Services;
using D4DataParser.ViewModels;

namespace D4DataParser
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        // Start of Constructors region

        #region Constructors

        public App()
        {
            InitializeComponent();

            Services = ConfigureServices();
        }

        #endregion

        // Start of Properties region

        #region Properties

        /// <summary>
        /// Gets the current <see cref="App"/> instance in use
        /// </summary>
        public new static App Current => (App)Application.Current;

        /// <summary>
        /// Gets the <see cref="IServiceProvider"/> instance to resolve application services.
        /// </summary>
        public IServiceProvider Services { get; }

        #endregion

        // Start of Methods region

        #region Methods

        private static IServiceProvider ConfigureServices()
        {
            var services = new ServiceCollection();

            // Services
            services.AddSingleton<IGameDataManager, GameDataManager>();
            services.AddSingleton<ILanguageManager, LanguageManager>();
            services.AddSingleton<ISettingsManager, SettingsManager>();

            // Parsers
            services.AddSingleton<D4BinaryParser>();
            services.AddSingleton<AffixParser>();
            services.AddSingleton<AspectParser>();
            services.AddSingleton<ItemTypeParser>();
            services.AddSingleton<ParagonParser>();
            services.AddSingleton<RuneParser>();
            services.AddSingleton<SigilParser>();
            services.AddSingleton<UniqueParser>();

            // ViewModels
            services.AddTransient<MainWindowViewModel>();
            services.AddTransient<ParserViewModel>();
            services.AddTransient<SettingsViewModel>();

            return services.BuildServiceProvider();
        }

        #endregion

    }
}
