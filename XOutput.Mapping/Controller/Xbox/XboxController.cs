using XOutput.Common;
using XOutput.Emulation;
using XOutput.Emulation.Xbox;
using XOutput.Mapping.Input;

namespace XOutput.Mapping.Controller.Xbox
{
    public class XboxController : ControllerBase<XboxInputTypes>
    {
        public override DeviceTypes DeviceType => DeviceTypes.MicrosoftXbox360;
        public override IDevice Device => device;
        private readonly object deviceLock = new object();
        private XboxDevice device;

        public XboxController(string id, string name) : base(id, name)
        {
        }

        public void Start(IXboxEmulator emulator)
        {
            lock (deviceLock)
            {
                if (device != null)
                {
                    return;
                }
                device = emulator.CreateXboxDevice();
                device.FeedbackEvent += DeviceFeedbackReceived;
            }
        }

        public override void Stop()
        {
            XboxDevice toClose;
            lock (deviceLock)
            {
                toClose = device;
                device = null;
            }
            if (toClose != null)
            {
                toClose.FeedbackEvent -= DeviceFeedbackReceived;
                toClose.Close();
            }
        }

        private void DeviceFeedbackReceived(object sender, XboxFeedbackEventArgs args)
        {
            SetForceFeedback(args.Large, args.Small);
        }

        protected override double GetDefaultValue(XboxInputTypes input)
        {
            return input.GetDefaultValue();
        }

        protected override void InputChanged(InputDeviceInputChangedEventArgs args)
        {
            var activeDevice = device;
            if (activeDevice == null)
            {
                return;
            }
            activeDevice.SendInput(new XboxInput
            {
                A = GetBoolValue(XboxInputTypes.A),
                B = GetBoolValue(XboxInputTypes.B),
                X = GetBoolValue(XboxInputTypes.X),
                Y = GetBoolValue(XboxInputTypes.Y),
                L1 = GetBoolValue(XboxInputTypes.L1),
                L3 = GetBoolValue(XboxInputTypes.L3),
                R1 = GetBoolValue(XboxInputTypes.R1),
                R3 = GetBoolValue(XboxInputTypes.R3),
                Start = GetBoolValue(XboxInputTypes.Start),
                Back = GetBoolValue(XboxInputTypes.Back),
                Home = GetBoolValue(XboxInputTypes.Home),
                Up = GetBoolValue(XboxInputTypes.Up),
                Down = GetBoolValue(XboxInputTypes.Down),
                Left = GetBoolValue(XboxInputTypes.Left),
                Right = GetBoolValue(XboxInputTypes.Right),
                LX = GetValue(XboxInputTypes.LX),
                LY = GetValue(XboxInputTypes.LY),
                RX = GetValue(XboxInputTypes.RX),
                RY = GetValue(XboxInputTypes.RY),
                L2 = GetValue(XboxInputTypes.L2),
                R2 = GetValue(XboxInputTypes.R2),
            });
        }
    }
}

