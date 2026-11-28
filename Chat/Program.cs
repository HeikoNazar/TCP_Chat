using System.Text;

namespace Chat;

class Program
{
    static void Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.InputEncoding = Encoding.UTF8;

        int role = AskNumber("Choose role:\n1. Server\n2. Client", 1, 2);
        int port = AskNumber($"Input port (0 = default {WorkWithFiles.DefaultPort})", 0, 65535);

        if (role == 1)
        {
            RunningRole(new Server(port));
        }
        else
        {
            string host = AskText("Input server IP address or host name");
            RunningRole(new Client(host, port));
        }
    }

    static void RunningRole(IChat role)
    {
        const string menu =
            "Choose option\n" +
            "1. Start chat\n" +
            "2. Show chat\n" +
            "3. Show all chats\n" +
            "4. Delete chat\n" +
            "5. Stop program\n" +
            "6. Clear console";

        bool isWorking = true;
        while (isWorking)
        {
            int choice = AskNumber(menu, 1, 6);
            switch (choice)
            {
                case 1:
                    role.StartChat();
                    break;
                case 2:
                    var chat = role.GetChat(AskText("Input chat name (format: dd-MM-yyyy)"));
                    if (chat != null)
                    {
                        foreach (var line in chat.Messages)
                        {
                            Console.WriteLine(line);
                        }
                    }
                    break;
                case 3:
                    var chats = role.GetAllChats();
                    if (chats.Length == 0)
                    {
                        Console.WriteLine("No chats in history");
                    }
                    foreach (var name in chats)
                    {
                        Console.WriteLine(name);
                    }
                    break;
                case 4:
                    role.DeleteChat(AskText("Input chat name (format: dd-MM-yyyy)"));
                    break;
                case 5:
                    isWorking = false;
                    role.EndChat();
                    break;
                case 6:
                    Console.Clear();
                    break;
            }
        }
    }

    // Keeps asking until the user enters a whole number in [min, max].
    static int AskNumber(string prompt, int min, int max)
    {
        while (true)
        {
            Console.WriteLine(prompt);
            var line = ReadLineOrExit();
            if (int.TryParse(line.Trim(), out int value) && value >= min && value <= max)
            {
                return value;
            }
            Console.WriteLine($"Please enter a number between {min} and {max}.");
        }
    }

    // Keeps asking until the user enters something non-empty.
    static string AskText(string prompt)
    {
        while (true)
        {
            Console.WriteLine(prompt);
            var line = ReadLineOrExit().Trim();
            if (line.Length > 0)
            {
                return line;
            }
            Console.WriteLine("Input cannot be empty.");
        }
    }

    // If the input stream is closed (Ctrl+D / Ctrl+Z), leave quietly instead of looping forever.
    static string ReadLineOrExit()
    {
        var line = Console.ReadLine();
        if (line == null)
        {
            Environment.Exit(0);
        }
        return line;
    }
}
