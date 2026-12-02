using System.Xml.Linq;

namespace TALXIS.Platform.Metadata.Serialization.Xml;

/// <summary>
/// The byte-level shape of an XML file that the XML object model does not keep: whether the file starts with a
/// UTF-8 byte order mark, and which line break it uses. <see cref="System.Xml.XmlReader"/> turns every CRLF into LF
/// on load, so the line break has to be read from the raw bytes.
/// </summary>
/// <remarks>
/// The writer never falls back to the machine's own line break, so a workspace written on Windows, macOS and Linux
/// comes out byte-for-byte the same.
/// </remarks>
internal sealed class XmlFileFormat
{
    /// <summary>
    /// The format of a new file in a workspace with no files to follow: CRLF with a BOM, as SolutionPackager and the
    /// TALXIS DevKit templates write.
    /// </summary>
    public static readonly XmlFileFormat Default = new(hasByteOrderMark: true, newLine: "\r\n", source: null);

    private HashSet<string>? _carriageReturnTexts;

    private XmlFileFormat(bool hasByteOrderMark, string? newLine, XDocument? source)
    {
        HasByteOrderMark = hasByteOrderMark;
        NewLine = newLine;
        Source = source;
    }

    public bool HasByteOrderMark { get; }

    /// <summary>The first line break in the file, or <c>null</c> when the file has none.</summary>
    public string? NewLine { get; }

    /// <summary>The document as it was loaded from the file, if this format was read from a loaded file.</summary>
    private XDocument? Source { get; }

    public static XmlFileFormat Detect(byte[] bytes, XDocument? source = null)
    {
        var hasByteOrderMark = bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF;
        return new XmlFileFormat(hasByteOrderMark, DetectNewLine(bytes), source);
    }

    /// <summary>Reads the format of an existing file, or returns <c>null</c> when there is no file.</summary>
    public static XmlFileFormat? Detect(string filePath)
    {
        return File.Exists(filePath) ? Detect(File.ReadAllBytes(filePath)) : null;
    }

    /// <summary>The format recorded on a document when it was loaded, or <c>null</c> for a document built in memory.</summary>
    public static XmlFileFormat? Of(XDocument document) => document.Annotation<XmlFileFormat>();

    /// <summary>
    /// The format most of the given loaded documents use, so a new file matches its neighbours (ties go to
    /// <see cref="Default"/>); <see cref="Default"/> when none of them was loaded from a file.
    /// </summary>
    public static XmlFileFormat Dominant(IEnumerable<XDocument> documents)
    {
        int crlf = 0, lf = 0, cr = 0, withBom = 0, withoutBom = 0;
        foreach (var format in documents.Select(Of))
        {
            if (format == null) continue;
            if (format.HasByteOrderMark) withBom++; else withoutBom++;
            switch (format.NewLine)
            {
                case "\r\n": crlf++; break;
                case "\n": lf++; break;
                case "\r": cr++; break;
            }
        }

        var newLine = lf > crlf && lf >= cr ? "\n" : cr > crlf && cr > lf ? "\r" : Default.NewLine;
        var hasByteOrderMark = withBom + withoutBom == 0 ? Default.HasByteOrderMark : withBom >= withoutBom;
        return new XmlFileFormat(hasByteOrderMark, newLine, source: null);
    }

    public void AttachTo(XDocument document)
    {
        document.RemoveAnnotations<XmlFileFormat>();
        document.AddAnnotation(this);
    }

    /// <summary>
    /// Whether <paramref name="value"/> is the value of a text node in the loaded file. A loaded text node can only
    /// hold a CR that the file wrote as a character reference (<c>&amp;#xD;</c>), so such a value is written back
    /// with its CRs as they are.
    /// </summary>
    public bool IsLoadedText(string value)
    {
        if (Source == null) return false;

        _carriageReturnTexts ??= new HashSet<string>(
            Source.DescendantNodes().OfType<XText>()
                .Where(text => text is not XCData && text.Value.IndexOf('\r') >= 0)
                .Select(text => text.Value),
            StringComparer.Ordinal);
        return _carriageReturnTexts.Contains(value);
    }

    // Solution files are UTF-8, where CR and LF are single bytes that never occur inside a multi-byte character.
    private static string? DetectNewLine(byte[] bytes)
    {
        for (var i = 0; i < bytes.Length; i++)
        {
            if (bytes[i] == (byte)'\n') return "\n";
            if (bytes[i] == (byte)'\r')
                return i + 1 < bytes.Length && bytes[i + 1] == (byte)'\n' ? "\r\n" : "\r";
        }

        return null;
    }
}
