using SharpDX;
using SharpDX.DirectInput;
using System;
using System.Collections.Generic;
using System.Linq;
using XOutput.Logging;

namespace XOutput.Devices.Input.DirectInput
{
    /// <summary>
    /// Controls force feedback (vibration) for a DirectInput device with full-scale Cartesian directions,
    /// periodic waveform support, and fallback modes for generic USB gamepad drivers.
    /// </summary>
    public class DirectDeviceForceFeedback : IDisposable
    {
        public const int MaxDirection = 10000;
        public const int PeriodicPeriodUs = 60000;
        private const int ContinuousDuration = int.MaxValue;
        private const int DefaultNominalGain = 10000;
        private const double StopThreshold = 0.005;

        private static readonly ILogger logger = LoggerFactory.GetLogger(typeof(DirectDeviceForceFeedback));
        private readonly Joystick joystick;
        private readonly object joystickLock;
        private readonly EffectInfo constantEffect;
        private readonly EffectInfo sineEffect;
        private readonly EffectInfo squareEffect;
        private readonly DeviceObjectInstance bigActuator;
        private readonly DeviceObjectInstance smallActuator;
        private readonly int gain;

        private Effect bigEffect;
        private Effect smallEffect;
        private Effect combinedEffect;
        private bool bigRunning;
        private bool smallRunning;
        private bool combinedRunning;
        private ForceFeedbackMode activeMode = ForceFeedbackMode.DualConstant;
        private bool useCombinedFallback;
        private bool loggedActiveMode;
        private double lastBig = -1;
        private double lastSmall = -1;
        private bool disposed;

        public DirectDeviceForceFeedback(Joystick joystick, object joystickLock, IList<EffectInfo> supportedEffects, DeviceObjectInstance actuator)
            : this(joystick, joystickLock, supportedEffects, actuator, null)
        {
        }

        public DirectDeviceForceFeedback(Joystick joystick, object joystickLock, IList<EffectInfo> supportedEffects, DeviceObjectInstance bigActuator, DeviceObjectInstance smallActuator)
        {
            this.joystick = joystick;
            this.joystickLock = joystickLock ?? new object();
            var effects = supportedEffects ?? Array.Empty<EffectInfo>();
            constantEffect = effects.FirstOrDefault(x => x.Guid == EffectGuid.ConstantForce) ?? effects.FirstOrDefault();
            sineEffect = effects.FirstOrDefault(x => x.Guid == EffectGuid.Sine);
            squareEffect = effects.FirstOrDefault(x => x.Guid == EffectGuid.Square);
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
        }

        public static double ScaleIntensity(double value, int strengthPercent)
        {
            value = Math.Clamp(value, 0.0, 1.0);
            if (value <= StopThreshold)
            {
                return 0.0;
            }
            int normalizedStrength = strengthPercent <= 0 ? 100 : Math.Clamp(strengthPercent, 10, 200);
            return Math.Clamp(value * (normalizedStrength / 100.0), 0.0, 1.0);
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
                DisposeAllEffects();
            }
        }

        public void SetForceFeedback(double big, double small)
        {
            SetForceFeedback(big, small, ForceFeedbackMode.DualConstant, false, 100);
        }

        public void SetForceFeedback(double big, double small, ForceFeedbackMode mode, bool swapMotors, int strengthPercent)
        {
            if (disposed || constantEffect == null)
            {
                return;
            }

            if (swapMotors)
            {
                (big, small) = (small, big);
            }

            big = ScaleIntensity(big, strengthPercent);
            small = ScaleIntensity(small, strengthPercent);

            lock (joystickLock)
            {
                if (disposed)
                {
                    return;
                }

                if (mode != activeMode)
                {
                    DisposeAllEffects();
                    activeMode = mode;
                    useCombinedFallback = false;
                    loggedActiveMode = false;
                    lastBig = -1;
                    lastSmall = -1;
                }

                if (Math.Abs(big - lastBig) < 0.005 && Math.Abs(small - lastSmall) < 0.005)
                {
                    return;
                }
                lastBig = big;
                lastSmall = small;

                if (smallActuator == null || useCombinedFallback || mode == ForceFeedbackMode.CombinedConstant)
                {
                    ApplyCombinedEffect(big, small);
                    return;
                }

                EffectInfo selectedEffect = constantEffect;
                bool isPeriodic = false;
                if (mode == ForceFeedbackMode.PeriodicSine && sineEffect != null)
                {
                    selectedEffect = sineEffect;
                    isPeriodic = true;
                }
                else if (mode == ForceFeedbackMode.PeriodicSquare && squareEffect != null)
                {
                    selectedEffect = squareEffect;
                    isPeriodic = true;
                }

                bool bigOk;
                bool smallOk;
                if (mode == ForceFeedbackMode.SingleAxisConstant)
                {
                    bigOk = ApplyEffect(
                        ref bigEffect,
                        ref bigRunning,
                        selectedEffect.Guid,
                        false,
                        new[] { (int)bigActuator.ObjectId },
                        new[] { MaxDirection },
                        big,
                        EffectFlags.Cartesian | EffectFlags.ObjectIds);

                    smallOk = ApplyEffect(
                        ref smallEffect,
                        ref smallRunning,
                        selectedEffect.Guid,
                        false,
                        new[] { (int)smallActuator.ObjectId },
                        new[] { MaxDirection },
                        small,
                        EffectFlags.Cartesian | EffectFlags.ObjectIds);
                }
                else
                {
                    // Use canonical {big, small} axis order with orthogonal full-scale vectors
                    // so drivers that ignore axis permutation still drive both motors at full power.
                    int[] dualAxes = new[] { (int)bigActuator.ObjectId, (int)smallActuator.ObjectId };
                    bigOk = ApplyEffect(
                        ref bigEffect,
                        ref bigRunning,
                        selectedEffect.Guid,
                        isPeriodic,
                        dualAxes,
                        new[] { MaxDirection, 0 },
                        big,
                        EffectFlags.Cartesian | EffectFlags.ObjectIds);

                    smallOk = ApplyEffect(
                        ref smallEffect,
                        ref smallRunning,
                        selectedEffect.Guid,
                        isPeriodic,
                        dualAxes,
                        new[] { 0, MaxDirection },
                        small,
                        EffectFlags.Cartesian | EffectFlags.ObjectIds);
                }

                if (!bigOk || !smallOk)
                {
                    logger.Info($"Force feedback mode {mode} was rejected by driver; falling back to combined vector mode");
                    useCombinedFallback = true;
                    DisposeEffect(ref bigEffect, ref bigRunning);
                    DisposeEffect(ref smallEffect, ref smallRunning);
                    ApplyCombinedEffect(big, small);
                }
            }
        }

        private void ApplyCombinedEffect(double big, double small)
        {
            double intensity = Math.Max(big, small);
            if (intensity <= StopThreshold)
            {
                StopEffect(combinedEffect, ref combinedRunning);
                return;
            }

            if (smallActuator != null)
            {
                int[] axes = new[] { (int)bigActuator.ObjectId, (int)smallActuator.ObjectId };
                int dirX = (int)Math.Round(big * MaxDirection);
                int dirY = (int)Math.Round(small * MaxDirection);
                if (dirX == 0 && dirY == 0)
                {
                    dirX = MaxDirection;
                    dirY = MaxDirection;
                }

                if (ApplyEffect(ref combinedEffect, ref combinedRunning, constantEffect.Guid, false, axes, new[] { dirX, dirY }, intensity, EffectFlags.Cartesian | EffectFlags.ObjectIds))
                {
                    return;
                }
                if (ApplyEffect(ref combinedEffect, ref combinedRunning, constantEffect.Guid, false, axes, new[] { 0, 0 }, intensity, EffectFlags.Polar | EffectFlags.ObjectIds))
                {
                    return;
                }
            }

            int[] singleAxis = new[] { (int)bigActuator.ObjectId };
            int[] singleDir = new[] { MaxDirection };
            if (ApplyEffect(ref combinedEffect, ref combinedRunning, constantEffect.Guid, false, singleAxis, singleDir, intensity, EffectFlags.Cartesian | EffectFlags.ObjectIds))
            {
                return;
            }
            ApplyEffect(ref combinedEffect, ref combinedRunning, constantEffect.Guid, false, new[] { bigActuator.Offset }, singleDir, intensity, EffectFlags.Cartesian | EffectFlags.ObjectOffsets);
        }

        private bool ApplyEffect(ref Effect effect, ref bool running, Guid effectGuid, bool isPeriodic, int[] axes, int[] directions, double value, EffectFlags flags)
        {
            if (value <= StopThreshold)
            {
                StopEffect(effect, ref running);
                return true;
            }

            var effectParams = CreateParameters(axes, directions, value, flags, isPeriodic);
            try
            {
                if (effect == null)
                {
                    effect = new Effect(joystick, effectGuid, effectParams);
                    effect.Start(1, EffectPlayFlags.None);
                    running = true;
                    LogActiveOnce(isPeriodic, axes.Length);
                    return true;
                }

                if (running)
                {
                    try
                    {
                        effect.SetParameters(
                            effectParams,
                            EffectParameterFlags.TypeSpecificParameters | EffectParameterFlags.Direction | EffectParameterFlags.Gain | EffectParameterFlags.NoRestart);
                    }
                    catch (SharpDXException)
                    {
                        DisposeEffect(ref effect, ref running);
                        effect = new Effect(joystick, effectGuid, effectParams);
                        effect.Start(1, EffectPlayFlags.None);
                        running = true;
                    }
                }
                else
                {
                    effect.SetParameters(
                        effectParams,
                        EffectParameterFlags.TypeSpecificParameters | EffectParameterFlags.Direction | EffectParameterFlags.Gain);
                    effect.Start(1, EffectPlayFlags.None);
                    running = true;
                }

                LogActiveOnce(isPeriodic, axes.Length);
                return true;
            }
            catch (SharpDXException ex) when (ex.ResultCode == ResultCode.InputLost || ex.ResultCode == ResultCode.NotAcquired)
            {
                try
                {
                    joystick.Acquire();
                    DisposeEffect(ref effect, ref running);
                    effect = new Effect(joystick, effectGuid, effectParams);
                    effect.Start(1, EffectPlayFlags.None);
                    running = true;
                    LogActiveOnce(isPeriodic, axes.Length);
                    return true;
                }
                catch (SharpDXException retryEx)
                {
                    logger.Warning($"Force feedback retry failed: {retryEx.Message}");
                    DisposeEffect(ref effect, ref running);
                    return false;
                }
            }
            catch (SharpDXException ex)
            {
                logger.Debug($"Force feedback effect update failed ({flags}, periodic={isPeriodic}): {ex.Message}");
                DisposeEffect(ref effect, ref running);
                return false;
            }
        }

        private void LogActiveOnce(bool isPeriodic, int axisCount)
        {
            if (!loggedActiveMode)
            {
                loggedActiveMode = true;
                logger.Info($"Force feedback active: mode={activeMode}, periodic={isPeriodic}, axes={axisCount}, gain={gain}");
            }
        }

        private EffectParameters CreateParameters(int[] axes, int[] directions, double value, EffectFlags flags, bool isPeriodic)
        {
            int magnitude = Math.Clamp((int)Math.Round(gain * value), 0, gain);
            TypeSpecificParameters specificParameters = isPeriodic
                ? (TypeSpecificParameters)new PeriodicForce
                {
                    Magnitude = magnitude,
                    Offset = 0,
                    Phase = 0,
                    Period = PeriodicPeriodUs,
                }
                : new ConstantForce
                {
                    Magnitude = magnitude,
                };

            var effectParams = new EffectParameters
            {
                Flags = flags,
                StartDelay = 0,
                SamplePeriod = 0,
                Duration = ContinuousDuration,
                TriggerButton = -1,
                TriggerRepeatInterval = 0,
                Gain = gain,
                Parameters = specificParameters,
            };
            effectParams.SetAxes(axes, directions);
            return effectParams;
        }

        private void DisposeAllEffects()
        {
            DisposeEffect(ref bigEffect, ref bigRunning);
            DisposeEffect(ref smallEffect, ref smallRunning);
            DisposeEffect(ref combinedEffect, ref combinedRunning);
        }

        private static void StopEffect(Effect effect, ref bool running)
        {
            if (effect != null && running)
            {
                try
                {
                    effect.Stop();
                }
                catch (SharpDXException)
                {
                }
                running = false;
            }
        }

        private static void DisposeEffect(ref Effect effect, ref bool running)
        {
            running = false;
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
