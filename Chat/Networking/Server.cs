using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace Chat;

class Server : WorkWithFiles, IChat
{
    private TcpListener? _listener;

    public Server(int port = 0) : base(port)
    {
    }

    public void StartChat()
    {
        EndChat(); // clean up any earlier session

        var listener = new TcpListener(IPAddress.Any, Port);
        try
        {
            listener.Start();
        }
        catch (SocketException ex)
        {
            Console.WriteLine($"Could not start the server on port {Port}: {ex.Message}");
            return;
        }
        _listener = listener;

        Console.WriteLine($"Server is running on port {Port}. Clients can connect using:");
        foreach (var address in GetLocalIPv4Addresses())
        {
            Console.WriteLine($"  {address}:{Port}");
        }
        Console.WriteLine("Waiting for a client... (press Esc to cancel)");

        if (!WaitForClient(listener))
        {
            Console.WriteLine("Cancelled.");
            EndChat();
            return;
        }

        try
        {
            _client = listener.AcceptTcpClient();
            listener.Stop(); // only one client at a time: free the port
            _stream = _client.GetStream();
            IsConnected = true;
            Console.WriteLine($"Client connected: {_client.Client.RemoteEndPoint}");

            var chatName = TodayChatName();
            var session = new ChatSession(_stream, "Server", "Client", m => SaveMessage(chatName, m));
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

    public override void EndChat()
    {
        base.EndChat();
        _listener?.Stop();
        _listener = null;
    }

    // Waits until a client is trying to connect. Returns false if the user pressed Esc.
    private static bool WaitForClient(TcpListener listener)
    {
        while (!listener.Pending())
        {
            if (!Console.IsInputRedirected && Console.KeyAvailable
                && Console.ReadKey(intercept: true).Key == ConsoleKey.Escape)
            {
                return false;
            }
            Thread.Sleep(100);
        }
        return true;
    }

    private static IEnumerable<IPAddress> GetLocalIPv4Addresses()
    {
        return NetworkInterface.GetAllNetworkInterfaces()
            .Where(n => n.OperationalStatus == OperationalStatus.Up
                     && n.NetworkInterfaceType != NetworkInterfaceType.Loopback)
            .SelectMany(n => n.GetIPProperties().UnicastAddresses)
            .Select(a => a.Address)
            .Where(a => a.AddressFamily == AddressFamily.InterNetwork);
    }
}
