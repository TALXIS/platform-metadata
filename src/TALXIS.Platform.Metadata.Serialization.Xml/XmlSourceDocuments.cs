using System.Runtime.CompilerServices;
using System.Xml.Linq;

namespace TALXIS.Platform.Metadata.Serialization.Xml;

/// <summary>
/// The XML documents a component or a workspace was read from, kept so that writing changes only what changed. A
/// component's document goes with the component object, so a component that is removed and added anew is written
/// from scratch. Documents that hold several components, such as <c>Other/Relationships.xml</c>, belong to the
/// workspace and are keyed by name.
/// </summary>
internal static class XmlSourceDocuments
{
    private static readonly ConditionalWeakTable<MetadataBase, XDocument> Components = new();
    private static readonly ConditionalWeakTable<Workspace, Dictionary<string, XDocument>> Files = new();

    public static void Set(MetadataBase component, XDocument document)
    {
        Components.Remove(component);
        Components.Add(component, document);
    }

    public static bool TryGet(MetadataBase component, out XDocument document) =>
        Components.TryGetValue(component, out document!);

    /// <summary>The workspace's documents that hold several components, by name.</summary>
    public static Dictionary<string, XDocument> SharedOf(Workspace workspace) =>
        Files.GetValue(workspace, _ => new Dictionary<string, XDocument>());

    public static void CopyShared(Workspace from, Workspace to)
    {
        var target = SharedOf(to);
        foreach (var document in SharedOf(from))
            target[document.Key] = document.Value;
    }

    /// <summary>Every document the workspace and its components were read from.</summary>
    public static IEnumerable<XDocument> AllOf(Workspace workspace)
    {
        foreach (var document in SharedOf(workspace).Values)
            yield return document;

        foreach (var component in workspace.Types.All.SelectMany(workspace.GetComponents))
        {
            if (TryGet(component, out var document))
                yield return document;
        }
    }

    internal static string SolutionKey(string uniqueName) => $"Solution:{uniqueName}";
}
