using System.Xml;
using System.Xml.Linq;

namespace TALXIS.Platform.Metadata.Validation;

/// <summary>
/// Maps positions in text joined from several text nodes, such as a saved query's CDATA sections and escaped text with
/// comments between them, back to the file. Each node is mapped from its own start, so a position is exact within a CDATA
/// section. In escaped text a column on a line with escapes before it is off by the escapes' extra characters.
/// </summary>
internal sealed class EmbeddedTextPositions
{
    private readonly IReadOnlyList<XText> _pieces;
    private readonly int[] _pieceStarts;
    private readonly List<int> _lineStarts = new() { 0 };
    private readonly int _length;

    public EmbeddedTextPositions(IReadOnlyList<XText> pieces)
    {
        _pieces = pieces;
        _pieceStarts = new int[pieces.Count];
        var offset = 0;
        for (var i = 0; i < pieces.Count; i++)
        {
            _pieceStarts[i] = offset;
            var value = pieces[i].Value;
            for (var j = 0; j < value.Length; j++)
            {
                if (IsLineBreak(value, ref j)) _lineStarts.Add(offset + j + 1);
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

        var piece = _pieces.Count - 1;
        while (piece > 0 && _pieceStarts[piece] > offset) piece--;

        IXmlLineInfo start = _pieces[piece];
        if (!start.HasLineInfo()) return diagnostic;

        // A text node's position is where its text starts, after "<![CDATA[" for a CDATA section.
        int fileLine = start.LineNumber, fileColumn = start.LinePosition;
        var value = _pieces[piece].Value;
        for (var j = 0; j < offset - _pieceStarts[piece] && j < value.Length; j++)
        {
            if (IsLineBreak(value, ref j))
            {
                fileLine++;
                fileColumn = 1;
            }
            else
            {
                fileColumn++;
            }
        }

        return new Diagnostic(diagnostic.Code, diagnostic.Severity, diagnostic.Message, new SourceLocation(location.FilePath, fileLine, fileColumn));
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
