using System;
using XOutput.App.Devices.Input;

namespace XOutput.App.UI.View.InputView
{
    public class InputSourceLiveItem : ModelBase
    {
        public InputSource Source { get; }
        public int Offset => Source.Offset;
        public string DisplayName => Source.DisplayName;
        public string TypeLabel => Source.Type.ToString();
        public bool SupportsDeadzone => Source.IsAxis || Source.IsSlider;

        private double currentValue;
        public double CurrentValue
        {
            get => currentValue;
            set
            {
                double clamped = Math.Clamp(value, 0.0, 1.0);
                if (Math.Abs(currentValue - clamped) > 0.0005)
                {
                    currentValue = clamped;
                    OnPropertyChanged(nameof(CurrentValue));
                    OnPropertyChanged(nameof(FormattedValue));
                }
            }
        }

        public string FormattedValue => CurrentValue.ToString("0.00");

        public double Deadzone
        {
            get => Source.Deadzone;
            set
            {
                double clamped = Math.Clamp(value, 0.0, 0.45);
                if (Math.Abs(Source.Deadzone - clamped) > 0.0005)
                {
                    Source.Deadzone = clamped;
                    OnPropertyChanged(nameof(Deadzone));
                    OnPropertyChanged(nameof(FormattedDeadzone));
                }
            }
        }

        public string FormattedDeadzone => Deadzone.ToString("0.00");

        public InputSourceLiveItem(InputSource source)
        {
            Source = source;
            currentValue = Math.Clamp(source.GetValue(), 0.0, 1.0);
        }
    }
}
