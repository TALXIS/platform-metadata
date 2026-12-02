using System.Xml;
using System.Xml.Linq;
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
            return ValidateXml(XDocument.Load(filePath, LoadOptions.SetLineInfo), filePath);
        }
        catch (XmlException)
        {
            // Malformed XML is already reported by the schema validation stage.
            return Array.Empty<ValidationResult>();
        }
    }

    /// <summary>Validates an in-memory document. Documents whose root is not &lt;savedqueries&gt; are skipped.</summary>
    /// <param name="document">The document, loaded with <see cref="LoadOptions.SetLineInfo"/> for positions.</param>
    /// <param name="sourcePath">File path reported on findings.</param>
    public IReadOnlyList<ValidationResult> ValidateXml(XDocument document, string? sourcePath = null)
    {
        if (document == null) throw new ArgumentNullException(nameof(document));
        if (document.Root?.Name != XName.Get(SavedQueriesElement)) return Array.Empty<ValidationResult>();

        var results = new List<ValidationResult>();
        foreach (var fetchXml in document.Root.Elements("savedquery").Elements("fetchxml"))
        {
            var query = Read(fetchXml, sourcePath ?? string.Empty);
            if (query == null) continue;

            results.AddRange(query.Diagnostics.Concat(FetchXmlSyntaxValidator.Validate(query)).Select(QueryFindings.ToResult));
        }

        return results;
    }

    /// <summary>
    /// Reads a &lt;fetchxml&gt; in any of the forms a view file uses: nested markup (what SolutionPackager writes), a
    /// CDATA section or escaped text. Returns null when it holds no query. Positions in escaped text are exact for
    /// lines; a column on a line with escapes before it is off by the escapes' extra characters.
    /// </summary>
    private static FetchXmlDocument? Read(XElement fetchXml, string filePath)
    {
        var element = fetchXml.Elements().FirstOrDefault();
        if (element != null) return FetchXmlDocument.FromElement(element, new FetchXmlReadOptions { FilePath = filePath });

        var pieces = fetchXml.Nodes().OfType<XText>().ToList(); // XCData derives from XText
        var text = string.Concat(pieces.Select(piece => piece.Value));
        if (text.Trim().Length == 0) return null;

        var options = new FetchXmlReadOptions { FilePath = filePath };
        // A text node's position is where its text starts, after "<![CDATA[" for a CDATA section.
        IXmlLineInfo first = pieces[0];
        if (first.HasLineInfo())
        {
            options.StartLine = first.LineNumber;
            options.StartColumn = first.LinePosition;
        }

        return FetchXmlDocument.Parse(text, options);
    }

    private static string? RootElementName(string filePath)
    {
        var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Ignore, XmlResolver = null };
        using var reader = XmlReader.Create(filePath, settings);
        return reader.MoveToContent() == XmlNodeType.Element ? reader.LocalName : null;
    }
}
