using TALXIS.Platform.Metadata.Components;

namespace TALXIS.Platform.Metadata.Serialization.Xml;

/// <summary>
/// Maps <c>&lt;OwnershipTypeMask&gt;</c> in Entity.xml to <see cref="OwnershipType"/>. Dataverse exports <c>UserOwned</c>,
/// <c>OrgOwned</c>, <c>BusinessOwned</c> (system tables such as systemuser and team) and <c>None</c>; the SDK enum's
/// <c>OrganizationOwned</c> spelling is also read, because earlier versions of this writer produced it.
/// </summary>
internal static class OwnershipTypeXml
{
    /// <summary>
    /// The ownership a value stands for, or <c>null</c> when the value is missing or not one Dataverse is known to write.
    /// </summary>
    public static OwnershipType? Parse(string? value)
    {
        switch (value?.Trim())
        {
            case null: return null;
            case var v when Is(v, "UserOwned"): return OwnershipType.UserOwned;
            case var v when Is(v, "OrgOwned") || Is(v, "OrganizationOwned"): return OwnershipType.OrganizationOwned;
            case var v when Is(v, "BusinessOwned"): return OwnershipType.BusinessOwned;
            case var v when Is(v, "None"): return OwnershipType.None;
            default: return null;
        }
    }

    /// <summary>
    /// The model value for an unrecognized <c>OwnershipTypeMask</c>: unspecified, rather than a guess that would be
    /// written back. The writer leaves such a value as it is unless the model is given another ownership.
    /// </summary>
    public const OwnershipType Unrecognized = OwnershipType.None;

    /// <summary>The spelling Dataverse uses in an export.</summary>
    public static string ToXmlValue(OwnershipType value)
    {
        return value switch
        {
            OwnershipType.UserOwned => "UserOwned",
            OwnershipType.OrganizationOwned => "OrgOwned",
            OwnershipType.BusinessOwned => "BusinessOwned",
            OwnershipType.None => "None",
            _ => throw new ArgumentOutOfRangeException(nameof(value), value, "Unknown ownership type.")
        };
    }

    /// <summary>
    /// The value to write for <paramref name="ownership"/> in place of <paramref name="current"/>, or <c>null</c> to keep
    /// <paramref name="current"/>: it already says the same, or it is a value the reader did not recognize and the model
    /// still holds what the reader gave it.
    /// </summary>
    public static string? Patch(string? current, OwnershipType ownership)
    {
        var parsed = Parse(current);
        if (parsed == ownership) return null;
        if (parsed == null && current != null && ownership == Unrecognized) return null;
        return ToXmlValue(ownership);
    }

    private static bool Is(string value, string expected) => string.Equals(value, expected, StringComparison.OrdinalIgnoreCase);
}
