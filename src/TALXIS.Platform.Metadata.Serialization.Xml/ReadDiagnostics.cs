using System.Xml;

namespace TALXIS.Platform.Metadata.Serialization.Xml;

/// <summary>The diagnostics for a file that could not be read, shared by every package that reads files.</summary>
internal static class ReadDiagnostics
{
    /// <summary><see cref="SerializationDiagnosticCodes.MalformedXml"/> at the position the parser stopped.</summary>
    public static Diagnostic MalformedXml(string filePath, XmlException exception, DiagnosticSeverity severity = DiagnosticSeverity.Error) =>
        new(SerializationDiagnosticCodes.MalformedXml, severity, $"Malformed XML: {exception.Message}",
            exception.LineNumber > 0
                ? new SourceLocation(filePath, exception.LineNumber, Math.Max(exception.LinePosition, 1))
                : new SourceLocation(filePath));

    /// <summary>
    /// <see cref="SerializationDiagnosticCodes.InvalidJson"/> at the 1-based position the parser stopped, or for the whole
    /// file when the parser gave none (a line of 0 or less).
    /// </summary>
    public static Diagnostic InvalidJson(string filePath, string reason, int line, int position) =>
        new(SerializationDiagnosticCodes.InvalidJson, DiagnosticSeverity.Error, $"Invalid JSON: {reason}",
            line > 0 ? new SourceLocation(filePath, line, Math.Max(position, 1)) : new SourceLocation(filePath));

    /// <summary><see cref="SerializationDiagnosticCodes.FileUnreadable"/> for a file that is missing, locked or not accessible.</summary>
    public static Diagnostic FileUnreadable(string filePath, string reason, DiagnosticSeverity severity = DiagnosticSeverity.Error) =>
        new(SerializationDiagnosticCodes.FileUnreadable, severity, reason, new SourceLocation(filePath));
}
