using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace TALXIS.Platform.Metadata.Query.FetchXml;

/// <summary>Builds the read-only views of an element tree and notes whether any value is a placeholder.</summary>
internal static class FetchXmlViewBuilder
{
    /// <summary>Builds the views of <paramref name="root"/> and everything inside it.</summary>
    /// <param name="templated">True when a value holds a placeholder such as <c>{0}</c>.</param>
    public static FetchXmlElement Build(XElement root, SourcePositionMap positions, out bool templated)
    {
        templated = false;
        FetchXmlElement? rootView = null;

        // An explicit stack, not recursion, so deeply nested input cannot overflow the stack.
        var pending = new Stack<KeyValuePair<XElement, FetchXmlElement?>>();
        pending.Push(new KeyValuePair<XElement, FetchXmlElement?>(root, null));
        while (pending.Count > 0)
        {
            var next = pending.Pop();
            var element = next.Key;

            var attributes = new List<FetchXmlAttribute>();
            foreach (var attribute in element.Attributes())
            {
                if (attribute.IsNamespaceDeclaration) continue;
                templated |= HasPlaceholder(attribute.Value);
                attributes.Add(new FetchXmlAttribute(attribute.Name.ToString(), attribute.Value, positions.Of(attribute)));
            }

            var text = OwnText(element);
            templated |= text != null && HasPlaceholder(text);

            var view = new FetchXmlElement(element.Name.ToString(), positions.ElementStart(element), attributes.ToArray(), text, next.Value)
            {
                TextLocation = text == null ? null : TextStart(element, positions)
            };
            rootView ??= view;

            // Pushed in reverse so children are built, and so added to their parent, in document order.
            var children = element.Elements().ToList();
            for (var i = children.Count - 1; i >= 0; i--)
                pending.Push(new KeyValuePair<XElement, FetchXmlElement?>(children[i], view));
        }

        return rootView!;
    }

    /// <summary>Text and CDATA directly inside the element; null when there is none, or only whitespace around child elements.</summary>
    private static string? OwnText(XElement element)
    {
        // Joined once with a builder: many small text or CDATA pieces must not cost quadratic copying.
        StringBuilder? builder = null;
        foreach (var node in element.Nodes())
            if (node is XText part) // XCData derives from XText
                (builder ??= new StringBuilder()).Append(part.Value);

        if (builder == null || builder.Length == 0) return null;
        var text = builder.ToString();
        // Only XML whitespace (space, tab, CR, LF) is indentation; a non-breaking space between elements is content.
        return element.HasElements && IsXmlWhiteSpace(text) ? null : text;
    }

    /// <summary>
    /// Where the element's first character of text other than XML whitespace is, or where its text starts when it is all
    /// whitespace. Exact in CDATA and plain text; after an entity or character reference the column is approximate.
    /// </summary>
    private static SourceLocation? TextStart(XElement element, SourcePositionMap positions)
    {
        XText? first = null;
        foreach (var node in element.Nodes())
        {
            if (node is not XText part) continue;
            first ??= part;

            var value = part.Value;
            var index = 0;
            while (index < value.Length && IsXmlWhiteSpace(value[index])) index++;
            if (index == value.Length) continue;

            if (part is not IXmlLineInfo info || !info.HasLineInfo()) return null;
            int line = info.LineNumber, column = info.LinePosition;
            for (var i = 0; i < index; i++)
            {
                // CRLF and a lone CR were normalised to LF when the XML was read.
                if (value[i] == '\n') { line++; column = 1; }
                else column++;
            }
            return positions.Map(line, column);
        }

        return first == null ? null : positions.Of(first);
    }

    /// <summary>True when the value holds a placeholder such as <c>{0}</c>, which quick-find views use for the search text.</summary>
    internal static bool HasPlaceholder(string value)
    {
        for (var open = value.IndexOf('{'); open >= 0; open = value.IndexOf('{', open + 1))
        {
            var i = open + 1;
            while (i < value.Length && value[i] >= '0' && value[i] <= '9') i++;
            if (i > open + 1 && i < value.Length && value[i] == '}') return true;
        }
        return false;
    }

    private static bool IsXmlWhiteSpace(string value)
    {
        foreach (var c in value)
            if (!IsXmlWhiteSpace(c)) return false;
        return true;
    }

    private static bool IsXmlWhiteSpace(char c) => c is ' ' or '\t' or '\r' or '\n';

    internal static bool IsWhiteSpace(string value)
    {
        foreach (var c in value)
            if (!char.IsWhiteSpace(c)) return false;
        return true;
    }
}
