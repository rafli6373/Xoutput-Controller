using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Threading;
using XOutput.Common;
using XOutput.Common.Input;
using XOutput.DependencyInjection;
using XOutput.Mapping.Controller;
using XOutput.Mapping.Input;
using XOutput.Rest.Mapping;

namespace XOutput.App.UI.View
{
    public class MappedControllerConfigViewModel : ViewModelBase<MappedControllerConfigModel>, IDisposable
    {
        private static readonly string[] OrderedSlotKeys =
        {
            "LX", "LY", "RX", "RY",
            "L2", "R2", "L1", "R1",
            "A", "B", "X", "Y",
            "Cross", "Circle", "Square", "Triangle",
            "Up", "Down", "Left", "Right",
            "L3", "R3",
            "Start", "Back", "Home",
            "Options", "Share", "Ps",
        };

        private static readonly HashSet<string> AxisKeys = new HashSet<string> { "LX", "LY", "RX", "RY" };

        private static readonly Dictionary<string, string> FriendlyLabels = new Dictionary<string, string>
        {
            ["LX"] = "Left Stick X",
            ["LY"] = "Left Stick Y",
            ["RX"] = "Right Stick X",
            ["RY"] = "Right Stick Y",
            ["L1"] = "Left Bumper (L1)",
            ["R1"] = "Right Bumper (R1)",
            ["L2"] = "Left Trigger (L2)",
            ["R2"] = "Right Trigger (R2)",
            ["L3"] = "Left Stick Click (L3)",
            ["R3"] = "Right Stick Click (R3)",
            ["Up"] = "D-Pad Up",
            ["Down"] = "D-Pad Down",
            ["Left"] = "D-Pad Left",
            ["Right"] = "D-Pad Right",
            ["Home"] = "Guide / Home",
            ["Ps"] = "PS Button",
        };

        private readonly MappedControllers mappedControllers;
        private readonly InputDevices mappingInputDevices;
        private readonly Dictionary<string, MappingSlotRowItem> slotRows = new Dictionary<string, MappingSlotRowItem>();
        private readonly DispatcherTimer telemetryTimer;
        private readonly DispatcherTimer detectTimeoutTimer;

        private IMappedController controller;
        private MappingSlotRowItem detectingRow;
        private readonly List<(InputDevice Device, InputDeviceInputChanged Handler)> detectSubscriptions = new List<(InputDevice, InputDeviceInputChanged)>();
        private readonly Dictionary<(string DeviceId, int SourceId), double> detectBaselines = new Dictionary<(string, int), double>();
        private bool loadingSlots;
        private bool disposed;

        public event Action BackRequested;

        [ResolverMethod]
        public MappedControllerConfigViewModel(MappedControllerConfigModel model, MappedControllers mappedControllers, InputDevices mappingInputDevices)
            : base(model)
        {
            this.mappedControllers = mappedControllers;
            this.mappingInputDevices = mappingInputDevices;

            this.mappingInputDevices.DeviceAdded += OnHardwareChanged;
            this.mappingInputDevices.DeviceRemoved += OnHardwareChanged;

            telemetryTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(33),
            };
            telemetryTimer.Tick += TelemetryTimer_Tick;

            detectTimeoutTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(5),
            };
            detectTimeoutTimer.Tick += (_, __) =>
            {
                CancelDetect("No input detected within 5 seconds.");
            };
        }

        public void LoadController(IMappedController targetController)
        {
            CancelDetect();
            controller = targetController;
            if (controller == null)
            {
                return;
            }
            Model.ControllerId = controller.Id;
            Model.ControllerName = controller.Name;
            Model.DeviceTypeLabel = controller.DeviceType == DeviceTypes.SonyDualShock4 ? "DualShock 4" : "Xbox 360";
            Model.Active = controller.Device != null;
            Model.StatusMessage = "Move your sticks or press buttons to test live values. Click Detect on any row to rebind.";

            RefreshDeviceOptions();
            LoadSlotsFromController();
            telemetryTimer.Start();
        }

        private void RefreshDeviceOptions()
        {
            var devices = mappingInputDevices.FindAll();
            var numbered = DeviceOptionItem.BuildNumberedDeviceOptions(devices);

            Model.AvailableDevices.Clear();
            Model.AvailableDevices.Add(new DeviceOptionItem { Id = "", Label = "Unmapped" });
            Model.AutoMapDevices.Clear();

            foreach (var option in numbered)
            {
                Model.AvailableDevices.Add(option);
                Model.AutoMapDevices.Add(option);
            }

            if (string.IsNullOrEmpty(Model.SelectedAutoMapDeviceId) || !devices.Any(d => d.Id == Model.SelectedAutoMapDeviceId))
            {
                var preferred = numbered.FirstOrDefault(o => o.Label.Contains("(DirectInput)"))
                    ?? numbered.FirstOrDefault(o => o.Label.Contains("(RawInput)"))
                    ?? numbered.FirstOrDefault();
                Model.SelectedAutoMapDeviceId = preferred?.Id ?? "";
            }
        }

        private IReadOnlyList<SourceOptionItem> GetSourcesForDevice(string deviceId)
        {
            var dev = mappingInputDevices.Find(deviceId);
            if (dev == null)
            {
                return Array.Empty<SourceOptionItem>();
            }
            return dev.FindAllSources()
                .Select(s => new SourceOptionItem { SourceId = s.Id, Label = $"{s.Name} ({s.Type})" })
                .ToList();
        }

        private void LoadSlotsFromController()
        {
            if (controller == null)
            {
                return;
            }
            loadingSlots = true;
            try
            {
                var dto = controller.ToMappingDto();
                Model.Slots.Clear();
                slotRows.Clear();

                var orderedKeys = dto.InputMapping.Keys
                    .OrderBy(k =>
                    {
                        int idx = Array.IndexOf(OrderedSlotKeys, k);
                        return idx < 0 ? 999 : idx;
                    })
                    .ToList();

                foreach (var key in orderedKeys)
                {
                    var slotDto = dto.InputMapping[key];
                    var firstMapper = slotDto?.Mappers?.FirstOrDefault();
                    string devId = firstMapper?.Device ?? "";
                    if (!string.IsNullOrEmpty(devId) && !Model.AvailableDevices.Any(d => d.Id == devId))
                    {
                        Model.AvailableDevices.Add(new DeviceOptionItem { Id = devId, Label = $"{devId} (Offline)" });
                    }

                    bool isAxis = AxisKeys.Contains(key);
                    string label = FriendlyLabels.TryGetValue(key, out var friendly) ? friendly : key;
                    var row = new MappingSlotRowItem(key, label, isAxis, GetSourcesForDevice, OnRowBindingChanged);
                    bool inverted = firstMapper != null && firstMapper.MinValue > firstMapper.MaxValue;
                    row.SetBinding(devId, firstMapper?.InputId, inverted, notify: false);

                    slotRows[key] = row;
                    Model.Slots.Add(row);
                }
            }
            finally
            {
                loadingSlots = false;
            }
        }

        private void OnRowBindingChanged()
        {
            if (loadingSlots || controller == null)
            {
                return;
            }
            ApplyCurrentRowsToController(persistToDisk: false);
        }

        public void ToggleDetect(string slotKey)
        {
            if (!slotRows.TryGetValue(slotKey, out var row))
            {
                return;
            }
            if (detectingRow == row)
            {
                CancelDetect("Detection cancelled.");
                return;
            }

            CancelDetect();
            detectingRow = row;
            row.IsDetecting = true;
            Model.StatusMessage = $"Listening for \"{row.DisplayLabel}\"... Press a button or move a stick on your controller now (5s).";

            detectBaselines.Clear();
            // Prefer DirectInput devices first so generic USB gamepads bind to DirectInput consistently
            var devices = mappingInputDevices.FindAll()
                .OrderBy(d => d.DeviceApi == InputDeviceApi.DirectInput ? 0 : d.DeviceApi == InputDeviceApi.RawInput ? 1 : 2)
                .ToList();

            foreach (var dev in devices)
            {
                foreach (var src in dev.FindAllSources())
                {
                    detectBaselines[(dev.Id, src.Id)] = src.Value;
                }
                InputDevice capturedDevice = dev;
                InputDeviceInputChanged handler = (sender, args) => OnDetectInputChanged(capturedDevice, args);
                dev.InputChanged += handler;
                detectSubscriptions.Add((dev, handler));
            }
            detectTimeoutTimer.Start();
        }

        private void OnDetectInputChanged(InputDevice sourceDevice, InputDeviceInputChangedEventArgs args)
        {
            if (detectingRow == null || args?.ChangedSources == null)
            {
                return;
            }

            // Pick the source with the largest movement from baseline
            InputDeviceSourceWithValue bestSource = null;
            double bestDelta = 0.25;
            foreach (var src in args.ChangedSources)
            {
                detectBaselines.TryGetValue((sourceDevice.Id, src.Id), out double baseline);
                double delta = Math.Abs(src.Value - baseline);
                if (delta >= bestDelta)
                {
                    bestDelta = delta;
                    bestSource = src;
                }
            }

            if (bestSource == null)
            {
                return;
            }

            var targetRow = detectingRow;
            var dispatcher = Application.Current?.Dispatcher;
            if (dispatcher == null)
            {
                return;
            }
            dispatcher.BeginInvoke(new Action(() =>
            {
                if (disposed || detectingRow != targetRow)
                {
                    return;
                }
                CancelDetect();
                targetRow.SetBinding(sourceDevice.Id, bestSource.Id, targetRow.Inverted, notify: true);
                Model.StatusMessage = $"Assigned \"{targetRow.DisplayLabel}\" to {sourceDevice.Name.Trim()} -> {bestSource.Name}. Click Save Mapping when done.";
            }));
        }

        public void CancelDetect(string message = null)
        {
            detectTimeoutTimer.Stop();
            foreach (var (dev, handler) in detectSubscriptions)
            {
                dev.InputChanged -= handler;
            }
            detectSubscriptions.Clear();
            detectBaselines.Clear();
            if (detectingRow != null)
            {
                detectingRow.IsDetecting = false;
                detectingRow = null;
            }
            if (!string.IsNullOrEmpty(message))
            {
                Model.StatusMessage = message;
            }
        }

        public void ApplyAutoMap()
        {
            CancelDetect();
            if (controller == null || string.IsNullOrEmpty(Model.SelectedAutoMapDeviceId))
            {
                Model.StatusMessage = "Select a connected controller first.";
                return;
            }
            try
            {
                mappedControllers.AutoMap(controller.Id, Model.SelectedAutoMapDeviceId);
                LoadSlotsFromController();
                Model.StatusMessage = "Auto-Map applied and saved. Move both sticks to verify direction.";
            }
            catch (Exception ex)
            {
                Model.StatusMessage = $"Auto-Map failed: {ex.Message}";
            }
        }

        private void ApplyCurrentRowsToController(bool persistToDisk)
        {
            if (controller == null)
            {
                return;
            }
            var existing = controller.ToMappingDto();
            var updatedInputs = new Dictionary<string, InputMappingSlotDto>();

            foreach (var row in Model.Slots)
            {
                var slot = new InputMappingSlotDto
                {
                    CenterPoint = row.IsAxis ? 0.5 : 0.0,
                    Mappers = new List<InputMapperDto>(),
                };
                if (!string.IsNullOrEmpty(row.SelectedDeviceId) && row.SelectedSourceId.HasValue)
                {
                    slot.Mappers.Add(new InputMapperDto
                    {
                        Device = row.SelectedDeviceId,
                        InputId = row.SelectedSourceId.Value,
                        MinValue = row.Inverted ? 1.0 : 0.0,
                        MaxValue = row.Inverted ? 0.0 : 1.0,
                    });
                }
                updatedInputs[row.SlotKey] = slot;
            }

            var request = new UpdateMappedControllerMappingRequest
            {
                Name = string.IsNullOrWhiteSpace(Model.ControllerName) ? controller.Name : Model.ControllerName.Trim(),
                InputMapping = updatedInputs,
                ForceFeedbackMapping = existing.ForceFeedbackMapping,
            };

            if (persistToDisk)
            {
                mappedControllers.UpdateMapping(controller.Id, request);
            }
            else
            {
                controller.ConfigureFromDto(request, mappingInputDevices.FindAll());
            }
        }

        public void SaveMapping()
        {
            CancelDetect();
            if (controller == null)
            {
                return;
            }
            try
            {
                ApplyCurrentRowsToController(persistToDisk: true);
                Model.StatusMessage = "Mapping saved to conf/controllers.json.";
            }
            catch (Exception ex)
            {
                Model.StatusMessage = $"Could not save mapping: {ex.Message}";
            }
        }

        public void ToggleStartStop()
        {
            CancelDetect();
            if (controller == null)
            {
                return;
            }
            try
            {
                if (controller.Device != null)
                {
                    mappedControllers.Stop(controller);
                    Model.StatusMessage = "Emulation stopped.";
                }
                else
                {
                    ApplyCurrentRowsToController(persistToDisk: true);
                    mappedControllers.Start(controller);
                    Model.StatusMessage = "Emulation active via ViGEmBus.";
                }
                Model.Active = controller.Device != null;
            }
            catch (Exception ex)
            {
                Model.StatusMessage = $"Emulation error: {ex.Message}";
            }
        }

        public void RequestBack()
        {
            CancelDetect();
            BackRequested?.Invoke();
        }

        private void TelemetryTimer_Tick(object sender, EventArgs e)
        {
            if (controller == null || disposed)
            {
                return;
            }
            var live = controller.GetSources();
            if (live.TryGetValue("LX", out var lx)) Model.LX = lx;
            if (live.TryGetValue("LY", out var ly)) Model.LY = ly;
            if (live.TryGetValue("RX", out var rx)) Model.RX = rx;
            if (live.TryGetValue("RY", out var ry)) Model.RY = ry;
            if (live.TryGetValue("L2", out var l2)) Model.L2 = l2;
            if (live.TryGetValue("R2", out var r2)) Model.R2 = r2;

            foreach (var kv in live)
            {
                if (slotRows.TryGetValue(kv.Key, out var row))
                {
                    row.LiveValue = kv.Value;
                }
            }
        }

        private void OnHardwareChanged(object sender, InputDevice e)
        {
            var dispatcher = Application.Current?.Dispatcher;
            if (dispatcher == null) return;
            dispatcher.BeginInvoke(new Action(() =>
            {
                if (disposed) return;
                RefreshDeviceOptions();
                foreach (var row in Model.Slots)
                {
                    row.RefreshAvailableSources(selectFirstIfEmpty: false);
                }
            }));
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }
            disposed = true;
            CancelDetect();
            telemetryTimer.Stop();
            telemetryTimer.Tick -= TelemetryTimer_Tick;
            mappingInputDevices.DeviceAdded -= OnHardwareChanged;
            mappingInputDevices.DeviceRemoved -= OnHardwareChanged;
        }
    }
}
