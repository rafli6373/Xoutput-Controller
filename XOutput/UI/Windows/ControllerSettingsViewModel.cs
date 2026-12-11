using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Controls;
using System.Windows.Documents;
using XOutput.Devices;
using XOutput.Devices.Input;
using XOutput.Devices.Input.DirectInput;
using XOutput.Devices.XInput;
using XOutput.UI.Component;

namespace XOutput.UI.Windows
{
    public class ControllerSettingsViewModel : ViewModelBase<ControllerSettingsModel>, IDisposable
    {
        private readonly GameController controller;
        private bool syncingForceFeedbackOptions;

        public ControllerSettingsViewModel(ControllerSettingsModel model, GameController controller, bool isAdmin) : base(model)
        {
            this.controller = controller;
            Model.Title = controller.DisplayName;
            CreateMappingControls();
            CreateXInputControls();
            Model.StartWhenConnected = controller.Mapper.StartWhenConnected;
            PopulateForceFeedbackModes();
            PopulateForceFeedbackStrengths();
            Model.ForceFeedbacks.Add(new ComboBoxItem { Content = new TextBlock(new Run("")) });
            var devices = InputDevices.Instance.GetDevices().OfType<DirectDevice>().ToArray();
            var nameCounts = devices.GroupBy(d => d.DisplayName).ToDictionary(g => g.Key, g => g.Count());
            var seenNames = new Dictionary<string, int>();
            foreach (var device in devices)
            {
                seenNames.TryGetValue(device.DisplayName, out int idx);
                idx++;
                seenNames[device.DisplayName] = idx;
                string label = nameCounts[device.DisplayName] > 1 ? $"{device.DisplayName} #{idx}" : device.DisplayName;
                var item = new ComboBoxItem();
                item.Tag = device;
                item.Content = new TextBlock(new Run(label));
                Model.ForceFeedbacks.Add(item);
                if (!string.IsNullOrEmpty(controller.Mapper.ForceFeedbackDevice) && controller.Mapper.ForceFeedbackDevice == device.UniqueId)
                {
                    Model.ForceFeedback = item;
                }
            }
            SyncForceFeedbackOptionsFromDevice();
        }

        private void PopulateForceFeedbackModes()
        {
            var modes = new (ForceFeedbackMode Mode, string Label)[]
            {
                (ForceFeedbackMode.DualConstant, "Dual Constant"),
                (ForceFeedbackMode.SingleAxisConstant, "Single-Axis Constant"),
                (ForceFeedbackMode.PeriodicSine, "Periodic Sine"),
                (ForceFeedbackMode.PeriodicSquare, "Periodic Square"),
                (ForceFeedbackMode.CombinedConstant, "Combined Vector"),
            };
            foreach (var entry in modes)
            {
                Model.ForceFeedbackModes.Add(new ComboBoxItem
                {
                    Tag = entry.Mode,
                    Content = new TextBlock(new Run(entry.Label)),
                });
            }
        }

        private void PopulateForceFeedbackStrengths()
        {
            int[] values = { 100, 125, 150, 175, 200 };
            foreach (int value in values)
            {
                Model.ForceFeedbackStrengths.Add(new ComboBoxItem
                {
                    Tag = value,
                    Content = new TextBlock(new Run($"{value}%")),
                });
            }
        }

        public void ConfigureAll()
        {
            var types = XInputHelper.Instance.Values;
            new AutoConfigureWindow(new AutoConfigureViewModel(new AutoConfigureModel(), InputDevices.Instance.GetDevices(), controller.Mapper, types.ToArray()), types.Any()).ShowDialog();
            foreach (var v in Model.MapperAxisViews.Concat(Model.MapperButtonViews).Concat(Model.MapperDPadViews))
            {
                v.Refresh();
            }
        }

        public void Update()
        {
            UpdateXInputControls();
        }

        public void SetForceFeedback()
        {
            if (Model.ForceFeedback?.Tag is IInputDevice device)
            {
                controller.Mapper.ForceFeedbackDevice = device.UniqueId;
                controller.ForceFeedbackDevice = device;
            }
            else
            {
                controller.Mapper.ForceFeedbackDevice = null;
                controller.ForceFeedbackDevice = null;
            }
            SyncForceFeedbackOptionsFromDevice();
        }

        public void ApplyForceFeedbackOptions()
        {
            if (syncingForceFeedbackOptions)
            {
                return;
            }
            var device = GetSelectedForceFeedbackDevice();
            if (device == null)
            {
                return;
            }
            if (Model.ForceFeedbackMode?.Tag is ForceFeedbackMode mode)
            {
                device.InputConfiguration.ForceFeedbackMode = mode;
            }
            if (Model.ForceFeedbackStrength?.Tag is int strength)
            {
                device.InputConfiguration.ForceFeedbackStrength = strength;
            }
            device.InputConfiguration.SwapMotors = Model.SwapMotors;
        }

        private IInputDevice GetSelectedForceFeedbackDevice()
        {
            if (Model.ForceFeedback?.Tag is IInputDevice selected)
            {
                return selected;
            }
            return controller.ForceFeedbackDevice;
        }

        private void SyncForceFeedbackOptionsFromDevice()
        {
            syncingForceFeedbackOptions = true;
            try
            {
                var device = GetSelectedForceFeedbackDevice();
                var config = device?.InputConfiguration;
                ForceFeedbackMode mode = config?.ForceFeedbackMode ?? ForceFeedbackMode.DualConstant;
                int strength = config != null && config.ForceFeedbackStrength > 0 ? config.ForceFeedbackStrength : 100;
                Model.ForceFeedbackMode = Model.ForceFeedbackModes.FirstOrDefault(i => i.Tag is ForceFeedbackMode m && m == mode)
                    ?? Model.ForceFeedbackModes.FirstOrDefault();
                Model.ForceFeedbackStrength = Model.ForceFeedbackStrengths.FirstOrDefault(i => i.Tag is int s && s == strength)
                    ?? Model.ForceFeedbackStrengths.FirstOrDefault();
                Model.SwapMotors = config?.SwapMotors ?? false;
            }
            finally
            {
                syncingForceFeedbackOptions = false;
            }
        }

        public async Task TestForceFeedbackPulseAsync()
        {
            var device = GetSelectedForceFeedbackDevice();
            if (device == null)
            {
                return;
            }
            ApplyForceFeedbackOptions();
            bool prevEnabled = device.InputConfiguration.ForceFeedback;
            device.InputConfiguration.ForceFeedback = true;
            try
            {
                device.SetForceFeedback(1.0, 0.0);
                await Task.Delay(650);
                device.SetForceFeedback(0.0, 0.0);
                await Task.Delay(150);
                device.SetForceFeedback(0.0, 1.0);
                await Task.Delay(650);
                device.SetForceFeedback(0.0, 0.0);
                await Task.Delay(150);
                device.SetForceFeedback(1.0, 1.0);
                await Task.Delay(750);
            }
            finally
            {
                device.SetForceFeedback(0.0, 0.0);
                device.InputConfiguration.ForceFeedback = prevEnabled;
            }
        }

        public void SetStartWhenConnected()
        {
            controller.Mapper.StartWhenConnected = Model.StartWhenConnected;
        }

        public void Dispose()
        {
            Model.XInputAxisViews.Clear();
            Model.XInputButtonViews.Clear();
            Model.XInputDPadViews.Clear();
            Model.MapperAxisViews.Clear();
            Model.MapperButtonViews.Clear();
            Model.MapperDPadViews.Clear();
        }

        private void CreateMappingControls()
        {
            foreach (var xInputType in XInputHelper.Instance.Buttons)
            {
                Model.MapperButtonViews.Add(new MappingView(new MappingViewModel(new MappingModel(), controller, xInputType)));
            }
            foreach (var xInputType in XInputHelper.Instance.DPad)
            {
                Model.MapperDPadViews.Add(new MappingView(new MappingViewModel(new MappingModel(), controller, xInputType)));
            }
            foreach (var xInputType in XInputHelper.Instance.Axes)
            {
                Model.MapperAxisViews.Add(new MappingView(new MappingViewModel(new MappingModel(), controller, xInputType)));
            }
            foreach (var xInputType in XInputHelper.Instance.Sliders)
            {
                Model.MapperAxisViews.Add(new MappingView(new MappingViewModel(new MappingModel(), controller, xInputType)));
            }
        }

        private void CreateXInputControls()
        {
            foreach (var buttonInput in controller.XInput.Sources.Where(s => s.Type == InputSourceTypes.Button))
            {
                Model.XInputButtonViews.Add(new ButtonView(new ButtonViewModel(new ButtonModel(), buttonInput)));
            }
            Model.XInputDPadViews.Add(new DPadView(new DPadViewModel(new DPadModel(), 0, false)));
            var lx = controller.XInput.Sources.OfType<XOutputSource>().First(s => s.XInputType == XInputTypes.LX);
            var ly = controller.XInput.Sources.OfType<XOutputSource>().First(s => s.XInputType == XInputTypes.LY);
            var rx = controller.XInput.Sources.OfType<XOutputSource>().First(s => s.XInputType == XInputTypes.RX);
            var ry = controller.XInput.Sources.OfType<XOutputSource>().First(s => s.XInputType == XInputTypes.RY);
            var l2 = controller.XInput.Sources.OfType<XOutputSource>().First(s => s.XInputType == XInputTypes.L2);
            var r2 = controller.XInput.Sources.OfType<XOutputSource>().First(s => s.XInputType == XInputTypes.R2);
            Model.XInputAxisViews.Add(new Axis2DView(new Axis2DViewModel(new Axis2DModel(), lx, ly)));
            Model.XInputAxisViews.Add(new Axis2DView(new Axis2DViewModel(new Axis2DModel(), rx, ry)));
            Model.XInputAxisViews.Add(new AxisView(new AxisViewModel(new AxisModel(), l2)));
            Model.XInputAxisViews.Add(new AxisView(new AxisViewModel(new AxisModel(), r2)));
        }

        private void UpdateXInputControls()
        {
            foreach (var axisView in Model.XInputAxisViews)
            {
                axisView.UpdateValues(controller.XInput);
            }
            foreach (var buttonView in Model.XInputButtonViews)
            {
                buttonView.UpdateValues(controller.XInput);
            }
            foreach (var dPadView in Model.XInputDPadViews)
            {
                dPadView.UpdateValues(controller.XInput);
            }
        }
    }
}
