using System.Text;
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

            var view = new FetchXmlElement(element.Name.ToString(), positions.ElementStart(element), attributes.ToArray(), text, next.Value);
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
            if (c != ' ' && c != '\t' && c != '\r' && c != '\n') return false;
        return true;
    }

    internal static bool IsWhiteSpace(string value)
    {
        foreach (var c in value)
            if (!char.IsWhiteSpace(c)) return false;
        return true;
    }
}
