# TCP Chat

A simple console chat between two computers on the same local network, built in C# on top of raw TCP sockets. One instance runs as the **server**, the other as the **client**. Both sides can send messages at any time. Messages are filtered for banned words and saved to daily text files, which you can read or delete from the menu.

This started as a university coursework project and is a small example of `TcpListener`, `TcpClient`, streams, a background receive task and basic file I/O in .NET.

## Features

- One-to-one chat over TCP (server and client roles)
- **Both sides can send at any time**, with no waiting for the other's turn
- UTF-8 support, so Ukrainian and other non-Latin text works
- Banned-word filter (whole words, any case, punctuation allowed): `stupid!` becomes `*****!`
- Chat history saved automatically, one file per day
- Menu to view a chat, list all chats and delete a chat
- Default port `8888`, or any port from 1 to 65535
- Validated input: a wrong value asks again instead of crashing

## Tech stack

- C# / .NET 8
- `System.Net.Sockets` (`TcpListener`, `TcpClient`, `NetworkStream`)
- Visual Studio solution (`Chat.sln`), also builds with the .NET CLI

## Getting started

### Requirements

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- Two computers on the same network (or two terminals on one machine)

### Build and run

```bash
cd TCP_Chat
dotnet run --project Chat
```

Run it on both computers. Start the **server first**, then the client.

### Step by step

1. **Server:** choose `1. Server`, enter a port (`0` = default `8888`), then `1. Start chat`. The server prints every IPv4 address it can be reached on and waits for a client. Press **Esc** to cancel waiting.
2. **Client:** choose `2. Client`, enter the same port and the server's IP address (or host name), then `1. Start chat`. You should see `Connected to server`.
3. **Chatting:** type a message and press **Enter** to send it. Incoming messages appear above the line you are typing. Press **Esc** or type `/exit` to leave the chat and return to the menu.

If the client cannot connect within 5 seconds, it prints a message and returns to the menu.

### Menu

| Option | What it does |
| --- | --- |
| 1. Start chat | Starts the server or connects the client |
| 2. Show chat | Prints a saved chat. Enter the name as a date, `dd-MM-yyyy` |
| 3. Show all chats | Lists saved chats, oldest first |
| 4. Delete chat | Deletes a saved chat by name (date, without `.txt`) |
| 5. Stop program | Closes the connection and exits |
| 6. Clear console | Clears the screen |

## Chat history

Messages are saved to `ChatHistory/dd-MM-yyyy.txt`, relative to the folder you run the program from, one line per message:

```
2025-06-05 17:48:12 Server: Hello!
2025-06-05 17:48:20 Client: Hi, how are you?
```

Set the `CHAT_HISTORY_DIR` environment variable to use a different folder.

### Testing on one computer

Server and client both write to the history folder, so on one machine they would write into the same file and every message would appear twice. Give each its own folder:

```bash
# terminal 1 (server)
CHAT_HISTORY_DIR=./history-server dotnet run --project Chat

# terminal 2 (client): use 127.0.0.1 as the IP
CHAT_HISTORY_DIR=./history-client dotnet run --project Chat
```

On Windows PowerShell: `$env:CHAT_HISTORY_DIR = ".\history-server"` before `dotnet run`.

## How it works

Each side runs a `ChatSession`: a background task reads incoming lines from the network stream while the main thread reads keys from the console. This is what makes messaging asynchronous. Messages are sent as UTF-8 text lines. The sender masks banned words before sending, and the receiver masks them again, so history files on both sides contain filtered text.

## Project structure

```
TCP_Chat/
├── Chat.sln
├── Chat/
│   ├── Program.cs            # Entry point, role selection, main menu, input validation
│   ├── IChat.cs              # Interface shared by Server and Client
│   ├── Networking/
│   │   ├── Server.cs         # Listens for a client (TcpListener)
│   │   ├── Client.cs         # Connects to a server (TcpClient)
│   │   └── ChatSession.cs    # Live conversation: receive task + console input
│   ├── Storage/
│   │   └── WorkWithFiles.cs  # Base class: connection state and chat history (save, get, list, delete)
│   └── Models/
│       ├── Message.cs        # Message model + banned-word filter
│       └── Chat.cs           # A saved chat loaded from a history file
└── doc/                      # Diagrams from the original version
```

Folders are only for organisation: all classes share the `Chat` namespace, so moving a file between folders needs no code changes.

The diagrams in `doc/` show the original turn-based design. `ChatSession` was added later and is not in them.

## Known limitations

- **One client at a time.**
- **No encryption.** Traffic and history files are plain text. Do not use it for anything sensitive.
- **Local network only.** To chat over the internet you would need port forwarding or a VPN (for example Tailscale).
- **Basic console UI.** Very long messages that wrap across several lines can make the input line redraw imperfectly.
- The word filter is a fixed list in `Message.cs`.

## Roadmap

- [ ] Support multiple clients
- [ ] Encryption (for example `SslStream`)
- [ ] Easier connection outside the local network
- [ ] Unit tests for `Message` and the history methods

## License

No license file is included yet. Add one (for example MIT) if you want others to reuse the code.