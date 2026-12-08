using TALXIS.Platform.Metadata.Components;
using TALXIS.Platform.Metadata.Components.Attributes;

namespace TALXIS.Platform.Metadata.Serialization.Xml;

/// <summary>
/// How a column's type, date and time behavior and API flags are spelled in <c>Entity.xml</c>, both ways, so the reader and
/// the writer agree.
/// </summary>
internal static class AttributeXml
{
    /// <summary>The column type a <c>Type</c> element names. An unknown type reads as text, so its column is kept.</summary>
    public static AttributeType ParseType(string? value) => value?.Trim().ToLowerInvariant() switch
    {
        "primarykey" or "uniqueidentifier" => AttributeType.Uniqueidentifier,
        "lookup" => AttributeType.Lookup,
        "customer" => AttributeType.Customer,
        "owner" => AttributeType.Owner,
        "datetime" => AttributeType.DateTime,
        "int" or "integer" => AttributeType.Integer,
        "bigint" => AttributeType.BigInt,
        "decimal" => AttributeType.Decimal,
        "float" or "double" => AttributeType.Double,
        "money" => AttributeType.Money,
        "memo" => AttributeType.Memo,
        "bit" or "boolean" => AttributeType.Boolean,
        "picklist" => AttributeType.Picklist,
        "state" => AttributeType.State,
        "status" => AttributeType.Status,
        "multiselectpicklist" => AttributeType.MultiSelectPicklist,
        "image" => AttributeType.Image,
        "file" => AttributeType.File,
        "partylist" => AttributeType.PartyList,
        "virtual" => AttributeType.Virtual,
        _ => AttributeType.String
    };

    public static string ToXmlValue(AttributeType value) => value switch
    {
        AttributeType.Memo => "memo",
        AttributeType.Integer => "int",
        AttributeType.BigInt => "bigint",
        AttributeType.Decimal => "decimal",
        AttributeType.Double => "float",
        AttributeType.Money => "money",
        AttributeType.Boolean => "bit",
        AttributeType.DateTime => "datetime",
        AttributeType.Lookup => "lookup",
        AttributeType.Customer => "customer",
        AttributeType.Owner => "owner",
        AttributeType.Uniqueidentifier => "uniqueidentifier",
        AttributeType.Picklist => "picklist",
        AttributeType.State => "state",
        AttributeType.Status => "status",
        AttributeType.MultiSelectPicklist => "multiselectpicklist",
        AttributeType.Image => "image",
        AttributeType.File => "file",
        AttributeType.PartyList => "partylist",
        AttributeType.Virtual => "virtual",
        _ => "nvarchar"
    };

    /// <summary>The lookup kind a lookup column type stands for.</summary>
    public static LookupKind ToLookupKind(AttributeType value) => value switch
    {
        AttributeType.Owner => LookupKind.Owner,
        AttributeType.Customer => LookupKind.Customer,
        _ => LookupKind.Lookup
    };

    /// <summary>A <c>Behavior</c> element's value. 3 is an older spelling of user local.</summary>
    public static DateTimeBehavior ParseBehavior(string? value) => value switch
    {
        "1" => DateTimeBehavior.DateOnly,
        "2" => DateTimeBehavior.TimeZoneIndependent,
        _ => DateTimeBehavior.UserLocal
    };

    public static string ToXmlValue(DateTimeBehavior value) => value switch
    {
        DateTimeBehavior.DateOnly => "1",
        DateTimeBehavior.TimeZoneIndependent => "2",
        _ => "0"
    };

    /// <summary>A flag written as <c>1</c>/<c>0</c> or <c>true</c>/<c>false</c>; null when absent or unreadable.</summary>
    public static bool? ParseBit(string? value) => value switch
    {
        "1" or "true" => true,
        "0" or "false" => false,
        _ => null
    };
}
