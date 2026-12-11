using System.Windows;
using System.Windows.Controls;
using XOutput.DependencyInjection;

namespace XOutput.App.UI.View
{
    public partial class GeneralPanel : Grid, IViewBase<GeneralPanelViewModel, GeneralPanelModel>
    {
        public GeneralPanelViewModel ViewModel => viewModel;

        private readonly GeneralPanelViewModel viewModel;

        [ResolverMethod]
        public GeneralPanel(GeneralPanelViewModel viewModel)
        {
            this.viewModel = viewModel;
            DataContext = viewModel;
            InitializeComponent();
        }

        private async void Connect_Click(object sender, RoutedEventArgs e)
        {
            await viewModel.Connect();
        }

        private async void Disconnect_Click(object sender, RoutedEventArgs e)
        {
            await viewModel.Disconnect();
        }

        private void OpenDashboard_Click(object sender, RoutedEventArgs e)
        {
            viewModel.OpenWebDashboard();
        }
    }
}
