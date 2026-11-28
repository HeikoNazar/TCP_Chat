using System.Globalization;
using System.Text.RegularExpressions;

namespace Chat;

class Message
{
    private static readonly string[] BannedWords = { "hitler", "дурень", "666", "stupid", "чорт" };
    private const string Mask = "*****";

    // Matches a banned word as a whole word (case-insensitive), even when it is
    // followed or preceded by punctuation, e.g. "stupid!" or "(666)".
    private static readonly Regex BannedRegex = new(
        @"(?<!\w)(" + string.Join("|", BannedWords.Select(Regex.Escape)) + @")(?!\w)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public DateTime Timestamp { get; }

    public string Sender { get; }

    public string Content { get; }

    public Message(string? content, string sender)
    {
        Timestamp = DateTime.Now;
        Sender = sender;
        Content = HideBannedWords(content);
    }

    public static string HideBannedWords(string? content)
    {
        if (string.IsNullOrEmpty(content))
        {
            return string.Empty;
        }
        return BannedRegex.Replace(content, Mask);
    }

    public override string ToString()
    {
        var time = Timestamp.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
        return $"{time} {Sender}: {Content}";
    }
}
