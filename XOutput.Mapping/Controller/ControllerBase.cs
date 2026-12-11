using System;
using System.Collections.Generic;
using System.Linq;
using XOutput.Common;
using XOutput.Emulation;
using XOutput.Mapping.Input;
using XOutput.Mapping.Mapper;
using XOutput.Rest.Mapping;

namespace XOutput.Mapping.Controller
{
    public abstract class ControllerBase<T> : IMappedController where T : struct, Enum
    {
        public string Id { get; }
        public string Name { get; set; }
        public abstract DeviceTypes DeviceType { get; }
        public abstract IDevice Device { get; }

        private readonly object bindingLock = new object();
        private ControllerConfig<T> currentConfig;
        private Dictionary<T, Func<double>> inputGetters = new Dictionary<T, Func<double>>();
        private List<Action<double, double>> forceFeedbackSetters = new List<Action<double, double>>();
        private readonly List<InputDevice> boundDevices = new List<InputDevice>();
        private double bigForceFeedback;
        private double smallForceFeedback;

        protected ControllerBase(string id, string name)
        {
            Id = id;
            Name = name;
            currentConfig = CreateDefaultConfig(name);
        }

        private ControllerConfig<T> CreateDefaultConfig(string displayName)
        {
            var config = new ControllerConfig<T> { DisplayName = displayName };
            foreach (var input in Enum.GetValues<T>())
            {
                config.InputMapping[input] = new InputMapperCollection(new List<InputMapper>(), GetDefaultValue(input));
            }
            return config;
        }

        public void Configure(ControllerConfig<T> config, IEnumerable<InputDevice> devices)
        {
            lock (bindingLock)
            {
                currentConfig = config ?? CreateDefaultConfig(Name);
                var mapping = currentConfig.InputMapping ?? new Dictionary<T, InputMapperCollection>();
                foreach (var input in Enum.GetValues<T>().Where(i => !mapping.ContainsKey(i)))
                {
                    mapping[input] = new InputMapperCollection(new List<InputMapper>(), GetDefaultValue(input));
                }
                currentConfig.InputMapping = mapping;
                BindCurrentConfigLocked(devices);
            }
        }

        public void ConfigureFromDto(UpdateMappedControllerMappingRequest request, IEnumerable<InputDevice> devices)
        {
            if (request == null)
            {
                return;
            }
            if (!string.IsNullOrWhiteSpace(request.Name))
            {
                Name = request.Name.Trim();
            }
            var config = CreateDefaultConfig(Name);
            if (request.InputMapping != null)
            {
                foreach (var kvp in request.InputMapping)
                {
                    if (Enum.TryParse<T>(kvp.Key, ignoreCase: true, out var inputKey) && kvp.Value != null)
                    {
                        var mappers = (kvp.Value.Mappers ?? new List<InputMapperDto>())
                            .Where(m => m != null && !string.IsNullOrWhiteSpace(m.Device))
                            .Select(m => new InputMapper
                            {
                                Device = m.Device,
                                InputId = m.InputId,
                                MinValue = m.MinValue,
                                MaxValue = m.MaxValue,
                            })
                            .ToList();
                        config.InputMapping[inputKey] = new InputMapperCollection(mappers, kvp.Value.CenterPoint);
                    }
                }
            }
            if (request.ForceFeedbackMapping != null)
            {
                config.ForceFeedbackMapping = request.ForceFeedbackMapping
                    .Where(m => m != null && !string.IsNullOrWhiteSpace(m.Device))
                    .Select(m => new ForceFeedbackMapper
                    {
                        Device = m.Device,
                        InputId = m.InputId,
                        Big = m.Big,
                    })
                    .ToList();
            }
            Configure(config, devices);
        }

        public void Rebind(IEnumerable<InputDevice> devices)
        {
            lock (bindingLock)
            {
                BindCurrentConfigLocked(devices);
            }
        }

        public MappedControllerMappingDto ToMappingDto()
        {
            lock (bindingLock)
            {
                var dto = new MappedControllerMappingDto
                {
                    Id = Id,
                    Name = Name,
                    DeviceType = DeviceType.ToString(),
                    Emulator = Device?.Emulator.ToString(),
                    Active = Device != null,
                    InputMapping = new Dictionary<string, InputMappingSlotDto>(),
                    ForceFeedbackMapping = (currentConfig?.ForceFeedbackMapping ?? new List<ForceFeedbackMapper>())
                        .Select(m => new ForceFeedbackMapperDto
                        {
                            Device = m.Device,
                            InputId = m.InputId,
                            Big = m.Big,
                        })
                        .ToList(),
                };
                foreach (var input in Enum.GetValues<T>())
                {
                    var slot = currentConfig?.InputMapping != null && currentConfig.InputMapping.TryGetValue(input, out var col)
                        ? col
                        : new InputMapperCollection(new List<InputMapper>(), GetDefaultValue(input));
                    dto.InputMapping[input.ToString()] = new InputMappingSlotDto
                    {
                        CenterPoint = slot.CenterPoint,
                        Mappers = (slot.Mappers ?? new List<InputMapper>())
                            .Select(m => new InputMapperDto
                            {
                                Device = m.Device,
                                InputId = m.InputId,
                                MinValue = m.MinValue,
                                MaxValue = m.MaxValue,
                            })
                            .ToList(),
                    };
                }
                return dto;
            }
        }

        private void BindCurrentConfigLocked(IEnumerable<InputDevice> devices)
        {
            foreach (var device in boundDevices)
            {
                device.InputChanged -= InputDeviceChanged;
            }
            forceFeedbackSetters.Clear();
            boundDevices.Clear();

            var deviceList = (devices ?? Enumerable.Empty<InputDevice>()).ToList();
            var deviceLookup = deviceList.ToDictionary(d => d.Id, d => d);
            var mapping = currentConfig.InputMapping ?? new Dictionary<T, InputMapperCollection>();
            inputGetters = mapping.ToDictionary(m => m.Key, m => CreateGetter(deviceLookup, m.Value, GetDefaultValue(m.Key)));
            forceFeedbackSetters = (currentConfig.ForceFeedbackMapping ?? new List<ForceFeedbackMapper>())
                .Select(m => CreateSetter(deviceLookup, m))
                .ToList();

            var referencedDeviceIds = new HashSet<string>(
                mapping.Values
                    .Where(c => c?.Mappers != null)
                    .SelectMany(c => c.Mappers)
                    .Where(m => !string.IsNullOrWhiteSpace(m?.Device))
                    .Select(m => m.Device));

            foreach (var device in deviceList)
            {
                if (referencedDeviceIds.Count == 0 || referencedDeviceIds.Contains(device.Id))
                {
                    device.InputChanged += InputDeviceChanged;
                    boundDevices.Add(device);
                }
            }
        }

        protected void InputDeviceChanged(object sender, InputDeviceInputChangedEventArgs e)
        {
            InputChanged(e);
        }

        protected abstract void InputChanged(InputDeviceInputChangedEventArgs args);

        protected abstract double GetDefaultValue(T input);

        public abstract void Stop();

        public Dictionary<T, double> GetValues()
        {
            return Enum.GetValues<T>().ToDictionary((input) => input, (input) => GetValue(input));
        }

        public Dictionary<string, double> GetSources()
        {
            return Enum.GetValues<T>().ToDictionary((input) => input.ToString(), (input) => GetValue(input));
        }

        public Dictionary<string, double> GetTargets()
        {
            return new Dictionary<string, double>
            {
                { "Big", bigForceFeedback },
                { "Small", smallForceFeedback },
            };
        }

        protected double GetValue(T input)
        {
            var getters = inputGetters;
            return getters.TryGetValue(input, out var getter) ? getter() : GetDefaultValue(input);
        }

        protected bool GetBoolValue(T input)
        {
            return GetValue(input) > 0.5;
        }

        protected void SetForceFeedback(double big, double small)
        {
            bigForceFeedback = Math.Clamp(big, 0.0, 1.0);
            smallForceFeedback = Math.Clamp(small, 0.0, 1.0);
            List<Action<double, double>> setters;
            lock (bindingLock)
            {
                setters = forceFeedbackSetters.ToList();
            }
            setters.ForEach(s => s(bigForceFeedback, smallForceFeedback));
        }

        private Func<double> CreateGetter(Dictionary<string, InputDevice> deviceLookup, InputMapperCollection collection, double defaultValue)
        {
            if (collection?.Mappers == null || collection.Mappers.Count == 0)
            {
                return () => defaultValue;
            }
            var bindings = collection.Mappers
                .Where(m => m != null && m.Device != null && deviceLookup.ContainsKey(m.Device))
                .Select(m => (Mapper: m, Source: deviceLookup[m.Device].FindSource(m.InputId)))
                .Where(b => b.Source != null)
                .ToArray();
            if (bindings.Length == 0)
            {
                return () => defaultValue;
            }
            return () =>
            {
                return collection.GetValue(bindings.Select(b => b.Mapper.GetValue(b.Source.Value)));
            };
        }

        private Action<double, double> CreateSetter(Dictionary<string, InputDevice> deviceLookup, ForceFeedbackMapper mapper)
        {
            if (mapper?.Device != null && deviceLookup.TryGetValue(mapper.Device, out var target) && target != null)
            {
                return (big, small) =>
                {
                    double motorValue = mapper.Big ? big : small;
                    if (!target.SetTargetFeedback(mapper.InputId, motorValue))
                    {
                        target.SetFeedback(small, big);
                    }
                };
            }
            return (big, small) => { };
        }
    }
}
