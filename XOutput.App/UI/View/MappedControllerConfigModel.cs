using System.Collections.ObjectModel;
using XOutput.DependencyInjection;

namespace XOutput.App.UI.View
{
    public class MappedControllerConfigModel : ModelBase
    {
        private string controllerId = "";
        public string ControllerId
        {
            get => controllerId;
            set { if (controllerId != value) { controllerId = value; OnPropertyChanged(nameof(ControllerId)); } }
        }

        private string controllerName = "";
        public string ControllerName
        {
            get => controllerName;
            set { if (controllerName != value) { controllerName = value; OnPropertyChanged(nameof(ControllerName)); } }
        }

        private string deviceTypeLabel = "";
        public string DeviceTypeLabel
        {
            get => deviceTypeLabel;
            set { if (deviceTypeLabel != value) { deviceTypeLabel = value; OnPropertyChanged(nameof(DeviceTypeLabel)); } }
        }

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
                    OnPropertyChanged(nameof(ToggleButtonLabel));
                }
            }
        }

        public string StatusLabel => Active ? "Active (Running)" : "Stopped";
        public string ToggleButtonLabel => Active ? "Stop Emulation" : "Start Emulation";

        private string selectedAutoMapDeviceId = "";
        public string SelectedAutoMapDeviceId
        {
            get => selectedAutoMapDeviceId;
            set { if (selectedAutoMapDeviceId != value) { selectedAutoMapDeviceId = value; OnPropertyChanged(nameof(SelectedAutoMapDeviceId)); } }
        }

        private string statusMessage = "";
        public string StatusMessage
        {
            get => statusMessage;
            set { if (statusMessage != value) { statusMessage = value; OnPropertyChanged(nameof(StatusMessage)); } }
        }

        private double lx = 0.5, ly = 0.5, rx = 0.5, ry = 0.5, l2 = 0, r2 = 0;
        public double LX { get => lx; set { if (System.Math.Abs(lx - value) > 0.001) { lx = value; OnPropertyChanged(nameof(LX)); OnPropertyChanged(nameof(LXText)); } } }
        public double LY { get => ly; set { if (System.Math.Abs(ly - value) > 0.001) { ly = value; OnPropertyChanged(nameof(LY)); OnPropertyChanged(nameof(LYText)); } } }
        public double RX { get => rx; set { if (System.Math.Abs(rx - value) > 0.001) { rx = value; OnPropertyChanged(nameof(RX)); OnPropertyChanged(nameof(RXText)); } } }
        public double RY { get => ry; set { if (System.Math.Abs(ry - value) > 0.001) { ry = value; OnPropertyChanged(nameof(RY)); OnPropertyChanged(nameof(RYText)); } } }
        public double L2 { get => l2; set { if (System.Math.Abs(l2 - value) > 0.001) { l2 = value; OnPropertyChanged(nameof(L2)); OnPropertyChanged(nameof(L2Text)); } } }
        public double R2 { get => r2; set { if (System.Math.Abs(r2 - value) > 0.001) { r2 = value; OnPropertyChanged(nameof(R2)); OnPropertyChanged(nameof(R2Text)); } } }

        public string LXText => LX.ToString("0.00");
        public string LYText => LY.ToString("0.00");
        public string RXText => RX.ToString("0.00");
        public string RYText => RY.ToString("0.00");
        public string L2Text => $"{(int)System.Math.Round(L2 * 100)}%";
        public string R2Text => $"{(int)System.Math.Round(R2 * 100)}%";

        public ObservableCollection<DeviceOptionItem> AvailableDevices { get; } = new ObservableCollection<DeviceOptionItem>();
        public ObservableCollection<DeviceOptionItem> AutoMapDevices { get; } = new ObservableCollection<DeviceOptionItem>();
        public ObservableCollection<MappingSlotRowItem> Slots { get; } = new ObservableCollection<MappingSlotRowItem>();

        [ResolverMethod]
        public MappedControllerConfigModel()
        {
        }
    }
}
