using System.Collections.ObjectModel;
using XOutput.DependencyInjection;

namespace XOutput.App.UI.View
{
    public class XInputPanelModel : ModelBase
    {
        private string driverStatus = "Checking driver...";
        public string DriverStatus
        {
            get => driverStatus;
            set
            {
                if (driverStatus != value)
                {
                    driverStatus = value;
                    OnPropertyChanged(nameof(DriverStatus));
                }
            }
        }

        private bool driverReady;
        public bool DriverReady
        {
            get => driverReady;
            set
            {
                if (driverReady != value)
                {
                    driverReady = value;
                    OnPropertyChanged(nameof(DriverReady));
                }
            }
        }

        private string hardwareSummary = "Scanning physical controllers...";
        public string HardwareSummary
        {
            get => hardwareSummary;
            set
            {
                if (hardwareSummary != value)
                {
                    hardwareSummary = value;
                    OnPropertyChanged(nameof(HardwareSummary));
                }
            }
        }

        private string newControllerName = "Controller 1";
        public string NewControllerName
        {
            get => newControllerName;
            set
            {
                if (newControllerName != value)
                {
                    newControllerName = value;
                    OnPropertyChanged(nameof(NewControllerName));
                }
            }
        }

        private string selectedDeviceType = "Xbox 360 (XInput)";
        public string SelectedDeviceType
        {
            get => selectedDeviceType;
            set
            {
                if (selectedDeviceType != value)
                {
                    selectedDeviceType = value;
                    OnPropertyChanged(nameof(SelectedDeviceType));
                }
            }
        }

        private string selectedHardwareId = "";
        public string SelectedHardwareId
        {
            get => selectedHardwareId;
            set
            {
                if (selectedHardwareId != value)
                {
                    selectedHardwareId = value;
                    OnPropertyChanged(nameof(SelectedHardwareId));
                }
            }
        }

        private string statusMessage = "";
        public string StatusMessage
        {
            get => statusMessage;
            set
            {
                if (statusMessage != value)
                {
                    statusMessage = value;
                    OnPropertyChanged(nameof(StatusMessage));
                }
            }
        }

        public ObservableCollection<string> DeviceTypes { get; } = new ObservableCollection<string>
        {
            "Xbox 360 (XInput)",
            "DualShock 4",
        };

        public ObservableCollection<DeviceOptionItem> HardwareDevices { get; } = new ObservableCollection<DeviceOptionItem>();
        public ObservableCollection<ControllerCardItem> Controllers { get; } = new ObservableCollection<ControllerCardItem>();

        [ResolverMethod]
        public XInputPanelModel()
        {
        }
    }
}
