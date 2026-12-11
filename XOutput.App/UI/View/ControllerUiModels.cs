using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using XOutput.Common.Input;
using XOutput.Mapping.Input;

namespace XOutput.App.UI.View
{
    public class DeviceOptionItem
    {
        public string Id { get; set; }
        public string Label { get; set; }
        public override string ToString() => Label;

        public static List<DeviceOptionItem> BuildNumberedDeviceOptions(IEnumerable<InputDevice> devices)
        {
            var ordered = devices
                .OrderBy(d => d.DeviceApi == InputDeviceApi.DirectInput ? 0 : d.DeviceApi == InputDeviceApi.RawInput ? 1 : 2)
                .ThenBy(d => (d.Name ?? "").Trim())
                .ThenBy(d => d.Id)
                .ToList();

            var counts = ordered
                .GroupBy(d => ((d.Name ?? "").Trim(), d.DeviceApi))
                .ToDictionary(g => g.Key, g => g.Count());

            var seen = new Dictionary<(string, InputDeviceApi), int>();
            var result = new List<DeviceOptionItem>();
            foreach (var d in ordered)
            {
                string cleanName = string.IsNullOrWhiteSpace(d.Name) ? d.Id : d.Name.Trim();
                var key = (cleanName, d.DeviceApi);
                int total = counts[key];
                seen.TryGetValue(key, out int idx);
                idx++;
                seen[key] = idx;
                string suffix = total > 1 ? $" #{idx}" : "";
                result.Add(new DeviceOptionItem
                {
                    Id = d.Id,
                    Label = $"{cleanName}{suffix} ({d.DeviceApi})",
                });
            }
            return result;
        }
    }

    public class SourceOptionItem
    {
        public int? SourceId { get; set; }
        public string Label { get; set; }
        public override string ToString() => Label;
    }

    public class ControllerCardItem : ModelBase
    {
        public string Id { get; }
        public string Name { get; }
        public string DeviceTypeLabel { get; }

        private bool active;
        public bool Active
        {
            get => active;
            set
            {
                if (active != value)
                {
                    active = value;
                    OnPropertyChanged(nameof(Active));
                    OnPropertyChanged(nameof(StatusLabel));
                    OnPropertyChanged(nameof(ToggleLabel));
                }
            }
        }

        public string StatusLabel => Active ? "Active (Running)" : "Stopped";
        public string ToggleLabel => Active ? "Stop" : "Start";

        public ControllerCardItem(string id, string name, string deviceTypeLabel, bool active)
        {
            Id = id;
            Name = name;
            DeviceTypeLabel = deviceTypeLabel;
            this.active = active;
        }
    }

    public class MappingSlotRowItem : ModelBase
    {
        public string SlotKey { get; }
        public string DisplayLabel { get; }
        public bool IsAxis { get; }

        private readonly Func<string, IReadOnlyList<SourceOptionItem>> sourceLookup;
        private readonly Action onBindingChanged;
        private bool suppressNotify;

        private string selectedDeviceId = "";
        public string SelectedDeviceId
        {
            get => selectedDeviceId;
            set
            {
                string next = value ?? "";
                if (selectedDeviceId != next)
                {
                    selectedDeviceId = next;
                    OnPropertyChanged(nameof(SelectedDeviceId));
                    RefreshAvailableSources(selectFirstIfEmpty: true);
                    if (!suppressNotify)
                    {
                        onBindingChanged?.Invoke();
                    }
                }
            }
        }

        public ObservableCollection<SourceOptionItem> AvailableSources { get; } = new ObservableCollection<SourceOptionItem>();

        private int? selectedSourceId;
        public int? SelectedSourceId
        {
            get => selectedSourceId;
            set
            {
                if (selectedSourceId != value)
                {
                    selectedSourceId = value;
                    OnPropertyChanged(nameof(SelectedSourceId));
                    if (!suppressNotify)
                    {
                        onBindingChanged?.Invoke();
                    }
                }
            }
        }

        private bool inverted;
        public bool Inverted
        {
            get => inverted;
            set
            {
                if (inverted != value)
                {
                    inverted = value;
                    OnPropertyChanged(nameof(Inverted));
                    if (!suppressNotify)
                    {
                        onBindingChanged?.Invoke();
                    }
                }
            }
        }

        private bool isDetecting;
        public bool IsDetecting
        {
            get => isDetecting;
            set
            {
                if (isDetecting != value)
                {
                    isDetecting = value;
                    OnPropertyChanged(nameof(IsDetecting));
                    OnPropertyChanged(nameof(DetectLabel));
                }
            }
        }

        public string DetectLabel => IsDetecting ? "Press..." : "Detect";

        private double liveValue;
        public double LiveValue
        {
            get => liveValue;
            set
            {
                double clamped = Math.Clamp(value, 0.0, 1.0);
                if (Math.Abs(liveValue - clamped) > 0.001)
                {
                    liveValue = clamped;
                    OnPropertyChanged(nameof(LiveValue));
                    OnPropertyChanged(nameof(FormattedLiveValue));
                }
            }
        }

        public string FormattedLiveValue => LiveValue.ToString("0.00");

        public MappingSlotRowItem(
            string slotKey,
            string displayLabel,
            bool isAxis,
            Func<string, IReadOnlyList<SourceOptionItem>> sourceLookup,
            Action onBindingChanged)
        {
            SlotKey = slotKey;
            DisplayLabel = displayLabel;
            IsAxis = isAxis;
            this.sourceLookup = sourceLookup;
            this.onBindingChanged = onBindingChanged;
            liveValue = isAxis ? 0.5 : 0.0;
        }

        public void SetBinding(string deviceId, int? sourceId, bool isInverted, bool notify)
        {
            suppressNotify = true;
            try
            {
                selectedDeviceId = deviceId ?? "";
                inverted = isInverted;
                OnPropertyChanged(nameof(SelectedDeviceId));
                OnPropertyChanged(nameof(Inverted));
                RefreshAvailableSources(selectFirstIfEmpty: false);
                if (sourceId.HasValue && !AvailableSources.Any(s => s.SourceId == sourceId.Value))
                {
                    AvailableSources.Add(new SourceOptionItem
                    {
                        SourceId = sourceId.Value,
                        Label = $"Source #{sourceId.Value}",
                    });
                }
                selectedSourceId = sourceId;
                OnPropertyChanged(nameof(SelectedSourceId));
            }
            finally
            {
                suppressNotify = false;
            }
            if (notify)
            {
                onBindingChanged?.Invoke();
            }
        }

        public void RefreshAvailableSources(bool selectFirstIfEmpty)
        {
            bool prevSuppress = suppressNotify;
            suppressNotify = true;
            try
            {
                AvailableSources.Clear();
                if (string.IsNullOrEmpty(selectedDeviceId))
                {
                    AvailableSources.Add(new SourceOptionItem { SourceId = null, Label = "None" });
                    selectedSourceId = null;
                    OnPropertyChanged(nameof(SelectedSourceId));
                    return;
                }

                var list = sourceLookup(selectedDeviceId);
                foreach (var item in list)
                {
                    AvailableSources.Add(item);
                }

                if (AvailableSources.Count == 0)
                {
                    AvailableSources.Add(new SourceOptionItem { SourceId = null, Label = "No sources" });
                    selectedSourceId = null;
                }
                else if (selectFirstIfEmpty || !AvailableSources.Any(s => s.SourceId == selectedSourceId))
                {
                    selectedSourceId = AvailableSources[0].SourceId;
                }
                OnPropertyChanged(nameof(SelectedSourceId));
            }
            finally
            {
                suppressNotify = prevSuppress;
            }
        }
    }
}
