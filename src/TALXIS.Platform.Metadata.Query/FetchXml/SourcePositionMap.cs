using System.Xml;
using System.Xml.Linq;

namespace TALXIS.Platform.Metadata.Query.FetchXml;

/// <summary>Turns positions in the text being read into positions in the file the text came from.</summary>
internal readonly struct SourcePositionMap
{
    private readonly string _filePath;
    private readonly int _startLine;
    private readonly int _startColumn;

    public SourcePositionMap(string? filePath, int startLine, int startColumn)
    {
        _filePath = filePath ?? string.Empty;
        _startLine = Math.Max(1, startLine);
        _startColumn = Math.Max(1, startColumn);
    }

    /// <summary>The first character of the text.</summary>
    public SourceLocation Start => Map(1, 1);

    /// <summary>Maps a 1-based line and column in the text; only the first line is shifted by the start column.</summary>
    public SourceLocation Map(int line, int column) =>
        new(_filePath, _startLine + line - 1, line == 1 ? _startColumn + column - 1 : column);

    /// <summary>Where a node starts, or null when it has no line information. For an XML attribute, that is its name.</summary>
    public SourceLocation? Of(XObject node) =>
        node is IXmlLineInfo info && info.HasLineInfo() ? Map(info.LineNumber, info.LinePosition) : null;

    /// <summary>
    /// Where an element starts. Line information points at its name; the element starts one column earlier, at its '&lt;'.
    /// The same holds for an <see cref="XmlReader"/> positioned on an element.
    /// </summary>
    public SourceLocation? ElementStart(IXmlLineInfo element) =>
        element.HasLineInfo() ? Map(element.LineNumber, Math.Max(1, element.LinePosition - 1)) : null;
}
