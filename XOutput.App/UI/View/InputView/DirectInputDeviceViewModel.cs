using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using XOutput.App.Devices.Input;
using XOutput.App.Devices.Input.DirectInput;
using XOutput.DependencyInjection;

namespace XOutput.App.UI.View.InputView
{
    public class DirectInputDeviceViewModel : DisposableViewModelBase<DirectInputDeviceModel>
    {
        private DirectInputDevice device;
        private readonly Dictionary<int, InputSourceLiveItem> sourceMap = new Dictionary<int, InputSourceLiveItem>();

        [ResolverMethod]
        public DirectInputDeviceViewModel(DirectInputDeviceModel model) : base(model)
        {
        }

        public void AttachDevice(DirectInputDevice inputDevice)
        {
            DetachDevice();
            device = inputDevice;
            if (device == null)
            {
                return;
            }
            Model.DisplayName = device.DisplayName;
            Model.HardwareId = string.IsNullOrWhiteSpace(device.HardwareID) ? "DirectInput Device" : device.HardwareID;
            Model.UniqueId = device.UniqueId;
            Model.Running = device.Running;
            Model.Sources.Clear();
            sourceMap.Clear();

            foreach (var source in device.Sources)
            {
                var item = new InputSourceLiveItem(source);
                sourceMap[source.Offset] = item;
                Model.Sources.Add(item);
            }

            device.InputChanged += OnInputChanged;
        }

        public void ToggleRunning()
        {
            if (device == null)
            {
                return;
            }
            if (device.Running)
            {
                device.Stop();
            }
            else
            {
                device.Start();
            }
            Model.Running = device.Running;
        }

        private void OnInputChanged(object sender, DeviceInputChangedEventArgs e)
        {
            var updates = e.ChangedValues.Select(s => (s.Offset, Value: s.GetValue())).ToList();
            if (updates.Count == 0)
            {
                return;
            }
            var dispatcher = Application.Current?.Dispatcher;
            if (dispatcher == null)
            {
                return;
            }
            dispatcher.BeginInvoke(new Action(() =>
            {
                foreach (var (offset, value) in updates)
                {
                    if (sourceMap.TryGetValue(offset, out var item))
                    {
                        item.CurrentValue = value;
                    }
                }
            }));
        }

        private void DetachDevice()
        {
            if (device != null)
            {
                device.InputChanged -= OnInputChanged;
                device = null;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                DetachDevice();
            }
            base.Dispose(disposing);
        }
    }
}
