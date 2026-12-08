using System.Xml;
using System.Xml.Linq;
using TALXIS.Platform.Metadata.Query;
using TALXIS.Platform.Metadata.Query.FetchXml;

namespace TALXIS.Platform.Metadata.Validation;

/// <summary>
/// Checks the FetchXML of saved queries (views, in <c>SavedQueries/*.xml</c>): that it can be read and uses only FetchXML
/// elements, XML attributes, values and operators. Findings carry the <c>TXQ</c> codes of <c>TALXIS.Platform.Metadata.Query</c>
/// and point at the line and column in the view file. Table and column names are not checked yet.
/// </summary>
public sealed class SavedQueryValidator
{
    private const string SavedQueriesElement = "savedqueries";

    /// <summary>Validates a file on disk; files that are not saved queries are skipped.</summary>
    /// <param name="filePath">Path to the XML file.</param>
    public IReadOnlyList<ValidationResult> ValidateFile(string filePath)
    {
        if (!File.Exists(filePath))
        {
            return new[]
            {
                new ValidationResult(ValidationSeverity.Error, $"File not found: {filePath}", filePath, null, null)
            };
        }

        try
        {
            // Most workspace files are not views: read only the root element's name before loading the whole file.
            if (!string.Equals(RootElementName(filePath), SavedQueriesElement, StringComparison.Ordinal)) return Array.Empty<ValidationResult>();
            // Whitespace between CDATA sections is part of the stored query; without PreserveWhitespace it is dropped.
            return ValidateXml(XDocument.Load(filePath, LoadOptions.SetLineInfo | LoadOptions.PreserveWhitespace), filePath);
        }
        catch (XmlException)
        {
            // Malformed XML is already reported by the schema validation stage.
            return Array.Empty<ValidationResult>();
        }
    }

    /// <summary>Validates an in-memory document. Documents whose root is not &lt;savedqueries&gt; are skipped.</summary>
    /// <param name="document">
    /// The document, loaded with <see cref="LoadOptions.SetLineInfo"/> for positions and <see cref="LoadOptions.PreserveWhitespace"/>
    /// so that whitespace between a query's CDATA sections is kept.
    /// </param>
    /// <param name="sourcePath">File path reported on findings.</param>
    public IReadOnlyList<ValidationResult> ValidateXml(XDocument document, string? sourcePath = null)
    {
        if (document == null) throw new ArgumentNullException(nameof(document));
        if (document.Root?.Name != XName.Get(SavedQueriesElement)) return Array.Empty<ValidationResult>();

        var results = new List<ValidationResult>();
        foreach (var fetchXml in document.Root.Elements("savedquery").Elements("fetchxml"))
            results.AddRange(Check(fetchXml, sourcePath ?? string.Empty).Select(problem => DiagnosticFindings.ToResult(problem, ValidationStage.Query)));

        return results;
    }

    /// <summary>
    /// Reads and checks a &lt;fetchxml&gt; in any of the forms a view file uses: nested markup (what SolutionPackager
    /// writes), CDATA sections or escaped text. An empty &lt;fetchxml&gt; holds no query and gives no problems.
    /// </summary>
    private static IEnumerable<Diagnostic> Check(XElement fetchXml, string filePath)
    {
        var options = new FetchXmlReadOptions { FilePath = filePath };
        var element = fetchXml.Elements().FirstOrDefault();
        if (element != null)
        {
            var query = FetchXmlDocument.FromElement(element, options);
            return StrayContent(fetchXml, element, filePath)
                .Concat(query.Diagnostics)
                .Concat(FetchXmlSyntaxValidator.Validate(query))
                .OrderBy(problem => problem.Location?.Line ?? int.MaxValue)
                .ThenBy(problem => problem.Location?.Column ?? int.MaxValue)
                .ToList();
        }

        var pieces = fetchXml.Nodes().OfType<XText>().ToList(); // XCData derives from XText
        var text = string.Concat(pieces.Select(piece => piece.Value));
        if (text.Trim().Length == 0) return Array.Empty<Diagnostic>();

        // Read as one text, then each position is moved to the CDATA section or text node it falls in.
        var parsed = FetchXmlDocument.Parse(text, options);
        var positions = new EmbeddedTextPositions(pieces);
        return parsed.Diagnostics.Concat(FetchXmlSyntaxValidator.Validate(parsed)).Select(positions.Relocate).ToList();
    }

    // Text or a second element next to the nested <fetch> makes the stored query something other than one XML document.
    private static IEnumerable<Diagnostic> StrayContent(XElement fetchXml, XElement query, string filePath)
    {
        foreach (var node in fetchXml.Nodes())
        {
            string what;
            if (node is XElement other && other != query) what = $"a second element, <{other.Name}>,";
            else if (node is XText text && (text is XCData || !IsXmlWhiteSpace(text.Value))) what = "text";
            else continue;

            IXmlLineInfo info = node;
            // An element's position is just after its '<'.
            var location = info.HasLineInfo()
                ? new SourceLocation(filePath, info.LineNumber, node is XElement ? Math.Max(1, info.LinePosition - 1) : info.LinePosition)
                : null;
            yield return new Diagnostic(QueryDiagnosticCodes.InvalidSyntax, DiagnosticSeverity.Error,
                $"The <fetchxml> holds {what} next to <{query.Name}>. It holds one FetchXML document and nothing else.", location);
        }
    }

    private static bool IsXmlWhiteSpace(string value) => value.All(c => c is ' ' or '\t' or '\r' or '\n');

    private static string? RootElementName(string filePath)
    {
        var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Ignore, XmlResolver = null };
        using var reader = XmlReader.Create(filePath, settings);
        return reader.MoveToContent() == XmlNodeType.Element ? reader.LocalName : null;
    }
}
