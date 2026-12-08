using TALXIS.Platform.Metadata.Components;
using TALXIS.Platform.Metadata.Components.Attributes;
using TALXIS.Platform.Metadata.Serialization.Xml;
using TALXIS.Platform.Metadata.Validation;

namespace TALXIS.Platform.Metadata.Tests;

public class EntityMetadataProviderTests : IDisposable
{
    private const string NameColumn = """
        <attribute PhysicalName="tp_name">
          <Type>nvarchar</Type>
          <Name>tp_name</Name>
          <LogicalName>tp_name</LogicalName>
        </attribute>
        """;

    private readonly string _root = Path.Combine(Path.GetTempPath(), $"pm-lookup-{Guid.NewGuid():N}");

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true);
    }

    [Theory]
    [InlineData("name", true, MetadataLookupStatus.Found)]
    [InlineData("NAME", true, MetadataLookupStatus.Found)]
    [InlineData("missing", true, MetadataLookupStatus.NotFound)]
    [InlineData("missing", false, MetadataLookupStatus.Unknown)]
    [InlineData(null, true, MetadataLookupStatus.NotFound)]
    public void FindAttribute_FollowsTheTableCompleteness(string? attribute, bool attributesComplete, MetadataLookupStatus expected)
    {
        var table = new EntityMetadata { LogicalName = "account" };
        table.AddAttribute(new StringAttributeMetadata { LogicalName = "name" });
        var result = EntityMetadataResult.Found(table, attributesComplete);

        var status = result.FindAttribute(attribute, out var found);

        Assert.Equal(expected, status);
        Assert.Equal(expected == MetadataLookupStatus.Found, found != null);
    }

    [Fact]
    public void FindAttribute_OnATableThatWasNotFound_HasTheTableStatus()
    {
        Assert.Equal(MetadataLookupStatus.NotFound, EntityMetadataResult.NotFound().FindAttribute("name", out var a));
        Assert.Equal(MetadataLookupStatus.Unknown, EntityMetadataResult.Unknown().FindAttribute("name", out var b));
        Assert.Null(a);
        Assert.Null(b);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Workspace_CombinesEverySolutionsCopyOfATable(bool ownerFirst)
    {
        var owner = CmtMetadataValidatorShellTests.CreateSolution(_root, "Owner", CmtMetadataValidatorShellTests.PrimaryKey + NameColumn);
        var shell = CmtMetadataValidatorShellTests.CreateSolution(_root, "App", string.Empty);
        var provider = Provider(ownerFirst ? new[] { owner, shell } : new[] { shell, owner });

        var result = provider.RetrieveEntity(new EntityMetadataRequest { LogicalName = "Test_Entity" });

        Assert.Equal(MetadataLookupStatus.Found, result.Status);
        Assert.True(result.AttributesComplete);
        Assert.Equal(MetadataLookupStatus.Found, result.FindAttribute("tp_name", out _));
        Assert.Equal(MetadataLookupStatus.NotFound, result.FindAttribute("tp_missing", out _));
    }

    [Fact]
    public void Workspace_TableWithoutItsPrimaryId_HasIncompleteAttributes()
    {
        var provider = Provider(new[] { CmtMetadataValidatorShellTests.CreateSolution(_root, "App", NameColumn) });

        var result = provider.RetrieveEntity(new EntityMetadataRequest { LogicalName = "test_entity" });

        Assert.Equal(MetadataLookupStatus.Found, result.Status);
        Assert.False(result.AttributesComplete);
        Assert.Equal(MetadataLookupStatus.Unknown, result.FindAttribute("tp_missing", out _));
    }

    [Fact]
    public void Workspace_TableOutsideTheWorkspace_IsUnknown()
    {
        var provider = Provider(new[] { CmtMetadataValidatorShellTests.CreateSolution(_root, "App", CmtMetadataValidatorShellTests.PrimaryKey) });

        var result = provider.RetrieveEntity(new EntityMetadataRequest { LogicalName = "account" });

        Assert.Equal(MetadataLookupStatus.Unknown, result.Status);
        Assert.Null(result.EntityMetadata);
        Assert.Contains("account", result.Reason);
    }

    [Fact]
    public void Workspace_CombinedTable_KeepsEveryPropertyOfTheOwnersCopy()
    {
        // Every settable EntityMetadata property gets a non-default value, so a property added to the core later and not
        // carried over by the combination makes this test fail.
        var owner = new EntityMetadata { LogicalName = "test_entity" };
        var properties = typeof(EntityMetadata).GetProperties().Where(p => p.CanWrite && p.Name != nameof(EntityMetadata.LogicalName)).ToList();
        foreach (var property in properties) property.SetValue(owner, NonDefault(property.PropertyType, property.Name));
        owner.AddAttribute(new UniqueIdentifierAttributeMetadata { LogicalName = owner.PrimaryIdAttribute! });
        var shell = new EntityMetadata { LogicalName = "test_entity" };
        shell.AddAttribute(new StringAttributeMetadata { LogicalName = "tp_extra" });

        var workspace = new Workspace(_root);
        workspace.Add(SolutionComponentTypes.Entity, shell);
        workspace.Layers.ImportManagedLayer(new Solutions.Solution { UniqueName = "Owner", IsManaged = true }, 0,
            new[] { new Solutions.LayerComponentDescriptor(new ComponentIdentity("Entity", "test_entity"), owner) });
        workspace.Layers.ImportManagedLayer(new Solutions.Solution { UniqueName = "App", IsManaged = true }, 1,
            new[] { new Solutions.LayerComponentDescriptor(new ComponentIdentity("Entity", "test_entity"), shell) });

        var combined = new WorkspaceEntityMetadataProvider(workspace).RetrieveEntity(new EntityMetadataRequest { LogicalName = "test_entity" }).EntityMetadata!;

        Assert.NotSame(owner, combined);
        Assert.All(properties, property => Assert.True(Equals(property.GetValue(owner), property.GetValue(combined)), $"{property.Name} was not kept."));
        Assert.NotNull(combined.FindAttribute("tp_extra"));
    }

    private static object NonDefault(Type type, string name)
    {
        var underlying = Nullable.GetUnderlyingType(type) ?? type;
        if (underlying == typeof(string)) return $"owner_{name.ToLowerInvariant()}";
        if (underlying == typeof(bool)) return true;
        if (underlying.IsEnum) return Enum.GetValues(underlying).Cast<object>().Last();
        if (underlying == typeof(Label)) return new Label();
        if (underlying == typeof(SourceLocation)) return new SourceLocation($"{name}.xml", 1, 1);
        throw new InvalidOperationException($"Give EntityMetadata.{name} ({type.Name}) a non-default test value here, and carry it over in WorkspaceEntityMetadataProvider.");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Workspace_NoName_IsNotFound(string? name)
    {
        var provider = Provider(new[] { CmtMetadataValidatorShellTests.CreateSolution(_root, "App", CmtMetadataValidatorShellTests.PrimaryKey) });

        Assert.Equal(MetadataLookupStatus.NotFound, provider.RetrieveEntity(new EntityMetadataRequest { LogicalName = name }).Status);
    }

    private static IEntityMetadataProvider Provider(IEnumerable<string> solutions) =>
        new WorkspaceEntityMetadataProvider(new XmlWorkspaceReader().LoadMany(solutions.Select((path, order) => new SolutionWorkspaceSource(path, order))));
}
