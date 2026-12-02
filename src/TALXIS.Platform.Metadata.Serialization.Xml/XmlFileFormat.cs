using System.Xml.Linq;

namespace TALXIS.Platform.Metadata.Serialization.Xml;

/// <summary>
/// The byte-level shape of an XML file that the XML object model does not keep: whether the file starts with a
/// UTF-8 byte order mark, and which line break it uses. <see cref="System.Xml.XmlReader"/> turns every CRLF into LF
/// on load, so the line break has to be read from the raw bytes.
/// </summary>
internal sealed class XmlFileFormat
{
    private XmlFileFormat(bool hasByteOrderMark, string? newLine)
    {
        HasByteOrderMark = hasByteOrderMark;
        NewLine = newLine;
    }

    public bool HasByteOrderMark { get; }

    /// <summary>The first line break in the file, or <c>null</c> when the file has none.</summary>
    public string? NewLine { get; }

    public static XmlFileFormat Detect(byte[] bytes)
    {
        var hasByteOrderMark = bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF;
        return new XmlFileFormat(hasByteOrderMark, DetectNewLine(bytes));
    }

    /// <summary>Reads the format of an existing file, or returns <c>null</c> when there is no file.</summary>
    public static XmlFileFormat? Detect(string filePath)
    {
        return File.Exists(filePath) ? Detect(File.ReadAllBytes(filePath)) : null;
    }

    /// <summary>The format recorded on a document when it was loaded, or <c>null</c> for a document built in memory.</summary>
    public static XmlFileFormat? Of(XDocument document) => document.Annotation<XmlFileFormat>();

    public void AttachTo(XDocument document)
    {
        document.RemoveAnnotations<XmlFileFormat>();
        document.AddAnnotation(this);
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
