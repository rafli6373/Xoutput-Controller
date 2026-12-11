using NLog;
using System;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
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
            var generalPanel = ApplicationContext.Global.Resolve<GeneralPanel>();
            ViewModel.Model.MainContent = generalPanel;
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
                        logger.Warn(ex, "AutoConnect to XOutput server failed on startup");
                    }
                });
            }
        }

        private async void OpenClick(object sender, RoutedEventArgs e)
        {
            string address;
            try
            {
                using (Socket socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, 0))
                {
                    await socket.ConnectAsync("8.8.8.8", 65530);
                    IPEndPoint endPoint = socket.LocalEndPoint as IPEndPoint;
                    address = endPoint?.Address.ToString() ?? "localhost";
                }
            } 
            catch
            {
                var ipAddresses = NetworkInterface.GetAllNetworkInterfaces()
                   .Where(i => i.NetworkInterfaceType == NetworkInterfaceType.Ethernet || i.NetworkInterfaceType == NetworkInterfaceType.Wireless80211)
                   .Where(i => i.OperationalStatus == OperationalStatus.Up)
                   .SelectMany(i => i.GetIPProperties().UnicastAddresses)
                   .Select(c => c.Address)
                   .Where(a => a.AddressFamily == AddressFamily.InterNetwork)
                   .Select(a => a.ToString())
                   .ToList();
                address = ipAddresses.FirstOrDefault() ?? "localhost";
            }
            int port = 8000;
            if (!string.IsNullOrWhiteSpace(appConfig?.ServerUrl))
            {
                string configured = appConfig.ServerUrl.Trim();
                if (!configured.Contains("://"))
                {
                    configured = $"http://{configured}";
                }
                if (Uri.TryCreate(configured, UriKind.Absolute, out var configuredUri) && configuredUri.Port > 0)
                {
                    port = configuredUri.Port;
                }
            }
            Process.Start(new ProcessStartInfo($"http://{address}:{port}") { UseShellExecute = true });
        }

        private void ExitClick(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }

        private void TreeView_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
        {
            var selectedItem = (sender as TreeView).SelectedItem;
            if (selectedItem is IInputDevice)
            {
                ViewModel.DeviceSelected(selectedItem as IInputDevice);
            }
            else if (selectedItem is TreeViewItem)
            {
                var treeItem = selectedItem as TreeViewItem;
                if (treeItem == GeneralTreeViewItem)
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
                else if (treeItem == XInputTreeViewItem)
                {
                    ViewModel.SetMainContent(ApplicationContext.Global.Resolve<XInputPanel>());
                }
            }
            else if (selectedItem == null)
            {
                return;
            }
        }
    }
}
