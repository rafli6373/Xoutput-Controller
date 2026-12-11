using NLog;
using SharpDX;
using SharpDX.DirectInput;
using System;
using XOutput.DependencyInjection;
using XOutput.Notifications;

namespace XOutput.App.Devices.Input.DirectInput
{
    public class DirectDeviceForceFeedback : IDisposable
    {
        private static readonly ILogger logger = LogManager.GetCurrentClassLogger();
        private double value;
        public double Value
        {
            get => value;
            set
            {
                if (value != this.value)
                {
                    if (!Error)
                    {
                        effect = DoForceFeedback(effect, axes, directions, value);
                    }
                    this.value = value;
                }
            }
        }
        public bool Error { get; private set; }

        private readonly Joystick joystick;
        private readonly EffectInfo force;
        private readonly string uniqueId;
        private readonly NotificationService notificationService;

        private readonly int[] axes;
        private readonly int[] directions;
        private Effect effect;
        private readonly int gain;
        private readonly int samplePeriod;
        private bool disposed;

        public DirectDeviceForceFeedback(Joystick joystick, string uniqueId, EffectInfo force, DeviceObjectInstance actuator)
        {
            notificationService = ApplicationContext.Global.Resolve<NotificationService>();
            this.joystick = joystick;
            this.force = force;
            this.uniqueId = uniqueId;
            Error = force == null;
            gain = joystick.Properties.ForceFeedbackGain;
            samplePeriod = joystick.Capabilities.ForceFeedbackSamplePeriod;
            axes = new int[] { (int)actuator.ObjectId };
            directions = new int[] { 0 };
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (disposed)
            {
                return;
            }
            if (disposing)
            {
                effect?.Dispose();
            }
            disposed = true;
        }

        private Effect DoForceFeedback(Effect oldEffect, int[] axes, int[] directions, double value)
        {
            if (force == null)
            {
                Error = true;
                return oldEffect;
            }
            var effectParams = new EffectParameters
            {
                Flags = EffectFlags.Cartesian | EffectFlags.ObjectIds,
                StartDelay = 0,
                SamplePeriod = samplePeriod,
                Duration = int.MaxValue,
                TriggerButton = -1,
                TriggerRepeatInterval = int.MaxValue,
                Gain = gain
            };
            effectParams.SetAxes(axes, directions);
            var cf = new ConstantForce
            {
                Magnitude = CalculateMagnitude(value)
            };
            effectParams.Parameters = cf;
            try
            {
                if (oldEffect != null)
                {
                    oldEffect.SetParameters(effectParams, EffectParameterFlags.TypeSpecificParameters | EffectParameterFlags.NoRestart);
                    return oldEffect;
                }
                var newEffect = new Effect(joystick, force.Guid, effectParams);
                newEffect.Start();
                return newEffect;
            }
            catch (SharpDXException e)
            {
                if (e.ResultCode == Result.NotImplemented || e.Message.Contains("E_NOTIMPL"))
                {
                    logger.Error(e, "Force feedback is not implemented");
                    notificationService.Add(Notifications.Notifications.ForceFeedbackNotImplemented, new[] { uniqueId }, NotificationTypes.Error);
                    Error = true;
                    oldEffect?.Dispose();
                    return null;
                }
                logger.Warn(e, $"Failed to create or update force feedback effect for {uniqueId}");
                oldEffect?.Dispose();
                return null;
            }
        }

        private int CalculateMagnitude(double value)
        {
            return (int)(gain * Math.Clamp(value, 0.0, 1.0));
        }
    }
}
