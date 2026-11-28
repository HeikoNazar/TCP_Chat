namespace Chat;

interface IChat
{
    void StartChat();

    Chat? GetChat(string chatName);

    void DeleteChat(string chatName);

    void EndChat();

    string[] GetAllChats();
}
