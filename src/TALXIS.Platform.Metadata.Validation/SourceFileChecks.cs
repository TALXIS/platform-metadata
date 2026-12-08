using TALXIS.Platform.Metadata.DataMigration;
using TALXIS.Platform.Metadata.Serialization.Xml;

namespace TALXIS.Platform.Metadata.Validation;

/// <summary>
/// The checks that work on files rather than on the loaded model. Each file is read once: a file that cannot be read is
/// reported once, with its position, and every check then runs on the parsed document.
/// </summary>
internal sealed class SourceFileChecks
{
    private readonly SchemaValidator _schemas;
    private readonly JsonValidator _json;
    private readonly SavedQueryValidator _savedQueries = new();
    private readonly CmtDataSchemaValidator _cmtSchemas = new();
    private readonly CmtPackageValidator _cmtPackages = new();

    public SourceFileChecks() : this(new SchemaValidator(), new JsonValidator()) { }

    internal SourceFileChecks(SchemaValidator schemas, JsonValidator json)
    {
        _schemas = schemas;
        _json = json;
    }

    /// <summary>
    /// Whether a problem a reader reported is about a whole file. The file checks read every file a reader reads, so
    /// they have already reported it.
    /// </summary>
    public static bool IsReportedByFileChecks(Diagnostic diagnostic) =>
        diagnostic.Code is ReadDiagnosticCodes.MalformedDocument or ReadDiagnosticCodes.UnreadableFile or ReadDiagnosticCodes.PathNotFound;

    /// <summary>
    /// Checks every XML and JSON file under <paramref name="directory"/>. Files inside one of
    /// <paramref name="solutionRoots"/> are checked as part of that solution; duplicate GUIDs are found across all files.
    /// </summary>
    public void Run(string directory, IReadOnlyList<string> solutionRoots, List<Diagnostic> results)
    {
        var guids = new GuidValidator.Scan(directory);
        foreach (var file in SourceFiles.Enumerate(directory, "*.xml"))
        {
            // A web resource's payload is the resource's own content, not solution XML.
            if (SolutionPackagerLayout.IsWebResourcePayload(file)) continue;

            var document = SourceFiles.TryLoadXml(file, results);
            if (document == null) continue;

            results.AddRange(_savedQueries.ValidateXml(document, file));
            results.AddRange(_cmtSchemas.ValidateXml(document, file));
            guids.Add(file, document);

            // Last: it empties xsi:nil elements in place.
            var root = solutionRoots.FirstOrDefault(r => SourceFiles.IsUnder(r, file));
            results.AddRange(_schemas.ValidateXml(document, file,
                root == null ? null : element => SolutionPackagerLayout.IsComponentDataFile(root, file, element)));

            if (string.Equals(Path.GetFileName(file), CmtPackageLayout.SchemaFileName, StringComparison.OrdinalIgnoreCase))
                CheckCmtPackage(Path.GetDirectoryName(file)!, results);
        }

        foreach (var file in SourceFiles.Enumerate(directory, "*.json"))
        {
            if (!_json.AppliesTo(file)) continue;

            var token = SourceFiles.TryLoadJson(file, results);
            if (token != null) results.AddRange(_json.Validate(token, file));
        }

        guids.Report(results);
    }

    private void CheckCmtPackage(string packageDirectory, List<Diagnostic> results)
    {
        var package = new CmtPackageXmlReader().LoadDirectory(packageDirectory);
        results.AddRange(package.Diagnostics.Where(d => !IsReportedByFileChecks(d)));
        if (package.Data == null) return;

        results.AddRange(_cmtPackages.Validate(package));
        CheckCmtFilePayloads(package, packageDirectory, results);
    }

    // Needs the package folder, so it lives here rather than in the I/O-free CmtPackageValidator. CMT reads a filedata
    // value's payload from files/<value>.bin; without it the record fails to import while the import still succeeds.
    private static void CheckCmtFilePayloads(CmtPackage package, string packageDirectory, List<Diagnostic> results)
    {
        foreach (var dataEntity in package.Data!.Entities)
        {
            var schemaEntity = package.Schema.FindEntity(dataEntity.Name);
            if (schemaEntity == null) continue;

            foreach (var field in dataEntity.Records.SelectMany(r => r.Fields))
            {
                if (string.IsNullOrEmpty(field.Value) || schemaEntity.FindField(field.Name)?.Type != CmtFieldTypes.FileData) continue;
                // The value is a file name segment; one with separators or other invalid characters (../x) counts as missing.
                if (field.Value!.IndexOfAny(Path.GetInvalidFileNameChars()) < 0
                    && File.Exists(Path.Combine(packageDirectory, CmtPackageLayout.FilesDirectory, field.Value + ".bin"))) continue;

                results.Add(Diagnostic.Warning(ValidationDiagnostics.CmtDataFilePayloadMissing,
                    $"CMT data.xml field '{dataEntity.Name}.{field.Name}' references file '{field.Value}', but {CmtPackageLayout.FilesDirectory}/{field.Value}.bin is missing. CMT fails that record's import without failing the package.",
                    field.Source));
            }
        }
    }
}
