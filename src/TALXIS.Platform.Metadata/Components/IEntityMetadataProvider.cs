namespace TALXIS.Platform.Metadata.Components;

/// <summary>
/// Supplies table metadata from whatever holds it, such as a loaded workspace or a snapshot of an environment, and says
/// when it cannot tell. Lookups run over in-memory metadata, so they are synchronous.
/// </summary>
public interface IEntityMetadataProvider
{
    /// <summary>
    /// Retrieves a table, like the Dataverse <c>RetrieveEntity</c> message. Never throws for an unknown or empty name: the
    /// result says <see cref="MetadataLookupStatus.NotFound"/> or <see cref="MetadataLookupStatus.Unknown"/> instead.
    /// </summary>
    EntityMetadataResult RetrieveEntity(EntityMetadataRequest request);
}

/// <summary>
/// A request for <see cref="IEntityMetadataProvider.RetrieveEntity"/>, shaped like the Dataverse <c>RetrieveEntityRequest</c>.
/// </summary>
public sealed class EntityMetadataRequest
{
    /// <summary>
    /// Gets or sets the table's logical name. Compared case-insensitively.
    /// </summary>
    public string? LogicalName { get; set; }
}
