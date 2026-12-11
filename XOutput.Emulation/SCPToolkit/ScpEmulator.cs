using System;
using System.Collections.Generic;
using System.Threading;
using XOutput.Common;
using XOutput.DependencyInjection;
using XOutput.Emulation.Xbox;

namespace XOutput.Emulation.SCPToolkit
{
    public class ScpEmulator : IXboxEmulator
    {
        public bool Installed { get; private set; }

        public Emulators Emulator => Emulators.SCPToolkit;

        public IEnumerable<DeviceTypes> SupportedDeviceTypes { get; } = new DeviceTypes[] { DeviceTypes.MicrosoftXbox360 };

        private readonly HashSet<int> usedSlots = new HashSet<int>();
        private readonly object slotLock = new object();
        private ScpClient client;

        [ResolverMethod]
        public ScpEmulator()
        {
            Installed = Initialize();
        }

        public XboxDevice CreateXboxDevice()
        {
            if (!Installed || client == null)
            {
                throw new InvalidOperationException("SCPToolkit driver is not installed or initialized.");
            }
            int controllerIndex;
            lock (slotLock)
            {
                controllerIndex = 1;
                while (usedSlots.Contains(controllerIndex))
                {
                    controllerIndex++;
                }
                usedSlots.Add(controllerIndex);
            }
            var device = new ScpDevice(controllerIndex, client);
            device.Closed += (s, e) =>
            {
                lock (slotLock)
                {
                    usedSlots.Remove(controllerIndex);
                }
            };
            return device;
        }

        public void Close()
        {
            Installed = false;
            lock (slotLock)
            {
                usedSlots.Clear();
            }
            if (client != null)
            {
                client.UnplugAll();
                client.Dispose();
                client = null;
            }
        }

        private bool Initialize()
        {
            try
            {
                client = new ScpClient();
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}
