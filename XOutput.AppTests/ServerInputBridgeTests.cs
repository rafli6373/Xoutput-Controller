using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System;
using XOutput.App.Devices;
using XOutput.App.Devices.Input;

namespace XOutput.App.Tests
{
    [TestClass]
    public class ServerInputBridgeTests
    {
        [TestMethod]
        public void BuildWebsocketBaseUriConvertsHttpAndHttpsCorrectlyTest()
        {
            var wsUri = ServerInputBridge.BuildWebsocketBaseUri(new Uri("http://localhost:8000/api/"));
            Assert.AreEqual("ws://localhost:8000/websocket/", wsUri.ToString());

            var wssUri = ServerInputBridge.BuildWebsocketBaseUri(new Uri("https://192.168.1.10:8443/api/"));
            Assert.AreEqual("wss://192.168.1.10:8443/websocket/", wssUri.ToString());
        }

        [TestMethod]
        public void GetServerDeviceIdSeparatesDirectInputAndRawInputTest()
        {
            var di = new Mock<IInputDevice>();
            di.Setup(d => d.InputMethod).Returns(InputDeviceMethod.DirectInput);
            di.Setup(d => d.UniqueId).Returns("same-uid");

            var raw = new Mock<IInputDevice>();
            raw.Setup(d => d.InputMethod).Returns(InputDeviceMethod.RawInput);
            raw.Setup(d => d.UniqueId).Returns("same-uid");

            Assert.AreNotEqual(
                ServerInputBridge.GetServerDeviceId(di.Object),
                ServerInputBridge.GetServerDeviceId(raw.Object));
        }
    }
}
