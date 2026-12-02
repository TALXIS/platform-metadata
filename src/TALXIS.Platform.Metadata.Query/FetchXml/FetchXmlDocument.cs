using System.Xml.Linq;

namespace TALXIS.Platform.Metadata.Query.FetchXml;

/// <summary>
/// A FetchXML document read into read-only views that carry file positions. Reading never throws on bad input: it
/// classifies the document (<see cref="Kind"/>) and reports every problem in <see cref="Diagnostics"/>, using the
/// language-neutral codes in <see cref="QueryDiagnosticCodes"/>.
/// </summary>
/// <remarks>
/// Reading is safe for untrusted text: document type definitions are refused, nothing outside the text is ever loaded,
/// and input over <see cref="FetchXmlReadOptions.MaxLength"/> or nested deeper than <see cref="FetchXmlReadOptions.MaxDepth"/>
/// is not read, so time and stack use stay bounded. The views describe the XML as written; whether its elements,
/// XML attributes and values are valid FetchXML is checked separately.
/// </remarks>
public sealed class FetchXmlDocument
{
    private const string FetchElementName = "fetch";

    private FetchXmlDocument(FetchXmlDocumentKind kind, FetchXmlElement? root, IReadOnlyList<Diagnostic> diagnostics)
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
    public IReadOnlyList<Diagnostic> Diagnostics { get; }

    /// <summary>
    /// Reads FetchXML text, such as a saved query's <c>&lt;fetchxml&gt;</c> or a rule stored in a column.
    /// </summary>
    /// <param name="text">The FetchXML. Null, empty or whitespace gives <see cref="FetchXmlDocumentKind.Empty"/>.</param>
    /// <param name="options">The file path, where in that file the text starts, and the size and depth limits. Optional.</param>
    public static FetchXmlDocument Parse(string? text, FetchXmlReadOptions? options = null)
    {
        options ??= new FetchXmlReadOptions();
        var positions = new SourcePositionMap(options.FilePath, options.StartLine, options.StartColumn);

        // Text over the limit goes straight to the loader, which refuses it without scanning it.
        if (text == null || (text.Length <= options.MaxLength && FetchXmlViewBuilder.IsWhiteSpace(text)))
            return Failed(FetchXmlDocumentKind.Empty, new Diagnostic(QueryDiagnosticCodes.Empty, DiagnosticSeverity.Error, "The FetchXML is empty.", positions.Start));

        var document = FetchXmlTextLoader.Load(text, options, positions, out var problem);
        return document == null ? Failed(FetchXmlDocumentKind.Malformed, problem!) : FromRoot(document.Root!, positions);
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
        return FromRoot(element, new SourcePositionMap(options?.FilePath, 1, 1));
    }

    private static FetchXmlDocument FromRoot(XElement root, SourcePositionMap positions)
    {
        if (root.Name != XName.Get(FetchElementName))
            return Failed(FetchXmlDocumentKind.Malformed, new Diagnostic(QueryDiagnosticCodes.InvalidSyntax, DiagnosticSeverity.Error,
                $"The FetchXML's root element is <{root.Name}>, not <{FetchElementName}>.", positions.ElementStart(root)));

        var view = FetchXmlViewBuilder.Build(root, positions, out var templated);
        return new FetchXmlDocument(templated ? FetchXmlDocumentKind.Templated : FetchXmlDocumentKind.WellFormed, view, Array.Empty<Diagnostic>());
    }

    private static FetchXmlDocument Failed(FetchXmlDocumentKind kind, Diagnostic problem) => new(kind, null, new[] { problem });
}
