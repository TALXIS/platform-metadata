using System.Xml;
using System.Xml.Linq;

namespace TALXIS.Platform.Metadata.Serialization.Xml;

/// <summary>
/// What a host element such as a saved query's <c>&lt;fetchxml&gt;</c> holds, as the file stores it: nested markup with
/// its root element, or character content (CDATA sections and escaped text) with a map from positions in that text back
/// to the file. <see cref="EmbeddedXmlContent"/> reads and writes the same content.
/// </summary>
internal sealed class EmbeddedXmlDocument
{
    private readonly IReadOnlyList<XText> _pieces;
    private readonly int[] _pieceStarts;
    // For each piece, the offsets within it just after each line break.
    private readonly List<int>[] _pieceLineEnds;
    // Offsets in Text where each line starts.
    private readonly List<int> _lineStarts = new() { 0 };

    /// <param name="content">The host's content without the indentation around it; see <see cref="EmbeddedXmlContent"/>.</param>
    internal EmbeddedXmlDocument(IReadOnlyList<XNode> content)
    {
        Root = content.OfType<XElement>().FirstOrDefault();
        Stray = Root == null
            ? Array.Empty<XNode>()
            : content.Where(node => (node is XElement && node != Root) || IsContentText(node)).ToList();

        _pieces = Root == null ? content.OfType<XText>().ToList() : Array.Empty<XText>(); // XCData derives from XText
        _pieceStarts = new int[_pieces.Count];
        _pieceLineEnds = new List<int>[_pieces.Count];
        var text = new System.Text.StringBuilder();
        for (var i = 0; i < _pieces.Count; i++)
        {
            _pieceStarts[i] = text.Length;
            _pieceLineEnds[i] = new List<int>();
            var value = _pieces[i].Value;
            for (var j = 0; j < value.Length; j++)
            {
                if (!IsLineBreak(value, ref j)) continue;
                _pieceLineEnds[i].Add(j + 1);
                _lineStarts.Add(text.Length + j + 1);
            }

            text.Append(value);
        }

        Text = text.ToString();
    }

    /// <summary>The root element of nested markup, or null when the host holds character content or nothing.</summary>
    public XElement? Root { get; }

    /// <summary>
    /// With nested markup, what stands next to <see cref="Root"/> and makes the content more than one document: another
    /// element, a CDATA section or text other than XML whitespace. Comments and processing instructions are not stray.
    /// </summary>
    public IReadOnlyList<XNode> Stray { get; }

    /// <summary>Without nested markup, the CDATA sections and escaped text joined; empty when the host holds nothing.</summary>
    public string Text { get; }

    /// <summary>
    /// Moves a position in <see cref="Text"/> to the file: exact within a CDATA section, and in escaped text off by the
    /// extra characters of the escapes before it on its line. Returns the position unchanged when the file position is
    /// not known, or is the whole text. Line breaks are indexed once, so each position costs two binary searches.
    /// </summary>
    public SourceLocation Locate(SourceLocation positionInText)
    {
        if (_pieces.Count == 0 || positionInText.Line is not { } lineInText) return positionInText;

        var line = Math.Min(Math.Max(lineInText, 1), _lineStarts.Count);
        var offset = Math.Min(Math.Max(_lineStarts[line - 1] + (positionInText.Column ?? 1) - 1, 0), Text.Length);

        // The last piece starting at or before the offset: at a boundary that is the later piece, as the text continues there.
        var piece = LastAtOrBefore(_pieceStarts, offset);
        IXmlLineInfo start = _pieces[piece];
        if (!start.HasLineInfo()) return positionInText;

        // A text node's position is where its text starts, after "<![CDATA[" for a CDATA section.
        var local = Math.Min(offset - _pieceStarts[piece], _pieces[piece].Value.Length);
        var lineEnds = _pieceLineEnds[piece];
        var breaks = CountAtOrBefore(lineEnds, local);
        var column = breaks == 0 ? start.LinePosition + local : local - lineEnds[breaks - 1] + 1;
        return new SourceLocation(positionInText.FilePath, start.LineNumber + breaks, column);
    }

    /// <summary>A CDATA section, or text other than XML whitespace: content that is not markup.</summary>
    internal static bool IsContentText(XNode node) =>
        node is XCData || (node is XText text && !text.Value.All(XmlConvert.IsWhitespaceChar));

    // Index of the last start at or before value; starts are ascending (equal for empty pieces) and starts[0] is 0.
    private static int LastAtOrBefore(int[] starts, int value)
    {
        int low = 0, high = starts.Length - 1;
        while (low < high)
        {
            var middle = low + (high - low + 1) / 2;
            if (starts[middle] <= value) low = middle;
            else high = middle - 1;
        }

        return low;
    }

    // How many of the ascending values are at or before value.
    private static int CountAtOrBefore(List<int> values, int value)
    {
        int low = 0, high = values.Count;
        while (low < high)
        {
            var middle = low + (high - low) / 2;
            if (values[middle] <= value) low = middle + 1;
            else high = middle;
        }

        return low;
    }

    // Counts CRLF, CR and LF as one line break each, as XmlReader does; leaves index on the break's last character.
    private static bool IsLineBreak(string text, ref int index)
    {
        if (text[index] == '\n') return true;
        if (text[index] != '\r') return false;
        if (index + 1 < text.Length && text[index + 1] == '\n') index++;
        return true;
    }
}
