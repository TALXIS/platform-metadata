using TALXIS.Platform.Metadata.Dataverse;

namespace TALXIS.Platform.Metadata.Tests;

public class DataverseComponentTypesTests
{
    [Theory]
    [InlineData("Entity", ComponentType.Entity)]
    [InlineData("SystemForm", ComponentType.SystemForm)]
    [InlineData("Table", ComponentType.Entity)]
    [InlineData("Column", ComponentType.Attribute)]
    [InlineData("Choice", ComponentType.OptionSet)]
    [InlineData("View", ComponentType.SavedQuery)]
    [InlineData("SecurityRole", ComponentType.Role)]
    [InlineData("Flow", ComponentType.Workflow)]
    [InlineData("Process", ComponentType.Workflow)]
    [InlineData("PluginStep", ComponentType.SdkMessageProcessingStep)]
    [InlineData("EnvironmentVariable", ComponentType.EnvironmentVariableDefinition)]
    [InlineData("PcfControl", ComponentType.CustomControl)]
    [InlineData("table", ComponentType.Entity)]
    [InlineData("SECURITYROLE", ComponentType.Role)]
    [InlineData("60", ComponentType.SystemForm)]
    [InlineData(" CanvasApp ", ComponentType.CanvasApp)]
    public void Find_ByNameAliasOrCode(string nameOrCode, ComponentType expected) =>
        Assert.Equal(expected, DataverseComponentTypes.Find(nameOrCode)?.Code);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("NonExistentType")]
    [InlineData("99999999")]
    [InlineData("Bot")] // a code without a catalog entry
    public void Find_Unknown_ReturnsNull(string? nameOrCode) =>
        Assert.Null(DataverseComponentTypes.Find(nameOrCode!));

    [Fact]
    public void Catalog_NamesAndAliasesAreUnique()
    {
        var names = DataverseComponentTypes.All.SelectMany(t => new[] { t.Name }.Concat(t.Aliases ?? Array.Empty<string>()));
        Assert.Equal(names.Count(), names.Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }

    [Fact]
    public void Catalog_NamesEveryBuiltInComponentType()
    {
        foreach (var type in SolutionComponentTypes.BuiltIn)
            Assert.Equal(type.Name, DataverseComponentTypes.Find(type.Name)?.Name);
    }

    [Theory]
    [InlineData(ComponentType.Attribute, ComponentType.Entity)]
    [InlineData(ComponentType.SystemForm, ComponentType.Entity)]
    [InlineData(ComponentType.SavedQuery, ComponentType.Entity)]
    [InlineData(ComponentType.SdkMessageProcessingStep, ComponentType.PluginAssembly)]
    public void ChildTypes_NameTheirParent(ComponentType type, ComponentType parent) =>
        Assert.Equal(parent, DataverseComponentTypes.Find(type)?.Parent);
}
