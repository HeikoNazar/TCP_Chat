namespace Chat;

/// <summary>A saved chat (one history file) loaded into memory.</summary>
class Chat
{
    public string Name { get; }

    public List<string> Messages { get; } = new();

    public Chat(string name)
    {
        Name = name;
    }

    public void AddMessage(string content)
    {
        Messages.Add(content);
    }
}
