namespace TALXIS.Platform.Metadata.Solutions;

/// <summary>
/// One component a solution holds, to import as part of its layer or snapshot.
/// </summary>
/// <param name="Identity">The component's identity.</param>
/// <param name="Metadata">The component, if a model of it is available.</param>
public sealed record LayerComponentDescriptor(ComponentIdentity Identity, MetadataBase? Metadata);
