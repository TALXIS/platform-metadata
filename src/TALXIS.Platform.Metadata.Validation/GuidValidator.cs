using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using TALXIS.Platform.Metadata.Serialization.Xml;

namespace TALXIS.Platform.Metadata.Validation;

/// <summary>
/// Scans XML files in a workspace directory for duplicate GUIDs across component types.
/// </summary>
public sealed class GuidValidator
{
    private static readonly Regex GuidPattern = new Regex(
        @"\{?[a-fA-F0-9]{8}-[a-fA-F0-9]{4}-[a-fA-F0-9]{4}-[a-fA-F0-9]{4}-[a-fA-F0-9]{12}\}?",
        RegexOptions.Compiled);

    // Filename suffix of a component's managed-layer counterpart ({id}_managed.xml).
    private const string ManagedLayerSuffix = "_managed";

    /// <summary>
    /// Identity rules for child elements: the element's text content carries
    /// a component GUID when its local name matches AND the file path contains
    /// at least one of the associated patterns.
    /// </summary>
    private static readonly (string ElementName, string FilePattern)[] IdentityRules =
    {
        ("savedqueryid",                    "SavedQueries"),
        ("savedqueryvisualizationid",       "SavedQueries"),
        ("formid",                          "FormXml"),
        ("WebResourceId",                   ".data.xml"),
        ("WorkflowId",                      "Workflows"),
        ("PluginTypeId",                    "PluginAssemblies"),
        ("connectionroleid",                "ConnectionRoles"),
        ("OptionSetId",                     "OptionSets"),
        ("environmentvariabledefinitionid", "environmentvariabledefinitions"),
        ("environmentvariablevalueid",      "environmentvariabledefinitions"),
    };

    /// <summary>
    /// Identity rules for attributes on root/top-level elements: the attribute
    /// value carries a component GUID when the attribute name matches AND the
    /// file path contains at least one of the associated patterns.
    /// </summary>
    private static readonly (string AttributeName, string FilePattern)[] AttributeIdentityRules =
    {
        ("SdkMessageProcessingStepId",  "SdkMessageProcessingSteps"),
        ("PluginAssemblyId",            "PluginAssemblies"),
        ("WorkflowId",                  "Workflows"),
        ("id",                          "Roles"),
        ("id",                          "ConnectionRoles"),
        ("AppModuleId",                 "AppModules"),
    };

    private static readonly Dictionary<string, List<string>> IdentityLookup;

    private static readonly Dictionary<string, List<string>> AttributeIdentityLookup;

    private static readonly HashSet<string> ComponentRootDirectories = new(ComponentDefinitionRegistry.GetAll().Select(d => d.Directory), StringComparer.OrdinalIgnoreCase);
        
    static GuidValidator()
    {
        IdentityLookup = BuildLookup(IdentityRules);
        AttributeIdentityLookup = BuildLookup(AttributeIdentityRules);
    }

    private static Dictionary<string, List<string>> BuildLookup((string Name, string FilePattern)[] rules)
    {
        var lookup = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, filePattern) in rules)
        {
            if (!lookup.TryGetValue(name, out var patterns))
            {
                patterns = new List<string>();
                lookup[name] = patterns;
            }
            patterns.Add(filePattern);
        }
        return lookup;
    }

    private readonly struct GuidLocation
    {
        public GuidLocation(string relativePath, string elementName, SourceLocation location)
        {
            RelativePath = relativePath;
            ElementName = elementName;
            Location = location;
        }

        public string RelativePath { get; }
        public string ElementName { get; }
        public SourceLocation Location { get; }
    }

    /// <summary>
    /// Reports identity GUIDs that more than one component uses, across every XML file under
    /// <paramref name="workspacePath"/>. A file that cannot be read is reported and skipped.
    /// </summary>
    public IReadOnlyList<Diagnostic> ValidateDirectory(string workspacePath)
    {
        var results = new List<Diagnostic>();
        if (!Directory.Exists(workspacePath))
        {
            results.Add(Diagnostic.Error(ReadDiagnosticCodes.PathNotFound, $"Directory not found: {workspacePath}", new SourceLocation(workspacePath)));
            return results;
        }

        var scan = new Scan(workspacePath);
        foreach (var file in SourceFiles.Enumerate(workspacePath, "*.xml"))
        {
            var document = SourceFiles.TryLoadXml(file, results);
            if (document != null) scan.Add(file, document);
        }

        scan.Report(results);
        return results;
    }

    /// <summary>Collects identity GUIDs from documents that are already loaded, then reports the duplicates.</summary>
    internal sealed class Scan
    {
        private readonly string _root;
        private readonly Dictionary<string, List<GuidLocation>> _guids = new(StringComparer.OrdinalIgnoreCase);

        /// <param name="root">The folder the file paths in messages are relative to.</param>
        public Scan(string root) => _root = root;

        public void Add(string filePath, XDocument document)
        {
            if (document.Root != null)
                ScanElements(document.Root, filePath, SourceFiles.RelativePath(_root, filePath), _guids);
        }

        public void Report(ICollection<Diagnostic> results)
        {
            foreach (var entry in _guids)
            {
                var locations = entry.Value;
                if (locations.Count < 2)
                    continue;

                for (int i = 0; i < locations.Count; i++)
                {
                    var loc = locations[i];
                    var locComponent = GetComponentIdentity(loc.RelativePath);

                    var otherFiles = locations
                        .Where((l, idx) => idx != i &&
                            !string.Equals(GetComponentIdentity(l.RelativePath), locComponent, StringComparison.OrdinalIgnoreCase))
                        .Select(l => l.RelativePath)
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .ToArray();

                    if (otherFiles.Length == 0)
                        continue;

                    results.Add(Diagnostic.Error(ValidationDiagnostics.DuplicateGuid,
                        $"Duplicate GUID {{{entry.Key}}} in <{loc.ElementName}>. Also found in: {string.Join(", ", otherFiles)}",
                        loc.Location));
                }
            }
        }
    }

    private static void ScanElements(XElement element, string filePath, string relativePath, Dictionary<string, List<GuidLocation>> guidMap)
    {
        // Scan attributes for identity GUIDs
        foreach (var attr in element.Attributes())
        {
            if (IsIdentityAttribute(attr.Name.LocalName, relativePath))
            {
                var value = attr.Value.Trim();
                if (GuidPattern.IsMatch(value))
                {
                    var normalized = NormalizeGuid(value);
                    if (normalized != null)
                    {
                        AddGuid(guidMap, normalized, new GuidLocation(relativePath, $"@{attr.Name.LocalName}", SourceFiles.Locate(filePath, element)));
                    }
                }
            }
        }

        // Scan leaf element text for identity GUIDs
        if (!element.HasElements)
        {
            var localName = element.Name.LocalName;

            if (!IsInsideParameters(element) && IsIdentityElement(localName, relativePath))
            {
                var value = element.Value.Trim();
                if (GuidPattern.IsMatch(value))
                {
                    var normalized = NormalizeGuid(value);
                    if (normalized != null)
                    {
                        AddGuid(guidMap, normalized, new GuidLocation(relativePath, localName, SourceFiles.Locate(filePath, element)));
                    }
                }
            }
        }

        foreach (var child in element.Elements())
        {
            ScanElements(child, filePath, relativePath, guidMap);
        }
    }

    private static bool IsInsideParameters(XElement element)
    {
        var parent = element.Parent;
        while (parent != null)
        {
            if (parent.Name.LocalName.Equals("parameters", StringComparison.OrdinalIgnoreCase))
                return true;
            parent = parent.Parent;
        }
        return false;
    }

    private static bool IsIdentityElement(string elementName, string filePath)
    {
        return MatchesLookup(IdentityLookup, elementName, filePath);
    }

    private static bool IsIdentityAttribute(string attributeName, string filePath)
    {
        return MatchesLookup(AttributeIdentityLookup, attributeName, filePath);
    }

    private static bool MatchesLookup(Dictionary<string, List<string>> lookup, string name, string filePath)
    {
        if (!lookup.TryGetValue(name, out var patterns))
            return false;

        if (patterns.Count == 0)
            return true;

        var segments = filePath.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

        foreach (var pattern in patterns)
        {
            var isFilePattern = pattern.IndexOf('.') >= 0;
            foreach (var segment in segments)
            {
                if (isFilePattern
                    ? segment.EndsWith(pattern, StringComparison.OrdinalIgnoreCase)
                    : segment.Equals(pattern, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
        }

        return false;
    }

    private static string? NormalizeGuid(string raw)
    {
        var stripped = raw.Trim().TrimStart('{').TrimEnd('}').ToLowerInvariant();
        if (Guid.TryParse(stripped, out var parsed))
            return parsed.ToString("D");
        return null;
    }

    private static string GetComponentIdentity(string relativePath)
    {
        var segments = relativePath.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

        var anchor = Array.FindIndex(segments, s => ComponentRootDirectories.Contains(s));
        var scoped = anchor >= 0 ? segments.Skip(anchor).ToArray() : segments;

        if (scoped.Length > 0)
        {
            var file = scoped[scoped.Length - 1];
            var ext = Path.GetExtension(file);
            var name = Path.GetFileNameWithoutExtension(file);

            if (name.EndsWith(ManagedLayerSuffix, StringComparison.OrdinalIgnoreCase))
            {
                name = name.Substring(0, name.Length - ManagedLayerSuffix.Length);
            }
            
            scoped[scoped.Length - 1] = name + ext;
        }

        return string.Join(Path.DirectorySeparatorChar.ToString(), scoped);
    }

    private static void AddGuid(Dictionary<string, List<GuidLocation>> map, string guid, GuidLocation location)
    {
        if (!map.TryGetValue(guid, out var list))
        {
            list = new List<GuidLocation>();
            map[guid] = list;
        }
        list.Add(location);
    }
}
