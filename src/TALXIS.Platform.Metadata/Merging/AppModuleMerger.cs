namespace TALXIS.Platform.Metadata.Merging;

using TALXIS.Platform.Metadata.Components;
using TALXIS.Platform.Metadata.Solutions;

public sealed class AppModuleMerger : IComponentMerger
{
    public SolutionComponentType ComponentType => SolutionComponentTypes.AppModule;

    public MetadataBase? Merge(IReadOnlyList<ComponentLayer> layers)
    {
        if (!LayerBodies.TryMerge<AppModuleMetadata>(layers, app => app.Body, out var baseApp, out var topApp, out var current))
            return null;

        var result = new AppModuleMetadata
        {
            UniqueName = topApp.UniqueName,
            DisplayName = topApp.DisplayName.LocalizedLabels.Count > 0 ? topApp.DisplayName : baseApp.DisplayName,
            IntroducedVersion = topApp.IntroducedVersion ?? baseApp.IntroducedVersion,
            WebResourceId = topApp.WebResourceId ?? baseApp.WebResourceId,
            FormFactor = topApp.FormFactor ?? baseApp.FormFactor,
            ClientType = topApp.ClientType ?? baseApp.ClientType,
            NavigationType = topApp.NavigationType ?? baseApp.NavigationType,
            Body = current
        };

        var sourceComponents = topApp.Components.Count > 0 ? topApp.Components : baseApp.Components;
        foreach (var component in sourceComponents)
            result.AddComponent(new AppModuleComponent { Type = component.Type, SchemaName = component.SchemaName, Id = component.Id });

        var sourceRoles = topApp.RoleIds.Count > 0 ? topApp.RoleIds : baseApp.RoleIds;
        foreach (var roleId in sourceRoles)
            result.AddRoleId(roleId);

        return result;
    }
}
