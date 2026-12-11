using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using XOutput.App.Devices.Input;

namespace XOutput.App.Tests
{
    [TestClass]
    public class InputDeviceHolderTests
    {
        [TestMethod]
        public void RemoveInputFiresDisconnectedWithoutThrowingTest()
        {
            var deviceMock = new Mock<IInputDevice>();
            deviceMock.Setup(d => d.InputMethod).Returns(InputDeviceMethod.DirectInput);

            var holder = new InputDeviceHolder("Test Pad", "hid://test", "uid-1", "hw-1");
            holder.SetInput(InputDeviceMethod.DirectInput, deviceMock.Object);

            Assert.AreSame(deviceMock.Object, holder.FindInput(InputDeviceMethod.DirectInput));
            Assert.IsNull(holder.FindInput(InputDeviceMethod.RawInput));

            IInputDevice disconnectedDevice = null;
            holder.Disconnected += (s, args) => disconnectedDevice = args.Device;

            bool empty = holder.RemoveInput(InputDeviceMethod.DirectInput);
            Assert.IsTrue(empty);
            Assert.AreSame(deviceMock.Object, disconnectedDevice);
            Assert.IsNull(holder.FindInput(InputDeviceMethod.DirectInput));
        }
    }
}
