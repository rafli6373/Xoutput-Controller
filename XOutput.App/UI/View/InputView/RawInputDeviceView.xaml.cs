using System.Windows;
using System.Windows.Controls;
using XOutput.App.Devices.Input.RawInput;
using XOutput.DependencyInjection;

namespace XOutput.App.UI.View.InputView
{
    public partial class RawInputDeviceView : Grid, IViewBase<RawInputDeviceViewModel, RawInputDeviceModel>
    {
        public RawInputDeviceViewModel ViewModel => viewModel;

        private readonly RawInputDeviceViewModel viewModel;

        public RawInputDeviceView(RawInputDevice inputDevice)
        {
            viewModel = ApplicationContext.Global.Resolve<RawInputDeviceViewModel>();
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
