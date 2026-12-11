using NLog;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using XOutput.App.Devices.Input;
using XOutput.Common.Input;
using XOutput.DependencyInjection;
using XOutput.Serialization;
using XOutput.Websocket;
using XOutput.Websocket.Input;

namespace XOutput.App.Devices
{
    public class ServerInputBridge : IDisposable
    {
        private static readonly ILogger logger = LogManager.GetCurrentClassLogger();

        public bool IsConnected => websocketBaseUri != null;
        public Uri WebsocketBaseUri => websocketBaseUri;

        private readonly InputDeviceManager inputDeviceManager;
        private readonly MessageReader messageReader;
        private readonly MessageWriter messageWriter;
        private readonly WebSocketHelper webSocketHelper;
        private readonly ConcurrentDictionary<string, DeviceSession> sessions = new ConcurrentDictionary<string, DeviceSession>();
        private readonly SemaphoreSlim lifecycleLock = new SemaphoreSlim(1, 1);

        private Uri websocketBaseUri;
        private bool disposed;

        [ResolverMethod]
        public ServerInputBridge(
            InputDeviceManager inputDeviceManager,
            MessageReader messageReader,
            MessageWriter messageWriter,
            WebSocketHelper webSocketHelper)
        {
            this.inputDeviceManager = inputDeviceManager;
            this.messageReader = messageReader;
            this.messageWriter = messageWriter;
            this.webSocketHelper = webSocketHelper;

            this.inputDeviceManager.DeviceConnected += OnDeviceConnected;
            this.inputDeviceManager.DeviceDisconnected += OnDeviceDisconnected;
        }

        public static Uri BuildWebsocketBaseUri(Uri serverHttpBaseUri)
        {
            if (serverHttpBaseUri == null)
            {
                throw new ArgumentNullException(nameof(serverHttpBaseUri));
            }
            string scheme = serverHttpBaseUri.Scheme.Equals("https", StringComparison.OrdinalIgnoreCase) ? "wss" : "ws";
            var builder = new UriBuilder(serverHttpBaseUri)
            {
                Scheme = scheme,
                Path = "/websocket/",
                Query = string.Empty,
                Fragment = string.Empty,
            };
            return builder.Uri;
        }

        public static string GetServerDeviceId(IInputDevice device)
        {
            return $"{device.InputMethod}:{device.UniqueId}";
        }

        public async Task ConnectAsync(Uri serverHttpBaseUri, CancellationToken token = default)
        {
            var wsUri = BuildWebsocketBaseUri(serverHttpBaseUri);
            await lifecycleLock.WaitAsync(token).ConfigureAwait(false);
            try
            {
                await DisconnectInternalAsync().ConfigureAwait(false);
                websocketBaseUri = wsUri;
                var allDevices = inputDeviceManager.GetInputDevices()
                    .SelectMany(h => h.GetInputDevices())
                    .ToList();
                foreach (var device in allDevices)
                {
                    await AttachDeviceInternalAsync(device, token).ConfigureAwait(false);
                }
                logger.Info($"ServerInputBridge connected to {wsUri} with {sessions.Count} active input device(s)");
            }
            finally
            {
                lifecycleLock.Release();
            }
        }

        public async Task DisconnectAsync()
        {
            await lifecycleLock.WaitAsync().ConfigureAwait(false);
            try
            {
                await DisconnectInternalAsync().ConfigureAwait(false);
            }
            finally
            {
                lifecycleLock.Release();
            }
        }

        private async Task DisconnectInternalAsync()
        {
            websocketBaseUri = null;
            var keys = sessions.Keys.ToList();
            foreach (var key in keys)
            {
                if (sessions.TryRemove(key, out var session))
                {
                    await session.CloseAndDisposeAsync().ConfigureAwait(false);
                }
            }
        }

        private void OnDeviceConnected(object sender, DeviceConnectedEventArgs e)
        {
            if (e?.Device == null || websocketBaseUri == null)
            {
                return;
            }
            _ = Task.Run(async () =>
            {
                await lifecycleLock.WaitAsync().ConfigureAwait(false);
                try
                {
                    if (websocketBaseUri != null)
                    {
                        await AttachDeviceInternalAsync(e.Device, CancellationToken.None).ConfigureAwait(false);
                    }
                }
                catch (Exception ex)
                {
                    logger.Warn(ex, $"Failed to bridge newly connected device {e.Device.DisplayName}");
                }
                finally
                {
                    lifecycleLock.Release();
                }
            });
        }

        private void OnDeviceDisconnected(object sender, DeviceDisconnectedEventArgs e)
        {
            if (e?.Device == null)
            {
                return;
            }
            string key = GetServerDeviceId(e.Device);
            if (sessions.TryRemove(key, out var session))
            {
                _ = Task.Run(() => session.CloseAndDisposeAsync());
            }
        }

        private async Task AttachDeviceInternalAsync(IInputDevice device, CancellationToken token)
        {
            if (websocketBaseUri == null || device == null)
            {
                return;
            }
            string key = GetServerDeviceId(device);
            if (sessions.TryRemove(key, out var existing))
            {
                await existing.CloseAndDisposeAsync().ConfigureAwait(false);
            }

            if (!device.Running && (device.InputMethod == InputDeviceMethod.DirectInput || device.InputMethod == InputDeviceMethod.RawInput))
            {
                try
                {
                    device.Start();
                }
                catch (Exception ex)
                {
                    logger.Warn(ex, $"Failed to auto-start input device {device.DisplayName} for server bridge");
                }
            }

            var client = new InputDeviceClient(messageReader, messageWriter, webSocketHelper, websocketBaseUri);
            var details = new InputDeviceDetailsRequest
            {
                Id = key,
                Name = device.DisplayName,
                HardwareId = device.HardwareID,
                InputApi = device.InputMethod.ToString(),
                Sources = device.Sources.Select(s => new InputDeviceSource
                {
                    Id = s.Offset,
                    Name = s.DisplayName,
                    Type = s.Type.ToString(),
                }).ToList(),
                Targets = device.ForceFeedbacks.Select(t => new InputDeviceTarget
                {
                    Id = t.Offset,
                    Name = t.DisplayName,
                    Type = "ForceFeedback",
                }).ToList(),
            };

            try
            {
                await client.ConnectAsync(details).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                logger.Warn(ex, $"Failed to connect InputDeviceClient for {device.DisplayName} to {websocketBaseUri}");
                client.Dispose();
                return;
            }

            var session = new DeviceSession(key, device, client, () =>
            {
                sessions.TryRemove(key, out _);
            });
            sessions[key] = session;
            await session.SendInitialSnapshotAsync().ConfigureAwait(false);
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }
            inputDeviceManager.DeviceConnected -= OnDeviceConnected;
            inputDeviceManager.DeviceDisconnected -= OnDeviceDisconnected;
            try
            {
                DisconnectAsync().GetAwaiter().GetResult();
            }
            catch (Exception ex)
            {
                logger.Debug(ex, "Error during ServerInputBridge dispose");
            }
            lifecycleLock.Dispose();
            disposed = true;
        }

        private sealed class DeviceSession
        {
            private readonly string key;
            private readonly IInputDevice device;
            private readonly InputDeviceClient client;
            private readonly Action onDisconnected;
            private int closed;

            public DeviceSession(string key, IInputDevice device, InputDeviceClient client, Action onDisconnected)
            {
                this.key = key;
                this.device = device;
                this.client = client;
                this.onDisconnected = onDisconnected;

                this.device.InputChanged += OnInputChanged;
                this.client.ForceFeedbackReceived += OnForceFeedbackReceived;
                this.client.Disconnected += OnClientDisconnected;
            }

            public Task SendInitialSnapshotAsync()
            {
                var snapshot = device.Sources
                    .Select(s => new InputDeviceSourceValue { Id = s.Offset, Value = s.GetValue() })
                    .ToList();
                if (snapshot.Count == 0)
                {
                    return Task.CompletedTask;
                }
                return client.SendInputAsync(new InputDeviceInputRequest { Inputs = snapshot });
            }

            private void OnInputChanged(object sender, DeviceInputChangedEventArgs e)
            {
                if (Volatile.Read(ref closed) != 0 || !client.Connected)
                {
                    return;
                }
                var values = e.ChangedValues
                    .Select(s => new InputDeviceSourceValue { Id = s.Offset, Value = s.GetValue() })
                    .ToList();
                if (values.Count == 0)
                {
                    return;
                }
                _ = client.SendInputAsync(new InputDeviceInputRequest { Inputs = values }).ContinueWith(
                    t => logger.Debug(t.Exception, $"Failed to send input update for {key}"),
                    TaskContinuationOptions.OnlyOnFaulted);
            }

            private void OnForceFeedbackReceived(object sender, InputDeviceFeedbackReceivedEventArgs e)
            {
                if (e?.ForceFeedbacks == null)
                {
                    return;
                }
                foreach (var targetValue in e.ForceFeedbacks)
                {
                    var target = device.FindTarget(targetValue.Id);
                    if (target != null)
                    {
                        target.Value = Math.Clamp(targetValue.Value, 0.0, 1.0);
                    }
                }
            }

            private void OnClientDisconnected(object sender, EventArgs e)
            {
                if (Interlocked.Exchange(ref closed, 1) == 0)
                {
                    device.InputChanged -= OnInputChanged;
                    client.ForceFeedbackReceived -= OnForceFeedbackReceived;
                    client.Disconnected -= OnClientDisconnected;
                    onDisconnected?.Invoke();
                    client.Dispose();
                }
            }

            public async Task CloseAndDisposeAsync()
            {
                if (Interlocked.Exchange(ref closed, 1) == 0)
                {
                    device.InputChanged -= OnInputChanged;
                    client.ForceFeedbackReceived -= OnForceFeedbackReceived;
                    client.Disconnected -= OnClientDisconnected;
                    await client.CloseAsync().ConfigureAwait(false);
                    client.Dispose();
                }
            }
        }
    }
}
