using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using XOutput.Configuration;
using XOutput.Websocket;

namespace XOutput.CoreTests.Reliability
{
    internal class ChunkedTestWebSocket : System.Net.WebSockets.WebSocket
    {
        private readonly byte[][] chunks;
        private int index;

        public ChunkedTestWebSocket(params byte[][] chunks)
        {
            this.chunks = chunks;
        }

        public override WebSocketCloseStatus? CloseStatus => null;
        public override string CloseStatusDescription => null;
        public override WebSocketState State => WebSocketState.Open;
        public override string SubProtocol => null;
        public override void Abort() { }
        public override Task CloseAsync(WebSocketCloseStatus closeStatus, string statusDescription, CancellationToken cancellationToken) => Task.CompletedTask;
        public override Task CloseOutputAsync(WebSocketCloseStatus closeStatus, string statusDescription, CancellationToken cancellationToken) => Task.CompletedTask;
        public override void Dispose() { }
        public override Task SendAsync(ArraySegment<byte> buffer, WebSocketMessageType messageType, bool endOfMessage, CancellationToken cancellationToken) => Task.CompletedTask;

        public override Task<WebSocketReceiveResult> ReceiveAsync(ArraySegment<byte> buffer, CancellationToken cancellationToken)
        {
            var chunk = chunks[index++];
            Array.Copy(chunk, 0, buffer.Array, buffer.Offset, chunk.Length);
            bool endOfMessage = index >= chunks.Length;
            return Task.FromResult(new WebSocketReceiveResult(chunk.Length, WebSocketMessageType.Text, endOfMessage));
        }
    }

    internal class SampleConfig : ConfigurationBase
    {
        public string Value { get; set; }
    }

    [TestClass]
    public class CoreReliabilityTests
    {
        [TestMethod]
        public async Task WebSocketHelperReassemblesMultiFrameMessagesTest()
        {
            string part1 = new string('A', 6000);
            string part2 = new string('B', 6000);
            string part3 = new string('C', 2000);
            string expected = part1 + part2 + part3;

            var ws = new ChunkedTestWebSocket(
                Encoding.UTF8.GetBytes(part1),
                Encoding.UTF8.GetBytes(part2),
                Encoding.UTF8.GetBytes(part3));

            var helper = new WebSocketHelper();
            string actual = await helper.ReadStringAsync(ws, Encoding.UTF8, CancellationToken.None);

            Assert.AreEqual(expected.Length, actual.Length);
            Assert.AreEqual(expected, actual);
        }

        [TestMethod]
        public void ConfigurationManagerRecoversFromCorruptedJsonTest()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "xoutput-cfg-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            try
            {
                string configBasePath = Path.Combine(tempDir, "broken");
                string jsonPath = configBasePath + ".json";
                File.WriteAllText(jsonPath, "{ this is corrupted json");

                var manager = new JsonConfigurationManager();
                var loaded = manager.Load(configBasePath, () => new SampleConfig { Value = "recovered" });

                Assert.IsNotNull(loaded);
                Assert.AreEqual("recovered", loaded.Value);
                Assert.IsTrue(File.Exists(jsonPath + ".corrupt"));
            }
            finally
            {
                if (Directory.Exists(tempDir))
                {
                    Directory.Delete(tempDir, true);
                }
            }
        }
    }
}
