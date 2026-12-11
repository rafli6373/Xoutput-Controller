using NLog;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using XOutput.App.Devices.Input;
using XOutput.Common.Input;
using XOutput.DependencyInjection;
using XOutput.Mapping.Input;

namespace XOutput.App.Devices
{
    /// <summary>
    /// Bridges local hardware devices from InputDeviceManager directly into XOutput.Mapping.Input.InputDevices
    /// in-process (zero network/localhost latency) so XOutput.App can emulate Xbox 360 and DualShock 4 standalone.
    /// </summary>
    public class LocalInputBridge : IDisposable
    {
        private static readonly ILogger logger = LogManager.GetCurrentClassLogger();

        private readonly InputDeviceManager inputDeviceManager;
        private readonly InputDevices mappingInputDevices;
        private readonly ConcurrentDictionary<string, LocalDeviceBinding> bindings = new ConcurrentDictionary<string, LocalDeviceBinding>();
        private bool disposed;

        [ResolverMethod]
        public LocalInputBridge(InputDeviceManager inputDeviceManager, InputDevices mappingInputDevices)
        {
            this.inputDeviceManager = inputDeviceManager;
            this.mappingInputDevices = mappingInputDevices;

            foreach (var holder in inputDeviceManager.GetInputDevices())
            {
                foreach (var device in holder.GetInputDevices())
                {
                    AttachDevice(device);
                }
            }

            this.inputDeviceManager.DeviceConnected += OnDeviceConnected;
            this.inputDeviceManager.DeviceDisconnected += OnDeviceDisconnected;
        }

        public static string GetDeviceId(IInputDevice device)
        {
            return $"{device.InputMethod}:{device.UniqueId}";
        }

        private void OnDeviceConnected(object sender, DeviceConnectedEventArgs e)
        {
            if (e?.Device != null)
            {
                AttachDevice(e.Device);
            }
        }

        private void OnDeviceDisconnected(object sender, DeviceDisconnectedEventArgs e)
        {
            if (e?.Device != null)
            {
                DetachDevice(e.Device);
            }
        }

        public void AttachDevice(IInputDevice device)
        {
            if (disposed || device == null)
            {
                return;
            }
            if (!Enum.TryParse<InputDeviceApi>(device.InputMethod.ToString(), ignoreCase: true, out var api))
            {
                return;
            }

            string id = GetDeviceId(device);
            if (bindings.ContainsKey(id))
            {
                return;
            }

            if (!device.Running && (device.InputMethod == InputDeviceMethod.DirectInput || device.InputMethod == InputDeviceMethod.RawInput))
            {
                try
                {
                    device.Start();
                }
                catch (Exception ex)
                {
                    logger.Warn(ex, $"Failed to auto-start input device {device.DisplayName} for local emulation");
                }
            }

            var sources = device.Sources.Select(s => new InputDeviceSourceWithValue
            {
                Id = s.Offset,
                Name = s.DisplayName,
                Type = s.Type,
                Value = s.GetValue(),
            }).ToList();

            var targets = device.ForceFeedbacks.Select(t => new InputDeviceTargetWithValue
            {
                Id = t.Offset,
                Name = t.DisplayName,
                Value = t.Value,
            }).ToList();

            var mappedDevice = mappingInputDevices.Create(id, device.DisplayName, api, sources, targets);
            var binding = new LocalDeviceBinding(device, mappedDevice);
            if (bindings.TryAdd(id, binding))
            {
                binding.SendInitialSnapshot();
                logger.Info($"LocalInputBridge attached {device.DisplayName} ({id}) with {sources.Count} sources");
            }
            else
            {
                binding.Dispose();
                mappingInputDevices.Remove(mappedDevice);
            }
        }

        public void DetachDevice(IInputDevice device)
        {
            if (device == null)
            {
                return;
            }
            string id = GetDeviceId(device);
            if (bindings.TryRemove(id, out var binding))
            {
                binding.Dispose();
                mappingInputDevices.Remove(binding.MappedDevice);
                logger.Info($"LocalInputBridge detached {device.DisplayName} ({id})");
            }
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }
            disposed = true;
            inputDeviceManager.DeviceConnected -= OnDeviceConnected;
            inputDeviceManager.DeviceDisconnected -= OnDeviceDisconnected;
            foreach (var key in bindings.Keys.ToList())
            {
                if (bindings.TryRemove(key, out var binding))
                {
                    binding.Dispose();
                    mappingInputDevices.Remove(binding.MappedDevice);
                }
            }
        }

        private sealed class LocalDeviceBinding : IDisposable
        {
            private readonly IInputDevice hardwareDevice;
            public InputDevice MappedDevice { get; }
            private bool disposed;

            public LocalDeviceBinding(IInputDevice hardwareDevice, InputDevice mappedDevice)
            {
                this.hardwareDevice = hardwareDevice;
                MappedDevice = mappedDevice;
                this.hardwareDevice.InputChanged += OnHardwareInputChanged;
                MappedDevice.FeedbackReceived += OnMappedFeedbackReceived;
            }

            public void SendInitialSnapshot()
            {
                var snapshot = new Dictionary<int, double>();
                foreach (var source in hardwareDevice.Sources)
                {
                    snapshot[source.Offset] = source.GetValue();
                }
                if (snapshot.Count > 0)
                {
                    MappedDevice.SetData(snapshot);
                }
            }

            private void OnHardwareInputChanged(object sender, DeviceInputChangedEventArgs e)
            {
                if (disposed || e?.ChangedValues == null)
                {
                    return;
                }
                var values = new Dictionary<int, double>();
                foreach (var source in e.ChangedValues)
                {
                    values[source.Offset] = source.GetValue();
                }
                if (values.Count > 0)
                {
                    MappedDevice.SetData(values);
                }
            }

            private void OnMappedFeedbackReceived(object sender, InputDeviceFeedbackEventArgs e)
            {
                if (disposed || e?.Targets == null)
                {
                    return;
                }
                foreach (var targetValue in e.Targets)
                {
                    var target = hardwareDevice.FindTarget(targetValue.Id);
                    if (target != null)
                    {
                        target.Value = Math.Clamp(targetValue.Value, 0.0, 1.0);
                    }
                }
            }

            public void Dispose()
            {
                if (disposed)
                {
                    return;
                }
                disposed = true;
                hardwareDevice.InputChanged -= OnHardwareInputChanged;
                MappedDevice.FeedbackReceived -= OnMappedFeedbackReceived;
            }
        }
    }
}
