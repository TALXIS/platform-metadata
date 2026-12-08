using TALXIS.Platform.Metadata;
using TALXIS.Platform.Metadata.Components;
using TALXIS.Platform.Metadata.Dataverse;
using TALXIS.Platform.Metadata.Serialization.Xml;
using TALXIS.Platform.Metadata.Solutions;

namespace TALXIS.Platform.Metadata.Validation;

public sealed class RelationshipValidator
{
    // Attribute types that legitimately back a one-to-many relationship.
    private static readonly HashSet<AttributeType> RelationshipBackingTypes = new()
    {
        AttributeType.Lookup, AttributeType.Customer, AttributeType.Owner,
        AttributeType.File, AttributeType.Image
    };

    // Custom column types an author is expected to pair with a relationship.
    private static readonly HashSet<AttributeType> OrphanCheckTypes = new()
    {
        AttributeType.Lookup, AttributeType.Customer
    };

    public IReadOnlyList<Diagnostic> Validate(Workspace workspace) => Validate(workspace, workspaceColumns: null);

    /// <summary>
    /// Validates <paramref name="workspace"/>, accepting a column that is missing from it when
    /// <paramref name="workspaceColumns"/> (keys from <see cref="ColumnKey"/>) holds it, because another solution defines it.
    /// </summary>
    internal IReadOnlyList<Diagnostic> Validate(Workspace workspace, ISet<string>? workspaceColumns)
    {
        if (workspace == null) throw new ArgumentNullException(nameof(workspace));

        var results = new List<Diagnostic>();
        var oneToMany = workspace.GetComponents(SolutionComponentTypes.EntityRelationship).OfType<OneToManyRelationshipMetadata>().ToList();
        var manyToMany = workspace.GetComponents(SolutionComponentTypes.EntityRelationship).OfType<ManyToManyRelationshipMetadata>().ToList();
        var shellEntities = BuildShellEntitySet(workspace);

        ValidateRelationshipResolves(oneToMany, results);
        ValidateOneToMany(workspace, oneToMany, shellEntities, workspaceColumns, results);
        ValidateManyToMany(manyToMany, results);
        ValidateOrphanLookupColumns(workspace, oneToMany, results);

        return results;
    }

    private static HashSet<string> BuildShellEntitySet(Workspace workspace)
    {
        var full = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var shell = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var solution in workspace.Solutions)
        {
            foreach (var component in solution.RootComponents)
            {
                if (component.Type != ComponentType.Entity || string.IsNullOrWhiteSpace(component.SchemaName))
                    continue;

                if (component.BehaviorOption == RootComponentBehavior.IncludeSubcomponents)
                    full.Add(component.SchemaName!);
                else
                    shell.Add(component.SchemaName!);
            }
        }

        shell.ExceptWith(full); 

        return shell;
    }

    private static void ValidateRelationshipResolves(
        IReadOnlyList<OneToManyRelationshipMetadata> relationships,
        List<Diagnostic> results)
    {
        foreach (var relationship in relationships)
        {
            var unresolved =
                string.IsNullOrWhiteSpace(relationship.ReferencingEntity) &&
                string.IsNullOrWhiteSpace(relationship.ReferencingAttribute) &&
                string.IsNullOrWhiteSpace(relationship.ReferencedEntity) &&
                string.IsNullOrWhiteSpace(relationship.ReferencedAttribute);

            if (unresolved)
            {
                results.Add(new Diagnostic(ValidationDiagnostics.RelationshipUndefined, DiagnosticSeverity.Error,
                    $"Relationship '{relationship.SchemaName}' is declared but has no definition " +
                    "(no referencing or referenced entity/column). Its full definition is missing, or the name in " +
                    "Other/Relationships.xml does not match the relationship definition in Other/Relationships/.",
                    relationship.Source));
            }
        }
    }

    private static void ValidateOneToMany(
        Workspace workspace,
        IReadOnlyList<OneToManyRelationshipMetadata> relationships,
        HashSet<string> shellEntities,
        ISet<string>? workspaceColumns,
        List<Diagnostic> results)
    {
        foreach (var relationship in relationships)
        {
            // Referencing (many) side carries the lookup column...
            ValidateColumnExists(workspace, relationship.SchemaName, relationship.Source,
                relationship.ReferencingEntity, relationship.ReferencingAttribute,
                requireLookupType: true, shellEntities, workspaceColumns, results);

            // ...referenced (one) side carries the key it points at.
            ValidateColumnExists(workspace, relationship.SchemaName, relationship.Source,
                relationship.ReferencedEntity, relationship.ReferencedAttribute,
                requireLookupType: false, shellEntities, workspaceColumns, results);
        }
    }

    private static void ValidateColumnExists(
        Workspace workspace,
        string relationshipName,
        SourceLocation? relationshipSource,
        string entityName,
        string columnName,
        bool requireLookupType,
        HashSet<string> shellEntities,
        ISet<string>? workspaceColumns,
        List<Diagnostic> results)
    {
        if (string.IsNullOrWhiteSpace(entityName) || string.IsNullOrWhiteSpace(columnName))
            return;

        var entity = workspace.Find(SolutionComponentTypes.Entity, entityName);
        if (entity == null)
            return;

        // System columns live in the platform base, not the solution's Entity.xml, so their absence is never a defect.
        if (DataverseSystemColumns.Referencing.Contains(columnName))
            return;

        var attribute = entity.FindAttribute(columnName);
        if (attribute == null)
        {
            var isShell = shellEntities.Contains(entityName);
            var definedElsewhere = workspaceColumns != null &&
                workspaceColumns.Contains(ColumnKey(entityName, columnName));

            if (isShell)
            {
                results.Add(new Diagnostic(ValidationDiagnostics.RelationshipColumnUndefined, DiagnosticSeverity.Warning,
                    $"Relationship '{relationshipName}' references column '{columnName}' on entity '{entityName}', " +
                    "which is included as a shell in this solution (behavior 1 or 2); the column is likely defined in the solution that owns the entity. Verify it across the full set of solutions.",
                    relationshipSource));
            }
            else if (definedElsewhere)
            {
                results.Add(new Diagnostic(ValidationDiagnostics.RelationshipColumnUndefined, DiagnosticSeverity.Warning,
                    $"Relationship '{relationshipName}' references column '{columnName}' on entity '{entityName}', " +
                    "which is not defined on this solution's copy of the entity but is defined in another solution in the workspace. Verify the solution layering.",
                    relationshipSource));
            }
            else
            {
                results.Add(new Diagnostic(ValidationDiagnostics.RelationshipColumnUndefined, DiagnosticSeverity.Error,
                    $"Relationship '{relationshipName}' references column '{columnName}' on entity '{entityName}', " +
                    "but that column is not defined on the entity.",
                    relationshipSource));
            }
            return;
        }

        if (requireLookupType && !RelationshipBackingTypes.Contains(attribute.AttributeType))
        {
            results.Add(new Diagnostic(ValidationDiagnostics.RelationshipColumnNotLookup, DiagnosticSeverity.Warning,
                    $"Relationship '{relationshipName}' references column '{columnName}' on entity '{entityName}', " +
                $"but it is of type '{attribute.AttributeType}', which cannot back a relationship.",
                    relationshipSource));
        }
    }


    private static void ValidateManyToMany(
        IReadOnlyList<ManyToManyRelationshipMetadata> relationships,
        List<Diagnostic> results)
    {
        foreach (var relationship in relationships)
        {
            if (string.IsNullOrWhiteSpace(relationship.Entity1LogicalName) ||
                string.IsNullOrWhiteSpace(relationship.Entity2LogicalName) ||
                string.IsNullOrWhiteSpace(relationship.IntersectEntityName))
            {
                results.Add(new Diagnostic(ValidationDiagnostics.ManyToManyNameMissing, DiagnosticSeverity.Error,
                    $"Many-to-many relationship '{relationship.SchemaName}' is missing one of its required names " +
                    "(Entity1LogicalName, Entity2LogicalName, IntersectEntityName).",
                    relationship.Source));
            }
        }
    }


    private static void ValidateOrphanLookupColumns(
        Workspace workspace,
        IReadOnlyList<OneToManyRelationshipMetadata> relationships,
        List<Diagnostic> results)
    {
        var referenced = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var relationship in relationships)
        {
            if (!string.IsNullOrWhiteSpace(relationship.ReferencingEntity) &&
                !string.IsNullOrWhiteSpace(relationship.ReferencingAttribute))
            {
                referenced.Add(ColumnKey(relationship.ReferencingEntity!, relationship.ReferencingAttribute!));
            }
        }

        foreach (var entity in workspace.GetComponents(SolutionComponentTypes.Entity))
        {
            foreach (var attribute in entity.Attributes)
            {
                if (!OrphanCheckTypes.Contains(attribute.AttributeType) || !attribute.IsCustomAttribute)
                    continue;

                if (!referenced.Contains(ColumnKey(entity.LogicalName, attribute.LogicalName)))
                {
                    results.Add(new Diagnostic(ValidationDiagnostics.LookupWithoutRelationship, DiagnosticSeverity.Warning,
                    $"Lookup column '{attribute.LogicalName}' on entity '{entity.LogicalName}' has no backing one-to-many relationship in this solution. " +
                        "Every lookup column is defined by a relationship; this one's relationship may live in another solution. Verify it across the full set of solutions.",
                    attribute.Source));
                }
            }
        }
    }

    /// <summary>The key a column set uses for <paramref name="columnName"/> on <paramref name="entityName"/>; compare keys ignoring case.</summary>
    internal static string ColumnKey(string entityName, string columnName) => entityName + "|" + columnName;
}
