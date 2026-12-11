using System;
using System.Windows;
using XOutput.App.Devices.Input;
using XOutput.App.Devices.Input.DirectInput;
using XOutput.App.Devices.Input.RawInput;
using XOutput.App.UI.View;
using XOutput.App.UI.View.InputView;
using XOutput.DependencyInjection;

namespace XOutput.App.UI
{
    public class MainWindowViewModel : ViewModelBase<MainWindowModel>, IDisposable
    {
        private readonly InputDeviceManager inputDeviceManager;

        [ResolverMethod]
        public MainWindowViewModel(MainWindowModel model, InputDeviceManager inputDeviceManager) : base(model)
        {
            this.inputDeviceManager = inputDeviceManager;
            foreach (var inputDeviceHolder in inputDeviceManager.GetInputDevices())
            {
                foreach (var inputDevice in inputDeviceHolder.GetInputDevices())
                {
                    AddDevice(inputDevice);
                }
            }
            this.inputDeviceManager.DeviceConnected += OnDeviceConnected;
            this.inputDeviceManager.DeviceDisconnected += OnDeviceDisconnected;
        }

        private void OnDeviceConnected(object sender, DeviceConnectedEventArgs e)
        {
            RunOnUiThread(() => AddDevice(e.Device));
        }

        private void OnDeviceDisconnected(object sender, DeviceDisconnectedEventArgs e)
        {
            RunOnUiThread(() => RemoveDevice(e.Device));
        }

        private void AddDevice(IInputDevice device)
        {
            if (device is DirectInputDevice directInput && !Model.DirectInputs.Contains(directInput))
            {
                Model.DirectInputs.Add(directInput);
            }
            else if (device is RawInputDevice rawInput && !Model.RawInputs.Contains(rawInput))
            {
                Model.RawInputs.Add(rawInput);
            }
        }

        private void RemoveDevice(IInputDevice device)
        {
            if (device is DirectInputDevice directInput)
            {
                Model.DirectInputs.Remove(directInput);
            }
            else if (device is RawInputDevice rawInput)
            {
                Model.RawInputs.Remove(rawInput);
            }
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

        public void SetMainContent(FrameworkElement nextContent)
        {
            if (Model.MainContent is FrameworkElement prevEl && prevEl.DataContext is IDisposable disposableVm && !ReferenceEquals(prevEl, nextContent))
            {
                if (prevEl is DirectInputDeviceView || prevEl is RawInputDeviceView || prevEl is MappedControllerConfigView)
                {
                    disposableVm.Dispose();
                }
            }
            Model.MainContent = nextContent;
        }

        public void DeviceSelected(IInputDevice inputDevice)
        {
            switch (inputDevice.InputMethod)
            {
                case InputDeviceMethod.DirectInput:
                    SetMainContent(new DirectInputDeviceView(inputDevice as DirectInputDevice));
                    break;
                case InputDeviceMethod.RawInput:
                    SetMainContent(new RawInputDeviceView(inputDevice as RawInputDevice));
                    break;
            }
        }

        public void Dispose()
        {
            inputDeviceManager.DeviceConnected -= OnDeviceConnected;
            inputDeviceManager.DeviceDisconnected -= OnDeviceDisconnected;
        }
    }
}
