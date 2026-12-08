namespace TALXIS.Platform.Metadata.Merging;

using TALXIS.Platform.Metadata.Components;
using TALXIS.Platform.Metadata.Solutions;

public sealed class SiteMapMerger : IComponentMerger
{
    public SolutionComponentType ComponentType => SolutionComponentTypes.SiteMap;

    public MetadataBase? Merge(IReadOnlyList<ComponentLayer> layers)
    {
        if (!LayerBodies.TryMerge<SiteMapMetadata>(layers, siteMap => siteMap.Body, out var baseSiteMap, out var topSiteMap, out var current))
            return null;

        return new SiteMapMetadata
        {
            UniqueName = topSiteMap.UniqueName,
            DisplayName = topSiteMap.DisplayName.LocalizedLabels.Count > 0 ? topSiteMap.DisplayName : baseSiteMap.DisplayName,
            IntroducedVersion = topSiteMap.IntroducedVersion ?? baseSiteMap.IntroducedVersion,
            EnableCollapsibleGroups = topSiteMap.EnableCollapsibleGroups,
            ShowHome = topSiteMap.ShowHome,
            ShowPinned = topSiteMap.ShowPinned,
            ShowRecents = topSiteMap.ShowRecents,
            Body = current
        };
    }
}
