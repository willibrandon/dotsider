using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;

namespace Dotsider.Website.Tests;

/// <summary>
/// Verifies the lifetime of a demo session against a real WebSocket pair.
/// </summary>
[TestClass]
public class DemoTerminalSessionTests
{
    /// <summary>Gets or sets the context of the running test.</summary>
    public required TestContext TestContext { get; set; }

    /// <summary>
    /// Verifies a client that starts the close handshake and leaves its connection up gets the
    /// server's answer, and that its session ends rather than running to the time limit.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task RunAsync_ClientClosesWebSocket_AnswersAndEndsSession()
    {
        var ct = TestContext.CancellationToken;
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        using var clientSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        var connect = clientSocket.ConnectAsync(listener.LocalEndpoint, ct).AsTask();
        using var serverSocket = await listener.AcceptSocketAsync(ct);
        await connect;

        await using var clientStream = new NetworkStream(clientSocket);
        await using var serverStream = new NetworkStream(serverSocket);
        using var client = WebSocket.CreateFromStream(clientStream, new WebSocketCreationOptions());
        using var server = WebSocket.CreateFromStream(serverStream, new WebSocketCreationOptions { IsServer = true });

        var session = DemoTerminalSession.RunAsync(server, SampleAssemblyHost.Instance.RichLibraryDll, ct);

        var buffer = new byte[4096];
        var first = await client.ReceiveAsync(buffer, ct);
        Assert.AreEqual(WebSocketMessageType.Text, first.MessageType);

        await client.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, null, ct);
        WebSocketReceiveResult received;
        do
        {
            received = await client.ReceiveAsync(buffer, ct);
        }
        while (received.MessageType != WebSocketMessageType.Close);

        Assert.AreEqual(WebSocketCloseStatus.NormalClosure, received.CloseStatus);
        await session.WaitAsync(ct);
    }
}
