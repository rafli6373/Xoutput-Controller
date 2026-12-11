using NLog;
using System;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using XOutput.Serialization;
using XOutput.Websocket.Common;

namespace XOutput.Websocket
{
    public abstract class WebsocketJsonClient : IDisposable
    {
        private static readonly ILogger logger = LogManager.GetCurrentClassLogger();

        public event EventHandler Disconnected;
        public bool Connected => started && client.State == WebSocketState.Open;

        protected readonly MessageReader messageReader;
        protected readonly MessageWriter messageWriter;
        protected readonly WebSocketHelper webSocketHelper;
        protected readonly ClientWebSocket client;
        protected readonly Uri baseUri;

        private readonly SemaphoreSlim sendLock = new SemaphoreSlim(1, 1);
        private CancellationTokenSource receiveCts;
        private Task receiveTask;
        private bool started = false;
        private bool disposed = false;

        protected WebsocketJsonClient(MessageReader messageReader, MessageWriter messageWriter, WebSocketHelper webSocketHelper, Uri baseUri)
            : this(messageReader, messageWriter, webSocketHelper, baseUri, new ClientWebSocket())
        {
        }

        protected WebsocketJsonClient(MessageReader messageReader, MessageWriter messageWriter, WebSocketHelper webSocketHelper, Uri baseUri, ClientWebSocket client)
        {
            this.messageReader = messageReader;
            this.messageWriter = messageWriter;
            this.webSocketHelper = webSocketHelper;
            this.baseUri = baseUri;
            this.client = client;
        }

        protected async Task ConnectAsync(string path, CancellationToken token = default)
        {
            if (started)
            {
                return;
            }
            string baseStr = baseUri.ToString().TrimEnd('/');
            string relPath = (path ?? string.Empty).TrimStart('/');
            var targetUri = new Uri($"{baseStr}/{relPath}");
            await client.ConnectAsync(targetUri, token).ConfigureAwait(false);
            started = true;
            receiveCts = new CancellationTokenSource();
            receiveTask = Task.Run(() => ReceiveLoopAsync(receiveCts.Token));
        }

        public async Task CloseAsync(CancellationToken token = default)
        {
            if (!started)
            {
                return;
            }
            started = false;
            try
            {
                receiveCts?.Cancel();
                if (client.State == WebSocketState.Open || client.State == WebSocketState.CloseReceived)
                {
                    await sendLock.WaitAsync(token).ConfigureAwait(false);
                    try
                    {
                        if (client.State == WebSocketState.Open || client.State == WebSocketState.CloseReceived)
                        {
                            await client.CloseAsync(WebSocketCloseStatus.NormalClosure, "Client closing", token).ConfigureAwait(false);
                        }
                    }
                    finally
                    {
                        sendLock.Release();
                    }
                }
            }
            catch (Exception ex)
            {
                logger.Debug(ex, "Error while closing websocket client");
            }
            if (receiveTask != null)
            {
                try
                {
                    await receiveTask.ConfigureAwait(false);
                }
                catch (Exception)
                {
                }
                receiveTask = null;
            }
        }

        protected async Task SendAsync<T>(T message, CancellationToken token = default) where T : MessageBase
        {
            if (!Connected)
            {
                return;
            }
            await sendLock.WaitAsync(token).ConfigureAwait(false);
            try
            {
                if (client.State == WebSocketState.Open)
                {
                    await webSocketHelper.SendStringAsync(client, messageWriter.GetString(message), Encoding.UTF8, token).ConfigureAwait(false);
                }
            }
            finally
            {
                sendLock.Release();
            }
        }

        private async Task ReceiveLoopAsync(CancellationToken token)
        {
            try
            {
                while (!token.IsCancellationRequested && client.State == WebSocketState.Open)
                {
                    string data = await webSocketHelper.ReadStringAsync(client, Encoding.UTF8, token).ConfigureAwait(false);
                    if (data == null)
                    {
                        break;
                    }
                    var message = messageReader.ReadString(data);
                    if (message == null)
                    {
                        continue;
                    }
                    if (message is DebugRequest debugRequest)
                    {
                        logger.Debug(debugRequest.Data);
                    }
                    else if (message is PingRequest pingRequest)
                    {
                        await SendAsync(new PongResponse { Timestamp = pingRequest.Timestamp }, token).ConfigureAwait(false);
                    }
                    else if (message is PongResponse pongResponse)
                    {
                        logger.Debug(() => $"Delay is {DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - pongResponse.Timestamp} ms");
                    }
                    else
                    {
                        ProcessMessage(message);
                    }
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                logger.Warn(ex, "WebSocket client receive loop terminated with error");
            }
            finally
            {
                started = false;
                Disconnected?.Invoke(this, EventArgs.Empty);
            }
        }

        protected abstract void ProcessMessage(MessageBase message);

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
                try
                {
                    receiveCts?.Cancel();
                }
                catch (ObjectDisposedException)
                {
                }
                receiveCts?.Dispose();
                client?.Dispose();
                sendLock?.Dispose();
            }
            disposed = true;
        }
    }
}
