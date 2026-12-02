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
    /// is kept), else the CDATA content, else the text. An element with only whitespace returns an empty string.
    /// </summary>
    public static string Read(XElement host)
    {
        if (host.Elements().Any())
            return string.Concat(ContentNodes(host.Nodes()).Select(node => node.ToString(SaveOptions.DisableFormatting)));

        if (host.Nodes().OfType<XCData>().Any())
            return string.Concat(host.Nodes().OfType<XCData>().Select(cdata => cdata.Value));

        return string.IsNullOrWhiteSpace(host.Value) ? string.Empty : host.Value;
    }

    /// <summary>
    /// Stores <paramref name="value"/> in <paramref name="host"/>, leaving the element untouched when the value is unchanged.
    /// CDATA and escaped text keep their encoding. Nested or empty content is written as nested markup, so the value must be
    /// well-formed XML with at least one element.
    /// </summary>
    /// <exception cref="ArgumentException">The value has to be written as nested markup but is not well-formed XML.</exception>
    public static void Write(XElement host, string value)
    {
        if (value == null) throw new ArgumentNullException(nameof(value));
        if (string.Equals(Read(host), value, StringComparison.Ordinal)) return;

        if (!host.Elements().Any() && host.Nodes().OfType<XCData>().ToList() is { Count: > 0 } sections)
        {
            if (value.IndexOf("]]>", StringComparison.Ordinal) >= 0)
            {
                host.Value = value; // CDATA cannot hold "]]>"; escaped text carries the same value.
                return;
            }

            sections[0].Value = value;
            foreach (var extra in sections.Skip(1)) extra.Remove();
            return;
        }

        if (!host.Elements().Any() && !string.IsNullOrWhiteSpace(host.Value))
        {
            host.Value = value;
            return;
        }

        if (string.IsNullOrWhiteSpace(value))
        {
            host.RemoveNodes();
            return;
        }

        var replacement = ParseFragment(value);
        var existing = ContentNodes(host.Nodes());
        if (existing.Count == 0)
        {
            host.RemoveNodes();
            host.Add(replacement);
            return;
        }

        // Keep the indentation around the nested markup and swap only the markup itself.
        existing[0].AddBeforeSelf(replacement);
        foreach (var node in existing) node.Remove();
    }

    /// <summary>The nodes without the leading and trailing whitespace-only text that only indents nested markup.</summary>
    private static List<XNode> ContentNodes(IEnumerable<XNode> nodes)
    {
        var list = nodes.ToList();
        var start = 0;
        var end = list.Count;
        while (start < end && IsWhitespaceText(list[start])) start++;
        while (end > start && IsWhitespaceText(list[end - 1])) end--;
        return list.GetRange(start, end - start);
    }

    private static bool IsWhitespaceText(XNode node) =>
        node is XText text && node is not XCData && string.IsNullOrWhiteSpace(text.Value);

    /// <summary>Parses an XML fragment with DTDs prohibited, without its surrounding whitespace.</summary>
    private static List<XNode> ParseFragment(string value)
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

        if (!nodes.OfType<XElement>().Any())
            throw new ArgumentException("The value contains no XML element.", nameof(value));

        return ContentNodes(nodes);
    }
}
