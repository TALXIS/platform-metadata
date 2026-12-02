namespace TALXIS.Platform.Metadata.Components;

/// <summary>
/// Whether metadata was found. <see cref="Unknown"/> means the provider cannot tell, which callers must not treat as
/// the item being missing.
/// </summary>
public enum MetadataLookupStatus
{
    /// <summary>The provider cannot tell whether the item exists.</summary>
    Unknown = 0,

    /// <summary>The item exists.</summary>
    Found = 1,

    /// <summary>The item is known not to exist.</summary>
    NotFound = 2,
}

/// <summary>
/// The result of <see cref="IEntityMetadataProvider.RetrieveEntity"/>. It holds the table's <see cref="Components.EntityMetadata"/>
/// as the provider has it; callers treat it as read-only.
/// </summary>
public sealed class EntityMetadataResult
{
    private EntityMetadataResult(MetadataLookupStatus status, EntityMetadata? entityMetadata, bool attributesComplete, string? reason)
    {
        Status = status;
        EntityMetadata = entityMetadata;
        AttributesComplete = attributesComplete;
        Reason = reason;
    }

    /// <summary>
    /// Creates a result for a table that exists.
    /// </summary>
    /// <param name="entityMetadata">The table's metadata.</param>
    /// <param name="attributesComplete">
    /// <see langword="false"/> when <paramref name="entityMetadata"/> may lack some of the table's attributes, for example
    /// a solution that holds a table another solution owns. A missing attribute is then
    /// <see cref="MetadataLookupStatus.Unknown"/> rather than <see cref="MetadataLookupStatus.NotFound"/>.
    /// </param>
    public static EntityMetadataResult Found(EntityMetadata entityMetadata, bool attributesComplete) =>
        new(MetadataLookupStatus.Found, entityMetadata ?? throw new ArgumentNullException(nameof(entityMetadata)), attributesComplete, null);

    /// <summary>
    /// Creates a result for a table that is known not to exist.
    /// </summary>
    public static EntityMetadataResult NotFound() => new(MetadataLookupStatus.NotFound, null, false, null);

    /// <summary>
    /// Creates a result for a table the provider cannot tell about, such as one outside the solutions it holds.
    /// </summary>
    /// <param name="reason">Why the provider cannot tell, for messages.</param>
    public static EntityMetadataResult Unknown(string? reason = null) => new(MetadataLookupStatus.Unknown, null, false, reason);

    /// <summary>Gets whether the table was found.</summary>
    public MetadataLookupStatus Status { get; }

    /// <summary>Gets the table's metadata when <see cref="Status"/> is <see cref="MetadataLookupStatus.Found"/>.</summary>
    public EntityMetadata? EntityMetadata { get; }

    /// <summary>Gets whether <see cref="EntityMetadata"/> lists all of the table's attributes.</summary>
    public bool AttributesComplete { get; }

    /// <summary>Gets why the provider cannot tell, when <see cref="Status"/> is <see cref="MetadataLookupStatus.Unknown"/>.</summary>
    public string? Reason { get; }

    /// <summary>
    /// Looks up an attribute of the table. A table that was not found has no attributes, and an attribute missing from a
    /// table whose attributes are incomplete is <see cref="MetadataLookupStatus.Unknown"/>.
    /// </summary>
    /// <param name="logicalName">The attribute's logical name. Compared case-insensitively.</param>
    /// <param name="attribute">The attribute when the result is <see cref="MetadataLookupStatus.Found"/>.</param>
    public MetadataLookupStatus FindAttribute(string? logicalName, out AttributeMetadata? attribute)
    {
        attribute = null;
        if (Status != MetadataLookupStatus.Found) return Status;

        attribute = logicalName == null ? null : EntityMetadata!.FindAttribute(logicalName);
        if (attribute != null) return MetadataLookupStatus.Found;
        return AttributesComplete ? MetadataLookupStatus.NotFound : MetadataLookupStatus.Unknown;
    }
}
