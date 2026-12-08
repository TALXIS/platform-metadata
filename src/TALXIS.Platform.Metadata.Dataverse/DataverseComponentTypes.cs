namespace TALXIS.Platform.Metadata.Dataverse;

/// <summary>
/// What Dataverse records about one solution component type: its code, the names developers use for it, the type it
/// belongs to, and how solution import treats it.
/// </summary>
/// <param name="Code">The type's code. Its name is the name of the matching <see cref="SolutionComponentType"/>.</param>
/// <param name="Aliases">Other names developers use for the type, such as <c>Table</c> for <c>Entity</c>.</param>
/// <param name="Parent">The type a component of this type belongs to, such as the table a column is part of.</param>
/// <param name="IsCustomizable">Whether a component of the type has the IsCustomizable managed property.</param>
/// <param name="CanBeDeleted">Whether a component of the type can be deleted from a solution.</param>
public sealed record DataverseComponentType(
    ComponentType Code,
    IReadOnlyList<string>? Aliases = null,
    ComponentType? Parent = null,
    bool IsCustomizable = false,
    bool CanBeDeleted = false)
{
    /// <summary>The type's name, matching <see cref="SolutionComponentType.Name"/>.</summary>
    public string Name => Code.ToString();
}

/// <summary>The component types Dataverse solutions hold.</summary>
public static class DataverseComponentTypes
{
    /// <summary>Every known type, by code.</summary>
    public static IReadOnlyList<DataverseComponentType> All { get; } = new DataverseComponentType[]
    {
        new(ComponentType.Entity, Aliases: new[] { "Table" }, IsCustomizable: true, CanBeDeleted: true),
        new(ComponentType.Attribute, Aliases: new[] { "Column" }, Parent: ComponentType.Entity, IsCustomizable: true, CanBeDeleted: true),
        new(ComponentType.OptionSet, Aliases: new[] { "Choice" }, IsCustomizable: true, CanBeDeleted: true),
        new(ComponentType.EntityRelationship),
        new(ComponentType.Form, Parent: ComponentType.Entity, IsCustomizable: true, CanBeDeleted: true),
        new(ComponentType.SavedQuery, Aliases: new[] { "View" }, Parent: ComponentType.Entity, IsCustomizable: true, CanBeDeleted: true),
        new(ComponentType.SiteMap, IsCustomizable: true),
        new(ComponentType.RibbonCustomization),
        new(ComponentType.Role, Aliases: new[] { "SecurityRole" }, IsCustomizable: true, CanBeDeleted: true),
        new(ComponentType.ConnectionRole),
        new(ComponentType.Dashboard),
        new(ComponentType.FieldSecurityProfile),
        new(ComponentType.SystemForm, Parent: ComponentType.Entity, IsCustomizable: true, CanBeDeleted: true),
        new(ComponentType.WebResource, IsCustomizable: true, CanBeDeleted: true),
        new(ComponentType.Workflow, Aliases: new[] { "Flow", "Process" }, IsCustomizable: true, CanBeDeleted: true),
        new(ComponentType.PluginAssembly, CanBeDeleted: true),
        new(ComponentType.SdkMessageProcessingStep, Aliases: new[] { "PluginStep" }, Parent: ComponentType.PluginAssembly, IsCustomizable: true, CanBeDeleted: true),
        new(ComponentType.ServiceEndpoint),
        new(ComponentType.Report),
        new(ComponentType.Template),
        new(ComponentType.EntityMap),
        new(ComponentType.ProfileRule),
        new(ComponentType.ChannelAccessProfile),
        new(ComponentType.SdkMessage),
        new(ComponentType.ComplexControl),
        new(ComponentType.Dialogs),
        new(ComponentType.StoredProcedure),
        new(ComponentType.AppModule, IsCustomizable: true, CanBeDeleted: true),
        new(ComponentType.AppModuleSiteMap),
        new(ComponentType.EntityPrivilege),
        new(ComponentType.WebWizard),
        new(ComponentType.SdkMessageFilter),
        new(ComponentType.EntityDataProvider),
        new(ComponentType.EntityDataSource),
        new(ComponentType.InteractionCentricDashboard),
        new(ComponentType.TeamTemplate),
        new(ComponentType.SyncAttributeMappingProfile),
        new(ComponentType.MobileOfflineProfile),
        new(ComponentType.CustomControl, Aliases: new[] { "PcfControl" }, CanBeDeleted: true),
        new(ComponentType.EnvironmentVariableDefinition, Aliases: new[] { "EnvironmentVariable" }),
        new(ComponentType.Connector, CanBeDeleted: true),
        new(ComponentType.OrganizationSettings),
        new(ComponentType.CanvasApp),
        new(ComponentType.ServicePlans),
        new(ComponentType.ServicePlanAppModules),
        new(ComponentType.ScfComponent),
        new(ComponentType.GenericComponent),
        new(ComponentType.SolutionComponent),
        new(ComponentType.Solution),
    };

    private static readonly Dictionary<ComponentType, DataverseComponentType> ByCode = All.ToDictionary(t => t.Code);

    private static readonly Dictionary<string, DataverseComponentType> ByName = All
        .SelectMany(t => new[] { t.Name }.Concat(t.Aliases ?? Array.Empty<string>()).Select(name => new KeyValuePair<string, DataverseComponentType>(name, t)))
        .ToDictionary(e => e.Key, e => e.Value, StringComparer.OrdinalIgnoreCase);

    /// <summary>Finds a type by its code.</summary>
    public static DataverseComponentType? Find(ComponentType code) => ByCode.TryGetValue(code, out var type) ? type : null;

    /// <summary>Finds a type by its name, one of its aliases, or its code written as a number, ignoring case.</summary>
    public static DataverseComponentType? Find(string nameOrCode)
    {
        if (string.IsNullOrWhiteSpace(nameOrCode)) return null;
        if (ByName.TryGetValue(nameOrCode.Trim(), out var type)) return type;
        return int.TryParse(nameOrCode, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var code)
            ? Find((ComponentType)code)
            : null;
    }
}
