using NLog;
using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using XOutput.App.Configuration;
using XOutput.App.Devices;
using XOutput.App.Devices.Input;
using XOutput.App.UI.View;
using XOutput.Configuration;
using XOutput.DependencyInjection;
using XOutput.External;
using XOutput.Mapping.Controller;
using XOutput.Rest;
using XOutput.Threading;

namespace XOutput.App.UI
{
    public partial class MainWindow : Window, IViewBase<MainWindowViewModel, MainWindowModel>
    {
        private static readonly ILogger logger = LogManager.GetCurrentClassLogger();
        public MainWindowViewModel ViewModel => viewModel;

        private readonly MainWindowViewModel viewModel;
        private readonly CommandRunner commandRunner;
        private readonly ConfigurationManager configurationManager;
        private readonly XInputPanel controllersPanel;

        private AppConfig appConfig;

        [ResolverMethod]
        public MainWindow(MainWindowViewModel viewModel, CommandRunner commandRunner, ConfigurationManager configurationManager,
            TranslationService translationService, DynamicHttpClientProvider dynamicHttpClientProvider, InputDeviceManager inputDeviceManager,
            ServerInputBridge serverInputBridge)
        {
            this.viewModel = viewModel;
            this.commandRunner = commandRunner;
            this.configurationManager = configurationManager;
            DataContext = viewModel;
            InitializeComponent();
            var helper = new WindowInteropHelper(this);
            WindowHandleStore.Handle = helper.EnsureHandle();
            appConfig = configurationManager.Load(() => new AppConfig(translationService.DefaultLanguage));
            if (!translationService.Load(appConfig.Language))
            {
                translationService.Load(translationService.DefaultLanguage);
            }

            controllersPanel = ApplicationContext.Global.Resolve<XInputPanel>();
            controllersPanel.ViewModel.ConfigureRequested += OpenControllerConfig;
            ViewModel.SetMainContent(controllersPanel);

            var generalPanel = ApplicationContext.Global.Resolve<GeneralPanel>();
            Uri configuredApiUri = null;
            if (!string.IsNullOrWhiteSpace(appConfig.ServerUrl))
            {
                string baseUrl = appConfig.ServerUrl.Trim().TrimEnd('/');
                if (!baseUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
                    !baseUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                {
                    baseUrl = $"http://{baseUrl}";
                }
                if (Uri.TryCreate($"{baseUrl}/api/", UriKind.Absolute, out configuredApiUri))
                {
                    dynamicHttpClientProvider.SetBaseAddress(configuredApiUri);
                }
            }
            if (!appConfig.Minimized)
            {
                Show();
            }
            inputDeviceManager.Start();
            if (appConfig.AutoConnect && configuredApiUri != null)
            {
                _ = Task.Run(async () =>
                {
                    try
                    {
                        await generalPanel.ViewModel.Connect().ConfigureAwait(false);
                    }
                    catch (Exception ex)
                    {
                        logger.Warn(ex, "Optional remote server AutoConnect failed");
                    }
                });
            }
        }

        private void OpenControllerConfig(IMappedController controller)
        {
            var configView = new MappedControllerConfigView(controller);
            configView.ViewModel.BackRequested += () =>
            {
                controllersPanel.ViewModel.RefreshAll();
                ViewModel.SetMainContent(controllersPanel);
            };
            ViewModel.SetMainContent(configView);
        }

        private void ShowWindowClick(object sender, RoutedEventArgs e)
        {
            Show();
            WindowState = WindowState.Normal;
            Activate();
        }

        private void ExitClick(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }

        private void TreeView_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
        {
            var selectedItem = (sender as TreeView)?.SelectedItem;
            if (selectedItem is IInputDevice inputDevice)
            {
                ViewModel.DeviceSelected(inputDevice);
            }
            else if (selectedItem is TreeViewItem treeItem)
            {
                if (treeItem == XInputTreeViewItem)
                {
                    if (controllersPanel != null)
                    {
                        controllersPanel.ViewModel.RefreshAll();
                        ViewModel.SetMainContent(controllersPanel);
                    }
                }
                else if (treeItem == GeneralTreeViewItem)
                {
                    ViewModel.SetMainContent(ApplicationContext.Global.Resolve<GeneralPanel>());
                }
                else if (treeItem == WindowsApiKeyboardTreeViewItem)
                {
                    ViewModel.SetMainContent(ApplicationContext.Global.Resolve<WindowsApiKeyboardPanel>());
                }
                else if (treeItem == WindowsApiMouseTreeViewItem)
                {
                    ViewModel.SetMainContent(ApplicationContext.Global.Resolve<WindowsApiMousePanel>());
                }
                else if (treeItem == DirectInputTreeViewItem)
                {
                    ViewModel.SetMainContent(ApplicationContext.Global.Resolve<DirectInputPanel>());
                }
                else if (treeItem == RawInputTreeViewItem)
                {
                    ViewModel.SetMainContent(ApplicationContext.Global.Resolve<RawInputPanel>());
                }
            }
        }
    }
}
