using TALXIS.Platform.Metadata.DataMigration;

namespace TALXIS.Platform.Metadata.Tests;

public class CmtSchemaFieldTests
{
    [Theory]
    [InlineData(null, new string[0])]
    [InlineData("", new string[0])]
    [InlineData("*", new string[0])]
    [InlineData("account", new[] { "account" })]
    [InlineData(" account | contact |", new[] { "account", "contact" })]
    public void LookupTypeTargets_ListsTheNamedTables(string? lookupType, string[] expected)
    {
        var field = new CmtSchemaField { Name = "parentid", Type = CmtFieldTypes.EntityReference, LookupType = lookupType };

        Assert.Equal(expected, field.LookupTypeTargets());
    }

    [Fact]
    public void ReferencedEntities_DoesNotTakeTheWildcardForATable()
    {
        var entity = new CmtDataSchema().AddEntity("note", "noteid", "subject");
        entity.AddField("regardingid", CmtFieldTypes.EntityReference, lookupType: "*");
        entity.AddField("ownerid", CmtFieldTypes.EntityReference, lookupType: "account|contact");

        Assert.Equal(new[] { "account", "contact" }, entity.ReferencedEntities());
    }
}
