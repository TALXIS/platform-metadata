namespace TALXIS.Platform.Metadata.Components.Attributes;

public sealed class LookupAttributeMetadata : AttributeMetadata
{
    /// <summary><see cref="AttributeType.Owner"/>, <see cref="AttributeType.Customer"/> or <see cref="AttributeType.Lookup"/>, from <see cref="LookupKind"/>.</summary>
    public override AttributeType AttributeType => LookupKind switch
    {
        LookupKind.Owner => AttributeType.Owner,
        LookupKind.Customer => AttributeType.Customer,
        _ => AttributeType.Lookup
    };
    public string[] Targets { get; set; } = Array.Empty<string>();
    public CascadeType CascadeDelete { get; set; } = CascadeType.RemoveLink;

    /// <summary>
    /// Plain lookup, customer (account or contact) or owner (user or team). It sets <see cref="AttributeType"/>.
    /// </summary>
    public LookupKind LookupKind { get; set; } = LookupKind.Lookup;
}

/// <summary>
/// Which kind of lookup column a <see cref="LookupAttributeMetadata"/> is. Dataverse stores all three as lookups but CMT and validation treat them differently.
/// </summary>
public enum LookupKind { Lookup, Customer, Owner }
