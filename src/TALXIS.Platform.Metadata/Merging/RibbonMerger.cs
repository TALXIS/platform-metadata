namespace TALXIS.Platform.Metadata.Merging;

using TALXIS.Platform.Metadata.Components;
using TALXIS.Platform.Metadata.Solutions;

public sealed class RibbonMerger : IComponentMerger
{
    public SolutionComponentType ComponentType => SolutionComponentTypes.RibbonCustomization;

    public MetadataBase? Merge(IReadOnlyList<ComponentLayer> layers)
    {
        if (!LayerBodies.TryMerge<RibbonMetadata>(layers, ribbon => ribbon.Body, out var baseRibbon, out var topRibbon, out var current))
            return null;

        return new RibbonMetadata
        {
            EntityLogicalName = topRibbon.EntityLogicalName ?? baseRibbon.EntityLogicalName,
            Body = current
        };
    }
}
