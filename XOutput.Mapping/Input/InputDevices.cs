using System;
using System.Collections.Generic;
using System.Linq;
using XOutput.Common.Input;
using XOutput.DependencyInjection;

namespace XOutput.Mapping.Input
{
    public class InputDevices
    {
        public event EventHandler<InputDevice> DeviceAdded;
        public event EventHandler<InputDevice> DeviceRemoved;

        private readonly List<InputDevice> devices = new List<InputDevice>();
        private readonly object sync = new object();

        [ResolverMethod]
        public InputDevices()
        {
        }

        public InputDevice Create(string id, string name, InputDeviceApi deviceApi, List<InputDeviceSourceWithValue> sources, List<InputDeviceTargetWithValue> targets)
        {
            var device = new InputDevice(id, name, deviceApi, sources, targets);
            InputDevice replaced = null;
            lock (sync)
            {
                replaced = devices.FirstOrDefault(d => d.Id == id);
                if (replaced != null)
                {
                    devices.Remove(replaced);
                }
                devices.Add(device);
            }
            if (replaced != null)
            {
                DeviceRemoved?.Invoke(this, replaced);
            }
            DeviceAdded?.Invoke(this, device);
            return device;
        }

        public InputDevice Find(string id)
        {
            lock (sync)
            {
                return devices.FirstOrDefault(d => d.Id == id);
            }
        }

        public List<InputDevice> FindAll()
        {
            lock (sync)
            {
                return devices.ToList();
            }
        }

        public bool Remove(InputDevice device)
        {
            bool removed;
            lock (sync)
            {
                removed = devices.Remove(device);
            }
            if (removed)
            {
                DeviceRemoved?.Invoke(this, device);
            }
            return removed;
        }
    }
}
