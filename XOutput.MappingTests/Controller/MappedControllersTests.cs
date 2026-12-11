using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System.Collections.Generic;
using System.Linq;
using XOutput.Common;
using XOutput.Common.Input;
using XOutput.Emulation;
using XOutput.Emulation.Xbox;
using XOutput.Mapping.Controller;
using XOutput.Mapping.Controller.Xbox;
using XOutput.Mapping.Input;
using XOutput.Mapping.Mapper;

namespace XOutput.Mapping.Tests
{
    internal class FakeXboxDevice : XboxDevice
    {
        public override Emulators Emulator => Emulators.ViGEm;
        public XboxInput LastInput { get; private set; }
        public bool ClosedCalled { get; private set; }

        public override void Close()
        {
            ClosedCalled = true;
            InvokeClosedEvent(new DeviceDisconnectedEventArgs());
        }

        public override void SendInput(XboxInput input)
        {
            LastInput = input;
        }

        public void TriggerFeedback(double large, double small)
        {
            InvokeFeedbackEvent(new XboxFeedbackEventArgs { Large = large, Small = small });
        }
    }

    [TestClass]
    public class MappedControllersTests
    {
        [TestMethod]
        public void CreateFindStartStopLifecycleTest()
        {
            var fakeDevice = new FakeXboxDevice();
            var emulatorMock = new Mock<IXboxEmulator>();
            emulatorMock.Setup(e => e.Installed).Returns(true);
            emulatorMock.Setup(e => e.Emulator).Returns(Emulators.ViGEm);
            emulatorMock.Setup(e => e.SupportedDeviceTypes).Returns(new[] { DeviceTypes.MicrosoftXbox360 });
            emulatorMock.Setup(e => e.CreateXboxDevice()).Returns(fakeDevice);

            var emulatorService = new EmulatorService(new List<IEmulator> { emulatorMock.Object });
            var mappedControllers = new MappedControllers(emulatorService);

            var controller = mappedControllers.Create("ctrl-1", "Gamepad 1", DeviceTypes.MicrosoftXbox360);
            Assert.AreEqual("ctrl-1", controller.Id);
            Assert.AreEqual("Gamepad 1", controller.Name);
            Assert.AreEqual(DeviceTypes.MicrosoftXbox360, controller.DeviceType);
            Assert.AreSame(controller, mappedControllers.Find("ctrl-1"));

            mappedControllers.Start(controller);
            Assert.AreSame(fakeDevice, controller.Device);

            Assert.IsTrue(mappedControllers.Remove(controller));
            Assert.IsTrue(fakeDevice.ClosedCalled);
            Assert.IsNull(controller.Device);
            Assert.IsNull(mappedControllers.Find("ctrl-1"));
        }

        [TestMethod]
        public void RxRyMappingInversionAndFeedbackTest()
        {
            var fakeDevice = new FakeXboxDevice();
            var emulatorMock = new Mock<IXboxEmulator>();
            emulatorMock.Setup(e => e.CreateXboxDevice()).Returns(fakeDevice);

            var inputDevice = new InputDevice(
                "dev-1",
                "Generic DirectInput",
                InputDeviceApi.DirectInput,
                new List<InputDeviceSourceWithValue>
                {
                    new InputDeviceSourceWithValue { Id = 1, Name = "Z Axis", Value = 0.5 },
                    new InputDeviceSourceWithValue { Id = 2, Name = "Rz Axis", Value = 0.5 },
                },
                new List<InputDeviceTargetWithValue>
                {
                    new InputDeviceTargetWithValue { Id = 10, Name = "Main Motor", Value = 0 },
                }
            );

            var controller = new XboxController("ctrl-rxry", "Test Xbox");
            var config = new ControllerConfig<XboxInputTypes>
            {
                InputMapping = new Dictionary<XboxInputTypes, InputMapperCollection>
                {
                    {
                        XboxInputTypes.RX,
                        new InputMapperCollection(new List<InputMapper>
                        {
                            new InputMapper { Device = "dev-1", InputId = 1, MinValue = 0, MaxValue = 1 }
                        }, 0.5)
                    },
                    {
                        XboxInputTypes.RY,
                        new InputMapperCollection(new List<InputMapper>
                        {
                            new InputMapper { Device = "dev-1", InputId = 2, MinValue = 1, MaxValue = 0 }
                        }, 0.5)
                    },
                },
                ForceFeedbackMapping = new List<ForceFeedbackMapper>
                {
                    new ForceFeedbackMapper { Device = "dev-1", InputId = 10, Big = true }
                }
            };

            controller.Configure(config, new[] { inputDevice });

            // Input changes before Start must not throw NullReferenceException
            inputDevice.SetData(new Dictionary<int, double> { { 1, 0.8 }, { 2, 0.2 } });
            Assert.IsNull(fakeDevice.LastInput);

            controller.Start(emulatorMock.Object);
            inputDevice.SetData(new Dictionary<int, double> { { 1, 0.75 }, { 2, 0.25 } });

            Assert.IsNotNull(fakeDevice.LastInput);
            Assert.AreEqual(0.75, fakeDevice.LastInput.RX.Value, 0.001);
            Assert.AreEqual(0.75, fakeDevice.LastInput.RY.Value, 0.001);

            double? receivedFeedback = null;
            inputDevice.FeedbackReceived += (s, args) =>
            {
                var first = args.Targets.FirstOrDefault();
                if (first != null)
                {
                    receivedFeedback = first.Value;
                }
            };
            fakeDevice.TriggerFeedback(0.8, 0.3);
            Assert.AreEqual(0.8, receivedFeedback.Value, 0.001);
            Assert.AreEqual(0.8, controller.GetTargets()["Big"], 0.001);
            Assert.AreEqual(0.3, controller.GetTargets()["Small"], 0.001);

            controller.Stop();
            // Double stop must not throw
            controller.Stop();
        }
    }
}
