using SharpDX;
using SharpDX.DirectInput;
using System;
using XOutput.Logging;

namespace XOutput.Devices.Input.DirectInput
{
    /// <summary>
    /// Controls force feedback (vibration) for a DirectInput device with robust fallback for generic USB drivers.
    /// </summary>
    public class DirectDeviceForceFeedback : IDisposable
    {
        private const int InfiniteDuration = unchecked((int)0xFFFFFFFF);
        private const int DefaultNominalGain = 10000;
        private const double StopThreshold = 0.005;

        private static readonly ILogger logger = LoggerFactory.GetLogger(typeof(DirectDeviceForceFeedback));
        private readonly Joystick joystick;
        private readonly object joystickLock;
        private readonly EffectInfo force;
        private readonly DeviceObjectInstance bigActuator;
        private readonly DeviceObjectInstance smallActuator;
        private readonly int gain;
        private readonly int samplePeriod;

        private Effect bigEffect;
        private Effect smallEffect;
        private Effect combinedEffect;
        private bool useCombinedFallback;
        private double lastBig = -1;
        private double lastSmall = -1;
        private bool disposed;

        public DirectDeviceForceFeedback(Joystick joystick, object joystickLock, EffectInfo force, DeviceObjectInstance actuator)
            : this(joystick, joystickLock, force, actuator, null)
        {
        }

        public DirectDeviceForceFeedback(Joystick joystick, object joystickLock, EffectInfo force, DeviceObjectInstance bigActuator, DeviceObjectInstance smallActuator)
        {
            this.joystick = joystick;
            this.joystickLock = joystickLock ?? new object();
            this.force = force;
            this.bigActuator = bigActuator;
            this.smallActuator = smallActuator;

            int detectedGain = DefaultNominalGain;
            try
            {
                int propGain = joystick.Properties.ForceFeedbackGain;
                if (propGain > 0)
                {
                    detectedGain = propGain;
                }
            }
            catch (SharpDXException)
            {
                detectedGain = DefaultNominalGain;
            }
            gain = detectedGain;

            int detectedSamplePeriod = 0;
            try
            {
                detectedSamplePeriod = joystick.Capabilities.ForceFeedbackSamplePeriod;
            }
            catch (SharpDXException)
            {
                detectedSamplePeriod = 0;
            }
            samplePeriod = detectedSamplePeriod;
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }
            disposed = true;
            lock (joystickLock)
            {
                DisposeEffect(ref bigEffect);
                DisposeEffect(ref smallEffect);
                DisposeEffect(ref combinedEffect);
            }
        }

        public void SetForceFeedback(double big, double small)
        {
            if (disposed || force == null)
            {
                return;
            }
            big = Math.Clamp(big, 0.0, 1.0);
            small = Math.Clamp(small, 0.0, 1.0);

            lock (joystickLock)
            {
                if (disposed)
                {
                    return;
                }
                if (Math.Abs(big - lastBig) < 0.005 && Math.Abs(small - lastSmall) < 0.005)
                {
                    return;
                }
                lastBig = big;
                lastSmall = small;

                if (smallActuator == null || useCombinedFallback)
                {
                    double combined = Math.Max(big, small);
                    ApplyCombinedEffect(combined);
                    return;
                }

                bool bigOk = ApplySingleMotorEffect(
                    ref bigEffect,
                    new[] { (int)bigActuator.ObjectId, (int)smallActuator.ObjectId },
                    new[] { 1, 0 },
                    big,
                    EffectFlags.Cartesian | EffectFlags.ObjectIds);

                bool smallOk = ApplySingleMotorEffect(
                    ref smallEffect,
                    new[] { (int)smallActuator.ObjectId, (int)bigActuator.ObjectId },
                    new[] { 1, 0 },
                    small,
                    EffectFlags.Cartesian | EffectFlags.ObjectIds);

                if (!bigOk || !smallOk)
                {
                    logger.Info("Switching force feedback to combined single-effect mode for driver compatibility");
                    useCombinedFallback = true;
                    DisposeEffect(ref bigEffect);
                    DisposeEffect(ref smallEffect);
                    ApplyCombinedEffect(Math.Max(big, small));
                }
            }
        }

        private void ApplyCombinedEffect(double intensity)
        {
            int[] axes = smallActuator != null
                ? new[] { (int)bigActuator.ObjectId, (int)smallActuator.ObjectId }
                : new[] { (int)bigActuator.ObjectId };
            int[] dirs = smallActuator != null ? new[] { 0, 0 } : new[] { 0 };

            if (ApplySingleMotorEffect(ref combinedEffect, axes, dirs, intensity, EffectFlags.Polar | EffectFlags.ObjectIds))
            {
                return;
            }
            int[] singleAxis = new[] { (int)bigActuator.ObjectId };
            int[] singleDir = new[] { 0 };
            if (ApplySingleMotorEffect(ref combinedEffect, singleAxis, singleDir, intensity, EffectFlags.Cartesian | EffectFlags.ObjectIds))
            {
                return;
            }
            ApplySingleMotorEffect(ref combinedEffect, new[] { bigActuator.Offset }, singleDir, intensity, EffectFlags.Cartesian | EffectFlags.ObjectOffsets);
        }

        private bool ApplySingleMotorEffect(ref Effect effect, int[] axes, int[] directions, double value, EffectFlags flags)
        {
            if (value <= StopThreshold)
            {
                if (effect != null)
                {
                    try
                    {
                        effect.Stop();
                    }
                    catch (SharpDXException)
                    {
                    }
                }
                return true;
            }

            var effectParams = CreateParameters(axes, directions, value, flags);
            try
            {
                if (effect == null)
                {
                    effect = new Effect(joystick, force.Guid, effectParams);
                    effect.Start(1, EffectPlayFlags.None);
                    return true;
                }
                effect.SetParameters(effectParams, EffectParameterFlags.TypeSpecificParameters | EffectParameterFlags.Start);
                return true;
            }
            catch (SharpDXException ex) when (ex.ResultCode == ResultCode.InputLost || ex.ResultCode == ResultCode.NotAcquired)
            {
                try
                {
                    joystick.Acquire();
                    DisposeEffect(ref effect);
                    effect = new Effect(joystick, force.Guid, effectParams);
                    effect.Start(1, EffectPlayFlags.None);
                    return true;
                }
                catch (SharpDXException retryEx)
                {
                    logger.Warning($"Force feedback retry failed: {retryEx.Message}");
                    DisposeEffect(ref effect);
                    return false;
                }
            }
            catch (SharpDXException ex)
            {
                logger.Debug($"Force feedback effect update failed ({flags}): {ex.Message}");
                DisposeEffect(ref effect);
                return false;
            }
        }

        private EffectParameters CreateParameters(int[] axes, int[] directions, double value, EffectFlags flags)
        {
            var effectParams = new EffectParameters
            {
                Flags = flags,
                StartDelay = 0,
                SamplePeriod = samplePeriod,
                Duration = InfiniteDuration,
                TriggerButton = -1,
                TriggerRepeatInterval = 0,
                Gain = gain,
                Parameters = new ConstantForce
                {
                    Magnitude = Math.Clamp((int)Math.Round(gain * value), 0, gain),
                },
            };
            effectParams.SetAxes(axes, directions);
            return effectParams;
        }

        private static void DisposeEffect(ref Effect effect)
        {
            if (effect != null)
            {
                try
                {
                    effect.Stop();
                }
                catch (SharpDXException)
                {
                }
                try
                {
                    effect.Dispose();
                }
                catch (SharpDXException)
                {
                }
                effect = null;
            }
        }
    }
}
