using System.Windows;
using System.Windows.Controls;
using XOutput.DependencyInjection;

namespace XOutput.App.UI.View
{
    public partial class XInputPanel : Grid, IViewBase<XInputPanelViewModel, XInputPanelModel>
    {
        public XInputPanelViewModel ViewModel => viewModel;

        private readonly XInputPanelViewModel viewModel;

        [ResolverMethod]
        public XInputPanel(XInputPanelViewModel viewModel)
        {
            this.viewModel = viewModel;
            DataContext = viewModel;
            InitializeComponent();
        }

        private void Refresh_Click(object sender, RoutedEventArgs e)
        {
            viewModel.RefreshAll();
        }

        private void AddController_Click(object sender, RoutedEventArgs e)
        {
            viewModel.CreateController();
        }

        private void ToggleStart_Click(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement fe && fe.Tag is string id)
            {
                viewModel.ToggleStartStop(id);
            }
        }

        private void Configure_Click(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement fe && fe.Tag is string id)
            {
                viewModel.RequestConfigure(id);
            }
        }

        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement fe && fe.Tag is string id)
            {
                var confirm = MessageBox.Show(
                    "Remove this virtual controller profile?",
                    "Delete Controller",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);
                if (confirm == MessageBoxResult.Yes)
                {
                    viewModel.DeleteController(id);
                }
            }
        }
    }
}
