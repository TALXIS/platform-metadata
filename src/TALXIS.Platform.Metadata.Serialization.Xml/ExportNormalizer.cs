using System.Text.RegularExpressions;
using System.Xml.Linq;
using TALXIS.Platform.Metadata.Components;
using TALXIS.Platform.Metadata.Solutions;

namespace TALXIS.Platform.Metadata.Serialization.Xml;

/// <summary>
/// Normalizes a freshly exported (unpacked and loaded) solution workspace against its source project
/// to reduce roundtrip noise: server-added system relationships, components outside the source solution,
/// server-enriched attributes, and Managed/Version drift.
/// </summary>
public sealed class ExportNormalizer
{
    private static readonly HashSet<string> SystemRelationshipEntities = new(StringComparer.OrdinalIgnoreCase)
    {
        "businessunit", "owner", "systemuser", "team"
    };

    private static readonly Regex SystemRelationshipNamePattern = new(
        "^(business_unit_.+|lk_.+_(createdby|modifiedby)|owner_.+|team_.+|user_.+)$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly string[] ServerVersionAttributeNames =
    {
        "OrganizationVersion", "OrganizationSchemaType", "CRMServerServiceabilityVersion"
    };

    /// <summary>
    /// Normalizes an exported workspace in place against the matching source solution project.
    /// </summary>
    /// <param name="exported">Workspace loaded from an unpacked solution export. Must contain exactly one solution.</param>
    /// <param name="source">Workspace loaded from the source project(s). Must contain a solution with the same unique name.</param>
    /// <param name="options">Rule toggles; all rules run when omitted.</param>
    /// <returns>A report of every applied change.</returns>
    public ExportNormalizationResult Normalize(Workspace exported, Workspace source, ExportNormalizationOptions? options = null)
    {
        if (exported == null) throw new ArgumentNullException(nameof(exported));
        if (source == null) throw new ArgumentNullException(nameof(source));
        options ??= new ExportNormalizationOptions();

        if (exported.Solutions.Count != 1)
            throw new InvalidOperationException("The exported workspace must contain exactly one solution manifest.");

        var exportedSolution = exported.Solutions[0];
        var sourceSolution = source.FindSolution(exportedSolution.UniqueName)
            ?? throw new InvalidOperationException($"The source workspace does not contain solution '{exportedSolution.UniqueName}'.");

        var changes = new List<ExportNormalizationChange>();

        if (options.StripComponentsNotInSource) StripComponentsNotInSource(exported, exportedSolution, source, sourceSolution, changes);
        if (options.EnforceRootComponentBehavior) EnforceRootComponentBehavior(exported, source, sourceSolution, changes);
        if (options.StripServerOwnedAttributes) StripServerOwnedAttributes(exported, source, changes);
        if (options.StripComponentsOwnedByOtherSolutions) StripComponentsOwnedByOtherSolutions(exported, exportedSolution, source, sourceSolution, changes);
        if (options.StripSystemRelationships) StripSystemRelationships(exported, source, changes);
        if (options.StripServerVersionAttributes) StripServerVersionAttributes(exported, exportedSolution, changes);
        if (options.NormalizeManagedFlag) NormalizeManagedFlag(exportedSolution, sourceSolution, changes);
        if (options.NormalizeSolutionVersion) NormalizeSolutionVersion(exportedSolution, sourceSolution, changes);

        return new ExportNormalizationResult(changes);
    }

    private static void StripComponentsNotInSource(Workspace exported, Solution exportedSolution, Workspace source, Solution sourceSolution, List<ExportNormalizationChange> changes)
    {
        // A source without declared root components is a bootstrap project (fresh clone/scaffold) —
        // there is no membership truth to enforce yet, so stripping would delete the whole export.
        if (sourceSolution.RootComponents.Count == 0) return;

        foreach (var entity in exported.GetComponents(SolutionComponentTypes.Entity).ToArray())
        {
            if (MatchesRootComponent(sourceSolution, ComponentType.Entity, entity.LogicalName, id: null)) continue;
            if (source.Find(SolutionComponentTypes.Entity, entity.LogicalName) != null) continue;

            StripEntityWithRelationships(exported, source, entity.LogicalName, changes);
            exportedSolution.RemoveRootComponent(ComponentType.Entity, entity.LogicalName, id: null);
        }

        foreach (var optionSet in exported.GetComponents(SolutionComponentTypes.OptionSet).ToArray())
        {
            if (MatchesRootComponent(sourceSolution, ComponentType.OptionSet, optionSet.Name, id: null)) continue;
            if (source.GetComponents(SolutionComponentTypes.OptionSet).Any(o => NameEquals(o.Name, optionSet.Name))) continue;

            exported.Remove(SolutionComponentTypes.OptionSet, optionSet.Name);
            exportedSolution.RemoveRootComponent(ComponentType.OptionSet, optionSet.Name, id: null);
            RecordStrip(changes, "option set", optionSet.Name, ComponentType.OptionSet, optionSet.Name);
        }

        foreach (var workflow in exported.GetComponents(SolutionComponentTypes.Workflow).ToArray())
        {
            if (MatchesRootComponent(sourceSolution, ComponentType.Workflow, workflow.UniqueName, workflow.WorkflowId)) continue;
            if (source.Find(SolutionComponentTypes.Workflow, workflow.WorkflowId) != null) continue;

            exported.Remove(SolutionComponentTypes.Workflow, workflow.WorkflowId);
            exportedSolution.RemoveRootComponent(ComponentType.Workflow, workflow.UniqueName, ParseGuid(workflow.WorkflowId));
            RecordStrip(changes, "workflow", workflow.UniqueName ?? workflow.WorkflowId, ComponentType.Workflow, workflow.WorkflowId);
        }

        foreach (var webResource in exported.GetComponents(SolutionComponentTypes.WebResource).ToArray())
        {
            if (MatchesRootComponent(sourceSolution, ComponentType.WebResource, webResource.Name, webResource.WebResourceId)) continue;
            if (source.Find(SolutionComponentTypes.WebResource, webResource.WebResourceId) != null || source.GetComponents(SolutionComponentTypes.WebResource).Any(w => NameEquals(w.Name, webResource.Name))) continue;

            exported.Remove(SolutionComponentTypes.WebResource, webResource.WebResourceId);
            exportedSolution.RemoveRootComponent(ComponentType.WebResource, webResource.Name, ParseGuid(webResource.WebResourceId));
            RecordStrip(changes, "web resource", webResource.Name, ComponentType.WebResource, webResource.WebResourceId);
        }

        foreach (var role in exported.GetComponents(SolutionComponentTypes.Role).ToArray())
        {
            if (MatchesRootComponent(sourceSolution, ComponentType.Role, role.Name, role.RoleId)) continue;
            if (source.Find(SolutionComponentTypes.Role, role.RoleId) != null) continue;

            exported.Remove(SolutionComponentTypes.Role, role.RoleId);
            exportedSolution.RemoveRootComponent(ComponentType.Role, schemaName: null, ParseGuid(role.RoleId));
            RecordStrip(changes, "security role", role.Name, ComponentType.Role, role.RoleId);
        }

        foreach (var appModule in exported.GetComponents(SolutionComponentTypes.AppModule).ToArray())
        {
            if (MatchesRootComponent(sourceSolution, ComponentType.AppModule, appModule.UniqueName, id: null)) continue;
            if (source.GetComponents(SolutionComponentTypes.AppModule).Any(a => NameEquals(a.UniqueName, appModule.UniqueName))) continue;

            exported.Remove(SolutionComponentTypes.AppModule, appModule.UniqueName);
            exportedSolution.RemoveRootComponent(ComponentType.AppModule, appModule.UniqueName, id: null);
            RecordStrip(changes, "app module", appModule.UniqueName, ComponentType.AppModule, appModule.UniqueName);
        }

        // Site maps are deliberately not filtered: their unique names do not reliably match the
        // schemaName in RootComponents (production data shows mismatches), and an app module's
        // site map may arrive without its own root-component row.

        foreach (var pluginAssembly in exported.GetComponents(SolutionComponentTypes.PluginAssembly).ToArray())
        {
            if (MatchesRootComponent(sourceSolution, ComponentType.PluginAssembly, pluginAssembly.Name, pluginAssembly.PluginAssemblyId)) continue;
            if (source.Find(SolutionComponentTypes.PluginAssembly, pluginAssembly.PluginAssemblyId) != null || source.GetComponents(SolutionComponentTypes.PluginAssembly).Any(p => NameEquals(p.Name, pluginAssembly.Name))) continue;

            exported.Remove(SolutionComponentTypes.PluginAssembly, pluginAssembly.PluginAssemblyId);
            exportedSolution.RemoveRootComponent(ComponentType.PluginAssembly, pluginAssembly.Name, ParseGuid(pluginAssembly.PluginAssemblyId));
            RecordStrip(changes, "plugin assembly", pluginAssembly.Name ?? pluginAssembly.PluginAssemblyId, ComponentType.PluginAssembly, pluginAssembly.PluginAssemblyId);
        }

        foreach (var step in exported.GetComponents(SolutionComponentTypes.SdkMessageProcessingStep).ToArray())
        {
            if (MatchesRootComponent(sourceSolution, ComponentType.SdkMessageProcessingStep, step.Name, step.SdkMessageProcessingStepId)) continue;
            if (source.Find(SolutionComponentTypes.SdkMessageProcessingStep, step.SdkMessageProcessingStepId) != null) continue;

            exported.Remove(SolutionComponentTypes.SdkMessageProcessingStep, step.SdkMessageProcessingStepId);
            exportedSolution.RemoveRootComponent(ComponentType.SdkMessageProcessingStep, step.Name, ParseGuid(step.SdkMessageProcessingStepId));
            RecordStrip(changes, "SDK message processing step", step.Name ?? step.SdkMessageProcessingStepId, ComponentType.SdkMessageProcessingStep, step.SdkMessageProcessingStepId);
        }
    }

    private static void StripEntityWithRelationships(Workspace exported, Workspace source, string logicalName, List<ExportNormalizationChange> changes)
    {
        var danglingRelationships = exported.GetComponents(SolutionComponentTypes.EntityRelationship)
            .Where(relationship => relationship.Involves(logicalName))
            .Where(relationship => !source.GetComponents(SolutionComponentTypes.EntityRelationship).Any(r => NameEquals(r.SchemaName, relationship.SchemaName)))
            .ToArray();

        exported.Remove(SolutionComponentTypes.Entity, logicalName);
        RecordStrip(changes, "entity", logicalName, ComponentType.Entity, logicalName);

        foreach (var relationship in danglingRelationships)
        {
            exported.Remove(SolutionComponentTypes.EntityRelationship, relationship.SchemaName);
            RecordStrip(changes, "relationship", relationship.SchemaName, ComponentType.EntityRelationship, relationship.SchemaName);
        }
    }

    private static void EnforceRootComponentBehavior(Workspace exported, Workspace source, Solution sourceSolution, List<ExportNormalizationChange> changes)
    {
        var entitiesWithoutSubcomponents = sourceSolution.RootComponents
            .Where(rc => rc.Type == ComponentType.Entity
                && rc.BehaviorOption != RootComponentBehavior.IncludeSubcomponents
                && !string.IsNullOrWhiteSpace(rc.SchemaName))
            .Select(rc => rc.SchemaName!)
            .ToArray();

        foreach (var entityName in entitiesWithoutSubcomponents)
        {

            foreach (var form in exported.GetComponents(SolutionComponentTypes.SystemForm).Where(f => NameEquals(f.EntityLogicalName, entityName)).ToArray())
            {
                if (MatchesRootComponent(sourceSolution, ComponentType.SystemForm, schemaName: null, form.FormId)) continue;
                if (source.Find(SolutionComponentTypes.SystemForm, form.FormId) != null) continue;

                exported.Remove(SolutionComponentTypes.SystemForm, form.FormId);
                RecordExcludedSubcomponent(changes, "form", form.DisplayName.Default ?? form.FormId, entityName, ComponentType.SystemForm, form.FormId);
            }

            foreach (var view in exported.GetComponents(SolutionComponentTypes.SavedQuery).Where(v => NameEquals(v.EntityLogicalName, entityName)).ToArray())
            {
                if (MatchesRootComponent(sourceSolution, ComponentType.SavedQuery, schemaName: null, view.SavedQueryId)) continue;
                if (source.Find(SolutionComponentTypes.SavedQuery, view.SavedQueryId) != null) continue;

                exported.Remove(SolutionComponentTypes.SavedQuery, view.SavedQueryId);
                RecordExcludedSubcomponent(changes, "view", view.DisplayName.Default ?? view.SavedQueryId, entityName, ComponentType.SavedQuery, view.SavedQueryId);
            }

            if (exported.Find(SolutionComponentTypes.RibbonCustomization, entityName) != null && source.Find(SolutionComponentTypes.RibbonCustomization, entityName) == null)
            {
                exported.Remove(SolutionComponentTypes.RibbonCustomization, entityName);
                RecordExcludedSubcomponent(changes, "ribbon customization", entityName, entityName, ComponentType.RibbonCustomization, entityName);
            }
        }
    }

    private static void StripServerOwnedAttributes(Workspace exported, Workspace source, List<ExportNormalizationChange> changes)
    {
        foreach (var entity in exported.GetComponents(SolutionComponentTypes.Entity))
        {
            var sourceEntity = source.Find(SolutionComponentTypes.Entity, entity.LogicalName);
            if (sourceEntity == null) continue;
            if (!XmlSourceDocuments.TryGet(entity, out var document)) continue;

            var attributesElement = document.Root?.Element("EntityInfo")?.Element("entity")?.Element("attributes");
            if (attributesElement == null) continue;

            var sourceAttributeNames = GetSourceAttributeNames(source, sourceEntity);

            foreach (var attributeElement in attributesElement.Elements("attribute").ToArray())
            {
                var physicalName = attributeElement.Attribute("PhysicalName")?.Value;
                var logicalName = attributeElement.Element("LogicalName")?.Value ?? physicalName;
                if (string.IsNullOrEmpty(logicalName)) continue;
                if (attributeElement.Element("IsCustomField")?.Value == "1") continue;
                if (sourceAttributeNames.Contains(logicalName!)) continue;
                if (physicalName != null && sourceAttributeNames.Contains(physicalName)) continue;

                if (attributeElement.PreviousNode is XText leadingWhitespace && string.IsNullOrWhiteSpace(leadingWhitespace.Value))
                    leadingWhitespace.Remove();
                attributeElement.Remove();
                entity.RemoveAttribute(logicalName!);
                changes.Add(new ExportNormalizationChange(
                    ExportNormalizationRule.ServerOwnedAttribute,
                    $"{entity.LogicalName}.{logicalName}",
                    $"Removed server-owned attribute '{logicalName}' of entity '{entity.LogicalName}' not present in the source.",
                    ComponentType.Attribute));
            }
        }
    }

    private static HashSet<string> GetSourceAttributeNames(Workspace source, EntityMetadata sourceEntity)
    {
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var attribute in sourceEntity.Attributes)
        {
            if (!string.IsNullOrEmpty(attribute.LogicalName)) names.Add(attribute.LogicalName);
        }

        if (XmlSourceDocuments.TryGet(sourceEntity, out var document))
        {
            var attributeElements = document.Root?.Element("EntityInfo")?.Element("entity")?.Element("attributes")?.Elements("attribute")
                ?? Enumerable.Empty<XElement>();
            foreach (var attributeElement in attributeElements)
            {
                var physicalName = attributeElement.Attribute("PhysicalName")?.Value;
                var logicalName = attributeElement.Element("LogicalName")?.Value;
                if (!string.IsNullOrEmpty(physicalName)) names.Add(physicalName!);
                if (!string.IsNullOrEmpty(logicalName)) names.Add(logicalName!);
            }
        }

        return names;
    }

    private static void RecordExcludedSubcomponent(List<ExportNormalizationChange> changes, string componentKind, string displayName, string entityName, ComponentType componentType, string target)
    {
        changes.Add(new ExportNormalizationChange(
            ExportNormalizationRule.ExcludedSubcomponent,
            target,
            $"Removed {componentKind} '{displayName}' because entity '{entityName}' excludes subcomponents in the source solution.",
            componentType));
    }

    private static void StripComponentsOwnedByOtherSolutions(Workspace exported, Solution exportedSolution, Workspace source, Solution sourceSolution, List<ExportNormalizationChange> changes)
    {
        foreach (var form in exported.GetComponents(SolutionComponentTypes.SystemForm).ToArray())
        {
            var owner = FindForeignOwner(source, sourceSolution, SolutionComponentTypes.SystemForm, form.FormId);
            if (owner == null) continue;

            exported.Remove(SolutionComponentTypes.SystemForm, form.FormId);
            exportedSolution.RemoveRootComponent(ComponentType.SystemForm, schemaName: null, ParseGuid(form.FormId));
            changes.Add(new ExportNormalizationChange(
                ExportNormalizationRule.CrossSolutionComponent,
                form.FormId,
                $"Removed form '{form.DisplayName.Default ?? form.FormId}' owned by solution '{owner}'.",
                ComponentType.SystemForm));
        }

        foreach (var view in exported.GetComponents(SolutionComponentTypes.SavedQuery).ToArray())
        {
            var owner = FindForeignOwner(source, sourceSolution, SolutionComponentTypes.SavedQuery, view.SavedQueryId);
            if (owner == null) continue;

            exported.Remove(SolutionComponentTypes.SavedQuery, view.SavedQueryId);
            exportedSolution.RemoveRootComponent(ComponentType.SavedQuery, schemaName: null, ParseGuid(view.SavedQueryId));
            changes.Add(new ExportNormalizationChange(
                ExportNormalizationRule.CrossSolutionComponent,
                view.SavedQueryId,
                $"Removed view '{view.DisplayName.Default ?? view.SavedQueryId}' owned by solution '{owner}'.",
                ComponentType.SavedQuery));
        }
    }

    private static string? FindForeignOwner(Workspace source, Solution sourceSolution, SolutionComponentType type, string key)
    {
        var identity = new ComponentIdentity(type.Name, key);
        var foreignOwner = source.ComponentSourceSnapshots.FirstOrDefault(snapshot =>
            snapshot.Identity.Equals(identity)
            && !NameEquals(snapshot.SourceSolutionUniqueName, sourceSolution.UniqueName));
        if (foreignOwner == null) return null;

        var ownedByCurrentSolution = source.ComponentSourceSnapshots.Any(snapshot =>
            snapshot.Identity.Equals(identity)
            && NameEquals(snapshot.SourceSolutionUniqueName, sourceSolution.UniqueName));

        return ownedByCurrentSolution ? null : foreignOwner.SourceSolutionUniqueName;
    }

    private static void StripSystemRelationships(Workspace exported, Workspace source, List<ExportNormalizationChange> changes)
    {
        foreach (var relationship in exported.GetComponents(SolutionComponentTypes.EntityRelationship).ToArray())
        {
            if (!IsSystemRelationship(relationship)) continue;
            if (source.GetComponents(SolutionComponentTypes.EntityRelationship).Any(r => NameEquals(r.SchemaName, relationship.SchemaName))) continue;

            exported.Remove(SolutionComponentTypes.EntityRelationship, relationship.SchemaName);
            changes.Add(new ExportNormalizationChange(
                ExportNormalizationRule.SystemRelationship,
                relationship.SchemaName,
                $"Removed server-added system relationship '{relationship.SchemaName}'.",
                ComponentType.EntityRelationship));
        }
    }

    private static bool IsSystemRelationship(RelationshipMetadata relationship)
    {
        if (relationship is OneToManyRelationshipMetadata oneToMany
            && (SystemRelationshipEntities.Contains(oneToMany.ReferencedEntity ?? string.Empty)
                || SystemRelationshipEntities.Contains(oneToMany.ReferencingEntity ?? string.Empty)))
        {
            return true;
        }

        if (relationship is ManyToManyRelationshipMetadata manyToMany
            && (SystemRelationshipEntities.Contains(manyToMany.Entity1LogicalName ?? string.Empty)
                || SystemRelationshipEntities.Contains(manyToMany.Entity2LogicalName ?? string.Empty)))
        {
            return true;
        }

        return SystemRelationshipNamePattern.IsMatch(relationship.SchemaName ?? string.Empty);
    }

    private static void StripServerVersionAttributes(Workspace exported, Solution exportedSolution, List<ExportNormalizationChange> changes)
    {
        if (XmlSourceDocuments.SharedOf(exported).TryGetValue(XmlSourceDocuments.SolutionKey(exportedSolution.UniqueName), out var manifest))
            StripRootAttributes(manifest, "Solution.xml", changes);

        var customizations = exported.Find(SolutionComponentTypes.GenericComponent, Path.Combine("Other", "Customizations.xml"));
        if (customizations != null && XmlSourceDocuments.TryGet(customizations, out var document))
        {
            StripRootAttributes(document, "Customizations.xml", changes);
            customizations.SerializedContent = document.ToString();
        }
    }

    private static void StripRootAttributes(XDocument document, string displayName, List<ExportNormalizationChange> changes)
    {
        var root = document.Root;
        if (root == null) return;

        foreach (var attributeName in ServerVersionAttributeNames)
        {
            var attribute = root.Attribute(attributeName);
            if (attribute == null) continue;

            attribute.Remove();
            changes.Add(new ExportNormalizationChange(
                ExportNormalizationRule.ServerVersionAttribute,
                attributeName,
                $"Removed server-enriched attribute '{attributeName}' from {displayName}."));
        }
    }

    private static void NormalizeManagedFlag(Solution exportedSolution, Solution sourceSolution, List<ExportNormalizationChange> changes)
    {
        if (string.Equals(exportedSolution.ManagedValue, sourceSolution.ManagedValue, StringComparison.Ordinal)) return;

        var previous = exportedSolution.ManagedValue;
        exportedSolution.ManagedValue = sourceSolution.ManagedValue;
        changes.Add(new ExportNormalizationChange(
            ExportNormalizationRule.ManagedFlag,
            "Managed",
            $"Normalized Managed flag from '{previous}' to '{sourceSolution.ManagedValue}'."));
    }

    private static void NormalizeSolutionVersion(Solution exportedSolution, Solution sourceSolution, List<ExportNormalizationChange> changes)
    {
        if (string.Equals(exportedSolution.Version, sourceSolution.Version, StringComparison.Ordinal)) return;

        var previous = exportedSolution.Version;
        exportedSolution.Version = sourceSolution.Version;
        changes.Add(new ExportNormalizationChange(
            ExportNormalizationRule.SolutionVersion,
            "Version",
            $"Normalized solution version from '{previous}' to '{sourceSolution.Version}'."));
    }

    private static void RecordStrip(List<ExportNormalizationChange> changes, string componentKind, string displayName, ComponentType componentType, string target)
    {
        changes.Add(new ExportNormalizationChange(
            ExportNormalizationRule.ComponentNotInSource,
            target,
            $"Removed {componentKind} '{displayName}' not present in the source solution.",
            componentType));
    }

    private static bool MatchesRootComponent(Solution solution, ComponentType type, string? schemaName, string? id)
    {
        foreach (var rootComponent in solution.RootComponents)
        {
            if (rootComponent.Type != type) continue;
            if (schemaName != null && NameEquals(rootComponent.SchemaName, schemaName)) return true;
            if (id != null && rootComponent.Id.HasValue && Guid.TryParse(id, out var parsed) && parsed == rootComponent.Id.Value) return true;
        }

        return false;
    }

    private static Guid? ParseGuid(string? value) =>
        Guid.TryParse(value, out var parsed) ? parsed : (Guid?)null;

    private static bool NameEquals(string? left, string? right) =>
        string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
}
