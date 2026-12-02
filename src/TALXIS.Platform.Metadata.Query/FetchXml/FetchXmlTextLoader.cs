using System.Globalization;
using System.Xml;
using System.Xml.Linq;

namespace TALXIS.Platform.Metadata.Query.FetchXml;

/// <summary>
/// Loads FetchXML text as XML safely: refuses document type definitions, never loads anything from outside the text,
/// and enforces the length and nesting limits. Says nothing about whether the XML is FetchXML.
/// </summary>
internal static class FetchXmlTextLoader
{
    /// <summary>Loads <paramref name="text"/> with line information, or returns the one problem that stopped it.</summary>
    public static XDocument? Load(string text, FetchXmlReadOptions options, SourcePositionMap positions, out Diagnostic? problem)
    {
        problem = null;
        if (text.Length > options.MaxLength)
        {
            problem = Error(QueryDiagnosticCodes.LimitExceeded, string.Format(CultureInfo.InvariantCulture,
                "The FetchXML is {0} characters long, over the limit of {1}, so it was not read.", text.Length, options.MaxLength), positions.Start);
            return null;
        }

        try
        {
            // Loading XML takes time that grows with the square of its nesting depth, so a quick linear pass first
            // stops at the depth limit. It also finds every well-formedness error before the slower load.
            using (var reader = CreateReader(text))
            {
                while (reader.Read())
                {
                    if (reader.NodeType == XmlNodeType.Element && reader.Depth >= options.MaxDepth)
                    {
                        problem = Error(QueryDiagnosticCodes.LimitExceeded, string.Format(CultureInfo.InvariantCulture,
                            "The FetchXML nests elements more than {0} levels deep, so it was not read.", options.MaxDepth),
                            positions.ElementStart((IXmlLineInfo)reader) ?? positions.Start);
                        return null;
                    }
                }
            }

            // Whitespace is kept so that a value such as <value> </value> reads as written.
            using (var reader = CreateReader(text))
                return XDocument.Load(reader, LoadOptions.SetLineInfo | LoadOptions.PreserveWhitespace);
        }
        catch (XmlException exception)
        {
            // The reader refuses a document type definition without saying so in a way code can rely on (its
            // message is localized, and other errors, such as a missing root element, also come without a
            // position). A DTD can only stand before the root element, so look for one there.
            if (FindDocumentTypeDeclaration(text) is { } dtd)
            {
                problem = Error(QueryDiagnosticCodes.NotSupported,
                    "The FetchXML contains a document type definition (<!DOCTYPE>), which is not allowed.", positions.Map(dtd.Key, dtd.Value));
                return null;
            }

            var location = exception.LineNumber > 0 ? positions.Map(exception.LineNumber, Math.Max(1, exception.LinePosition)) : positions.Start;
            problem = Error(QueryDiagnosticCodes.InvalidSyntax, "The FetchXML is not well-formed XML: " + WithoutPosition(exception.Message), location);
            return null;
        }
    }

    /// <summary>
    /// Returns the 1-based line and column of a <c>&lt;!DOCTYPE</c> that starts a document type declaration, or null.
    /// It skips what may come before one: whitespace, the XML declaration, processing instructions and comments, so
    /// <c>&lt;!DOCTYPE</c> inside a comment does not count. Linear in the length of that prolog.
    /// </summary>
    internal static KeyValuePair<int, int>? FindDocumentTypeDeclaration(string text)
    {
        var i = 0;
        while (i < text.Length)
        {
            var c = text[i];
            if (c == '\uFEFF' || c == ' ' || c == '\t' || c == '\r' || c == '\n') { i++; continue; }

            if (string.CompareOrdinal(text, i, "<?", 0, 2) == 0)
            {
                var end = text.IndexOf("?>", i + 2, StringComparison.Ordinal);
                if (end < 0) return null;
                i = end + 2;
                continue;
            }

            if (string.CompareOrdinal(text, i, "<!--", 0, 4) == 0)
            {
                var end = text.IndexOf("-->", i + 4, StringComparison.Ordinal);
                if (end < 0) return null;
                i = end + 3;
                continue;
            }

            return string.CompareOrdinal(text, i, "<!DOCTYPE", 0, 9) == 0 ? PositionOf(text, i) : null;
        }

        return null;
    }

    /// <summary>The 1-based line and column of an index, counting line breaks the way XML does (CRLF, CR and LF).</summary>
    private static KeyValuePair<int, int> PositionOf(string text, int index)
    {
        int line = 1, lineStart = 0;
        for (var i = 0; i < index; i++)
        {
            if (text[i] == '\n' || (text[i] == '\r' && (i + 1 >= text.Length || text[i + 1] != '\n')))
            {
                line++;
                lineStart = i + 1;
            }
        }
        return new KeyValuePair<int, int>(line, index - lineStart + 1);
    }

    private static XmlReader CreateReader(string text) =>
        XmlReader.Create(new StringReader(text), new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            MaxCharactersFromEntities = 0,
            CloseInput = true,
        });

    private static Diagnostic Error(string code, string message, SourceLocation location) =>
        new(code, DiagnosticSeverity.Error, message, location);

    /// <summary>Drops the " Line 3, position 7." that <see cref="XmlException.Message"/> ends with; those positions are in the text, not the file.</summary>
    private static string WithoutPosition(string message)
    {
        var index = message.LastIndexOf(" Line ", StringComparison.Ordinal);
        return index > 0 && message.IndexOf(", position ", index, StringComparison.Ordinal) > index ? message.Substring(0, index) : message;
    }
}
