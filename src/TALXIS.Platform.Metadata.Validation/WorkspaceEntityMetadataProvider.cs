using TALXIS.Platform.Metadata.Components;
using TALXIS.Platform.Metadata.Serialization.Xml;

namespace TALXIS.Platform.Metadata.Validation;

/// <summary>
/// The tables of a <see cref="Workspace"/> as the target environment sees them: every solution's copy of a table combined.
/// A table that is not in the workspace is <see cref="MetadataLookupStatus.Unknown"/>, since the environment can have
/// tables no loaded solution holds.
/// </summary>
/// <remarks>
/// <see cref="XmlWorkspaceReader.LoadMany"/> keeps only the copy of the solution loaded last, so a shell an app solution holds
/// would otherwise hide the columns the owning solution declares.
/// Temporary: internal until the core metamodel resolves an effective table across solution layers the way Dataverse does
/// (table properties top-wins, columns and relationships combined per component). Callers should then read that view instead.
/// </remarks>
internal sealed class WorkspaceEntityMetadataProvider : IEntityMetadataProvider
{
    private readonly Workspace _metadata;
    private readonly Dictionary<string, List<EntityMetadata>> _copies;
    private readonly Dictionary<string, EntityMetadata?> _combined = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, EntityMetadataResult> _results = new(StringComparer.OrdinalIgnoreCase);

    public WorkspaceEntityMetadataProvider(Workspace metadata)
    {
        _metadata = metadata;
        _copies = metadata.Layers.Stacks
            .Where(s => string.Equals(s.Identity.TypeName, SolutionComponentTypes.Entity.Name, StringComparison.OrdinalIgnoreCase))
            .SelectMany(s => s.Layers.Select(l => l.Metadata).OfType<EntityMetadata>())
            .GroupBy(e => e.LogicalName, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.Distinct().ToList(), StringComparer.OrdinalIgnoreCase);
    }

    /// <inheritdoc />
    public EntityMetadataResult RetrieveEntity(EntityMetadataRequest request)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        if (string.IsNullOrEmpty(request.LogicalName)) return EntityMetadataResult.NotFound();

        // Validators ask about the same table once per record field, so each table's result is worked out once.
        if (!_results.TryGetValue(request.LogicalName!, out var result))
        {
            var table = Find(request.LogicalName!);
            result = table == null
                ? EntityMetadataResult.Unknown($"Table '{request.LogicalName}' is not in the workspace.")
                : EntityMetadataResult.Found(table, attributesComplete: table.FindAttribute(PrimaryIdColumn(table)) != null);
            _results[request.LogicalName!] = result;
        }

        return result;
    }

    /// <summary>
    /// The table's primary id column: the declared one, else Dataverse's naming convention.
    /// </summary>
    /// <remarks>
    /// A table added to a solution without all its columns, typically one owned by another solution, lacks its primary id
    /// column, which is how <see cref="RetrieveEntity"/> decides that its attributes are incomplete. Temporary heuristic: a
    /// table from another publisher can also carry its primary id with only some columns, so completeness should come from
    /// the metamodel's effective table view once it exists.
    /// </remarks>
    public static string PrimaryIdColumn(EntityMetadata table) =>
        !string.IsNullOrEmpty(table.PrimaryIdAttribute) ? table.PrimaryIdAttribute! : table.IsActivity ? "activityid" : $"{table.LogicalName.ToLowerInvariant()}id";

    private EntityMetadata? Find(string logicalName)
    {
        if (!_combined.TryGetValue(logicalName, out var table))
        {
            table = Combine(logicalName);
            _combined[logicalName] = table;
        }

        return table;
    }

    /// <summary>
    /// Every solution's copy of column <paramref name="columnName"/> on table <paramref name="tableName"/>, the combined table's own copy first.
    /// </summary>
    public IReadOnlyList<AttributeMetadata> ColumnCopies(string tableName, string columnName)
    {
        var first = Find(tableName)?.FindAttribute(columnName);
        if (first == null) return Array.Empty<AttributeMetadata>();
        if (!_copies.TryGetValue(tableName, out var copies)) return new[] { first };

        var others = copies.Select(c => c.FindAttribute(columnName)).Where(a => a != null && !ReferenceEquals(a, first)).Select(a => a!);
        return new[] { first }.Concat(others).Distinct().ToList();
    }

    private EntityMetadata? Combine(string logicalName)
    {
        var effective = _metadata.Find(SolutionComponentTypes.Entity, logicalName);
        if (effective == null) return null;
        if (!_copies.TryGetValue(logicalName, out var copies) || copies.Count < 2) return effective;

        // The copy that declares the primary id is the owner's full definition, so its columns and settings come first.
        // Every table property comes from the owner; EntityMetadataProviderTests fails when EntityMetadata gains one this misses.
        var ordered = copies.OrderByDescending(c => !string.IsNullOrEmpty(c.PrimaryIdAttribute)).ToList();
        var owner = ordered[0];
        var combined = new EntityMetadata
        {
            LogicalName = effective.LogicalName,
            SchemaName = owner.SchemaName,
            DisplayName = owner.DisplayName,
            PluralName = owner.PluralName,
            Description = owner.Description,
            Ownership = owner.Ownership,
            PrimaryIdAttribute = ordered.Select(c => c.PrimaryIdAttribute).FirstOrDefault(n => !string.IsNullOrEmpty(n)),
            PrimaryNameAttribute = ordered.Select(c => c.PrimaryNameAttribute).FirstOrDefault(n => !string.IsNullOrEmpty(n)),
            EntitySetName = owner.EntitySetName,
            IsCustomEntity = owner.IsCustomEntity,
            IsActivity = ordered.Any(c => c.IsActivity),
            IsImportable = ordered.Select(c => c.IsImportable).FirstOrDefault(i => i != null),
            HasNotes = owner.HasNotes,
            HasActivities = owner.HasActivities,
            IsAuditEnabled = owner.IsAuditEnabled,
            ChangeTrackingEnabled = owner.ChangeTrackingEnabled,
            IsMSTeamsIntegrationEnabled = owner.IsMSTeamsIntegrationEnabled,
            ExternalName = owner.ExternalName,
            ExternalCollectionName = owner.ExternalCollectionName,
            EntityColor = owner.EntityColor,
            Source = owner.Source
        };

        // The owner's copy of a column comes first; ColumnCopies keeps the others for checks that combine them, such as choice options.
        foreach (var attribute in ordered.SelectMany(c => c.Attributes))
        {
            if (combined.FindAttribute(attribute.LogicalName) == null) combined.AddAttribute(attribute);
        }
        foreach (var relationship in ordered.SelectMany(c => c.Relationships).Distinct().ToList())
            combined.AddRelationship(relationship);

        return combined;
    }
}
