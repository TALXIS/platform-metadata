using System.Xml;

namespace TALXIS.Platform.Metadata.Query.FetchXml;

/// <summary>
/// XML whitespace: space, tab, carriage return and line feed. Other Unicode whitespace, such as a non-breaking space,
/// is content in XML, so it is content here too.
/// </summary>
internal static class XmlWhiteSpace
{
    private static readonly char[] Characters = { ' ', '\t', '\r', '\n' };

    public static bool Is(char c) => XmlConvert.IsWhitespaceChar(c);

    /// <summary>True when the text holds only XML whitespace, or nothing.</summary>
    public static bool IsAll(string text)
    {
        foreach (var c in text)
            if (!Is(c)) return false;
        return true;
    }

    public static string Trim(string text) => text.Trim(Characters);

    /// <summary>The text on one line: each run of XML whitespace becomes one space, and the ends are trimmed.</summary>
    public static string Collapse(string text) => string.Join(" ", text.Split(Characters, StringSplitOptions.RemoveEmptyEntries));
}
