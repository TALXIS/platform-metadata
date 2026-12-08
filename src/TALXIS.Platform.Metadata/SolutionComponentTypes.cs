using TALXIS.Platform.Metadata.Components;

namespace TALXIS.Platform.Metadata;

/// <summary>
/// The component types this library has a model class for. Every <see cref="SolutionComponentTypeRegistry"/> starts
/// with them. A type's name is the name Dataverse gives it, so a solution manifest's root component maps to it by name.
/// </summary>
public static class SolutionComponentTypes
{
    /// <summary>A table, keyed by logical name.</summary>
    public static readonly SolutionComponentType<EntityMetadata> Entity = new("Entity", e => e.LogicalName);

    /// <summary>A global choice, keyed by name.</summary>
    public static readonly SolutionComponentType<OptionSetMetadata> OptionSet = new("OptionSet", o => o.Name);

    /// <summary>A relationship between tables, keyed by schema name.</summary>
    public static readonly SolutionComponentType<RelationshipMetadata> EntityRelationship = new("EntityRelationship", r => r.SchemaName);

    /// <summary>A form of a table, keyed by form id.</summary>
    public static readonly SolutionComponentType<FormMetadata> SystemForm =
        new("SystemForm", f => f.FormId, Entity, f => f.EntityLogicalName);

    /// <summary>A view of a table, keyed by saved query id.</summary>
    public static readonly SolutionComponentType<SavedQueryMetadata> SavedQuery =
        new("SavedQuery", v => v.SavedQueryId, Entity, v => v.EntityLogicalName);

    /// <summary>A table's ribbon customization, keyed by the table's logical name.</summary>
    public static readonly SolutionComponentType<RibbonMetadata> RibbonCustomization =
        new("RibbonCustomization", r => r.EntityLogicalName, Entity, r => r.EntityLogicalName);

    /// <summary>A plug-in assembly, keyed by id.</summary>
    public static readonly SolutionComponentType<PluginAssemblyMetadata> PluginAssembly = new("PluginAssembly", p => p.PluginAssemblyId);

    /// <summary>A plug-in step, keyed by id.</summary>
    public static readonly SolutionComponentType<SdkMessageProcessingStepMetadata> SdkMessageProcessingStep =
        new("SdkMessageProcessingStep", s => s.SdkMessageProcessingStepId);

    /// <summary>A security role, keyed by id.</summary>
    public static readonly SolutionComponentType<SecurityRoleMetadata> Role = new("Role", r => r.RoleId);

    /// <summary>A model-driven app, keyed by unique name.</summary>
    public static readonly SolutionComponentType<AppModuleMetadata> AppModule = new("AppModule", a => a.UniqueName);

    /// <summary>A site map, keyed by unique name.</summary>
    public static readonly SolutionComponentType<SiteMapMetadata> SiteMap = new("SiteMap", s => s.UniqueName);

    /// <summary>A web resource, keyed by id.</summary>
    public static readonly SolutionComponentType<WebResourceMetadata> WebResource = new("WebResource", w => w.WebResourceId);

    /// <summary>A process, such as a cloud flow, keyed by id. A cloud flow's definition is its <see cref="WorkflowMetadata.FlowDefinition"/>.</summary>
    public static readonly SolutionComponentType<WorkflowMetadata> Workflow = new("Workflow", w => w.WorkflowId);

    /// <summary>A component of a type this library has no model class for, kept as it was read, keyed by its file.</summary>
    public static readonly SolutionComponentType<GenericComponentMetadata> GenericComponent = new("GenericComponent", c => c.FilePath);

    /// <summary>All of the above, parents before their children.</summary>
    public static IReadOnlyList<SolutionComponentType> BuiltIn { get; } = new SolutionComponentType[]
    {
        Entity, OptionSet, EntityRelationship, SystemForm, SavedQuery, RibbonCustomization, PluginAssembly,
        SdkMessageProcessingStep, Role, AppModule, SiteMap, WebResource, Workflow, GenericComponent,
    };
}
