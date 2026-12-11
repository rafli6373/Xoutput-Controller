using Nefarius.ViGEm.Client;
using Nefarius.ViGEm.Client.Exceptions;
using System;
using System.Collections.Generic;
using XOutput.Common;
using XOutput.DependencyInjection;
using XOutput.Emulation.Ds4;
using XOutput.Emulation.Xbox;

namespace XOutput.Emulation.ViGEm
{
    public class ViGEmEmulator : IXboxEmulator, IDs4Emulator
    {
        public bool Installed { get; private set; }

        public Emulators Emulator => Emulators.ViGEm;

        public IEnumerable<DeviceTypes> SupportedDeviceTypes { get; } = new DeviceTypes[] { DeviceTypes.MicrosoftXbox360, DeviceTypes.SonyDualShock4 };

        private ViGEmClient client;

        [ResolverMethod]
        public ViGEmEmulator()
        {
            try
            {
                Installed = Initialize();
            }
            catch
            {
                Installed = false;
            }
        }

        public XboxDevice CreateXboxDevice()
        {
            if (!Installed || client == null)
            {
                throw new InvalidOperationException("ViGEmBus driver is not installed or initialized.");
            }
            var controller = client.CreateXbox360Controller();
            return new ViGEmXboxDevice(controller);
        }

        public Ds4Device CreateDs4Device()
        {
            if (!Installed || client == null)
            {
                throw new InvalidOperationException("ViGEmBus driver is not installed or initialized.");
            }
            var controller = client.CreateDualShock4Controller();
            return new ViGEmDs4Device(controller);
        }

        public void Close()
        {
            Installed = false;
            client?.Dispose();
            client = null;
        }

        private bool Initialize()
        {
            try
            {
                client = new ViGEmClient();
                return true;
            }
            catch (VigemBusNotFoundException)
            {
                return false;
            }
            catch (DllNotFoundException)
            {
                return false;
            }
        }
    }
}
