using System;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using XOutput.App.Devices.Input;
using XOutput.App.Devices.Input.RawInput;
using XOutput.DependencyInjection;

namespace XOutput.App.UI.View
{
    public class RawInputPanelViewModel : ViewModelBase<RawInputPanelModel>
    {
        private readonly RawInputDeviceProvider provider;

        [ResolverMethod]
        public RawInputPanelViewModel(RawInputPanelModel model, RawInputDeviceProvider provider) : base(model)
        {
            this.provider = provider;
            Model.Enabled = provider.Enabled;
            RefreshList();
            Model.PropertyChanged += Model_PropertyChanged;
            provider.Connected += OnProviderChanged;
            provider.Disconnected += OnProviderChanged;
        }

        private void Model_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(Model.Enabled))
            {
                provider.Enabled = Model.Enabled;
                RefreshList();
            }
        }

        private void OnProviderChanged(object sender, EventArgs e)
        {
            RunOnUiThread(RefreshList);
        }

        public void ScanDevices()
        {
            provider.SearchDevices();
            RefreshList();
        }

        private void RefreshList()
        {
            Model.Devices.Clear();
            var active = provider.GetActiveDevices().ToList();
            foreach (var d in active)
            {
                Model.Devices.Add(d);
            }
            Model.StatusText = active.Count == 0
                ? "No HID RawInput gamepads detected. Plug in a HID controller and click Scan Devices."
                : $"{active.Count} RawInput HID device(s) active. Select a device in the left tree to inspect live telemetry.";
        }

        private static void RunOnUiThread(Action action)
        {
            var dispatcher = Application.Current?.Dispatcher;
            if (dispatcher == null || dispatcher.CheckAccess())
            {
                action();
            }
            else
            {
                dispatcher.BeginInvoke(action);
            }
        }
    }
}
