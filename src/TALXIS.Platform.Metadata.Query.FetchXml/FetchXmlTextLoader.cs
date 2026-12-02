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

        var elementRead = false;
        try
        {
            // Loading XML takes time that grows with the square of its nesting depth, so a quick linear pass first
            // stops at the depth limit. It also finds every well-formedness error before the slower load.
            using (var reader = CreateReader(text))
            {
                while (reader.Read())
                {
                    if (reader.NodeType != XmlNodeType.Element) continue;
                    elementRead = true;
                    if (reader.Depth >= options.MaxDepth)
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
            // The reader refuses a document type definition before the root element and, unlike every other error,
            // without a position. Text that only looks like one, inside a comment or CDATA, never gets here.
            // A DTD can only stand before the root, so the start of the text is where to look.
            if (!elementRead && exception.LineNumber == 0)
            {
                problem = Error(QueryDiagnosticCodes.NotSupported,
                    "The FetchXML contains a document type definition (<!DOCTYPE>), which is not allowed.", positions.Start);
                return null;
            }

            var location = exception.LineNumber > 0 ? positions.Map(exception.LineNumber, Math.Max(1, exception.LinePosition)) : positions.Start;
            problem = Error(QueryDiagnosticCodes.InvalidSyntax, "The FetchXML is not well-formed XML: " + WithoutPosition(exception.Message), location);
            return null;
        }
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
