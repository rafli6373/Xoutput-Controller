using NLog;
using System;
using System.Collections.Generic;
using System.Linq;
using XOutput.Common;
using XOutput.Configuration;
using XOutput.DependencyInjection;
using XOutput.Emulation;
using XOutput.Mapping.Controller.Ds4;
using XOutput.Mapping.Controller.Xbox;
using XOutput.Mapping.Input;
using XOutput.Rest.Mapping;

namespace XOutput.Mapping.Controller
{
    public class MappedControllers : IDisposable
    {
        private static readonly ILogger logger = LogManager.GetCurrentClassLogger();

        private readonly List<IMappedController> controllers = new List<IMappedController>();
        private readonly EmulatorService emulatorService;
        private readonly InputDevices inputDevices;
        private readonly ConfigurationManager configurationManager;
        private readonly object sync = new object();
        private bool disposed;

        public MappedControllers(EmulatorService emulatorService)
            : this(emulatorService, null, null)
        {
        }

        [ResolverMethod]
        public MappedControllers(EmulatorService emulatorService, InputDevices inputDevices, ConfigurationManager configurationManager)
        {
            this.emulatorService = emulatorService;
            this.inputDevices = inputDevices;
            this.configurationManager = configurationManager;

            LoadSavedControllers();

            if (this.inputDevices != null)
            {
                this.inputDevices.DeviceAdded += OnInputDevicesChanged;
                this.inputDevices.DeviceRemoved += OnInputDevicesChanged;
            }
        }

        public IMappedController Create(string id, string name, DeviceTypes deviceType)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                id = Guid.NewGuid().ToString();
            }
            IMappedController controller = CreateInstance(id, name, deviceType);
            lock (sync)
            {
                controllers.Add(controller);
            }
            SaveControllers();
            return controller;
        }

        public IMappedController Find(string id)
        {
            lock (sync)
            {
                return controllers.FirstOrDefault(d => d.Id == id);
            }
        }

        public MappedControllerMappingDto UpdateMapping(string id, UpdateMappedControllerMappingRequest request)
        {
            var controller = Find(id);
            if (controller == null)
            {
                return null;
            }
            var liveDevices = inputDevices?.FindAll() ?? new List<InputDevice>();
            controller.ConfigureFromDto(request, liveDevices);
            SaveControllers();
            return controller.ToMappingDto();
        }

        public MappedControllerMappingDto AutoMap(string id, string inputDeviceId)
        {
            var controller = Find(id);
            if (controller == null)
            {
                return null;
            }
            var inputDevice = inputDevices?.Find(inputDeviceId);
            if (inputDevice == null)
            {
                throw new KeyNotFoundException($"Cannot find input device with id {inputDeviceId}");
            }
            var request = ControllerAutoMapper.BuildAutoMapping(inputDevice, controller.DeviceType, controller.Name);
            controller.ConfigureFromDto(request, inputDevices.FindAll());
            SaveControllers();
            return controller.ToMappingDto();
        }

        public void Start(IMappedController controller)
        {
            if (controller == null)
            {
                throw new ArgumentNullException(nameof(controller));
            }
            if (inputDevices != null)
            {
                controller.Rebind(inputDevices.FindAll());
            }
            switch (controller.DeviceType) {
                case DeviceTypes.MicrosoftXbox360:
                    var xboxEmulator = emulatorService.FindBestXboxEmulator();
                    if (xboxEmulator == null)
                    {
                        throw new InvalidOperationException("No installed Xbox 360 emulator driver (ViGEmBus or SCPToolkit) was found.");
                    }
                    ((XboxController)controller).Start(xboxEmulator);
                    break;
                case DeviceTypes.SonyDualShock4:
                    var ds4Emulator = emulatorService.FindBestDs4Emulator();
                    if (ds4Emulator == null)
                    {
                        throw new InvalidOperationException("No installed DualShock 4 emulator driver (ViGEmBus) was found.");
                    }
                    ((Ds4Controller)controller).Start(ds4Emulator);
                    break;
                default:
                    throw new ArgumentException($"Unknown device type {controller.DeviceType}");
            }
        }

        public void Stop(IMappedController controller)
        {
            controller?.Stop();
        }

        public List<IMappedController> FindAll()
        {
            lock (sync)
            {
                return controllers.ToList();
            }
        }

        public bool Remove(IMappedController controller)
        {
            if (controller == null)
            {
                return false;
            }
            controller.Stop();
            bool removed;
            lock (sync)
            {
                removed = controllers.Remove(controller);
            }
            if (removed)
            {
                SaveControllers();
            }
            return removed;
        }

        private static IMappedController CreateInstance(string id, string name, DeviceTypes deviceType)
        {
            return deviceType switch
            {
                DeviceTypes.MicrosoftXbox360 => new XboxController(id, name),
                DeviceTypes.SonyDualShock4 => new Ds4Controller(id, name),
                _ => throw new NotImplementedException($"Unknown device type {deviceType}"),
            };
        }

        private void OnInputDevicesChanged(object sender, InputDevice changedDevice)
        {
            var liveDevices = inputDevices.FindAll();
            foreach (var controller in FindAll())
            {
                controller.Rebind(liveDevices);
            }
        }

        private void LoadSavedControllers()
        {
            if (configurationManager == null)
            {
                return;
            }
            try
            {
                var savedConfig = configurationManager.Load(() => new MappedControllersConfig());
                if (savedConfig?.Controllers == null)
                {
                    return;
                }
                var liveDevices = inputDevices?.FindAll() ?? new List<InputDevice>();
                foreach (var saved in savedConfig.Controllers)
                {
                    if (saved == null || !Enum.TryParse<DeviceTypes>(saved.DeviceType, ignoreCase: true, out var deviceType))
                    {
                        continue;
                    }
                    string id = string.IsNullOrWhiteSpace(saved.Id) ? Guid.NewGuid().ToString() : saved.Id;
                    string name = string.IsNullOrWhiteSpace(saved.Name) ? deviceType.ToString() : saved.Name;
                    var controller = CreateInstance(id, name, deviceType);
                    controller.ConfigureFromDto(new UpdateMappedControllerMappingRequest
                    {
                        Name = name,
                        InputMapping = saved.InputMapping,
                        ForceFeedbackMapping = saved.ForceFeedbackMapping,
                    }, liveDevices);
                    lock (sync)
                    {
                        controllers.Add(controller);
                    }
                }
            }
            catch (Exception ex)
            {
                logger.Warn(ex, "Failed to load saved mapped controllers");
            }
        }

        private void SaveControllers()
        {
            if (configurationManager == null)
            {
                return;
            }
            try
            {
                var config = new MappedControllersConfig
                {
                    Controllers = FindAll().Select(c => c.ToMappingDto()).ToList(),
                };
                configurationManager.Save("conf/controllers", config);
            }
            catch (Exception ex)
            {
                logger.Warn(ex, "Failed to save mapped controllers configuration");
            }
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }
            if (inputDevices != null)
            {
                inputDevices.DeviceAdded -= OnInputDevicesChanged;
                inputDevices.DeviceRemoved -= OnInputDevicesChanged;
            }
            foreach (var controller in FindAll())
            {
                controller.Stop();
            }
            disposed = true;
        }
    }
}
