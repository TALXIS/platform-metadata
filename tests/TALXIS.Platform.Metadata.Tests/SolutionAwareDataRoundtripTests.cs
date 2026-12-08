using System.Xml.Linq;
using TALXIS.Platform.Metadata.Components;
using TALXIS.Platform.Metadata.Serialization.Xml;

namespace TALXIS.Platform.Metadata.Tests;

/// <summary>
/// A Dataverse export of a solution with an organization-owned, solution-aware custom table. Loading and writing it
/// back must not change a byte: the table stays <c>OrgOwned</c>, and the files exported without an XML declaration
/// (the table's records and <c>Assets/solutioncomponentconfigurations.xml</c>) do not gain one.
/// </summary>
public class SolutionAwareDataRoundtripTests
{
    private static readonly string FixturePath = Path.Combine(AppContext.BaseDirectory, "TestData", "SolutionAwareDataWorkspace");
    private static readonly string EntityPath = Path.Combine("Entities", "udpp_fileexplorerconfiguration", "Entity.xml");
    private static readonly string RecordPath = Path.Combine("udpp_fileexplorerconfigurations", "udpp_sharepoint_account_files", "udpp_fileexplorerconfiguration.xml");
    private static readonly string ConfigurationsPath = Path.Combine("Assets", "solutioncomponentconfigurations.xml");

    public static TheoryData<string> XmlFiles => new()
    {
        Path.Combine("Other", "Solution.xml"),
        EntityPath,
        RecordPath,
        ConfigurationsPath,
    };

    [Theory]
    [MemberData(nameof(XmlFiles))]
    public void Roundtrip_InPlace_IsByteForByte(string file)
    {
        using var workspace = TempDirectory.CopyOf(FixturePath);

        new XmlWorkspaceWriter().Write(new XmlWorkspaceReader().Load(workspace.Path), workspace.Path);

        AssertSameBytes(Path.Combine(FixturePath, file), Path.Combine(workspace.Path, file));
    }

    [Theory]
    [MemberData(nameof(XmlFiles))]
    public void Roundtrip_IntoNewDirectory_IsByteForByte(string file)
    {
        using var output = new TempDirectory();

        new XmlWorkspaceWriter().Write(new XmlWorkspaceReader().Load(FixturePath), output.Path);

        AssertSameBytes(Path.Combine(FixturePath, file), Path.Combine(output.Path, file));
    }

    [Theory]
    [MemberData(nameof(XmlFiles))]
    public void Roundtrip_CrlfExport_IsByteForByte(string file)
    {
        using var workspace = TempDirectory.CopyOf(FixturePath);
        foreach (var xml in Directory.GetFiles(workspace.Path, "*.xml", SearchOption.AllDirectories))
            File.WriteAllText(xml, File.ReadAllText(xml).Replace("\n", "\r\n"));
        var before = File.ReadAllBytes(Path.Combine(workspace.Path, file));

        new XmlWorkspaceWriter().Write(new XmlWorkspaceReader().Load(workspace.Path), workspace.Path);

        Assert.Equal(before, File.ReadAllBytes(Path.Combine(workspace.Path, file)));
    }

    [Fact]
    public void Reader_OrgOwned_IsOrganizationOwned()
    {
        var entity = Assert.Single(new XmlWorkspaceReader().Load(FixturePath).GetComponents(SolutionComponentTypes.Entity));

        Assert.Equal(OwnershipType.OrganizationOwned, entity.Ownership);
    }

    [Theory]
    [InlineData("UserOwned", OwnershipType.UserOwned)]
    [InlineData("OrgOwned", OwnershipType.OrganizationOwned)]
    [InlineData("BusinessOwned", OwnershipType.BusinessOwned)]
    [InlineData("None", OwnershipType.None)]
    [InlineData("OrganizationOwned", OwnershipType.OrganizationOwned)] // written by earlier versions of this writer
    public void Reader_MapsEveryOwnershipSpelling(string mask, OwnershipType expected)
    {
        using var workspace = WithOwnershipTypeMask(mask);

        Assert.Equal(expected, Assert.Single(new XmlWorkspaceReader().Load(workspace.Path).GetComponents(SolutionComponentTypes.Entity)).Ownership);
    }

    [Theory]
    [InlineData("UserOwned")]
    [InlineData("OrgOwned")]
    [InlineData("BusinessOwned")]
    [InlineData("None")]
    [InlineData("OrganizationOwned")]
    [InlineData("SomethingNew")]
    public void Roundtrip_AnyOwnershipValue_IsKept(string mask)
    {
        using var workspace = WithOwnershipTypeMask(mask);
        var before = File.ReadAllBytes(Path.Combine(workspace.Path, EntityPath));

        new XmlWorkspaceWriter().Write(new XmlWorkspaceReader().Load(workspace.Path), workspace.Path);

        Assert.Equal(before, File.ReadAllBytes(Path.Combine(workspace.Path, EntityPath)));
    }

    [Fact]
    public void Reader_UnrecognizedOwnership_IsNotUserOwned()
    {
        using var workspace = WithOwnershipTypeMask("SomethingNew");

        Assert.Equal(OwnershipType.None, Assert.Single(new XmlWorkspaceReader().Load(workspace.Path).GetComponents(SolutionComponentTypes.Entity)).Ownership);
    }

    [Theory]
    [InlineData("UserOwned", OwnershipType.OrganizationOwned, "OrgOwned")]
    [InlineData("OrgOwned", OwnershipType.UserOwned, "UserOwned")]
    [InlineData("OrganizationOwned", OwnershipType.UserOwned, "UserOwned")]
    [InlineData("SomethingNew", OwnershipType.OrganizationOwned, "OrgOwned")]
    public void Writer_ChangedOwnership_IsWrittenWithTheDataverseSpelling(string mask, OwnershipType ownership, string expected)
    {
        using var workspace = WithOwnershipTypeMask(mask);
        var loaded = new XmlWorkspaceReader().Load(workspace.Path);
        loaded.GetComponents(SolutionComponentTypes.Entity).Single().Ownership = ownership;

        new XmlWorkspaceWriter().Write(loaded, workspace.Path);

        Assert.Equal(expected, ReadOwnershipTypeMask(Path.Combine(workspace.Path, EntityPath)));
    }

    [Theory]
    [InlineData(OwnershipType.UserOwned, "UserOwned")]
    [InlineData(OwnershipType.OrganizationOwned, "OrgOwned")]
    [InlineData(OwnershipType.BusinessOwned, "BusinessOwned")]
    [InlineData(OwnershipType.None, "None")]
    public void Writer_NewEntity_UsesTheDataverseSpelling(OwnershipType ownership, string expected)
    {
        using var output = new TempDirectory();
        var workspace = new Workspace(output.Path);
        workspace.Add(SolutionComponentTypes.Entity, new EntityMetadata { LogicalName = "udpp_new", Ownership = ownership });

        new XmlWorkspaceWriter().Write(workspace, output.Path);

        Assert.Equal(expected, ReadOwnershipTypeMask(Path.Combine(output.Path, "Entities", "udpp_new", "Entity.xml")));
    }

    [Fact]
    public void Writer_FileWithoutDeclaration_StaysWithoutOne()
    {
        using var output = new TempDirectory();

        new XmlWorkspaceWriter().Write(new XmlWorkspaceReader().Load(FixturePath), output.Path);

        Assert.StartsWith("<udpp_fileexplorerconfiguration ", File.ReadAllText(Path.Combine(output.Path, RecordPath)));
        Assert.StartsWith("<solutioncomponentconfigurations>", File.ReadAllText(Path.Combine(output.Path, ConfigurationsPath)));
        Assert.StartsWith("<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<Entity ", File.ReadAllText(Path.Combine(output.Path, EntityPath)));
    }

    [Fact]
    public void Writer_GenericComponentBuiltInMemory_GetsADeclaration()
    {
        using var output = new TempDirectory();
        var workspace = new Workspace(output.Path);
        workspace.Add(SolutionComponentTypes.GenericComponent, new GenericComponentMetadata
        {
            ComponentTypeName = "udpp_thing",
            FilePath = Path.Combine("udpp_things", "udpp_one", "udpp_thing.xml"),
            SerializedContent = "<udpp_thing udpp_uniquename=\"udpp_one\"><udpp_name>One</udpp_name></udpp_thing>"
        });

        new XmlWorkspaceWriter().Write(workspace, output.Path);

        var text = File.ReadAllText(Path.Combine(output.Path, "udpp_things", "udpp_one", "udpp_thing.xml"));
        Assert.StartsWith("<?xml version=\"1.0\" encoding=\"utf-8\"?>", text);
    }

    private static TempDirectory WithOwnershipTypeMask(string mask)
    {
        var workspace = TempDirectory.CopyOf(FixturePath);
        var path = Path.Combine(workspace.Path, EntityPath);
        File.WriteAllText(path, File.ReadAllText(path).Replace(
            "<OwnershipTypeMask>OrgOwned</OwnershipTypeMask>", $"<OwnershipTypeMask>{mask}</OwnershipTypeMask>"));
        return workspace;
    }

    private static string? ReadOwnershipTypeMask(string entityFile) =>
        XDocument.Load(entityFile).Descendants("OwnershipTypeMask").Single().Value;

    private static void AssertSameBytes(string expectedFile, string actualFile)
    {
        var expected = File.ReadAllBytes(expectedFile);
        var actual = File.ReadAllBytes(actualFile);
        if (!expected.SequenceEqual(actual))
            Assert.Equal(System.Text.Encoding.UTF8.GetString(expected), System.Text.Encoding.UTF8.GetString(actual));
        Assert.Equal(expected, actual);
    }

    private sealed class TempDirectory : IDisposable
    {
        public TempDirectory()
        {
            Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"solutionaware-{Guid.NewGuid():N}");
            Directory.CreateDirectory(Path);
        }

        public string Path { get; }

        public static TempDirectory CopyOf(string source)
        {
            var copy = new TempDirectory();
            foreach (var file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
            {
                var target = System.IO.Path.Combine(copy.Path, file.Substring(source.Length + 1));
                Directory.CreateDirectory(System.IO.Path.GetDirectoryName(target)!);
                File.Copy(file, target);
            }

            return copy;
        }

        public void Dispose()
        {
            if (Directory.Exists(Path)) Directory.Delete(Path, recursive: true);
        }
    }
}
