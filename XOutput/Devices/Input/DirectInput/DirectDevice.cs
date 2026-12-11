using SharpDX;
using SharpDX.DirectInput;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Interop;
using XOutput.Logging;
using XOutput.Tools;

namespace XOutput.Devices.Input.DirectInput
{
    /// <summary>
    /// Device that contains data for a DirectInput device
    /// </summary>
    public sealed class DirectDevice : IInputDevice
    {
        #region Constants
        public const int ReadDelayMs = 1;
        private static readonly Regex hidRegex = new Regex("(hid)#([^#]+)#([^#]+)");
        #endregion

        #region Events
        public event DeviceInputChangedHandler InputChanged;
        public event DeviceDisconnectedHandler Disconnected;
        #endregion

        #region Properties
        public Guid Id => deviceInstance.InstanceGuid;
        public string UniqueId => deviceInstance.InstanceGuid.ToString();
        public string DisplayName => deviceInstance.ProductName?.Trim() ?? deviceInstance.InstanceGuid.ToString();

        public bool Connected
        {
            get => connected;
            set
            {
                if (value != connected)
                {
                    connected = value;
                    if (!connected)
                    {
                        Disconnected?.Invoke(this, new DeviceDisconnectedEventArgs());
                    }
                }
            }
        }

        public IEnumerable<DPadDirection> DPads => state.DPads;
        public IEnumerable<InputSource> Sources => sources;
        public int ForceFeedbackCount => actuators.Count;
        public InputConfig InputConfiguration => inputConfig;

        public string HardwareID
        {
            get
            {
                if (deviceInstance.IsHumanInterfaceDevice)
                {
                    return IdHelper.GetHardwareId(joystick.Properties.InterfacePath);
                }
                return null;
            }
        }
        #endregion

        private static readonly ILogger logger = LoggerFactory.GetLogger(typeof(DirectDevice));
        private readonly DeviceInstance deviceInstance;
        private readonly Joystick joystick;
        private readonly DirectInputSource[] sources;
        private readonly DeviceState state;
        private readonly List<DirectDeviceForceFeedback> actuators = new List<DirectDeviceForceFeedback>();
        private readonly InputConfig inputConfig;
        private readonly object joystickLock = new object();
        private readonly bool isSwappedZRz;
        private bool connected = false;
        private readonly Thread inputRefresher;
        private bool disposed = false;
        private readonly DeviceInputChangedEventArgs deviceInputChangedEventArgs;

        public DirectDevice(DeviceInstance deviceInstance, Joystick joystick)
        {
            this.deviceInstance = deviceInstance;
            this.joystick = joystick;
            string detectedHardwareId = null;
            try
            {
                detectedHardwareId = HardwareID;
            }
            catch (SharpDXException)
            {
            }
            isSwappedZRz = IsSwappedZRzDevice(deviceInstance.ProductGuid, detectedHardwareId);
            if (isSwappedZRz)
            {
                logger.Info($"Detected Twin USB / VID_0810 Z/Rz right-stick layout for {DisplayName}");
            }

            var buttonObjectInstances = joystick.GetObjects(DeviceObjectTypeFlags.Button)
                .Where(b => b.Usage > 0)
                .OrderBy(b => b.ObjectId.InstanceNumber)
                .Take(128)
                .ToArray();
            var buttons = buttonObjectInstances.Select((b, i) => new DirectInputSource(
                this,
                "Button " + b.Usage,
                InputSourceTypes.Button,
                b.Offset,
                s => i < s.Buttons.Length && s.Buttons[i] ? 1.0 : 0.0)).ToArray();

            var axes = GetAxes().OrderBy(a => a.Usage).Take(24).Select(GetAxisSource).ToArray();
            var sliders = GetSliders().OrderBy(a => a.Usage).Select(GetSliderSource).ToArray();

            IEnumerable<DirectInputSource> dpads = Array.Empty<DirectInputSource>();
            if (joystick.Capabilities.PovCount > 0)
            {
                dpads = Enumerable.Range(0, joystick.Capabilities.PovCount)
                    .SelectMany(i => new DirectInputSource[]
                    {
                        new DirectInputSource(this, "DPad" + (i + 1) + " Up", InputSourceTypes.Dpad, 1000 + i * 4, s => GetDPadDirection(s, i).HasFlag(DPadDirection.Up) ? 1.0 : 0.0),
                        new DirectInputSource(this, "DPad" + (i + 1) + " Down", InputSourceTypes.Dpad, 1001 + i * 4, s => GetDPadDirection(s, i).HasFlag(DPadDirection.Down) ? 1.0 : 0.0),
                        new DirectInputSource(this, "DPad" + (i + 1) + " Left", InputSourceTypes.Dpad, 1002 + i * 4, s => GetDPadDirection(s, i).HasFlag(DPadDirection.Left) ? 1.0 : 0.0),
                        new DirectInputSource(this, "DPad" + (i + 1) + " Right", InputSourceTypes.Dpad, 1003 + i * 4, s => GetDPadDirection(s, i).HasFlag(DPadDirection.Right) ? 1.0 : 0.0),
                    });
            }
            sources = buttons.Concat(axes).Concat(sliders).Concat(dpads).ToArray();

            joystick.Properties.AxisMode = DeviceAxisMode.Absolute;
            IntPtr hwnd = ResolveWindowHandle();
            bool exclusiveSet = false;
            if (hwnd != IntPtr.Zero)
            {
                try
                {
                    joystick.SetCooperativeLevel(hwnd, CooperativeLevel.Background | CooperativeLevel.Exclusive);
                    exclusiveSet = true;
                }
                catch (Exception ex)
                {
                    logger.Warning($"Failed to set cooperative level to exclusive for {ToString()}: {ex.Message}");
                }
                if (!exclusiveSet)
                {
                    try
                    {
                        joystick.SetCooperativeLevel(hwnd, CooperativeLevel.Background | CooperativeLevel.NonExclusive);
                    }
                    catch (Exception fallbackEx)
                    {
                        logger.Warning($"Failed to set non-exclusive cooperative level for {ToString()}: {fallbackEx.Message}");
                    }
                }
            }

            try
            {
                joystick.Properties.AutoCenter = false;
            }
            catch (SharpDXException)
            {
                // Some drivers do not support AutoCenter property
            }

            try
            {
                joystick.Acquire();
            }
            catch (SharpDXException ex)
            {
                logger.Warning($"Initial Acquire failed for {ToString()}: {ex.Message}");
            }

            if (deviceInstance.ForceFeedbackDriverGuid != Guid.Empty)
            {
                try
                {
                    try
                    {
                        joystick.Properties.ForceFeedbackGain = 10000;
                    }
                    catch (SharpDXException)
                    {
                        // Some drivers do not allow setting ForceFeedbackGain
                    }

                    var effects = joystick.GetEffects();
                    if (effects != null && effects.Count > 0)
                    {
                        var actuatorAxes = joystick.GetObjects()
                            .Where(doi => doi.ObjectId.Flags.HasFlag(DeviceObjectTypeFlags.ForceFeedbackActuator))
                            .OrderBy(doi => doi.ObjectId.InstanceNumber)
                            .Take(2)
                            .ToArray();
                        if (actuatorAxes.Length == 0)
                        {
                            // Fallback for generic USB vibration drivers that do not flag ForceFeedbackActuator on axes
                            actuatorAxes = joystick.GetObjects(DeviceObjectTypeFlags.Axis)
                                .OrderBy(doi => doi.ObjectId.InstanceNumber)
                                .Take(2)
                                .ToArray();
                        }
                        if (actuatorAxes.Length >= 2)
                        {
                            actuators.Add(new DirectDeviceForceFeedback(joystick, joystickLock, effects, actuatorAxes[0], actuatorAxes[1]));
                        }
                        else if (actuatorAxes.Length == 1)
                        {
                            actuators.Add(new DirectDeviceForceFeedback(joystick, joystickLock, effects, actuatorAxes[0]));
                        }
                        logger.Info($"Force feedback initialized for {DisplayName} ({actuators.Count} actuator group(s), {effects.Count} effect(s), exclusive={exclusiveSet})");
                    }
                }
                catch (Exception ffbEx)
                {
                    logger.Warning($"Failed to initialize force feedback for {DisplayName}: {ffbEx.Message}");
                }
            }

            try
            {
                logger.Info(joystick.Properties.InstanceName + " " + ToString());
                foreach (var obj in joystick.GetObjects())
                {
                    logger.Info("  " + obj.Name + " " + obj.ObjectId + " offset: " + obj.Offset + " objecttype: " + obj.ObjectType.ToString() + " usage: " + obj.Usage);
                }
            }
            catch
            {
            }

            state = new DeviceState(sources, joystick.Capabilities.PovCount);
            deviceInputChangedEventArgs = new DeviceInputChangedEventArgs(this);
            inputConfig = new InputConfig(ForceFeedbackCount);
            inputRefresher = new Thread(InputRefresher)
            {
                Name = ToString() + " input reader",
                IsBackground = true
            };
            inputRefresher.SetApartmentState(ApartmentState.STA);
            connected = true;
            inputRefresher.Start();
        }

        private static IntPtr ResolveWindowHandle()
        {
            if (App.MainWindowHandle != IntPtr.Zero)
            {
                return App.MainWindowHandle;
            }
            var mainWindow = Application.Current?.MainWindow;
            if (mainWindow != null)
            {
                return new WindowInteropHelper(mainWindow).EnsureHandle();
            }
            return IntPtr.Zero;
        }

        ~DirectDevice()
        {
            Dispose();
        }

        public void Dispose()
        {
            if (!disposed)
            {
                disposed = true;
                connected = false;
                inputRefresher?.Interrupt();
                lock (joystickLock)
                {
                    foreach (var actuator in actuators)
                    {
                        actuator.Dispose();
                    }
                    actuators.Clear();
                    try
                    {
                        joystick.Unacquire();
                    }
                    catch (SharpDXException)
                    {
                    }
                    joystick.Dispose();
                }
            }
        }

        public override string ToString()
        {
            return UniqueId;
        }

        private void InputRefresher()
        {
            try
            {
                while (Connected && !disposed)
                {
                    Connected = RefreshInput();
                    Thread.Sleep(ReadDelayMs);
                }
            }
            catch (ThreadInterruptedException)
            {
            }
        }

        public double Get(InputSource source)
        {
            return source.Value;
        }

        public void SetForceFeedback(double big, double small)
        {
            if (ForceFeedbackCount == 0 || disposed)
            {
                return;
            }
            if (!inputConfig.ForceFeedback)
            {
                big = 0;
                small = 0;
            }
            big = Math.Clamp(big, 0.0, 1.0);
            small = Math.Clamp(small, 0.0, 1.0);
            foreach (var actuator in actuators)
            {
                actuator.SetForceFeedback(big, small, inputConfig.ForceFeedbackMode, inputConfig.SwapMotors, inputConfig.ForceFeedbackStrength);
            }
        }

        public bool RefreshInput(bool force = false)
        {
            state.ResetChanges();
            if (disposed)
            {
                return false;
            }

            JoystickState currentState;
            lock (joystickLock)
            {
                if (disposed)
                {
                    return false;
                }
                try
                {
                    joystick.Poll();
                    currentState = joystick.GetCurrentState();
                }
                catch (SharpDXException ex) when (ex.ResultCode == ResultCode.InputLost || ex.ResultCode == ResultCode.NotAcquired)
                {
                    try
                    {
                        joystick.Acquire();
                        joystick.Poll();
                        currentState = joystick.GetCurrentState();
                    }
                    catch (SharpDXException)
                    {
                        return true;
                    }
                }
                catch (SharpDXException ex) when (ex.ResultCode == ResultCode.OtherApplicationHasPriority)
                {
                    return true;
                }
                catch (Exception ex)
                {
                    logger.Warning($"Poll failed for {ToString()}: {ex.Message}");
                    return false;
                }
            }

            int povCount = state.DPads.Count();
            for (int i = 0; i < povCount; i++)
            {
                state.SetDPad(i, GetDPadDirection(currentState, i));
            }
            for (int i = 0; i < sources.Length; i++)
            {
                if (sources[i].Refresh(currentState))
                {
                    state.MarkChanged(sources[i]);
                }
            }
            var changes = state.GetChanges(force);
            var dpadChanges = state.GetChangedDpads(force);
            if (changes.Any() || dpadChanges.Any())
            {
                deviceInputChangedEventArgs.Refresh(changes, dpadChanges);
                InputChanged?.Invoke(this, deviceInputChangedEventArgs);
            }
            return true;
        }

        private static int GetAxisValueFromState(JoystickState currentState, int instanceNumber)
        {
            if (instanceNumber < 0)
            {
                throw new ArgumentException(nameof(instanceNumber));
            }
            switch (instanceNumber)
            {
                case 0:
                    return currentState.X;
                case 1:
                    return ushort.MaxValue - currentState.Y;
                case 2:
                    return currentState.Z;
                case 3:
                    return currentState.RotationX;
                case 4:
                    return ushort.MaxValue - currentState.RotationY;
                case 5:
                    return ushort.MaxValue - currentState.RotationZ;
                case 6:
                    return currentState.AccelerationX;
                case 7:
                    return ushort.MaxValue - currentState.AccelerationY;
                case 8:
                    return currentState.AccelerationZ;
                case 9:
                    return currentState.AngularAccelerationX;
                case 10:
                    return ushort.MaxValue - currentState.AngularAccelerationY;
                case 11:
                    return currentState.AngularAccelerationZ;
                case 12:
                    return currentState.ForceX;
                case 13:
                    return ushort.MaxValue - currentState.ForceY;
                case 14:
                    return currentState.ForceZ;
                case 15:
                    return currentState.TorqueX;
                case 16:
                    return ushort.MaxValue - currentState.TorqueY;
                case 17:
                    return currentState.TorqueZ;
                case 18:
                    return currentState.VelocityX;
                case 19:
                    return ushort.MaxValue - currentState.VelocityY;
                case 20:
                    return currentState.VelocityZ;
                case 21:
                    return currentState.AngularVelocityX;
                case 22:
                    return ushort.MaxValue - currentState.AngularVelocityY;
                case 23:
                    return currentState.AngularVelocityZ;
                default:
                    return 0;
            }
        }

        private static DPadDirection GetDPadDirection(JoystickState currentState, int dpad)
        {
            if (dpad < 0 || dpad >= currentState.PointOfViewControllers.Length)
            {
                return DPadDirection.None;
            }
            int pov = currentState.PointOfViewControllers[dpad];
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

        private DeviceObjectInstance[] GetAxes()
        {
            var axes = joystick.GetObjects(DeviceObjectTypeFlags.AbsoluteAxis)
                .Where(o => o.ObjectType != ObjectGuid.Slider)
                .ToArray();
            foreach (var axis in axes)
            {
                var properties = joystick.GetObjectPropertiesById(axis.ObjectId);
                try
                {
                    properties.Range = new InputRange(ushort.MinValue, ushort.MaxValue);
                    properties.DeadZone = 0;
                    properties.Saturation = 10000;
                }
                catch (SharpDXException ex)
                {
                    logger.Error(ex);
                }
            }
            return axes;
        }

        private DeviceObjectInstance[] GetSliders()
        {
            return joystick.GetObjects().Where(o => o.ObjectType == ObjectGuid.Slider).ToArray();
        }

        private DirectInputSource GetAxisSource(DeviceObjectInstance instance)
        {
            InputSourceTypes type = InputSourceTypes.AxisX;
            Func<JoystickState, int> reader;

            if (instance.ObjectType == ObjectGuid.XAxis)
            {
                type = InputSourceTypes.AxisX;
                reader = s => s.X;
            }
            else if (instance.ObjectType == ObjectGuid.YAxis)
            {
                type = InputSourceTypes.AxisY;
                reader = s => ushort.MaxValue - s.Y;
            }
            else if (instance.ObjectType == ObjectGuid.ZAxis)
            {
                type = InputSourceTypes.AxisZ;
                reader = isSwappedZRz ? (Func<JoystickState, int>)(s => ushort.MaxValue - s.Z) : (s => s.Z);
            }
            else if (instance.ObjectType == ObjectGuid.RxAxis)
            {
                type = InputSourceTypes.AxisX;
                reader = s => s.RotationX;
            }
            else if (instance.ObjectType == ObjectGuid.RyAxis)
            {
                type = InputSourceTypes.AxisY;
                reader = s => ushort.MaxValue - s.RotationY;
            }
            else if (instance.ObjectType == ObjectGuid.RzAxis)
            {
                type = InputSourceTypes.AxisZ;
                reader = isSwappedZRz ? (Func<JoystickState, int>)(s => s.RotationZ) : (s => ushort.MaxValue - s.RotationZ);
            }
            else
            {
                int axisCount = instance.Usage >= 48 ? instance.Usage - 48 : instance.ObjectId.InstanceNumber;
                reader = s => GetAxisValueFromState(s, axisCount);
            }

            string name = instance.Name;
            return new DirectInputSource(this, name, type, instance.Offset, s => Math.Clamp(reader(s) / (double)ushort.MaxValue, 0.0, 1.0));
        }

        public static bool IsSwappedZRzDevice(Guid productGuid, string hardwareId)
        {
            if (!string.IsNullOrEmpty(hardwareId) &&
                hardwareId.IndexOf("vid_0810", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }
            byte[] guidBytes = productGuid.ToByteArray();
            ushort vid = BitConverter.ToUInt16(guidBytes, 0);
            return vid == 0x0810;
        }

        private DirectInputSource GetSliderSource(DeviceObjectInstance instance, int i)
        {
            string name = instance.Name;
            return new DirectInputSource(
                this,
                name,
                InputSourceTypes.Slider,
                instance.Offset,
                s => i < s.Sliders.Length ? Math.Clamp(s.Sliders[i] / (double)ushort.MaxValue, 0.0, 1.0) : 0.0);
        }
    }
}
