using System.Collections.ObjectModel;
using XOutput.App.Devices.Input;
using XOutput.DependencyInjection;

namespace XOutput.App.UI.View
{
    public class DirectInputPanelModel : ModelBase
    {
        private bool enabled = true;
        public bool Enabled
        {
            get => enabled;
            set
            {
                if (enabled != value)
                {
                    enabled = value;
                    OnPropertyChanged(nameof(Enabled));
                }
            }
        }

        private string statusText = "";
        public string StatusText
        {
            get => statusText;
            set
            {
                if (statusText != value)
                {
                    statusText = value;
                    OnPropertyChanged(nameof(StatusText));
                }
            }
        }

        private readonly ObservableCollection<IInputDevice> devices = new ObservableCollection<IInputDevice>();
        public ObservableCollection<IInputDevice> Devices => devices;

        [ResolverMethod]
        public DirectInputPanelModel()
        {
        }
    }
}
