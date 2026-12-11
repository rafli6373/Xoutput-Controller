using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using XOutput.Mapping.Input;

namespace XOutput.App.UI.View
{
    public class DeviceOptionItem
    {
        public string Id { get; set; }
        public string Label { get; set; }
        public override string ToString() => Label;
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
                }
            }
        }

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
            Func<string, IReadOnlyList<SourceOptionItem>> sourceLookup)
        {
            SlotKey = slotKey;
            DisplayLabel = displayLabel;
            IsAxis = isAxis;
            this.sourceLookup = sourceLookup;
            liveValue = isAxis ? 0.5 : 0.0;
        }

        public void SetInitialBinding(string deviceId, int? sourceId, bool isInverted)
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

        public void RefreshAvailableSources(bool selectFirstIfEmpty)
        {
            AvailableSources.Clear();
            if (string.IsNullOrEmpty(selectedDeviceId))
            {
                AvailableSources.Add(new SourceOptionItem { SourceId = null, Label = "None" });
                SelectedSourceId = null;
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
                SelectedSourceId = null;
            }
            else if (selectFirstIfEmpty || !AvailableSources.Any(s => s.SourceId == selectedSourceId))
            {
                SelectedSourceId = AvailableSources[0].SourceId;
            }
        }
    }
}
