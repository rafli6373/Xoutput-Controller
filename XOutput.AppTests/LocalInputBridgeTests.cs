using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Collections.Generic;
using System.Linq;
using XOutput.App.Devices;
using XOutput.App.Devices.Input;
using XOutput.Common.Devices;
using XOutput.Mapping.Input;

namespace XOutput.AppTests
{
    [TestClass]
    public class LocalInputBridgeTests
    {
        private sealed class TestSource : InputSource
        {
            public TestSource(IInputDevice device, string name, SourceTypes type, int offset, double initialValue)
                : base(device, name, type, offset)
            {
                value = initialValue;
            }

            public void SetValue(double newVal)
            {
                RefreshValue(newVal);
            }
        }

        private sealed class FakeHardwareDevice : IInputDevice
        {
            public event DeviceInputChangedHandler InputChanged;
            public List<TestSource> TestSources { get; } = new List<TestSource>();
            public List<ForceFeedbackTarget> TestTargets { get; } = new List<ForceFeedbackTarget>();

            public IEnumerable<InputSource> Sources => TestSources;
            public IEnumerable<ForceFeedbackTarget> ForceFeedbacks => TestTargets;
            public InputConfig InputConfiguration { get; set; }
            public InputDeviceMethod InputMethod { get; set; } = InputDeviceMethod.DirectInput;
            public string DisplayName { get; set; } = "Twin USB Gamepad";
            public string InterfacePath { get; set; } = "";
            public string UniqueId { get; set; } = "twin-pad-1";
            public string HardwareID { get; set; } = "VID_0810&PID_0001";
            public bool Running { get; private set; }

            public void Start() => Running = true;
            public void Stop() => Running = false;
            public InputSource FindSource(int offset) => TestSources.FirstOrDefault(s => s.Offset == offset);
            public ForceFeedbackTarget FindTarget(int offset) => TestTargets.FirstOrDefault(t => t.Offset == offset);
            public void Dispose() => Stop();

            public void RaiseChanged(params InputSource[] changed)
            {
                var args = new DeviceInputChangedEventArgs(this);
                args.Refresh(changed);
                InputChanged?.Invoke(this, args);
            }
        }

        private sealed class FakeProvider : IInputDeviceProvider
        {
            public event DeviceConnectedHandler Connected;
            public event DeviceDisconnectedHandler Disconnected;
            public bool Enabled { get; set; } = true;
            private readonly List<IInputDevice> devices = new List<IInputDevice>();

            public void Add(IInputDevice device)
            {
                devices.Add(device);
                Connected?.Invoke(this, new DeviceConnectedEventArgs(device));
            }

            public void Remove(IInputDevice device)
            {
                devices.Remove(device);
                Disconnected?.Invoke(this, new DeviceDisconnectedEventArgs(device));
            }

            public IEnumerable<IInputDevice> GetActiveDevices() => devices.ToList();
            public void SearchDevices() { }
            public void Dispose() { }
        }

        [TestMethod]
        public void LocalInputBridgeForwardsInputsAndFeedbackInProcess()
        {
            var provider = new FakeProvider();
            var manager = new InputDeviceManager(null, new List<IInputDeviceProvider> { provider });
            var mappingInputs = new InputDevices();
            using var bridge = new LocalInputBridge(manager, mappingInputs);

            var hw = new FakeHardwareDevice();
            var rzSource = new TestSource(hw, "Rz", SourceTypes.AxisZ, 12, 0.5);
            hw.TestSources.Add(rzSource);
            var motorTarget = new ForceFeedbackTarget(hw, "Motor 1", 0);
            hw.TestTargets.Add(motorTarget);

            provider.Add(hw);

            Assert.IsTrue(hw.Running, "DirectInput device should auto-start when attached to LocalInputBridge");
            string expectedId = LocalInputBridge.GetDeviceId(hw);
            var mapped = mappingInputs.Find(expectedId);
            Assert.IsNotNull(mapped);
            Assert.AreEqual(0.5, mapped.FindSource(12).Value, 0.001);

            rzSource.SetValue(0.85);
            hw.RaiseChanged(rzSource);
            Assert.AreEqual(0.85, mapped.FindSource(12).Value, 0.001);

            mapped.SetFeedback(0.4, 0.75);
            Assert.AreEqual(0.75, motorTarget.Value, 0.001);

            provider.Remove(hw);
            Assert.IsNull(mappingInputs.Find(expectedId));
        }
    }
}
