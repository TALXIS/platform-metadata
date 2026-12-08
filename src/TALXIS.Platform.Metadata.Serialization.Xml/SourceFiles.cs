using System.Xml;
using System.Xml.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace TALXIS.Platform.Metadata.Serialization.Xml;

/// <summary>
/// The one place that reads source files from disk. A file that cannot be parsed or read is reported with a
/// <see cref="ReadDiagnosticCodes"/> code and its position, and the caller skips it.
/// </summary>
internal static class SourceFiles
{
    private const LoadOptions XmlLoadOptions = LoadOptions.PreserveWhitespace | LoadOptions.SetLineInfo;

    /// <summary>Folders that hold build output, tooling or packages rather than source, never read.</summary>
    public static readonly HashSet<string> IgnoredDirectories = new(StringComparer.OrdinalIgnoreCase)
    {
        "bin", "obj", ".vs", ".git", ".github", "node_modules", "packages", "TestResults"
    };

    /// <summary>The files under <paramref name="directory"/> that match <paramref name="pattern"/>, outside ignored folders.</summary>
    public static IEnumerable<string> Enumerate(string directory, string pattern)
    {
        foreach (var file in Directory.EnumerateFiles(directory, pattern, SearchOption.AllDirectories))
        {
            var relative = RelativePath(directory, file).Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (!relative.Take(relative.Length - 1).Any(IgnoredDirectories.Contains)) yield return file;
        }
    }

    /// <summary>
    /// Loads an XML file with whitespace and line information preserved, and records its BOM and line break on the
    /// document so the writer can give the file back with the same bytes. Returns null when the file is reported.
    /// </summary>
    public static XDocument? TryLoadXml(string path, ICollection<Diagnostic> diagnostics)
    {
        var bytes = TryReadBytes(path, diagnostics);
        return bytes == null ? null : TryParseXml(path, bytes, diagnostics);
    }

    /// <summary>Parses XML file content the way <see cref="TryLoadXml"/> does. Returns null when it is reported.</summary>
    public static XDocument? TryParseXml(string path, byte[] bytes, ICollection<Diagnostic> diagnostics)
    {
        try
        {
            return ParseXml(bytes);
        }
        catch (XmlException ex)
        {
            diagnostics.Add(Diagnostic.Error(ReadDiagnosticCodes.MalformedDocument, $"The file is not well-formed XML: {ex.Message}",
                At(path, ex.LineNumber, ex.LinePosition)));
            return null;
        }
    }

    /// <summary>Parses XML file content the way <see cref="TryLoadXml"/> does, throwing when it is not well-formed.</summary>
    public static XDocument ParseXml(byte[] bytes)
    {
        XDocument document;
        using (var stream = new MemoryStream(bytes, writable: false))
            document = XDocument.Load(stream, XmlLoadOptions);

        XmlFileFormat.Detect(bytes, document).AttachTo(document);
        return document;
    }

    /// <summary>Loads a JSON file with line information. Returns null when the file is reported.</summary>
    public static JToken? TryLoadJson(string path, ICollection<Diagnostic> diagnostics)
    {
        var bytes = TryReadBytes(path, diagnostics);
        if (bytes == null) return null;

        try
        {
            using var textReader = new StreamReader(new MemoryStream(bytes, writable: false), detectEncodingFromByteOrderMarks: true);
            using var jsonReader = new JsonTextReader(textReader) { DateParseHandling = DateParseHandling.None };
            return JToken.Load(jsonReader, new JsonLoadSettings
            {
                CommentHandling = CommentHandling.Ignore,
                LineInfoHandling = LineInfoHandling.Load
            });
        }
        catch (JsonReaderException ex)
        {
            diagnostics.Add(Diagnostic.Error(ReadDiagnosticCodes.MalformedDocument, $"The file is not valid JSON: {ex.Message}",
                At(path, ex.LineNumber, ex.LinePosition)));
            return null;
        }
    }

    /// <summary>The location of an XML node, or of the whole file when the node has no line information.</summary>
    public static SourceLocation Locate(string path, XObject? node) =>
        node is IXmlLineInfo info && info.HasLineInfo() ? new SourceLocation(path, info.LineNumber, info.LinePosition) : new SourceLocation(path);

    /// <summary>The location of a JSON token, or of the whole file when the token has no line information.</summary>
    public static SourceLocation Locate(string path, JToken? token) =>
        token is IJsonLineInfo info && info.HasLineInfo() ? new SourceLocation(path, info.LineNumber, info.LinePosition) : new SourceLocation(path);

    /// <summary>
    /// The path of <paramref name="path"/> relative to <paramref name="root"/>, with the platform's separators. A path
    /// outside the root is returned unchanged.
    /// </summary>
    public static string RelativePath(string root, string path)
    {
        var prefix = DirectoryPrefix(root);
        var full = Path.GetFullPath(path);
        return full.StartsWith(prefix, StringComparison.Ordinal) ? full.Substring(prefix.Length) : path;
    }

    /// <summary>Whether <paramref name="path"/> is inside <paramref name="directory"/>.</summary>
    public static bool IsUnder(string directory, string path) =>
        Path.GetFullPath(path).StartsWith(DirectoryPrefix(directory), StringComparison.Ordinal);

    private static string DirectoryPrefix(string directory) =>
        Path.GetFullPath(directory).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;

    /// <summary>Reads a file's bytes. Returns null when the file is reported.</summary>
    public static byte[]? TryReadBytes(string path, ICollection<Diagnostic> diagnostics)
    {
        try
        {
            return File.ReadAllBytes(path);
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            diagnostics.Add(Diagnostic.Error(ReadDiagnosticCodes.PathNotFound, $"File not found: {path}", new SourceLocation(path)));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            diagnostics.Add(Diagnostic.Error(ReadDiagnosticCodes.UnreadableFile, $"The file cannot be read: {ex.Message}", new SourceLocation(path)));
        }

        return null;
    }

    private static SourceLocation At(string path, int line, int column) =>
        line > 0 ? new SourceLocation(path, line, Math.Max(column, 1)) : new SourceLocation(path);
}
