using System.Xml;
using System.Xml.Linq;

namespace TALXIS.Platform.Metadata.Query.FetchXml;

/// <summary>Turns line information of the text being read into <see cref="SourceLocation"/>s with the file it came from.</summary>
internal readonly struct SourcePositionMap
{
    private readonly string _filePath;

    public SourcePositionMap(string? filePath)
    {
        _filePath = filePath ?? string.Empty;
    }

    /// <summary>The first character of the text.</summary>
    public SourceLocation Start => Map(1, 1);

    /// <summary>A 1-based line and column in the text.</summary>
    public SourceLocation Map(int line, int column) => new(_filePath, Math.Max(1, line), Math.Max(1, column));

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
