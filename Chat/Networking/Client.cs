using System.Net.Sockets;

namespace Chat;

class Client : WorkWithFiles, IChat
{
    public string Host { get; }

    public Client(string host, int port = 0) : base(port)
    {
        Host = host;
    }

    public void StartChat()
    {
        EndChat(); // clean up any earlier session

        Console.WriteLine($"Connecting to {Host}:{Port}...");
        try
        {
            _client = new TcpClient();
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            _client.ConnectAsync(Host, Port, timeout.Token).AsTask().GetAwaiter().GetResult();
        }
        catch (Exception ex) when (ex is SocketException or OperationCanceledException or ArgumentException)
        {
            Console.WriteLine("Problem with connection. Check the IP address, the port and that the server is running.");
            EndChat();
            return;
        }

        try
        {
            _stream = _client.GetStream();
            IsConnected = true;
            Console.WriteLine("Connected to server");

            var chatName = TodayChatName();
            var session = new ChatSession(_stream, "Client", "Server", m => SaveMessage(chatName, m));
            session.Run();
        }
        catch (Exception ex) when (ex is SocketException or IOException or ObjectDisposedException)
        {
            Console.WriteLine($"Connection error: {ex.Message}");
        }
        finally
        {
            EndChat();
        }
    }
}
