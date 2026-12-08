using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Schema;
using TALXIS.Platform.Metadata.Serialization.Xml;

namespace TALXIS.Platform.Metadata.Validation;

/// <summary>
/// Validates JSON files against embedded JSON Schema definitions.
/// </summary>
public sealed class JsonValidator
{
    private readonly Dictionary<string, JSchema> _routedSchemas = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<JSchema> _explicitSchemas = new();
    private readonly bool _useRouting;

    /// <summary>
    /// Creates a validator pre-loaded with all embedded JSON schemas. Each file is
    /// validated only against the schema that applies to it (resolved by file name
    /// and location); files that match no schema are left untouched.
    /// </summary>
    public JsonValidator()
    {
        foreach (var name in SchemaResourceLoader.GetAvailableSchemas().Where(n => n.EndsWith(".json")))
        {
            using var stream = SchemaResourceLoader.OpenSchema(name);
            using var reader = new StreamReader(stream);
            var dotIndex = name.IndexOf('.');
            var stem = dotIndex > 0 ? name.Substring(0, dotIndex) : name;
            _routedSchemas[stem] = JSchema.Parse(reader.ReadToEnd());
        }

        _useRouting = true;
    }

    internal JsonValidator(IEnumerable<JSchema> schemas)
    {
        if (schemas is null)
            throw new ArgumentNullException(nameof(schemas));

        _explicitSchemas.AddRange(schemas);
        _useRouting = false;
    }

    /// <summary>
    /// Validates a JSON file against the schema that applies to it.
    /// </summary>
    public IReadOnlyList<Diagnostic> ValidateFile(string filePath)
    {
        if (!AppliesTo(filePath)) return System.Array.Empty<Diagnostic>();

        var results = new List<Diagnostic>();
        var token = SourceFiles.TryLoadJson(filePath, results);
        return token == null ? results : Validate(token, filePath);
    }

    /// <summary>Whether any schema applies to <paramref name="filePath"/>; other JSON files are not read.</summary>
    internal bool AppliesTo(string filePath) => (_useRouting ? ResolveSchemas(filePath) : _explicitSchemas).Count > 0;

    /// <summary>
    /// Validates a loaded JSON document against the schema that applies to <paramref name="filePath"/>. It passes when it
    /// matches any of them.
    /// </summary>
    internal IReadOnlyList<Diagnostic> Validate(JToken token, string filePath)
    {
        var schemas = _useRouting ? ResolveSchemas(filePath) : _explicitSchemas;
        var allErrors = new List<Diagnostic>();
        foreach (var schema in schemas)
        {
            var schemaErrors = ValidateAgainstSchema(token, schema, filePath);
            if (schemaErrors.Count == 0)
                return System.Array.Empty<Diagnostic>();

            allErrors.AddRange(schemaErrors);
        }

        return allErrors;
    }

    private IReadOnlyList<JSchema> ResolveSchemas(string filePath)
    {
        if (_routedSchemas.TryGetValue("Flow", out var flow) && IsFlowDefinition(filePath))
            return new[] { flow };

        return System.Array.Empty<JSchema>();
    }

    private static bool IsFlowDefinition(string filePath)
    {
        var segments = filePath.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        return segments.Any(s => s.Equals("Workflows", StringComparison.OrdinalIgnoreCase));
    }

    private static IReadOnlyList<Diagnostic> ValidateAgainstSchema(JToken token, JSchema schema, string filePath)
    {
        var results = new List<Diagnostic>();

        token.Validate(schema, (_, args) =>
        {
            var error = args.ValidationError;
            var location = ResolveLocation(token, error);
            results.Add(Diagnostic.Error(ValidationDiagnostics.JsonSchemaViolation, error.Message,
                new SourceLocation(filePath, location.lineNumber, location.linePosition)));
        });

        return results;
    }

    private static (int? lineNumber, int? linePosition) ResolveLocation(JToken root, ValidationError error)
    {
        var location = TryGetLineInfo(error);
        if (location.lineNumber.HasValue || location.linePosition.HasValue)
            return location;

        location = TryGetLineInfo(root, error.Path);
        if (location.lineNumber.HasValue || location.linePosition.HasValue)
            return location;

        foreach (var childError in error.ChildErrors)
        {
            location = ResolveLocation(root, childError);
            if (location.lineNumber.HasValue || location.linePosition.HasValue)
                return location;
        }

        return (null, null);
    }

    private static (int? lineNumber, int? linePosition) TryGetLineInfo(ValidationError error)
    {
        var value = error.Value;
        if (value is IJsonLineInfo lineInfo && lineInfo.HasLineInfo())
        {
            int? lineNumber = lineInfo.LineNumber > 0 ? lineInfo.LineNumber : null;
            int? linePosition = lineInfo.LinePosition > 0 ? lineInfo.LinePosition : null;
            return (lineNumber, linePosition);
        }

        return (null, null);
    }

    private static (int? lineNumber, int? linePosition) TryGetLineInfo(JToken root, string? path)
    {
        JToken? token;
        if (string.IsNullOrEmpty(path))
            token = root;
        else
        {
            var nonNullPath = path!;
            token = root.SelectToken(nonNullPath, false);
        }

        if (token is IJsonLineInfo lineInfo && lineInfo.HasLineInfo())
        {
            int? lineNumber = lineInfo.LineNumber > 0 ? lineInfo.LineNumber : null;
            int? linePosition = lineInfo.LinePosition > 0 ? lineInfo.LinePosition : null;
            return (lineNumber, linePosition);
        }

        return (null, null);
    }
}
