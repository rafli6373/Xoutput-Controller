using System;
using System.Linq;
using System.Windows;
using XOutput.Common;
using XOutput.Common.Input;
using XOutput.DependencyInjection;
using XOutput.Emulation;
using XOutput.Mapping.Controller;
using XOutput.Mapping.Input;

namespace XOutput.App.UI.View
{
    public class XInputPanelViewModel : ViewModelBase<XInputPanelModel>, IDisposable
    {
        private readonly MappedControllers mappedControllers;
        private readonly InputDevices mappingInputDevices;
        private readonly EmulatorService emulatorService;

        public event Action<IMappedController> ConfigureRequested;

        [ResolverMethod]
        public XInputPanelViewModel(
            XInputPanelModel model,
            MappedControllers mappedControllers,
            InputDevices mappingInputDevices,
            EmulatorService emulatorService) : base(model)
        {
            this.mappedControllers = mappedControllers;
            this.mappingInputDevices = mappingInputDevices;
            this.emulatorService = emulatorService;

            this.mappingInputDevices.DeviceAdded += OnHardwareChanged;
            this.mappingInputDevices.DeviceRemoved += OnHardwareChanged;

            RefreshAll();
        }

        public void RefreshAll()
        {
            var emulators = emulatorService.GetEmulators();
            bool vigem = emulators.Any(e => e.Emulator == Emulators.ViGEm && e.Installed);
            bool scp = emulators.Any(e => e.Emulator == Emulators.SCPToolkit && e.Installed);
            Model.DriverReady = vigem || scp;
            Model.DriverStatus = vigem
                ? "ViGEmBus: Ready"
                : scp
                    ? "SCPToolkit: Ready"
                    : "No virtual controller driver found (install ViGEmBus)";

            RefreshHardwareList();
            RefreshControllersList();
        }

        private void RefreshHardwareList()
        {
            string prevSelected = Model.SelectedHardwareId;
            var allDevices = mappingInputDevices.FindAll()
                .OrderBy(d => d.DeviceApi == InputDeviceApi.DirectInput ? 0 : d.DeviceApi == InputDeviceApi.RawInput ? 1 : 2)
                .ThenBy(d => d.Name)
                .ToList();

            Model.HardwareDevices.Clear();
            Model.HardwareDevices.Add(new DeviceOptionItem { Id = "", Label = "None (manual mapping)" });
            foreach (var d in allDevices)
            {
                Model.HardwareDevices.Add(new DeviceOptionItem
                {
                    Id = d.Id,
                    Label = $"{d.Name} ({d.DeviceApi})",
                });
            }

            if (!string.IsNullOrEmpty(prevSelected) && allDevices.Any(d => d.Id == prevSelected))
            {
                Model.SelectedHardwareId = prevSelected;
            }
            else
            {
                var preferred = allDevices.FirstOrDefault(d => d.DeviceApi == InputDeviceApi.DirectInput)
                    ?? allDevices.FirstOrDefault(d => d.DeviceApi == InputDeviceApi.RawInput);
                Model.SelectedHardwareId = preferred?.Id ?? "";
            }

            int gamepads = allDevices.Count(d => d.DeviceApi == InputDeviceApi.DirectInput || d.DeviceApi == InputDeviceApi.RawInput);
            Model.HardwareSummary = gamepads == 0
                ? "No USB or Bluetooth gamepads detected yet. Plug in a controller to map it."
                : $"{gamepads} controller input(s) ready for mapping.";
        }

        private void RefreshControllersList()
        {
            var list = mappedControllers.FindAll();
            Model.Controllers.Clear();
            foreach (var c in list)
            {
                string typeLabel = c.DeviceType == DeviceTypes.SonyDualShock4 ? "DualShock 4" : "Xbox 360";
                Model.Controllers.Add(new ControllerCardItem(c.Id, c.Name, typeLabel, c.Device != null));
            }
            if (string.IsNullOrWhiteSpace(Model.NewControllerName) || Model.NewControllerName.StartsWith("Controller "))
            {
                Model.NewControllerName = $"Controller {list.Count + 1}";
            }
        }

        public void CreateController()
        {
            Model.StatusMessage = "";
            string name = string.IsNullOrWhiteSpace(Model.NewControllerName)
                ? $"Controller {mappedControllers.FindAll().Count + 1}"
                : Model.NewControllerName.Trim();
            DeviceTypes deviceType = Model.SelectedDeviceType.Contains("DualShock")
                ? DeviceTypes.SonyDualShock4
                : DeviceTypes.MicrosoftXbox360;

            try
            {
                var created = mappedControllers.Create(null, name, deviceType);
                if (!string.IsNullOrEmpty(Model.SelectedHardwareId))
                {
                    mappedControllers.AutoMap(created.Id, Model.SelectedHardwareId);
                    Model.StatusMessage = $"Created \"{created.Name}\" and applied Auto-Map.";
                }
                else
                {
                    Model.StatusMessage = $"Created \"{created.Name}\".";
                }
                RefreshControllersList();
                ConfigureRequested?.Invoke(created);
            }
            catch (Exception ex)
            {
                Model.StatusMessage = $"Could not create controller: {ex.Message}";
            }
        }

        public void ToggleStartStop(string controllerId)
        {
            Model.StatusMessage = "";
            var controller = mappedControllers.Find(controllerId);
            if (controller == null)
            {
                return;
            }
            try
            {
                if (controller.Device != null)
                {
                    mappedControllers.Stop(controller);
                    Model.StatusMessage = $"Stopped \"{controller.Name}\".";
                }
                else
                {
                    mappedControllers.Start(controller);
                    Model.StatusMessage = $"Started \"{controller.Name}\" via ViGEmBus.";
                }
            }
            catch (Exception ex)
            {
                Model.StatusMessage = $"Failed to toggle \"{controller.Name}\": {ex.Message}";
            }
            RefreshControllersList();
        }

        public void RequestConfigure(string controllerId)
        {
            var controller = mappedControllers.Find(controllerId);
            if (controller != null)
            {
                ConfigureRequested?.Invoke(controller);
            }
        }

        public void DeleteController(string controllerId)
        {
            Model.StatusMessage = "";
            var controller = mappedControllers.Find(controllerId);
            if (controller == null)
            {
                return;
            }
            string name = controller.Name;
            mappedControllers.Remove(controller);
            Model.StatusMessage = $"Deleted \"{name}\".";
            RefreshControllersList();
        }

        private void OnHardwareChanged(object sender, InputDevice e)
        {
            RunOnUiThread(RefreshHardwareList);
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

        public void Dispose()
        {
            mappingInputDevices.DeviceAdded -= OnHardwareChanged;
            mappingInputDevices.DeviceRemoved -= OnHardwareChanged;
        }
    }
}
