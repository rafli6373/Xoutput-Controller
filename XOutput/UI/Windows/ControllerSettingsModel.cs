using System.Collections.ObjectModel;
using System.Windows.Controls;
using XOutput.UI.Component;

namespace XOutput.UI.Windows
{
    public class ControllerSettingsModel : ModelBase
    {
        private readonly ObservableCollection<MappingView> mapperAxisViews = new ObservableCollection<MappingView>();
        public ObservableCollection<MappingView> MapperAxisViews => mapperAxisViews;
        private readonly ObservableCollection<MappingView> mapperDPadViews = new ObservableCollection<MappingView>();
        public ObservableCollection<MappingView> MapperDPadViews => mapperDPadViews;
        private readonly ObservableCollection<MappingView> mapperButtonViews = new ObservableCollection<MappingView>();
        public ObservableCollection<MappingView> MapperButtonViews => mapperButtonViews;

        private readonly ObservableCollection<IUpdatableView> xInputAxisViews = new ObservableCollection<IUpdatableView>();
        public ObservableCollection<IUpdatableView> XInputAxisViews => xInputAxisViews;
        private readonly ObservableCollection<IUpdatableView> xInputDPadViews = new ObservableCollection<IUpdatableView>();
        public ObservableCollection<IUpdatableView> XInputDPadViews => xInputDPadViews;
        private readonly ObservableCollection<IUpdatableView> xInputButtonViews = new ObservableCollection<IUpdatableView>();
        public ObservableCollection<IUpdatableView> XInputButtonViews => xInputButtonViews;

        private readonly ObservableCollection<ComboBoxItem> forceFeedbacks = new ObservableCollection<ComboBoxItem>();
        public ObservableCollection<ComboBoxItem> ForceFeedbacks => forceFeedbacks;

        private readonly ObservableCollection<ComboBoxItem> forceFeedbackModes = new ObservableCollection<ComboBoxItem>();
        public ObservableCollection<ComboBoxItem> ForceFeedbackModes => forceFeedbackModes;

        private readonly ObservableCollection<ComboBoxItem> forceFeedbackStrengths = new ObservableCollection<ComboBoxItem>();
        public ObservableCollection<ComboBoxItem> ForceFeedbackStrengths => forceFeedbackStrengths;

        private ComboBoxItem forceFeedback;
        public ComboBoxItem ForceFeedback
        {
            get => forceFeedback;
            set
            {
                if (forceFeedback != value)
                {
                    forceFeedback = value;
                    OnPropertyChanged(nameof(ForceFeedback));
                    OnPropertyChanged(nameof(HasForceFeedbackDevice));
                }
            }
        }

        public bool HasForceFeedbackDevice => forceFeedback?.Tag != null;

        private ComboBoxItem forceFeedbackMode;
        public ComboBoxItem ForceFeedbackMode
        {
            get => forceFeedbackMode;
            set
            {
                if (forceFeedbackMode != value)
                {
                    forceFeedbackMode = value;
                    OnPropertyChanged(nameof(ForceFeedbackMode));
                }
            }
        }

        private ComboBoxItem forceFeedbackStrength;
        public ComboBoxItem ForceFeedbackStrength
        {
            get => forceFeedbackStrength;
            set
            {
                if (forceFeedbackStrength != value)
                {
                    forceFeedbackStrength = value;
                    OnPropertyChanged(nameof(ForceFeedbackStrength));
                }
            }
        }

        private bool swapMotors;
        public bool SwapMotors
        {
            get => swapMotors;
            set
            {
                if (swapMotors != value)
                {
                    swapMotors = value;
                    OnPropertyChanged(nameof(SwapMotors));
                }
            }
        }

        private string title;
        public string Title
        {
            get => title;
            set
            {
                if (title != value)
                {
                    title = value;
                    OnPropertyChanged(nameof(Title));
                }
            }
        }

        private bool startWhenConnected;
        public bool StartWhenConnected
        {
            get => startWhenConnected;
            set
            {
                if (startWhenConnected != value)
                {
                    startWhenConnected = value;
                    OnPropertyChanged(nameof(StartWhenConnected));
                }
            }
        }
    }
}
