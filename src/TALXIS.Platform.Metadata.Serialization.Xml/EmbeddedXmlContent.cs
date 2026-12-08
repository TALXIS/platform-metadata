using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace TALXIS.Platform.Metadata.Serialization.Xml;

/// <summary>
/// Reads and writes an XML document embedded in a host element, such as a saved query's <c>&lt;fetchxml&gt;</c> or
/// <c>&lt;layoutxml&gt;</c>. The document can be nested markup (what SolutionPackager writes), a CDATA section, or
/// escaped text; writing keeps the encoding the file already uses.
/// </summary>
internal static class EmbeddedXmlContent
{
    /// <summary>
    /// Returns the embedded document: the nested markup serialized without reformatting (so the file's own whitespace
    /// is kept), else the character content (CDATA sections and escaped text, concatenated). Indentation around the
    /// document is ignored, so an element with only whitespace returns an empty string.
    /// </summary>
    public static string Read(XElement host)
    {
        var content = ContentNodes(host.Nodes());
        return host.Elements().Any() ? string.Concat(content.Select(Serialize)) : Inspect(content).Text;
    }

    /// <summary>
    /// What <paramref name="host"/> holds, for checking it: the nested root element and anything stray next to it, or the
    /// character content with its positions in the file. The same content <see cref="Read"/> returns as a string.
    /// </summary>
    public static EmbeddedXmlDocument Inspect(XElement host) => Inspect(ContentNodes(host.Nodes()));

    private static EmbeddedXmlDocument Inspect(List<XNode> content) => new(content);

    /// <summary>
    /// Stores <paramref name="value"/> in <paramref name="host"/>, leaving the element untouched when the value is unchanged.
    /// Character content keeps its encoding: one CDATA section if the file used CDATA (escaped text when the value contains
    /// <c>]]&gt;</c>), else escaped text. Nested or empty content is written as nested markup, so the value must be a
    /// well-formed XML document: exactly one root element and no text outside it.
    /// </summary>
    /// <exception cref="ArgumentException">The value has to be written as nested markup but is not a well-formed XML document.</exception>
    public static void Write(XElement host, string value)
    {
        if (value == null) throw new ArgumentNullException(nameof(value));
        if (string.Equals(Read(host), value, StringComparison.Ordinal)) return;

        var content = ContentNodes(host.Nodes());
        if (!host.Elements().Any() && content.OfType<XText>().Any())
        {
            var useCData = content.OfType<XCData>().Any() && value.IndexOf("]]>", StringComparison.Ordinal) < 0;
            ReplaceContent(content, new[] { useCData ? new XCData(value) : new XText(value) });
            return;
        }

        if (value.All(XmlConvert.IsWhitespaceChar))
        {
            host.RemoveNodes();
            return;
        }

        var replacement = ParseDocument(value);
        if (content.Count == 0)
        {
            host.RemoveNodes();
            host.Add(replacement);
            return;
        }

        ReplaceContent(content, replacement);
    }

    /// <summary>
    /// Serializes a node without reformatting and with line feeds, unlike <see cref="XNode.ToString(SaveOptions)"/>,
    /// which writes <see cref="Environment.NewLine"/> and so returns CRLF on Windows.
    /// </summary>
    private static string Serialize(XNode node)
    {
        var settings = new XmlWriterSettings
        {
            OmitXmlDeclaration = true,
            ConformanceLevel = ConformanceLevel.Fragment,
            NewLineChars = "\n",
            NewLineHandling = NewLineHandling.Replace,
        };

        var builder = new StringBuilder();
        using (var writer = XmlWriter.Create(builder, settings))
        {
            node.WriteTo(writer);
        }

        return builder.ToString();
    }

    /// <summary>Swaps the content nodes for <paramref name="replacement"/>, keeping the indentation around them.</summary>
    private static void ReplaceContent(List<XNode> content, IEnumerable<XNode> replacement)
    {
        content[0].AddBeforeSelf(replacement);
        foreach (var node in content) node.Remove();
    }

    /// <summary>The nodes without the leading and trailing text of only XML whitespace, which only indents the content.</summary>
    private static List<XNode> ContentNodes(IEnumerable<XNode> nodes)
    {
        var list = nodes.ToList();
        var start = 0;
        var end = list.Count;
        while (start < end && IsWhitespaceText(list[start])) start++;
        while (end > start && IsWhitespaceText(list[end - 1])) end--;
        return list.GetRange(start, end - start);
    }

    private static bool IsWhitespaceText(XNode node) => node is XText && !EmbeddedXmlDocument.IsContentText(node);

    /// <summary>
    /// Parses a value that must be an XML document (exactly one root element, no text outside it, DTDs prohibited) and
    /// returns its nodes without surrounding whitespace.
    /// </summary>
    private static List<XNode> ParseDocument(string value)
    {
        var settings = new XmlReaderSettings
        {
            ConformanceLevel = ConformanceLevel.Fragment,
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
        };

        var nodes = new List<XNode>();
        try
        {
            using var stringReader = new StringReader(value);
            using var reader = XmlReader.Create(stringReader, settings);
            reader.Read();
            while (!reader.EOF && reader.NodeType != XmlNodeType.None)
                nodes.Add(XNode.ReadFrom(reader)); // ReadFrom advances past the node it returns.
        }
        catch (XmlException ex)
        {
            throw new ArgumentException($"The value is not well-formed XML: {ex.Message}", nameof(value), ex);
        }

        var content = ContentNodes(nodes);
        var roots = content.OfType<XElement>().Count();
        if (roots != 1)
            throw new ArgumentException($"The value has {roots} root elements; exactly one is required.", nameof(value));
        if (content.Any(EmbeddedXmlDocument.IsContentText))
            throw new ArgumentException("The value has text outside its root element.", nameof(value));

        return content;
    }
}
