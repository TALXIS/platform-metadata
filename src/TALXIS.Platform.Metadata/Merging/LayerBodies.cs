namespace TALXIS.Platform.Metadata.Merging;

using TALXIS.Platform.Metadata.Solutions;

/// <summary>
/// The part every tree merger shares: skip deleted layers, stop when the top layer deletes the component, and fold the
/// layers' bodies from the bottom up with <see cref="TreeMergeEngine"/>. The mergers then decide the scalar properties.
/// </summary>
internal static class LayerBodies
{
    /// <summary>
    /// Merges the bodies of the layers that hold a <typeparamref name="T"/>. Returns false when the top layer deletes the
    /// component or no layer holds one.
    /// </summary>
    public static bool TryMerge<T>(IReadOnlyList<ComponentLayer> layers, Func<T, MergeableNode?> bodyOf,
        out T bottom, out T top, out MergeableNode? body) where T : MetadataBase
    {
        bottom = top = null!;
        body = null;
        if (layers.Count == 0 || IsDeleted(layers[layers.Count - 1])) return false;

        var components = layers.Where(layer => !IsDeleted(layer)).Select(layer => layer.Metadata).OfType<T>().ToList();
        if (components.Count == 0) return false;

        bottom = components[0];
        top = components[components.Count - 1];
        foreach (var layerBody in components.Select(bodyOf))
        {
            if (layerBody != null)
                body = body == null ? layerBody : TreeMergeEngine.Merge(body, layerBody);
        }

        return true;
    }

    private static bool IsDeleted(ComponentLayer layer) =>
        layer.State == ComponentState.Delete || layer.State == ComponentState.UnpublishedDelete;
}
