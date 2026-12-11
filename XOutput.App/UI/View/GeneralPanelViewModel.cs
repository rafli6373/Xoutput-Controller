using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Threading.Tasks;
using XOutput.App.Configuration;
using XOutput.App.Devices;
using XOutput.Configuration;
using XOutput.DependencyInjection;
using XOutput.Rest;
using XOutput.Rest.Help;

namespace XOutput.App.UI.View
{
    public class GeneralPanelViewModel : ViewModelBase<GeneralPanelModel>
    {
        private readonly ConfigurationManager configurationManager;
        private readonly TranslationService translationService;
        private readonly DynamicHttpClientProvider dynamicHttpClientProvider;
        private readonly ServerInputBridge serverInputBridge;

        [ResolverMethod]
        public GeneralPanelViewModel(
            GeneralPanelModel model,
            ConfigurationManager configurationManager,
            TranslationService translationService,
            DynamicHttpClientProvider dynamicHttpClientProvider,
            ServerInputBridge serverInputBridge) : base(model)
        {
            this.configurationManager = configurationManager;
            this.translationService = translationService;
            this.dynamicHttpClientProvider = dynamicHttpClientProvider;
            this.serverInputBridge = serverInputBridge;
            foreach (var language in translationService.GetAvailableLanguages())
            {
                Model.Languages.Add(language);
            }
            Model.SelectedLanguage = TranslationModel.Instance.Language;
            var appConfig = GetAppConfig();
            Model.AutoConnect = string.IsNullOrWhiteSpace(appConfig.ServerUrl) ? true : appConfig.AutoConnect;
            Model.ServerUrl = string.IsNullOrWhiteSpace(appConfig.ServerUrl) ? AppConfig.DefaultServerUrl : appConfig.ServerUrl;
            Model.IsBridgeConnected = serverInputBridge.IsConnected;
            Model.PropertyChanged += Model_PropertyChanged;
        }

        private void Model_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(Model.SelectedLanguage))
            {
                if (translationService.Load(Model.SelectedLanguage))
                {
                    var appConfig = GetAppConfig();
                    appConfig.Language = Model.SelectedLanguage;
                    configurationManager.Save(appConfig);
                }
            }
        }

        public string GetNormalizedWebUrl()
        {
            string rawUrl = (Model.ServerUrl ?? "http://localhost:8000").Trim().TrimEnd('/');
            if (string.IsNullOrWhiteSpace(rawUrl))
            {
                rawUrl = "http://localhost:8000";
            }
            if (!rawUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
                !rawUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                rawUrl = $"http://{rawUrl}";
            }
            return rawUrl;
        }

        public async Task Connect()
        {
            Model.ConnectionErrorMessage = "";
            Model.ServerVersion = "";
            Uri uri;
            try
            {
                string rawUrl = GetNormalizedWebUrl();
                uri = new Uri($"{rawUrl}/api/");
            }
            catch (UriFormatException)
            {
                Model.ConnectionErrorMessage = "General.InvalidUriConnectionError";
                Model.IsBridgeConnected = false;
                return;
            }
            try
            {
                var info = await new InfoClient(new StaticHttpClientProvider(uri)).GetInfoAsync();
                Model.ServerVersion = $"Server v{info.Version}";
            }
            catch
            {
                Model.ConnectionErrorMessage = "General.FailedToConnectToServerError";
                Model.IsBridgeConnected = false;
                return;
            }
            var appConfig = GetAppConfig();
            appConfig.AutoConnect = Model.AutoConnect;
            appConfig.ServerUrl = Model.ServerUrl;
            configurationManager.Save(appConfig);
            dynamicHttpClientProvider.SetBaseAddress(uri);
            await serverInputBridge.ConnectAsync(uri);
            Model.IsBridgeConnected = serverInputBridge.IsConnected;
        }

        public async Task Disconnect()
        {
            await serverInputBridge.DisconnectAsync();
            Model.IsBridgeConnected = false;
            Model.ServerVersion = "";
        }

        public void OpenWebDashboard()
        {
            string url = GetNormalizedWebUrl();
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }

        private AppConfig GetAppConfig()
        {
            return configurationManager.Load(() => new AppConfig(translationService.DefaultLanguage));
        }
    }
}
