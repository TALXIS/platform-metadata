using System.Xml.Linq;
using TALXIS.Platform.Metadata.Merging;

namespace TALXIS.Platform.Metadata.Serialization.Xml;

/// <summary>
/// Converts between XElement trees and MergeableNode trees.
/// This is the bridge between XML serialization and the format-agnostic merge engine.
/// </summary>
public static class MergeableNodeXmlConverter
{
    private const string SolutionAction = "solutionaction";

    /// <summary>
    /// Converts an XElement tree to a MergeableNode tree.
    /// The "solutionaction" attribute is mapped to <see cref="MergeableNode.Action"/>.
    /// </summary>
    public static MergeableNode FromXElement(XElement element)
    {
        var node = new MergeableNode
        {
            Name = element.Name.LocalName
        };

        foreach (var attr in element.Attributes())
        {
            if (attr.Name.LocalName == SolutionAction)
            {
                node.Action = attr.Value switch
                {
                    "Added" => MergeAction.Added,
                    "Removed" => MergeAction.Removed,
                    "Modified" => MergeAction.Modified,
                    _ => null
                };
            }
            else
            {
                node.SetAttribute(ToAttributeKey(attr), attr.Value);
            }
        }

        if (!element.HasElements && !string.IsNullOrEmpty(element.Value))
        {
            node.TextContent = element.Value;
        }

        foreach (var child in element.Elements())
        {
            node.AddChild(FromXElement(child));
        }

        return node;
    }

    /// <summary>
    /// Converts a MergeableNode tree back to an XElement tree.
    /// <see cref="MergeableNode.Action"/> is mapped to "solutionaction" attribute.
    /// </summary>
    public static XElement ToXElement(MergeableNode node)
    {
        var element = new XElement(node.Name);

        foreach (var kvp in node.Attributes)
        {
            element.SetAttributeValue(ToAttributeName(kvp.Key), kvp.Value);
        }

        if (node.Action != null)
        {
            var actionStr = node.Action switch
            {
                MergeAction.Added => "Added",
                MergeAction.Removed => "Removed",
                MergeAction.Modified => "Modified",
                _ => null
            };
            if (actionStr != null)
            {
                element.SetAttributeValue(SolutionAction, actionStr);
            }
        }

        if (node.Children.Count > 0)
        {
            foreach (var child in node.Children)
            {
                element.Add(ToXElement(child));
            }
        }
        else if (node.TextContent != null)
        {
            element.Value = node.TextContent;
        }

        return element;
    }

    // Plain attributes keep their bare name; namespace declarations become "xmlns:prefix" and
    // namespaced attributes "{namespace}local", so both survive the roundtrip.
    /// <summary>
    /// Whether two elements convert to the same tree: the same name, attributes and child elements, and the same text
    /// on leaves. Whitespace between elements and attribute order do not count.
    /// </summary>
    internal static bool ContentEquals(XElement left, XElement right)
    {
        if (left.Name != right.Name) return false;

        var leftAttributes = left.Attributes().ToDictionary(a => a.Name, a => a.Value);
        var rightAttributes = right.Attributes().ToDictionary(a => a.Name, a => a.Value);
        if (leftAttributes.Count != rightAttributes.Count
            || leftAttributes.Any(attribute =>
                !rightAttributes.TryGetValue(attribute.Key, out var value) || value != attribute.Value))
            return false;

        var leftChildren = left.Elements().ToList();
        var rightChildren = right.Elements().ToList();
        if (leftChildren.Count == 0 && rightChildren.Count == 0) return left.Value == right.Value;

        return leftChildren.Count == rightChildren.Count
            && leftChildren.Zip(rightChildren, ContentEquals).All(same => same);
    }

    private static string ToAttributeKey(XAttribute attribute)
    {
        if (attribute.IsNamespaceDeclaration)
            return attribute.Name.Namespace == XNamespace.None ? "xmlns" : $"xmlns:{attribute.Name.LocalName}";

        return attribute.Name.Namespace == XNamespace.None
            ? attribute.Name.LocalName
            : attribute.Name.ToString();
    }

    private static XName ToAttributeName(string key)
    {
        if (key.StartsWith("xmlns:", StringComparison.Ordinal))
            return XNamespace.Xmlns + key.Substring("xmlns:".Length);

        return XName.Get(key);
    }
}
