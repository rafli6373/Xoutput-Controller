using System;
using System.Collections.Generic;
using System.Linq;
using XOutput.Common;
using XOutput.Common.Devices;
using XOutput.Mapping.Input;
using XOutput.Rest.Mapping;

namespace XOutput.Mapping.Controller
{
    public static class ControllerAutoMapper
    {
        public static UpdateMappedControllerMappingRequest BuildAutoMapping(InputDevice inputDevice, DeviceTypes targetType, string controllerName)
        {
            var request = new UpdateMappedControllerMappingRequest
            {
                Name = controllerName,
                InputMapping = new Dictionary<string, InputMappingSlotDto>(),
                ForceFeedbackMapping = new List<ForceFeedbackMapperDto>(),
            };
            if (inputDevice == null)
            {
                return request;
            }

            var sources = inputDevice.FindAllSources();
            var targets = inputDevice.FindAllTargets();

            // Axes (supports both X/Y/Rx/Ry and generic DirectInput X/Y/Z/Rz layouts)
            var axisXSources = sources.Where(s => s.Type == SourceTypes.AxisX).ToList();
            var axisYSources = sources.Where(s => s.Type == SourceTypes.AxisY).ToList();
            var axisZSources = sources.Where(s => s.Type == SourceTypes.AxisZ).ToList();
            var sliderSources = sources.Where(s => s.Type == SourceTypes.Slider).ToList();

            var lx = axisXSources.FirstOrDefault(s => !IsRotationName(s.Name)) ?? axisXSources.FirstOrDefault();
            var ly = axisYSources.FirstOrDefault(s => !IsRotationName(s.Name)) ?? axisYSources.FirstOrDefault();

            var rx = axisXSources.FirstOrDefault(s => s != lx && IsRotationName(s.Name))
                ?? axisXSources.FirstOrDefault(s => s != lx)
                ?? axisZSources.FirstOrDefault(s => !IsRotationName(s.Name))
                ?? axisZSources.FirstOrDefault();

            var ry = axisYSources.FirstOrDefault(s => s != ly && IsRotationName(s.Name))
                ?? axisYSources.FirstOrDefault(s => s != ly)
                ?? axisZSources.FirstOrDefault(s => s != rx && IsRotationName(s.Name))
                ?? axisZSources.FirstOrDefault(s => s != rx);

            MapAxis(request, "LX", inputDevice.Id, lx);
            MapAxis(request, "LY", inputDevice.Id, ly);
            MapAxis(request, "RX", inputDevice.Id, rx);
            MapAxis(request, "RY", inputDevice.Id, ry);

            // D-Pad
            var dpadSources = sources.Where(s => s.Type == SourceTypes.Dpad).ToList();
            MapButton(request, "Up", inputDevice.Id, FindByName(dpadSources, "up"));
            MapButton(request, "Down", inputDevice.Id, FindByName(dpadSources, "down"));
            MapButton(request, "Left", inputDevice.Id, FindByName(dpadSources, "left"));
            MapButton(request, "Right", inputDevice.Id, FindByName(dpadSources, "right"));

            // Buttons and triggers
            var buttons = sources.Where(s => s.Type == SourceTypes.Button).ToList();
            bool isDs4 = targetType == DeviceTypes.SonyDualShock4;

            // Face buttons (DirectInput standard order: 1..4)
            MapButton(request, isDs4 ? "Cross" : "A", inputDevice.Id, GetAt(buttons, 0));
            MapButton(request, isDs4 ? "Circle" : "B", inputDevice.Id, GetAt(buttons, 1));
            MapButton(request, isDs4 ? "Square" : "X", inputDevice.Id, GetAt(buttons, 2));
            MapButton(request, isDs4 ? "Triangle" : "Y", inputDevice.Id, GetAt(buttons, 3));

            // Shoulders
            MapButton(request, "L1", inputDevice.Id, GetAt(buttons, 4));
            MapButton(request, "R1", inputDevice.Id, GetAt(buttons, 5));

            // Triggers: prefer analog sliders when present, otherwise digital buttons 7/8
            var l2Source = GetAt(sliderSources, 0) ?? GetAt(buttons, 6);
            var r2Source = GetAt(sliderSources, 1) ?? GetAt(buttons, 7);
            MapTrigger(request, "L2", inputDevice.Id, l2Source);
            MapTrigger(request, "R2", inputDevice.Id, r2Source);

            // Menu / Thumb buttons
            MapButton(request, isDs4 ? "Share" : "Back", inputDevice.Id, GetAt(buttons, 8));
            MapButton(request, isDs4 ? "Options" : "Start", inputDevice.Id, GetAt(buttons, 9));
            MapButton(request, "L3", inputDevice.Id, GetAt(buttons, 10));
            MapButton(request, "R3", inputDevice.Id, GetAt(buttons, 11));
            MapButton(request, isDs4 ? "Ps" : "Home", inputDevice.Id, GetAt(buttons, 12));

            // Force feedback
            if (targets.Count > 0)
            {
                request.ForceFeedbackMapping.Add(new ForceFeedbackMapperDto
                {
                    Device = inputDevice.Id,
                    InputId = targets[0].Id,
                    Big = true,
                });
                request.ForceFeedbackMapping.Add(new ForceFeedbackMapperDto
                {
                    Device = inputDevice.Id,
                    InputId = targets.Count > 1 ? targets[1].Id : targets[0].Id,
                    Big = false,
                });
            }

            return request;
        }

        private static bool IsRotationName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return false;
            }
            string lower = name.ToLowerInvariant();
            return lower.Contains("rotation") || lower.StartsWith("rx") || lower.StartsWith("ry") || lower.StartsWith("rz")
                || lower.Contains(" r-axis") || lower.Contains("z rotation");
        }

        private static InputDeviceSourceWithValue FindByName(List<InputDeviceSourceWithValue> list, string keyword)
        {
            return list.FirstOrDefault(s => !string.IsNullOrEmpty(s.Name) && s.Name.Contains(keyword, StringComparison.OrdinalIgnoreCase));
        }

        private static InputDeviceSourceWithValue GetAt(List<InputDeviceSourceWithValue> list, int index)
        {
            return index >= 0 && index < list.Count ? list[index] : null;
        }

        private static void MapAxis(UpdateMappedControllerMappingRequest request, string key, string deviceId, InputDeviceSourceWithValue source)
        {
            if (source == null)
            {
                return;
            }
            request.InputMapping[key] = new InputMappingSlotDto
            {
                CenterPoint = 0.5,
                Mappers = new List<InputMapperDto>
                {
                    new InputMapperDto
                    {
                        Device = deviceId,
                        InputId = source.Id,
                        MinValue = 0,
                        MaxValue = 1,
                    }
                }
            };
        }

        private static void MapButton(UpdateMappedControllerMappingRequest request, string key, string deviceId, InputDeviceSourceWithValue source)
        {
            if (source == null)
            {
                return;
            }
            request.InputMapping[key] = new InputMappingSlotDto
            {
                CenterPoint = 0,
                Mappers = new List<InputMapperDto>
                {
                    new InputMapperDto
                    {
                        Device = deviceId,
                        InputId = source.Id,
                        MinValue = 0,
                        MaxValue = 1,
                    }
                }
            };
        }

        private static void MapTrigger(UpdateMappedControllerMappingRequest request, string key, string deviceId, InputDeviceSourceWithValue source)
        {
            MapButton(request, key, deviceId, source);
        }
    }
}
