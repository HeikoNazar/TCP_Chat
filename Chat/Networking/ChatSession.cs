using System.Net.Sockets;
using System.Text;

namespace Chat;

/// <summary>
/// One live conversation over an open connection. Both the server and the
/// client use it, so incoming and outgoing messages work the same way on both
/// sides: a background task receives messages while the main thread reads
/// what the user types, so either side can send at any time.
/// </summary>
class ChatSession
{
    private const string Prompt = "> ";

    private readonly NetworkStream _stream;
    private readonly string _localName;
    private readonly string _remoteName;
    private readonly Action<Message> _save;
    private readonly object _consoleLock = new();
    private readonly StringBuilder _input = new();
    private volatile bool _remoteClosed;

    public ChatSession(NetworkStream stream, string localName, string remoteName, Action<Message> save)
    {
        _stream = stream;
        _localName = localName;
        _remoteName = remoteName;
        _save = save;
    }

    private static bool CanUseConsoleTricks => !Console.IsInputRedirected && !Console.IsOutputRedirected;

    public void Run()
    {
        var utf8 = new UTF8Encoding(false);
        using var reader = new StreamReader(_stream, utf8, false, 1024, leaveOpen: true);
        using var writer = new StreamWriter(_stream, utf8, 1024, leaveOpen: true) { AutoFlush = true };
        using var cts = new CancellationTokenSource();

        var receiveTask = Task.Run(() => ReceiveLoopAsync(reader, cts.Token));

        PrintLine("* Chat started. Type a message and press Enter. Press Esc or type /exit to leave.");

        try
        {
            if (CanUseConsoleTricks)
            {
                InteractiveInputLoop(writer);
            }
            else
            {
                RedirectedInputLoop(writer);
            }
        }
        finally
        {
            cts.Cancel();
            try
            {
                receiveTask.Wait(TimeSpan.FromSeconds(1));
            }
            catch (AggregateException)
            {
            }
        }

        Console.WriteLine();
        Console.WriteLine("Chat ended.");
    }

    private async Task ReceiveLoopAsync(StreamReader reader, CancellationToken token)
    {
        try
        {
            while (!token.IsCancellationRequested)
            {
                string? line = await reader.ReadLineAsync(token);
                if (line == null)
                {
                    break; // the other side closed the connection
                }

                var message = new Message(line, _remoteName);
                _save(message);
                PrintLine(message.ToString());
            }
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (ObjectDisposedException)
        {
            return;
        }
        catch (IOException)
        {
            // connection lost: handled below
        }

        if (!token.IsCancellationRequested)
        {
            _remoteClosed = true;
            PrintLine($"* {_remoteName} disconnected.");
        }
    }

    private void InteractiveInputLoop(StreamWriter writer)
    {
        while (!_remoteClosed)
        {
            if (!Console.KeyAvailable)
            {
                Thread.Sleep(30);
                continue;
            }

            var key = Console.ReadKey(intercept: true);
            lock (_consoleLock)
            {
                if (key.Key == ConsoleKey.Escape)
                {
                    return;
                }

                if (key.Key == ConsoleKey.Enter)
                {
                    var text = _input.ToString().Trim();
                    _input.Clear();

                    if (text.Length == 0)
                    {
                        RedrawPrompt();
                        continue;
                    }
                    if (text.Equals("/exit", StringComparison.OrdinalIgnoreCase))
                    {
                        return;
                    }
                    if (!SendMessage(writer, text))
                    {
                        return;
                    }
                }
                else if (key.Key == ConsoleKey.Backspace)
                {
                    if (_input.Length > 0)
                    {
                        _input.Length--;
                        RedrawPrompt();
                    }
                }
                else if (!char.IsControl(key.KeyChar))
                {
                    _input.Append(key.KeyChar);
                    Console.Write(key.KeyChar);
                }
            }
        }
    }

    // Used when input is piped (no key presses available): read whole lines.
    private void RedirectedInputLoop(StreamWriter writer)
    {
        string? line;
        while (!_remoteClosed && (line = Console.ReadLine()) != null)
        {
            var text = line.Trim();
            if (text.Length == 0)
            {
                continue;
            }
            if (text.Equals("/exit", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }
            if (!SendMessage(writer, text))
            {
                return;
            }
        }
    }

    private bool SendMessage(StreamWriter writer, string text)
    {
        var message = new Message(text, _localName); // banned words are masked before sending
        try
        {
            writer.WriteLine(message.Content);
        }
        catch (Exception ex) when (ex is IOException or ObjectDisposedException)
        {
            _remoteClosed = true;
            PrintLine($"* {_remoteName} disconnected.");
            return false;
        }

        _save(message);
        PrintLine(message.ToString());
        return true;
    }

    // Prints a line above the prompt without destroying what the user is typing.
    private void PrintLine(string line)
    {
        lock (_consoleLock)
        {
            if (CanUseConsoleTricks)
            {
                ClearCurrentLine();
            }
            Console.WriteLine(line);
            Console.Write(Prompt + _input);
        }
    }

    private void RedrawPrompt()
    {
        ClearCurrentLine();
        Console.Write(Prompt + _input);
    }

    private static void ClearCurrentLine()
    {
        var width = Math.Max(Console.BufferWidth - 1, 1);
        Console.Write("\r" + new string(' ', width) + "\r");
    }
}
