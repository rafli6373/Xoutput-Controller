using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System;
using System.Collections.Generic;
using System.IO;
using XOutput.Common;
using XOutput.Common.Devices;
using XOutput.Common.Input;
using XOutput.Configuration;
using XOutput.Emulation;
using XOutput.Emulation.Xbox;
using XOutput.Mapping.Controller;
using XOutput.Mapping.Input;
using XOutput.Rest.Mapping;

namespace XOutput.Mapping.Tests
{
    internal class TempDirectoryJsonConfigurationManager : JsonConfigurationManager
    {
        private readonly string baseDir;

        public TempDirectoryJsonConfigurationManager(string baseDir)
        {
            this.baseDir = baseDir;
        }

        protected override string GetFilePath(string path)
        {
            return Path.Combine(baseDir, path + ".json");
        }
    }

    [TestClass]
    public class AutoMapperAndPersistenceTests
    {
        [TestMethod]
        public void AutoMapGenericDirectInputGamepadMapsZAndRzToRxAndRyTest()
        {
            var fakeDevice = new FakeXboxDevice();
            var emulatorMock = new Mock<IXboxEmulator>();
            emulatorMock.Setup(e => e.Installed).Returns(true);
            emulatorMock.Setup(e => e.Emulator).Returns(Emulators.ViGEm);
            emulatorMock.Setup(e => e.SupportedDeviceTypes).Returns(new[] { DeviceTypes.MicrosoftXbox360 });
            emulatorMock.Setup(e => e.CreateXboxDevice()).Returns(fakeDevice);

            var inputDevices = new InputDevices();
            var genericPad = inputDevices.Create(
                "DirectInput:generic-1",
                "USB Twin Gamepad",
                InputDeviceApi.DirectInput,
                new List<InputDeviceSourceWithValue>
                {
                    new InputDeviceSourceWithValue { Id = 0, Name = "X Axis", Type = SourceTypes.AxisX, Value = 0.5 },
                    new InputDeviceSourceWithValue { Id = 4, Name = "Y Axis", Type = SourceTypes.AxisY, Value = 0.5 },
                    new InputDeviceSourceWithValue { Id = 8, Name = "Z Axis", Type = SourceTypes.AxisZ, Value = 0.5 },
                    new InputDeviceSourceWithValue { Id = 20, Name = "Z Rotation", Type = SourceTypes.AxisZ, Value = 0.5 },
                    new InputDeviceSourceWithValue { Id = 100000, Name = "DPad1 Up", Type = SourceTypes.Dpad, Value = 0 },
                    new InputDeviceSourceWithValue { Id = 48, Name = "Button 1", Type = SourceTypes.Button, Value = 0 },
                },
                new List<InputDeviceTargetWithValue>
                {
                    new InputDeviceTargetWithValue { Id = 1, Name = "Motor", Value = 0 },
                });

            var mappedControllers = new MappedControllers(new EmulatorService(new List<IEmulator> { emulatorMock.Object }), inputDevices, null);
            var controller = mappedControllers.Create("pad-1", "Xbox 1", DeviceTypes.MicrosoftXbox360);
            var mappingDto = mappedControllers.AutoMap(controller.Id, genericPad.Id);

            Assert.AreEqual(8, mappingDto.InputMapping["RX"].Mappers[0].InputId);
            Assert.AreEqual(20, mappingDto.InputMapping["RY"].Mappers[0].InputId);
            Assert.AreEqual(0.5, mappingDto.InputMapping["RX"].CenterPoint, 0.001);
            Assert.AreEqual(0.5, mappingDto.InputMapping["RY"].CenterPoint, 0.001);
            Assert.AreEqual(48, mappingDto.InputMapping["A"].Mappers[0].InputId);
            Assert.AreEqual(100000, mappingDto.InputMapping["Up"].Mappers[0].InputId);

            mappedControllers.Start(controller);
            genericPad.SetData(new Dictionary<int, double> { { 8, 0.9 }, { 20, 0.1 }, { 48, 1.0 } });

            Assert.AreEqual(0.9, fakeDevice.LastInput.RX.Value, 0.001);
            Assert.AreEqual(0.1, fakeDevice.LastInput.RY.Value, 0.001);
            Assert.IsTrue(fakeDevice.LastInput.A.Value);

            mappedControllers.Dispose();
        }

        [TestMethod]
        public void AutoMapStandardGamepadPrefersRxRyAndSlidersTest()
        {
            var pad = new InputDevice(
                "RawInput:std-1",
                "Modern Pad",
                InputDeviceApi.RawInput,
                new List<InputDeviceSourceWithValue>
                {
                    new InputDeviceSourceWithValue { Id = 1, Name = "X axis", Type = SourceTypes.AxisX, Value = 0.5 },
                    new InputDeviceSourceWithValue { Id = 2, Name = "Y axis", Type = SourceTypes.AxisY, Value = 0.5 },
                    new InputDeviceSourceWithValue { Id = 3, Name = "Rx axis", Type = SourceTypes.AxisX, Value = 0.5 },
                    new InputDeviceSourceWithValue { Id = 4, Name = "Ry axis", Type = SourceTypes.AxisY, Value = 0.5 },
                    new InputDeviceSourceWithValue { Id = 5, Name = "Slider L", Type = SourceTypes.Slider, Value = 0 },
                    new InputDeviceSourceWithValue { Id = 6, Name = "Slider R", Type = SourceTypes.Slider, Value = 0 },
                    new InputDeviceSourceWithValue { Id = 10, Name = "Button 1", Type = SourceTypes.Button, Value = 0 },
                },
                new List<InputDeviceTargetWithValue>());

            var req = ControllerAutoMapper.BuildAutoMapping(pad, DeviceTypes.SonyDualShock4, "DS4 Pad");

            Assert.AreEqual(1, req.InputMapping["LX"].Mappers[0].InputId);
            Assert.AreEqual(2, req.InputMapping["LY"].Mappers[0].InputId);
            Assert.AreEqual(3, req.InputMapping["RX"].Mappers[0].InputId);
            Assert.AreEqual(4, req.InputMapping["RY"].Mappers[0].InputId);
            Assert.AreEqual(5, req.InputMapping["L2"].Mappers[0].InputId);
            Assert.AreEqual(6, req.InputMapping["R2"].Mappers[0].InputId);
            Assert.AreEqual(10, req.InputMapping["Cross"].Mappers[0].InputId);
        }

        [TestMethod]
        public void PersistenceReloadsMappingAndAutoRebindsLateConnectedDeviceTest()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "xoutput-map-persist-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            try
            {
                var configManager = new TempDirectoryJsonConfigurationManager(tempDir);
                var fakeDevice = new FakeXboxDevice();
                var emulatorMock = new Mock<IXboxEmulator>();
                emulatorMock.Setup(e => e.Installed).Returns(true);
                emulatorMock.Setup(e => e.Emulator).Returns(Emulators.ViGEm);
                emulatorMock.Setup(e => e.SupportedDeviceTypes).Returns(new[] { DeviceTypes.MicrosoftXbox360 });
                emulatorMock.Setup(e => e.CreateXboxDevice()).Returns(fakeDevice);
                var emulatorService = new EmulatorService(new List<IEmulator> { emulatorMock.Object });

                // Session 1: Create and save inverted RY mapping
                var inputDevices1 = new InputDevices();
                using (var mc1 = new MappedControllers(emulatorService, inputDevices1, configManager))
                {
                    var c1 = mc1.Create("saved-1", "Saved Xbox", DeviceTypes.MicrosoftXbox360);
                    mc1.UpdateMapping(c1.Id, new UpdateMappedControllerMappingRequest
                    {
                        Name = "Saved Xbox",
                        InputMapping = new Dictionary<string, InputMappingSlotDto>
                        {
                            {
                                "RY",
                                new InputMappingSlotDto
                                {
                                    CenterPoint = 0.5,
                                    Mappers = new List<InputMapperDto>
                                    {
                                        new InputMapperDto { Device = "DirectInput:pad-9", InputId = 20, MinValue = 1, MaxValue = 0 }
                                    }
                                }
                            }
                        }
                    });
                }

                // Session 2: Restart server BEFORE input device connects
                var inputDevices2 = new InputDevices();
                using (var mc2 = new MappedControllers(emulatorService, inputDevices2, configManager))
                {
                    var reloaded = mc2.Find("saved-1");
                    Assert.IsNotNull(reloaded);
                    Assert.AreEqual("Saved Xbox", reloaded.Name);

                    mc2.Start(reloaded);

                    // Input device connects AFTER server started (plug-and-play)
                    var latePad = inputDevices2.Create(
                        "DirectInput:pad-9",
                        "Late Pad",
                        InputDeviceApi.DirectInput,
                        new List<InputDeviceSourceWithValue>
                        {
                            new InputDeviceSourceWithValue { Id = 20, Name = "Z Rotation", Type = SourceTypes.AxisZ, Value = 0.5 },
                        },
                        new List<InputDeviceTargetWithValue>());

                    latePad.SetData(new Dictionary<int, double> { { 20, 0.2 } });
                    // Inverted 1 -> 0 maps 0.2 to 0.8
                    Assert.AreEqual(0.8, fakeDevice.LastInput.RY.Value, 0.001);
                }
            }
            finally
            {
                if (Directory.Exists(tempDir))
                {
                    Directory.Delete(tempDir, true);
                }
            }
        }
    }
}
