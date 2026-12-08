using System.Xml;
using System.Xml.Linq;

namespace TALXIS.Platform.Metadata.Validation;

/// <summary>
/// Maps positions in text joined from several text nodes, such as a saved query's CDATA sections and escaped text with
/// comments between them, back to the file. Each node is mapped from its own start, so a position is exact within a CDATA
/// section. In escaped text a column on a line with escapes before it is off by the escapes' extra characters.
/// </summary>
/// <remarks>
/// Line breaks are indexed once, so moving a diagnostic costs two binary searches however many diagnostics the text has.
/// </remarks>
internal sealed class EmbeddedTextPositions
{
    private readonly IReadOnlyList<XText> _pieces;
    private readonly int[] _pieceStarts;
    // For each piece, the offsets within it just after each line break.
    private readonly List<int>[] _pieceLineEnds;
    // Offsets in the joined text where each line starts.
    private readonly List<int> _lineStarts = new() { 0 };
    private readonly int _length;

    public EmbeddedTextPositions(IReadOnlyList<XText> pieces)
    {
        _pieces = pieces;
        _pieceStarts = new int[pieces.Count];
        _pieceLineEnds = new List<int>[pieces.Count];
        var offset = 0;
        for (var i = 0; i < pieces.Count; i++)
        {
            _pieceStarts[i] = offset;
            _pieceLineEnds[i] = new List<int>();
            var value = pieces[i].Value;
            for (var j = 0; j < value.Length; j++)
            {
                if (!IsLineBreak(value, ref j)) continue;
                _pieceLineEnds[i].Add(j + 1);
                _lineStarts.Add(offset + j + 1);
            }

            offset += value.Length;
        }

        _length = offset;
    }

    /// <summary>The diagnostic with its position, given in the joined text, moved to the file; unchanged when that is not known.</summary>
    public Diagnostic Relocate(Diagnostic diagnostic)
    {
        var location = diagnostic.Location;
        if (location == null || _pieces.Count == 0) return diagnostic;

        var line = Math.Min(Math.Max(location.Line, 1), _lineStarts.Count);
        var offset = Math.Min(Math.Max(_lineStarts[line - 1] + location.Column - 1, 0), _length);

        // The last piece starting at or before the offset: at a boundary that is the later piece, as the text continues there.
        var piece = LastAtOrBefore(_pieceStarts, offset);
        IXmlLineInfo start = _pieces[piece];
        if (!start.HasLineInfo()) return diagnostic;

        // A text node's position is where its text starts, after "<![CDATA[" for a CDATA section.
        var local = Math.Min(offset - _pieceStarts[piece], _pieces[piece].Value.Length);
        var lineEnds = _pieceLineEnds[piece];
        var breaks = CountAtOrBefore(lineEnds, local);
        var fileLine = start.LineNumber + breaks;
        var fileColumn = breaks == 0 ? start.LinePosition + local : local - lineEnds[breaks - 1] + 1;

        return new Diagnostic(diagnostic.Code, diagnostic.Severity, diagnostic.Message, new SourceLocation(location.FilePath, fileLine, fileColumn));
    }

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
