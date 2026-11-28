using System.Globalization;
using System.Net.Sockets;
using System.Text;

namespace Chat;

/// <summary>
/// Shared base for Server and Client: connection state plus everything
/// related to chat history files.
/// </summary>
abstract class WorkWithFiles
{
    public const int DefaultPort = 8888;

    private const string DateFormat = "dd-MM-yyyy";

    // Folder can be changed with the CHAT_HISTORY_DIR environment variable.
    protected static readonly string ChatsFolder =
        Path.GetFullPath(Environment.GetEnvironmentVariable("CHAT_HISTORY_DIR") ?? "ChatHistory");

    private static readonly object FileLock = new();

    protected TcpClient? _client;
    protected NetworkStream? _stream;

    public int Port { get; }

    public bool IsConnected { get; protected set; }

    protected WorkWithFiles(int port)
    {
        Port = port == 0 ? DefaultPort : port;
    }

    protected static string TodayChatName()
    {
        return DateTime.Now.ToString(DateFormat, CultureInfo.InvariantCulture);
    }

    private static bool IsValidChatName(string? name)
    {
        return !string.IsNullOrWhiteSpace(name)
            && name == Path.GetFileName(name)
            && name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0;
    }

    private static string PathFor(string chatName)
    {
        return Path.Combine(ChatsFolder, chatName + ".txt");
    }

    protected static void SaveMessage(string chatName, Message message)
    {
        try
        {
            lock (FileLock)
            {
                Directory.CreateDirectory(ChatsFolder);
                File.AppendAllText(PathFor(chatName), message + Environment.NewLine, Encoding.UTF8);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Console.WriteLine($"Warning: could not save message to history ({ex.Message})");
        }
    }

    public void DeleteChat(string chatName)
    {
        if (!IsValidChatName(chatName))
        {
            Console.WriteLine($"Invalid chat name. Use the format {DateFormat}.");
            return;
        }

        var filePath = PathFor(chatName);
        if (File.Exists(filePath))
        {
            File.Delete(filePath);
            Console.WriteLine($"Chat {chatName} deleted");
        }
        else
        {
            Console.WriteLine($"No chat with {chatName} name");
        }
    }

    public Chat? GetChat(string chatName)
    {
        if (!IsValidChatName(chatName))
        {
            Console.WriteLine($"Invalid chat name. Use the format {DateFormat}.");
            return null;
        }

        var path = PathFor(chatName);
        if (!File.Exists(path))
        {
            Console.WriteLine($"No chat with {chatName} name");
            return null;
        }

        var chat = new Chat(chatName);
        foreach (var line in File.ReadLines(path, Encoding.UTF8))
        {
            chat.AddMessage(line);
        }
        return chat;
    }

    /// <summary>Names of saved chats (without ".txt"), oldest first. Empty if there are none.</summary>
    public string[] GetAllChats()
    {
        if (!Directory.Exists(ChatsFolder))
        {
            return Array.Empty<string>();
        }

        return Directory.GetFiles(ChatsFolder, "*.txt")
            .Select(file => Path.GetFileNameWithoutExtension(file))
            .OrderBy(name => DateTime.TryParseExact(name, DateFormat, CultureInfo.InvariantCulture,
                                                    DateTimeStyles.None, out var date)
                                ? date
                                : DateTime.MaxValue)
            .ThenBy(name => name)
            .ToArray();
    }

    /// <summary>Closes the connection. Safe to call several times.</summary>
    public virtual void EndChat()
    {
        IsConnected = false;
        _stream?.Dispose();
        _client?.Dispose();
        _stream = null;
        _client = null;
    }
}
