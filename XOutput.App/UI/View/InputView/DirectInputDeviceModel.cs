using System.Collections.ObjectModel;
using XOutput.DependencyInjection;

namespace XOutput.App.UI.View.InputView
{
    public class DirectInputDeviceModel : DisposableModelBase
    {
        private string displayName = "";
        public string DisplayName
        {
            get => displayName;
            set
            {
                if (displayName != value)
                {
                    displayName = value;
                    OnPropertyChanged(nameof(DisplayName));
                }
            }
        }

        private string hardwareId = "";
        public string HardwareId
        {
            get => hardwareId;
            set
            {
                if (hardwareId != value)
                {
                    hardwareId = value;
                    OnPropertyChanged(nameof(HardwareId));
                }
            }
        }

        private string uniqueId = "";
        public string UniqueId
        {
            get => uniqueId;
            set
            {
                if (uniqueId != value)
                {
                    uniqueId = value;
                    OnPropertyChanged(nameof(UniqueId));
                }
            }
        }

        private bool running;
        public bool Running
        {
            get => running;
            set
            {
                if (running != value)
                {
                    running = value;
                    OnPropertyChanged(nameof(Running));
                    OnPropertyChanged(nameof(ToggleButtonLabel));
                    OnPropertyChanged(nameof(StatusLabel));
                }
            }
        }

        public string ToggleButtonLabel => Running ? "Stop Polling" : "Start Polling";
        public string StatusLabel => Running ? "Polling Active" : "Idle";

        private readonly ObservableCollection<InputSourceLiveItem> sources = new ObservableCollection<InputSourceLiveItem>();
        public ObservableCollection<InputSourceLiveItem> Sources => sources;

        [ResolverMethod]
        public DirectInputDeviceModel()
        {
        }
    }
}
