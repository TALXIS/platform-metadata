using System.Xml;
using System.Xml.Linq;
using System.Xml.Schema;
using TALXIS.Platform.Metadata.Serialization.Xml;

namespace TALXIS.Platform.Metadata.Validation;

/// <summary>
/// Validates XML documents against the embedded XSD schema set.
/// </summary>
public sealed class SchemaValidator
{
    private readonly XmlSchemaSet _schemas;

    /// <summary>
    /// Loads all embedded XSD schemas and compiles the schema set.
    /// </summary>
    public SchemaValidator()
    {
        _schemas = new XmlSchemaSet();
        foreach (var schemaFile in SchemaResourceLoader.GetAvailableSchemas()
                     .Where(f => f.EndsWith(".xsd", StringComparison.OrdinalIgnoreCase)))
        {
            using var stream = SchemaResourceLoader.OpenSchema(schemaFile);
            _schemas.Add(null, XmlReader.Create(stream));
        }
        _schemas.Compile();
    }

    /// <summary>
    /// Validates a file on disk. The file is loaded, nil-normalized, then
    /// validated against the schema set.
    /// </summary>
    public IReadOnlyList<Diagnostic> ValidateFile(string filePath) => ValidateFile(filePath, null);

    /// <summary>
    /// Validates a file on disk. When no XSD declares the file's root element, the caller decides through
    /// <paramref name="skipUndeclaredRoot"/> whether the file is skipped without a finding; the schema
    /// validator itself knows nothing about solution layout.
    /// </summary>
    private IReadOnlyList<Diagnostic> ValidateFile(string filePath, Func<XElement, bool>? skipUndeclaredRoot)
    {
        var results = new List<Diagnostic>();
        var document = SourceFiles.TryLoadXml(filePath, results);
        return document == null ? results : ValidateXml(document, filePath, skipUndeclaredRoot);
    }

    /// <summary>
    /// Validates an in-memory <see cref="XDocument"/> against the schema set.
    /// Nil elements are normalized before validation to avoid false positives.
    /// A document whose root element no XSD declares gets a single <see cref="ValidationDiagnostics.SchemaNotFound"/> warning.
    /// </summary>
    public IReadOnlyList<Diagnostic> ValidateXml(XDocument document, string? sourcePath = null) => ValidateXml(document, sourcePath, null);

    internal IReadOnlyList<Diagnostic> ValidateXml(XDocument document, string? sourcePath, Func<XElement, bool>? skipUndeclaredRoot)
    {
        if (document.Root != null && !DeclaresRootElement(document.Root.Name))
        {
            return skipUndeclaredRoot?.Invoke(document.Root) == true
                ? Array.Empty<Diagnostic>()
                : new[] { SchemaNotFound(document.Root, sourcePath) };
        }

        XmlNormalizer.NormalizeNilElements(document);

        var results = new List<Diagnostic>();

        var settings = new XmlReaderSettings
        {
            ValidationType  = ValidationType.Schema,
            ValidationFlags = XmlSchemaValidationFlags.ReportValidationWarnings
                            | XmlSchemaValidationFlags.ProcessIdentityConstraints,
            Schemas         = _schemas,
            DtdProcessing   = DtdProcessing.Ignore,
            XmlResolver     = null
        };

        settings.ValidationEventHandler += (_, e) =>
        {
            var severity = e.Severity == XmlSeverityType.Error
                ? DiagnosticSeverity.Error
                : DiagnosticSeverity.Warning;

            int? line = e.Exception?.LineNumber is > 0 ? e.Exception.LineNumber : null;
            int? col  = e.Exception?.LinePosition is > 0 ? e.Exception.LinePosition : null;

            results.Add(new Diagnostic(ValidationDiagnostics.XmlSchemaViolation, severity, e.Message, At(sourcePath, line, col)));
        };

        try
        {
            using var nodeReader = document.CreateReader();
            using var reader = XmlReader.Create(nodeReader, settings);
            while (reader.Read()) { /* drives validation */ }
        }
        catch (XmlException ex)
        {
            results.Add(Diagnostic.Error(ReadDiagnosticCodes.MalformedDocument, ex.Message,
                At(sourcePath, ex.LineNumber > 0 ? ex.LineNumber : null, ex.LinePosition > 0 ? ex.LinePosition : null)));
        }

        return results;
    }

    private bool DeclaresRootElement(XName name) =>
        _schemas.GlobalElements.Contains(new XmlQualifiedName(name.LocalName, name.NamespaceName));

    private static Diagnostic SchemaNotFound(XElement root, string? sourcePath) =>
        Diagnostic.Warning(ValidationDiagnostics.SchemaNotFound,
            $"No schema declares the root element '{root.Name.LocalName}', so the file is not schema-validated. " +
            "Expected for a component type the validator does not know yet; otherwise check the root element name.",
            sourcePath == null ? null : SourceFiles.Locate(sourcePath, root));

    private static SourceLocation? At(string? sourcePath, int? line, int? column) =>
        sourcePath == null ? null : new SourceLocation(sourcePath, line, column);
}
