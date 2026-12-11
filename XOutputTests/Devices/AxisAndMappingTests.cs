using Microsoft.VisualStudio.TestTools.UnitTesting;
using Nefarius.ViGEm.Client.Targets.Xbox360;
using System;
using XOutput.Devices.Input.DirectInput;
using XOutput.Devices.Mapper;
using XOutput.Devices.XInput;
using XOutput.Devices.XInput.Vigem;
using XOutput.UI.Windows;

namespace XOutputTests.Devices
{
    [TestClass]
    public class AxisAndMappingTests
    {
        [TestMethod]
        public void MapperDataInvertsAxisCleanly()
        {
            var mapper = new MapperData { MinValue = 1.0, MaxValue = 0.0 };
            Assert.AreEqual(1.0, mapper.GetValue(0.0), 0.001);
            Assert.AreEqual(0.5, mapper.GetValue(0.5), 0.001);
            Assert.AreEqual(0.0, mapper.GetValue(1.0), 0.001);
        }

        [TestMethod]
        public void MapperDataAntiDeadzoneDoesNotDriftAtExactCenter()
        {
            var mapper = new MapperData
            {
                MinValue = 0.0,
                MaxValue = 1.0,
                Deadzone = 0.05,
                AntiDeadzone = 0.20,
            };
            Assert.AreEqual(0.5, mapper.GetValue(0.5), 0.0001, "Centered stick must remain at 0.50");
            Assert.AreEqual(0.5, mapper.GetValue(0.52), 0.0001, "Stick within deadzone must stay at 0.50");
            Assert.IsTrue(mapper.GetValue(0.60) > 0.60, "Stick outside deadzone should receive anti-deadzone boost");
            Assert.IsTrue(mapper.GetValue(0.40) < 0.40, "Negative deflection should boost negatively");
        }

        [TestMethod]
        public void VigemAxisAndSliderClampOutOfRangeValuesWithoutOverflow()
        {
            var axis = new VigemXbox360AxisMapping(Xbox360Axis.RightThumbY);
            Assert.AreEqual(short.MaxValue, axis.GetValue(1.5));
            Assert.AreEqual((short)-short.MaxValue, axis.GetValue(-0.5));
            Assert.AreEqual((short)0, axis.GetValue(0.5));

            var slider = new VigemXbox360SliderMapping(Xbox360Slider.RightTrigger);
            Assert.AreEqual(byte.MaxValue, slider.GetValue(1.5));
            Assert.AreEqual((byte)0, slider.GetValue(-0.5));
        }

        [TestMethod]
        public void AutoConfigureDetectsNormalAndInvertedStickPolarity()
        {
            Assert.AreEqual((0.0, 100.0), AutoConfigureViewModel.DetectAxisRange(0.5, 0.95));
            Assert.AreEqual((100.0, 0.0), AutoConfigureViewModel.DetectAxisRange(0.5, 0.05));
            Assert.AreEqual("Move Right Stick RIGHT", AutoConfigureViewModel.GetDirectionHint(XInputTypes.RX));
            Assert.AreEqual("Move Right Stick UP", AutoConfigureViewModel.GetDirectionHint(XInputTypes.RY));
            Assert.AreEqual(string.Empty, AutoConfigureViewModel.GetDirectionHint(XInputTypes.A));
        }

        [TestMethod]
        public void DirectDeviceDetectsTwinUsbSwappedRightStickLayout()
        {
            var twinUsbGuid = new Guid("00010810-0000-0000-0000-504944564944");
            var logitechGuid = new Guid("c216046d-0000-0000-0000-504944564944");

            Assert.IsTrue(DirectDevice.IsSwappedZRzDevice(twinUsbGuid, null));
            Assert.IsTrue(DirectDevice.IsSwappedZRzDevice(Guid.Empty, @"HID\VID_0810&PID_0001&COL01"));
            Assert.IsFalse(DirectDevice.IsSwappedZRzDevice(logitechGuid, @"HID\VID_046D&PID_C216"));
        }

        [TestMethod]
        public void ForceFeedbackStrengthScalesAndClampsCleanly()
        {
            Assert.AreEqual(0.0, DirectDeviceForceFeedback.ScaleIntensity(0.0, 200), 0.0001);
            Assert.AreEqual(0.0, DirectDeviceForceFeedback.ScaleIntensity(0.004, 200), 0.0001);
            Assert.AreEqual(0.5, DirectDeviceForceFeedback.ScaleIntensity(0.5, 100), 0.0001);
            Assert.AreEqual(0.75, DirectDeviceForceFeedback.ScaleIntensity(0.5, 150), 0.0001);
            Assert.AreEqual(1.0, DirectDeviceForceFeedback.ScaleIntensity(0.8, 200), 0.0001);
            Assert.AreEqual(0.5, DirectDeviceForceFeedback.ScaleIntensity(0.5, 0), 0.0001);
        }
    }
}
