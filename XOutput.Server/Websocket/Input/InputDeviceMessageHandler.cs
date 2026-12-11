using NLog;
using System;
using System.Linq;
using XOutput.Common.Input;
using XOutput.Mapping.Input;

namespace XOutput.Websocket.Input
{
    class InputDeviceMessageHandler : MessageHandler
    {
        private static readonly ILogger logger = LogManager.GetCurrentClassLogger();

        private readonly InputDevices inputDevices;
        private InputDevice device;

        public InputDeviceMessageHandler(CloseFunction closeFunction, SenderFunction senderFunction, InputDevices inputDevices) : base(closeFunction, senderFunction)
        {
            this.inputDevices = inputDevices;
        }

        protected override void HandleMessage(MessageBase message)
        {
            if (message is InputDeviceDetailsRequest detailsMessage)
            {
                if (device != null)
                {
                    logger.Warn($"Input device was received multiple times");
                }
                else if (!Enum.TryParse<InputDeviceApi>(detailsMessage.InputApi, ignoreCase: true, out var deviceApi))
                {
                    logger.Warn($"Unknown input device API: {detailsMessage.InputApi}");
                }
                else
                {
                    var sources = (detailsMessage.Sources ?? Enumerable.Empty<InputDeviceSource>()).Select(InputDeviceSourceWithValue.Create).ToList();
                    var targets = (detailsMessage.Targets ?? Enumerable.Empty<InputDeviceTarget>()).Select(InputDeviceTargetWithValue.Create).ToList();
                    device = inputDevices.Create(detailsMessage.Id, detailsMessage.Name, deviceApi, sources, targets);
                    device.FeedbackReceived += DeviceFeedbackReceived;
                }
            }
            else if (message is InputDeviceInputRequest inputMessage)
            {
                if (device == null)
                {
                    logger.Warn($"Input was received to Input device without sending details first");
                }
                else if (inputMessage.Inputs != null)
                {
                    var values = new System.Collections.Generic.Dictionary<int, double>();
                    foreach (var input in inputMessage.Inputs)
                    {
                        values[input.Id] = input.Value;
                    }
                    device.SetData(values);
                }
            }
        }

        private void DeviceFeedbackReceived(object sender, InputDeviceFeedbackEventArgs args)
        {
            senderFunction(new InputDeviceFeedbackResponse
            {
                Targets = args.Targets.Select(t => new InputDeviceTargetValue { Id = t.Id, Value = t.Value }).ToList(),
            });
        }

        public override void Close()
        {
            base.Close();
            if (device != null)
            {
                device.FeedbackReceived -= DeviceFeedbackReceived;
                inputDevices.Remove(device);
            }
        }
    }
}
