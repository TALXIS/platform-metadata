using System.Globalization;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace TALXIS.Platform.Metadata.Query.FetchXml;

/// <summary>
/// A FetchXML document read into read-only views that carry file positions. Reading never throws on bad input: it
/// classifies the document (<see cref="Kind"/>) and reports every problem in <see cref="Diagnostics"/>.
/// </summary>
/// <remarks>
/// Reading is safe for untrusted text: document type definitions are refused, nothing outside the text is ever loaded,
/// and input over <see cref="FetchXmlReadOptions.MaxLength"/> or nested deeper than <see cref="FetchXmlReadOptions.MaxDepth"/>
/// is not read, so time and stack use stay bounded.
/// The views describe the XML as written; whether its elements, attributes and values are valid FetchXML is checked
/// separately.
/// </remarks>
public sealed class FetchXmlDocument
{
    private const string FetchElementName = "fetch";

    private FetchXmlDocument(FetchXmlDocumentKind kind, FetchXmlElement? root, IReadOnlyList<QueryDiagnostic> diagnostics)
    {
        Kind = kind;
        Root = root;
        Diagnostics = diagnostics;
    }

    /// <summary>What was found: well-formed, templated, malformed or empty.</summary>
    public FetchXmlDocumentKind Kind { get; }

    /// <summary>The <c>&lt;fetch&gt;</c> element; null unless <see cref="Kind"/> is WellFormed or Templated.</summary>
    public FetchXmlElement? Root { get; }

    /// <summary>Every problem found while reading, in document order. Empty for a WellFormed or Templated document.</summary>
    public IReadOnlyList<QueryDiagnostic> Diagnostics { get; }

    /// <summary>
    /// Reads FetchXML text, such as a saved query's <c>&lt;fetchxml&gt;</c> or a rule stored in a column.
    /// </summary>
    /// <param name="text">The FetchXML. Null, empty or whitespace gives <see cref="FetchXmlDocumentKind.Empty"/>.</param>
    /// <param name="options">The file path, where in that file the text starts, and the size and depth limits. Optional.</param>
    public static FetchXmlDocument Parse(string? text, FetchXmlReadOptions? options = null)
    {
        options ??= new FetchXmlReadOptions();
        var positions = new PositionMap(options.FilePath, options.StartLine, options.StartColumn);

        if (text == null || IsWhiteSpace(text))
            return Failed(FetchXmlDocumentKind.Empty, QueryDiagnosticCodes.FetchXmlEmpty, QueryDiagnosticCategory.Invalid,
                "The FetchXML is empty.", positions.Map(1, 1));

        if (text.Length > options.MaxLength)
            return Failed(FetchXmlDocumentKind.Malformed, QueryDiagnosticCodes.FetchXmlTooLarge, QueryDiagnosticCategory.Unsupported,
                string.Format(CultureInfo.InvariantCulture,
                    "The FetchXML is {0} characters long, over the limit of {1}, so it was not read.", text.Length, options.MaxLength),
                positions.Map(1, 1));

        XDocument document;
        var elementRead = false;
        try
        {
            // A quick pass first: it finds well-formedness errors and stops at the depth limit before the slower load.
            using (var reader = CreateReader(text))
            {
                while (reader.Read())
                {
                    elementRead |= reader.NodeType == XmlNodeType.Element;
                    if (reader.NodeType == XmlNodeType.Element && reader.Depth >= options.MaxDepth)
                        return Failed(FetchXmlDocumentKind.Malformed, QueryDiagnosticCodes.FetchXmlTooDeep, QueryDiagnosticCategory.Unsupported,
                            string.Format(CultureInfo.InvariantCulture,
                                "The FetchXML nests elements more than {0} levels deep, so it was not read.", options.MaxDepth),
                            reader is IXmlLineInfo info && info.HasLineInfo() ? positions.Map(info.LineNumber, Math.Max(1, info.LinePosition - 1)) : positions.Map(1, 1));
                }
            }

            // Whitespace is kept so that a value such as <value> </value> reads as written; OwnText drops indentation.
            using (var reader = CreateReader(text))
                document = XDocument.Load(reader, LoadOptions.SetLineInfo | LoadOptions.PreserveWhitespace);
        }
        catch (XmlException exception)
        {
            var location = exception.LineNumber > 0 ? positions.Map(exception.LineNumber, Math.Max(1, exception.LinePosition)) : positions.Map(1, 1);

            // The reader refuses a document type definition before the root element and, unlike every other error,
            // without a position. Text that only looks like one, inside a comment or CDATA, never gets here.
            // A DTD can only stand before the root, so the start of the document is where to look.
            if (!elementRead && exception.LineNumber == 0)
                return Failed(FetchXmlDocumentKind.Malformed, QueryDiagnosticCodes.FetchXmlDtdNotAllowed, QueryDiagnosticCategory.Unsupported,
                    "The FetchXML contains a document type definition (<!DOCTYPE>), which is not allowed.", location);

            return Failed(FetchXmlDocumentKind.Malformed, QueryDiagnosticCodes.FetchXmlNotWellFormed, QueryDiagnosticCategory.Invalid,
                "The FetchXML is not well-formed XML: " + WithoutPosition(exception.Message), location);
        }

        return FromRoot(document.Root!, positions);
    }

    /// <summary>
    /// Reads a <c>&lt;fetch&gt;</c> element that is already loaded, keeping its line information, for example the
    /// nested <c>&lt;fetch&gt;</c> of a saved query file loaded with <see cref="LoadOptions.SetLineInfo"/>. Positions
    /// are the element's own, so only <see cref="FetchXmlReadOptions.FilePath"/> is used from <paramref name="options"/>.
    /// </summary>
    /// <param name="element">The element to read. It should be <c>&lt;fetch&gt;</c>; any other element is reported as Malformed.</param>
    /// <param name="options">The file path for the positions. Optional.</param>
    public static FetchXmlDocument FromElement(XElement element, FetchXmlReadOptions? options = null)
    {
        if (element == null) throw new ArgumentNullException(nameof(element));
        return FromRoot(element, new PositionMap(options?.FilePath ?? string.Empty, 1, 1));
    }

    private static FetchXmlDocument FromRoot(XElement root, PositionMap positions)
    {
        if (root.Name != XName.Get(FetchElementName))
            return Failed(FetchXmlDocumentKind.Malformed, QueryDiagnosticCodes.FetchXmlRootNotFetch, QueryDiagnosticCategory.Invalid,
                $"The FetchXML's root element is <{root.Name}>, not <{FetchElementName}>.", positions.ElementStart(root));

        var templated = false;
        FetchXmlElement? rootView = null;

        // Built with an explicit stack, not recursion, so deeply nested input cannot overflow the stack.
        var pending = new Stack<KeyValuePair<XElement, FetchXmlElement?>>();
        pending.Push(new KeyValuePair<XElement, FetchXmlElement?>(root, null));
        while (pending.Count > 0)
        {
            var next = pending.Pop();
            var element = next.Key;

            var attributes = new List<FetchXmlAttribute>();
            foreach (var attribute in element.Attributes())
            {
                if (attribute.IsNamespaceDeclaration) continue;
                templated |= HasPlaceholder(attribute.Value);
                attributes.Add(new FetchXmlAttribute(attribute.Name.ToString(), attribute.Value, positions.Start(attribute)));
            }

            var text = OwnText(element);
            templated |= text != null && HasPlaceholder(text);

            var view = new FetchXmlElement(element.Name.ToString(), positions.ElementStart(element), attributes.ToArray(), text, next.Value);
            rootView ??= view;

            // Push in reverse so children are built, and so added to their parent, in document order.
            var children = element.Elements().ToList();
            for (var i = children.Count - 1; i >= 0; i--)
                pending.Push(new KeyValuePair<XElement, FetchXmlElement?>(children[i], view));
        }

        return new FetchXmlDocument(templated ? FetchXmlDocumentKind.Templated : FetchXmlDocumentKind.WellFormed, rootView, Array.Empty<QueryDiagnostic>());
    }

    /// <summary>A reader that refuses document type definitions and never loads anything from outside the text.</summary>
    private static XmlReader CreateReader(string text) =>
        XmlReader.Create(new StringReader(text), new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            MaxCharactersFromEntities = 0,
            CloseInput = true,
        });

    private static FetchXmlDocument Failed(FetchXmlDocumentKind kind, string code, QueryDiagnosticCategory category, string message, SourceLocation? location) =>
        new(kind, null, new[] { new QueryDiagnostic(code, QueryDiagnosticSeverity.Error, category, message, location) });

    /// <summary>Text and CDATA directly inside the element; null when there is none, or only whitespace around child elements.</summary>
    private static string? OwnText(XElement element)
    {
        // Joined once with a builder: many small text or CDATA pieces must not cost quadratic copying.
        StringBuilder? builder = null;
        foreach (var node in element.Nodes())
            if (node is XText part) // XCData derives from XText
                (builder ??= new StringBuilder()).Append(part.Value);

        if (builder == null || builder.Length == 0) return null;
        var text = builder.ToString();
        return element.HasElements && IsWhiteSpace(text) ? null : text;
    }

    /// <summary>True when the value holds a placeholder such as <c>{0}</c>, which quick-find views use for the search text.</summary>
    private static bool HasPlaceholder(string value)
    {
        for (var open = value.IndexOf('{'); open >= 0; open = value.IndexOf('{', open + 1))
        {
            var i = open + 1;
            while (i < value.Length && value[i] >= '0' && value[i] <= '9') i++;
            if (i > open + 1 && i < value.Length && value[i] == '}') return true;
        }
        return false;
    }

    private static bool IsWhiteSpace(string value)
    {
        foreach (var c in value)
            if (!char.IsWhiteSpace(c)) return false;
        return true;
    }

    /// <summary>Drops the " Line 3, position 7." that <see cref="XmlException.Message"/> ends with; those positions are in the text, not the file.</summary>
    private static string WithoutPosition(string message)
    {
        var index = message.LastIndexOf(" Line ", StringComparison.Ordinal);
        return index > 0 && message.IndexOf(", position ", index, StringComparison.Ordinal) > index ? message.Substring(0, index) : message;
    }

    /// <summary>Turns positions in the text into positions in the file the text came from.</summary>
    private readonly struct PositionMap
    {
        private readonly string _filePath;
        private readonly int _startLine;
        private readonly int _startColumn;

        public PositionMap(string filePath, int startLine, int startColumn)
        {
            _filePath = filePath ?? string.Empty;
            _startLine = Math.Max(1, startLine);
            _startColumn = Math.Max(1, startColumn);
        }

        public SourceLocation Map(int line, int column) =>
            new(_filePath, _startLine + line - 1, line == 1 ? _startColumn + column - 1 : column);

        public SourceLocation? Start(XObject node) =>
            node is IXmlLineInfo info && info.HasLineInfo() ? Map(info.LineNumber, info.LinePosition) : null;

        /// <summary>Line information on an element points at its name; the element starts one column earlier, at its '&lt;'.</summary>
        public SourceLocation? ElementStart(XElement element) =>
            element is IXmlLineInfo info && info.HasLineInfo() ? Map(info.LineNumber, Math.Max(1, info.LinePosition - 1)) : null;
    }
}
