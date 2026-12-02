using System.Xml.Linq;

namespace TALXIS.Platform.Metadata.Validation;

/// <summary>
/// Shared file-enumeration and file-layout rules for validators that scan a workspace tree.
/// </summary>
internal static class WorkspaceFiles
{
    internal static readonly HashSet<string> IgnoredDirectories = new(StringComparer.OrdinalIgnoreCase)
    {
        "bin", "obj", ".vs", ".git", ".github", "node_modules", "packages", "TestResults"
    };

    internal static IEnumerable<string> Enumerate(string directory, string pattern)
    {
        foreach (var file in Directory.EnumerateFiles(directory, pattern, SearchOption.AllDirectories))
        {
            if (RelativePathParts(directory, file).Any(p => IgnoredDirectories.Contains(p)))
                continue;
            yield return file;
        }
    }

    /// <summary>
    /// Whether a file under <paramref name="directory"/> is solution component data as Dataverse exports it: records of
    /// solution-aware tables and SCF components, whose root element and columns come from the table definition rather
    /// than an XSD. The configured <c>filescope</c> decides the layout:
    /// <list type="bullet">
    /// <item>Individual: one file per record, <c>&lt;entity set&gt;/&lt;key&gt;/&lt;logical name&gt;.xml</c>, root
    /// <c>&lt;logical name&gt;</c>. Child components nest the same shape inside their parent's folder, for example
    /// <c>uxagentprojects/&lt;id&gt;/uxagentprojectfiles/&lt;fileid&gt;/uxagentprojectfile.xml</c>.</item>
    /// <item>Global: one file per table, <c>Assets/&lt;entity set&gt;.xml</c>, root <c>&lt;entity set&gt;</c>.</item>
    /// </list>
    /// </summary>
    internal static bool IsComponentDataFile(string directory, string filePath, XElement root)
    {
        var parts = RelativePathParts(directory, filePath);
        if (!string.Equals(Path.GetFileNameWithoutExtension(parts[parts.Length - 1]), root.Name.LocalName, StringComparison.OrdinalIgnoreCase))
            return false;

        return parts.Length == 2
            ? string.Equals(parts[0], "Assets", StringComparison.OrdinalIgnoreCase)
            : parts.Length > 2 && IsKeyFolder(parts[parts.Length - 2], root);
    }

    /// <summary>
    /// The key folder names the record by its export key, one column's value or <c>name=value</c> pairs sorted by name
    /// and joined by commas, or by its primary id when the table has no export key. The root carries the same columns
    /// as attributes. Dataverse URL-encodes the folder name.
    /// </summary>
    private static bool IsKeyFolder(string folder, XElement root)
    {
        var key = Uri.UnescapeDataString(folder);
        var attributes = root.Attributes().Where(a => !a.IsNamespaceDeclaration).ToList();
        if (attributes.Any(a => string.Equals(a.Value, key, StringComparison.OrdinalIgnoreCase)))
            return true;

        var compositeKey = string.Join(",", attributes
            .OrderBy(a => a.Name.LocalName, StringComparer.Ordinal)
            .Select(a => $"{a.Name.LocalName}={a.Value}"));
        return attributes.Count > 1 && string.Equals(compositeKey, key, StringComparison.OrdinalIgnoreCase);
    }

    private static string[] RelativePathParts(string directory, string filePath)
    {
        var fullDir = Path.GetFullPath(directory);
        var relativePath = Path.GetFullPath(filePath).Substring(fullDir.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        return relativePath.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
    }

    internal static bool IsWebResourcePayload(string filePath)
    {
        if (filePath.EndsWith(".data.xml", StringComparison.OrdinalIgnoreCase)) return false;
        var normalized = filePath.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar);
        return normalized.IndexOf($"{Path.DirectorySeparatorChar}WebResources{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
