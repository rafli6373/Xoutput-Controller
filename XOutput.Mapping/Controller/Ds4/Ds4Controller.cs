using XOutput.Common;
using XOutput.Emulation;
using XOutput.Emulation.Ds4;
using XOutput.Mapping.Input;

namespace XOutput.Mapping.Controller.Ds4
{
    public class Ds4Controller : ControllerBase<Ds4InputTypes>
    {
        public override DeviceTypes DeviceType => DeviceTypes.SonyDualShock4;
        public override IDevice Device => device;
        private readonly object deviceLock = new object();
        private Ds4Device device;

        public Ds4Controller(string id, string name) : base(id, name)
        {
        }

        public void Start(IDs4Emulator emulator)
        {
            lock (deviceLock)
            {
                if (device != null)
                {
                    return;
                }
                device = emulator.CreateDs4Device();
                device.FeedbackEvent += DeviceFeedbackReceived;
            }
        }

        public override void Stop()
        {
            Ds4Device toClose;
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

        private void DeviceFeedbackReceived(object sender, Ds4FeedbackEventArgs args)
        {
            SetForceFeedback(args.Large, args.Small);
        }

        protected override double GetDefaultValue(Ds4InputTypes input)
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
            activeDevice.SendInput(new Ds4Input
            {
                Circle = GetBoolValue(Ds4InputTypes.Circle),
                Cross = GetBoolValue(Ds4InputTypes.Cross),
                Triangle = GetBoolValue(Ds4InputTypes.Triangle),
                Square = GetBoolValue(Ds4InputTypes.Square),
                L1 = GetBoolValue(Ds4InputTypes.L1),
                L3 = GetBoolValue(Ds4InputTypes.L3),
                R1 = GetBoolValue(Ds4InputTypes.R1),
                R3 = GetBoolValue(Ds4InputTypes.R3),
                Options = GetBoolValue(Ds4InputTypes.Options),
                Share = GetBoolValue(Ds4InputTypes.Share),
                Ps = GetBoolValue(Ds4InputTypes.Ps),
                Up = GetBoolValue(Ds4InputTypes.Up),
                Down = GetBoolValue(Ds4InputTypes.Down),
                Left = GetBoolValue(Ds4InputTypes.Left),
                Right = GetBoolValue(Ds4InputTypes.Right),
                LX = GetValue(Ds4InputTypes.LX),
                LY = GetValue(Ds4InputTypes.LY),
                RX = GetValue(Ds4InputTypes.RX),
                RY = GetValue(Ds4InputTypes.RY),
                L2 = GetValue(Ds4InputTypes.L2),
                R2 = GetValue(Ds4InputTypes.R2),
            });
        }
    }
}
