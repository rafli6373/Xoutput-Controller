using System.Windows;
using System.Windows.Controls;
using XOutput.DependencyInjection;
using XOutput.Mapping.Controller;

namespace XOutput.App.UI.View
{
    public partial class MappedControllerConfigView : Grid, IViewBase<MappedControllerConfigViewModel, MappedControllerConfigModel>
    {
        public MappedControllerConfigViewModel ViewModel => viewModel;

        private readonly MappedControllerConfigViewModel viewModel;

        public MappedControllerConfigView(IMappedController controller)
        {
            viewModel = ApplicationContext.Global.Resolve<MappedControllerConfigViewModel>();
            viewModel.LoadController(controller);
            DataContext = viewModel;
            InitializeComponent();
            Unloaded += (_, __) => viewModel.Dispose();
        }

        private void Back_Click(object sender, RoutedEventArgs e)
        {
            viewModel.RequestBack();
        }

        private void AutoMap_Click(object sender, RoutedEventArgs e)
        {
            viewModel.ApplyAutoMap();
        }

        private void Detect_Click(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement fe && fe.Tag is string slotKey)
            {
                viewModel.ToggleDetect(slotKey);
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            viewModel.SaveMapping();
        }

        private void ToggleStart_Click(object sender, RoutedEventArgs e)
        {
            viewModel.ToggleStartStop();
        }
    }
}
