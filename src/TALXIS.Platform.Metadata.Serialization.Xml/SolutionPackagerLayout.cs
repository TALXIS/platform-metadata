using System.Xml.Linq;

namespace TALXIS.Platform.Metadata.Serialization.Xml;

/// <summary>
/// Where SolutionPackager puts components in a solution folder.
/// </summary>
internal static class SolutionPackagerLayout
{
    /// <summary>The top-level folders SolutionPackager writes components into.</summary>
    public static readonly IReadOnlyCollection<string> ComponentDirectories = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "AppModuleSiteMaps", "AppModules", "CanvasApps", "ChannelAccess", "ComplexControls", "Controls", "Dashboards",
        "Dialogs", "Entities", "EntityDataProviders", "EntityDataSources", "EntityPrivileges", "EnvironmentVariables",
        "InteractionCentricDashboards", "Maps", "MobileOfflineProfiles", "OptionSets", "OrganizationSettings", "Other",
        "PluginAssemblies", "Reports", "Roles", "SdkMessageProcessingSteps", "SdkMessages", "ServicePlans",
        "StoredProcedures", "SyncAttributeMappingProfiles", "TeamTemplates", "Templates", "WebResources", "WebWizards",
        "Workflows",
    };

    /// <summary>The solution manifest of the solution folder <paramref name="solutionRoot"/>: <c>Other/Solution.xml</c>.</summary>
    public static string ManifestPath(string solutionRoot) => Path.Combine(solutionRoot, "Other", "Solution.xml");

    /// <summary>Whether <paramref name="directory"/> is a solution folder, which its manifest marks.</summary>
    public static bool IsSolutionRoot(string directory) => File.Exists(ManifestPath(directory));

    /// <summary>The solution folder whose manifest is <paramref name="manifestPath"/>.</summary>
    public static string? SolutionRootOf(string manifestPath) => Path.GetDirectoryName(Path.GetDirectoryName(manifestPath));

    /// <summary>The relationships no table file holds, relative to the solution folder.</summary>
    public static readonly string RelationshipsFile = Path.Combine("Other", "Relationships.xml");

    /// <summary>The folder of per-table relationship files, relative to the solution folder.</summary>
    public static readonly string RelationshipsDirectory = Path.Combine("Other", "Relationships");

    /// <summary>The relationship file of <paramref name="entityLogicalName"/>, relative to the solution folder.</summary>
    public static string EntityRelationshipsFile(string entityLogicalName) => Path.Combine(RelationshipsDirectory, entityLogicalName + ".xml");

    /// <summary>The table whose relationship file is <paramref name="filePath"/>, or null when it is not one.</summary>
    public static string? EntityOfRelationshipsFile(string filePath)
    {
        var directory = Path.GetDirectoryName(filePath);
        var parent = directory == null ? null : Path.GetDirectoryName(directory);
        return parent != null
            && string.Equals(Path.GetFileName(directory), "Relationships", StringComparison.OrdinalIgnoreCase)
            && string.Equals(Path.GetFileName(parent), "Other", StringComparison.OrdinalIgnoreCase)
            ? Path.GetFileNameWithoutExtension(filePath)
            : null;
    }

    /// <summary>
    /// The logical name in a table's <c>Entity.xml</c>: on <c>EntityInfo/entity</c>, or in <c>Name</c> for a stub
    /// without <c>EntityInfo</c>.
    /// </summary>
    public static string? EntityName(XElement entityRoot) =>
        entityRoot.Element("EntityInfo")?.Element("entity")?.Attribute("Name")?.Value ?? entityRoot.Element("Name")?.Value;

    /// <summary>Whether <paramref name="path"/> is a cloud flow definition: a JSON file in the <c>Workflows</c> folder.</summary>
    public static bool IsFlowDefinitionFile(string path) =>
        string.Equals(Path.GetExtension(path), ".json", StringComparison.OrdinalIgnoreCase)
        && (Path.GetDirectoryName(path) ?? string.Empty).Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            .Any(segment => string.Equals(segment, "Workflows", StringComparison.OrdinalIgnoreCase));

    /// <summary>Whether the file is the managed layer of a component, written next to it as <c>{name}_managed.xml</c>.</summary>
    public static bool IsManagedVariant(string path) =>
        Path.GetFileNameWithoutExtension(path).EndsWith(ManagedVariantSuffix, StringComparison.OrdinalIgnoreCase);

    /// <summary>The file name of the component whose managed layer <paramref name="fileName"/> is, or the name itself.</summary>
    public static string WithoutManagedVariantSuffix(string fileName)
    {
        var name = Path.GetFileNameWithoutExtension(fileName);
        return IsManagedVariant(fileName) ? name.Substring(0, name.Length - ManagedVariantSuffix.Length) + Path.GetExtension(fileName) : fileName;
    }

    private const string ManagedVariantSuffix = "_managed";

    /// <summary>
    /// Whether a file under <paramref name="directory"/> is solution component data as Dataverse exports it: records of
    /// solution-aware tables and SCF components, whose root element and columns come from the table definition rather
    /// than an XSD. The configured <c>filescope</c> decides the layout:
    /// <list type="bullet">
    /// <item>Individual: one file per record, <c>&lt;entity set&gt;/&lt;key&gt;/&lt;logical name&gt;.xml</c>, root
    /// <c>&lt;logical name&gt;</c>. Each child component level adds an <c>&lt;entity set&gt;/&lt;key&gt;</c> pair inside
    /// its parent's folder, for example <c>uxagentprojects/&lt;id&gt;/uxagentprojectfiles/&lt;fileid&gt;/uxagentprojectfile.xml</c>,
    /// so the path always has an odd number of segments.</item>
    /// <item>Global: one file per table, <c>Assets/&lt;entity set&gt;.xml</c>, root <c>&lt;entity set&gt;</c>.</item>
    /// </list>
    /// Dataverse writes the root element exactly as the file name and without a namespace.
    /// </summary>
    internal static bool IsComponentDataFile(string directory, string filePath, XElement root)
    {
        var parts = RelativePathParts(directory, filePath);
        if (root.Name.Namespace != XNamespace.None
            || !string.Equals(Path.GetFileNameWithoutExtension(parts[parts.Length - 1]), root.Name.LocalName, StringComparison.Ordinal))
            return false;

        if (parts.Length == 2)
            return string.Equals(parts[0], "Assets", StringComparison.OrdinalIgnoreCase);

        return parts.Length >= 3 && parts.Length % 2 == 1 && IsKeyFolder(parts[parts.Length - 2], root);
    }

    /// <summary>
    /// The key folder names the record by its export key, one column's value or <c>name=value</c> pairs sorted by name
    /// and joined by commas, or by its primary id when the table has no export key. The root carries those columns
    /// as attributes, possibly with others. Dataverse URL-encodes the folder name.
    /// </summary>
    private static bool IsKeyFolder(string folder, XElement root)
    {
        var key = Uri.UnescapeDataString(folder);
        if (root.Attributes().Any(a => !a.IsNamespaceDeclaration && string.Equals(a.Value, key, StringComparison.OrdinalIgnoreCase)))
            return true;

        var pairs = key.Split(',').Select(pair => pair.Split(new[] { '=' }, 2)).ToList();
        return pairs.Count > 1
            && pairs.All(pair => pair.Length == 2
                && root.Attributes().Any(a => a.Name.LocalName == pair[0] && string.Equals(a.Value, pair[1], StringComparison.OrdinalIgnoreCase)));
    }

    private static string[] RelativePathParts(string directory, string filePath) =>
        SourceFiles.RelativePath(directory, filePath).Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

    /// <summary>Whether the file is a web resource's own content rather than solution XML.</summary>
    internal static bool IsWebResourcePayload(string filePath)
    {
        if (filePath.EndsWith(".data.xml", StringComparison.OrdinalIgnoreCase)) return false;
        var normalized = filePath.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar);
        return normalized.IndexOf($"{Path.DirectorySeparatorChar}WebResources{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
