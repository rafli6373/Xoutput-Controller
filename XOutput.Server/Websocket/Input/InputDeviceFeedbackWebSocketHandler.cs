using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using XOutput.DependencyInjection;
using XOutput.Mapping.Input;

namespace XOutput.Websocket.Input
{
    class InputDeviceFeedbackWebSocketHandler : IWebSocketHandler
    {
        private static readonly Regex PathRegex = new Regex($"^{IWebSocketHandler.WebsocketBasePath}/InputDevice/([^/]+)$");
        private readonly InputDevices inputDevices;

        [ResolverMethod]
        public InputDeviceFeedbackWebSocketHandler(InputDevices inputDevices)
        {
            this.inputDevices = inputDevices;
        }

        public bool CanHandle(HttpContext context)
        {
            return context.Request.Path.HasValue && PathRegex.IsMatch(context.Request.Path.Value);
        }

        public IMessageHandler CreateHandler(HttpContext context, CloseFunction closeFunction, SenderFunction sendFunction)
        {
            string id = Uri.UnescapeDataString(PathRegex.Match(context.Request.Path.Value).Groups[1].Value);
            var device = inputDevices.Find(id);
            if (device == null)
            {
                throw new KeyNotFoundException($"Input device {id} not found");
            }
            return new InputDeviceFeedbackHandler(closeFunction, sendFunction, device);
        }
    }
}
