using System;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace XOutput.Websocket
{
    public class WebSocketHelper
    {
        public WebSocketHelper()
        {

        }

        public async Task<string> ReadStringAsync(System.Net.WebSockets.WebSocket websocket, Encoding encoding, CancellationToken cancellationToken)
        {
            var data = await ReadBytesAsync(websocket, cancellationToken);
            if (data == null)
            {
                return null;
            }
            return encoding.GetString(data);
        }

        public async Task<byte[]> ReadBytesAsync(System.Net.WebSockets.WebSocket websocket, CancellationToken cancellationToken)
        {
            WebSocketReceiveResult result;
            var buffer = new byte[8192];
            using var stream = new MemoryStream();
            do
            {
                result = await websocket.ReceiveAsync(new ArraySegment<byte>(buffer), cancellationToken).ConfigureAwait(false);
                if (result.MessageType == WebSocketMessageType.Close || result.CloseStatus != null)
                {
                    return null;
                }
                if (result.Count > 0)
                {
                    stream.Write(buffer, 0, result.Count);
                }
            }
            while (!result.EndOfMessage);

            return stream.ToArray();
        }

        public Task SendStringAsync(System.Net.WebSockets.WebSocket websocket, string message, Encoding encoding, CancellationToken cancellationToken)
        {
            return SendBytesAsync(websocket, encoding.GetBytes(message), cancellationToken);
        }

        public async Task SendBytesAsync(System.Net.WebSockets.WebSocket websocket, byte[] data, CancellationToken cancellationToken)
        {
            if (websocket.CloseStatus == null)
            {
                ArraySegment<byte> buffer = new ArraySegment<byte>(data);
                await websocket.SendAsync(buffer, WebSocketMessageType.Text, true, cancellationToken);
            }
        }
    }
}
