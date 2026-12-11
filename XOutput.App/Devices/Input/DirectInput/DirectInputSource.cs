using SharpDX.DirectInput;
using System;
using XOutput.Common.Devices;

namespace XOutput.App.Devices.Input.DirectInput
{
    public class DirectInputSource : InputSource
    {
        private readonly Func<JoystickState, double> valueGetter;

        public DirectInputSource(IInputDevice inputDevice, string name, SourceTypes type, int offset, Func<JoystickState, double> valueGetter) : base(inputDevice, name, type, offset)
        {
            this.valueGetter = valueGetter;
        }

        public static DirectInputSource FromButton(IInputDevice device, DeviceObjectInstance instance, int index)
        {
            return new DirectInputSource(device, "Button " + instance.Usage, SourceTypes.Button, instance.Offset,
                state => index >= 0 && index < state.Buttons.Length && state.Buttons[index] ? 1 : 0);
        }

        public static DirectInputSource[] FromDPad(IInputDevice device, int index)
        {
            return new DirectInputSource[] {
                new DirectInputSource(device, "DPad" + (index + 1) + " Up", SourceTypes.Dpad, 100000 + index * 4, state => GetDirection(state, index).HasFlag(DPadDirection.Up) ? 1 : 0),
                new DirectInputSource(device, "DPad" + (index + 1) + " Down", SourceTypes.Dpad, 100001 + index * 4, state => GetDirection(state,index).HasFlag(DPadDirection.Down) ? 1 : 0),
                new DirectInputSource(device, "DPad" + (index + 1) + " Left", SourceTypes.Dpad, 100002 + index * 4, state => GetDirection(state, index).HasFlag(DPadDirection.Left) ? 1 : 0),
                new DirectInputSource(device, "DPad" + (index + 1) + " Right", SourceTypes.Dpad, 100003 + index * 4, state => GetDirection(state, index).HasFlag(DPadDirection.Right) ? 1 : 0),
            };
        }

        private static DPadDirection GetDirection(JoystickState state, int index)
        {
            if (index < 0 || index >= state.PointOfViewControllers.Length)
            {
                return DPadDirection.None;
            }
            int pov = state.PointOfViewControllers[index];
            if (pov < 0 || pov >= 36000)
            {
                return DPadDirection.None;
            }
            int sector = ((pov + 2250) / 4500) % 8;
            return sector switch
            {
                0 => DPadDirection.Up,
                1 => DPadDirection.Up | DPadDirection.Right,
                2 => DPadDirection.Right,
                3 => DPadDirection.Down | DPadDirection.Right,
                4 => DPadDirection.Down,
                5 => DPadDirection.Down | DPadDirection.Left,
                6 => DPadDirection.Left,
                7 => DPadDirection.Up | DPadDirection.Left,
                _ => DPadDirection.None,
            };
        }

        public static DirectInputSource FromAxis(IInputDevice device, DeviceObjectInstance instance)
        {
            SourceTypes type = SourceTypes.AxisX;
            Func<JoystickState, int> axisReader = null;

            if (instance.ObjectType == ObjectGuid.XAxis)
            {
                type = SourceTypes.AxisX;
                axisReader = state => state.X;
            }
            else if (instance.ObjectType == ObjectGuid.YAxis)
            {
                type = SourceTypes.AxisY;
                axisReader = state => ushort.MaxValue - state.Y;
            }
            else if (instance.ObjectType == ObjectGuid.ZAxis)
            {
                type = SourceTypes.AxisZ;
                axisReader = state => state.Z;
            }
            else if (instance.ObjectType == ObjectGuid.RxAxis)
            {
                type = SourceTypes.AxisX;
                axisReader = state => state.RotationX;
            }
            else if (instance.ObjectType == ObjectGuid.RyAxis)
            {
                type = SourceTypes.AxisY;
                axisReader = state => ushort.MaxValue - state.RotationY;
            }
            else if (instance.ObjectType == ObjectGuid.RzAxis)
            {
                type = SourceTypes.AxisZ;
                axisReader = state => ushort.MaxValue - state.RotationZ;
            }
            else
            {
                int axisCount = instance.Usage >= 48 ? instance.Usage - 48 : instance.ObjectId.InstanceNumber;
                axisReader = state => GetAxisValue(state, axisCount);
            }

            string name = instance.Name;
            return new DirectInputSource(device, name, type, instance.Offset, state => Math.Clamp(axisReader(state) / (double)ushort.MaxValue, 0.0, 1.0));
        }

        private static int GetAxisValue(JoystickState state, int instanceNumber)
        {
            if (instanceNumber < 0)
            {
                throw new ArgumentException(nameof(instanceNumber));
            }
            switch (instanceNumber)
            {
                case 0:
                    return state.X;
                case 1:
                    return ushort.MaxValue - state.Y;
                case 2:
                    return state.Z;
                case 3:
                    return state.RotationX;
                case 4:
                    return ushort.MaxValue - state.RotationY;
                case 5:
                    return ushort.MaxValue - state.RotationZ;
                case 6:
                    return state.AccelerationX;
                case 7:
                    return ushort.MaxValue - state.AccelerationY;
                case 8:
                    return state.AccelerationZ;
                case 9:
                    return state.AngularAccelerationX;
                case 10:
                    return ushort.MaxValue - state.AngularAccelerationY;
                case 11:
                    return state.AngularAccelerationZ;
                case 12:
                    return state.ForceX;
                case 13:
                    return ushort.MaxValue - state.ForceY;
                case 14:
                    return state.ForceZ;
                case 15:
                    return state.TorqueX;
                case 16:
                    return ushort.MaxValue - state.TorqueY;
                case 17:
                    return state.TorqueZ;
                case 18:
                    return state.VelocityX;
                case 19:
                    return ushort.MaxValue - state.VelocityY;
                case 20:
                    return state.VelocityZ;
                case 21:
                    return state.AngularVelocityX;
                case 22:
                    return ushort.MaxValue - state.AngularVelocityY;
                case 23:
                    return state.AngularVelocityZ;
                default:
                    return 0;
            }
        }

        public static DirectInputSource FromSlider(IInputDevice device, DeviceObjectInstance instance, int index)
        {
            string name = instance.Name;
            return new DirectInputSource(device, name, SourceTypes.Slider, instance.Offset, state => GetSliderValue(state, index + 1) / (double)ushort.MaxValue);
        }

        private static int GetSliderValue(JoystickState state, int slider)
        {
            if (slider < 1)
            {
                throw new ArgumentException(nameof(slider));
            }
            return state.Sliders[slider - 1];
        }


        internal bool Refresh(JoystickState state)
        {
            double newValue = valueGetter(state);
            return RefreshValue(newValue);
        }
    }
}
