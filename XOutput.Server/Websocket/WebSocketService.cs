using Microsoft.AspNetCore.Http;
using NLog;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using XOutput.DependencyInjection;
using XOutput.Serialization;
using XOutput.Websocket.Common;

namespace XOutput.Websocket
{
    public class WebSocketService
    {

        private static readonly ILogger logger = LogManager.GetCurrentClassLogger();

        private readonly List<IWebSocketHandler> webSocketHandlers;
        private readonly MessageReader messageReader;
        private readonly MessageWriter messageWriter;
        private readonly WebSocketHelper webSocketHelper;

        [ResolverMethod]
        public WebSocketService(List<IWebSocketHandler> webSocketHandlers, WebSocketHelper webSocketHelper, MessageReader messageReader)
        {
            this.webSocketHandlers = webSocketHandlers;
            this.messageReader = messageReader;
            messageWriter = new MessageWriter();
            this.webSocketHelper = webSocketHelper;
        }

        public async Task HandleWebSocketAsync(HttpContext httpContext, CancellationToken cancellationToken)
        {
            try
            {
                List<IWebSocketHandler> acceptedHandlers = webSocketHandlers.Where(h => h.CanHandle(httpContext)).ToList();
                if (acceptedHandlers.Count == 0)
                {
                    logger.Error("No handlers found for {0}", httpContext.Request.Path);
                    httpContext.Response.StatusCode = 404;
                    return;
                }
                if (acceptedHandlers.Count > 1)
                {
                    logger.Error("Multiple handlers found for {0}: {1}", httpContext.Request.Path, string.Join(", ", acceptedHandlers.Select(handler => handler.GetType().FullName)));
                    httpContext.Response.StatusCode = 500;
                    return;
                }
                var acceptedHandler = acceptedHandlers[0];
                var ws = await httpContext.WebSockets.AcceptWebSocketAsync().ConfigureAwait(false);
                if (ws == null)
                {
                    return;
                }
                using (ws)
                {
                    await HandleWebSocketContextAsync(ws, httpContext, acceptedHandler, cancellationToken);
                }
            }
            catch (Exception ex)
            {
                logger.Error(ex, "Error while handling websocket");
            }
        }

        private async Task WriteStringAsync(WebSocket ws, SemaphoreSlim sendLock, string message, CancellationToken cancellationToken)
        {
            var data = Encoding.UTF8.GetBytes(message);
            ArraySegment<byte> buffer = new ArraySegment<byte>(data);
            await sendLock.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                if (ws.State == WebSocketState.Open)
                {
                    await ws.SendAsync(buffer, WebSocketMessageType.Text, true, cancellationToken).ConfigureAwait(false);
                }
            }
            finally
            {
                sendLock.Release();
            }
        }

        private async Task HandleWebSocketContextAsync(WebSocket ws, HttpContext httpContext, IWebSocketHandler handler, CancellationToken cancellationToken)
        {
            using var sendLock = new SemaphoreSlim(1, 1);
            CloseFunction closeFunction = async () =>
            {
                if (ws.State == WebSocketState.Open || ws.State == WebSocketState.CloseReceived)
                {
                    await sendLock.WaitAsync(CancellationToken.None).ConfigureAwait(false);
                    try
                    {
                        if (ws.State == WebSocketState.Open || ws.State == WebSocketState.CloseReceived)
                        {
                            await ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "Done", CancellationToken.None).ConfigureAwait(false);
                        }
                    }
                    finally
                    {
                        sendLock.Release();
                    }
                }
            };
            SenderFunction sendFunction = (message) => WriteStringAsync(ws, sendLock, messageWriter.GetString(message), cancellationToken);
            IMessageHandler messageHandler;
            try
            {
                messageHandler = handler.CreateHandler(httpContext, closeFunction, sendFunction);
            }
            catch (Exception e)
            {
                logger.Error(e, "Error occured while creating handlers for {0}", httpContext.Request.Path);
                if (ws.State == WebSocketState.Open)
                {
                    await ws.CloseAsync(WebSocketCloseStatus.InternalServerError, "Failed to initialize handler", CancellationToken.None).ConfigureAwait(false);
                }
                return;
            }

            try
            {
                while (ws.State == WebSocketState.Open && !cancellationToken.IsCancellationRequested)
                {
                    string requestMessage = await webSocketHelper.ReadStringAsync(ws, Encoding.UTF8, cancellationToken).ConfigureAwait(false);
                    if (requestMessage == null)
                    {
                        break;
                    }
                    ProcessMessage(requestMessage, messageHandler);
                }
                if (ws.State == WebSocketState.Open || ws.State == WebSocketState.CloseReceived)
                {
                    await closeFunction().ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException)
            {
                logger.Debug("WebSocket connection cancelled for {0}", httpContext.Request.Path);
            }
            catch (WebSocketException ex)
            {
                logger.Warn(ex, "WebSocket disconnected abruptly for {0}", httpContext.Request.Path);
            }
            finally
            {
                messageHandler.Close();
            }
        }

        private void ProcessMessage(string requestMessage, IMessageHandler messageHandler)
        {
            try
            {
                var message = messageReader.ReadString(requestMessage);
                messageHandler.Handle(message);
            }
            catch (Exception e)
            {
                logger.Warn(e, "Error while handling websocket message: " + requestMessage);
            }
        }
    }
}
