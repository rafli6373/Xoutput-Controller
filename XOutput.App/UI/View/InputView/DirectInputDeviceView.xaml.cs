using System.Windows;
using System.Windows.Controls;
using XOutput.App.Devices.Input.DirectInput;
using XOutput.DependencyInjection;

namespace XOutput.App.UI.View.InputView
{
    public partial class DirectInputDeviceView : Grid, IViewBase<DirectInputDeviceViewModel, DirectInputDeviceModel>
    {
        public DirectInputDeviceViewModel ViewModel => viewModel;

        private readonly DirectInputDeviceViewModel viewModel;

        public DirectInputDeviceView(DirectInputDevice inputDevice)
        {
            viewModel = ApplicationContext.Global.Resolve<DirectInputDeviceViewModel>();
            viewModel.AttachDevice(inputDevice);
            DataContext = viewModel;
            InitializeComponent();
            Unloaded += (_, __) => viewModel.Dispose();
        }

        private void ToggleRunning_Click(object sender, RoutedEventArgs e)
        {
            viewModel.ToggleRunning();
        }
    }
}
