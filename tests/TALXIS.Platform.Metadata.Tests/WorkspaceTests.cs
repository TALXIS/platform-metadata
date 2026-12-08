using TALXIS.Platform.Metadata.Components;

namespace TALXIS.Platform.Metadata.Tests;

public class WorkspaceTests
{
    public static TheoryData<string, Action<Workspace>, int> DuplicateAddCases =>
        new()
        {
            { "Entity", workspace => AddDuplicateEntity(workspace), 1 },
            { "OptionSet", workspace => AddDuplicateOptionSet(workspace), 1 },
            { "EntityRelationship", workspace => AddDuplicateRelationship(workspace), 1 },
            { "SystemForm", workspace => AddDuplicateForm(workspace), 1 },
            { "SavedQuery", workspace => AddDuplicateView(workspace), 1 },
            { "PluginAssembly", workspace => AddDuplicatePluginAssembly(workspace), 1 },
            { "SdkMessageProcessingStep", workspace => AddDuplicateStep(workspace), 1 },
            { "Role", workspace => AddDuplicateSecurityRole(workspace), 1 },
            { "AppModule", workspace => AddDuplicateAppModule(workspace), 1 },
            { "SiteMap", workspace => AddDuplicateSiteMap(workspace), 1 },
            { "WebResource", workspace => AddDuplicateWebResource(workspace), 1 },
            { "Workflow", workspace => AddDuplicateWorkflow(workspace), 1 },
            { "RibbonCustomization", workspace => AddDuplicateRibbon(workspace), 1 },
            { "GenericComponent", workspace => AddDuplicateGenericComponent(workspace), 1 },
        };

    [Theory]
    [MemberData(nameof(DuplicateAddCases))]
    public void AddMethods_DuplicateIdentity_Throws(string componentType, Action<Workspace> addDuplicate, int expectedCount)
    {
        var workspace = new Workspace("/tmp/workspace");

        var exception = Assert.Throws<InvalidOperationException>(() => addDuplicate(workspace));

        Assert.Contains(componentType, exception.Message);
        Assert.Equal(expectedCount, GetCount(workspace, componentType));
    }

    [Fact]
    public void AddMethods_DistinctIdentities_AreAccepted()
    {
        var workspace = new Workspace("/tmp/workspace");

        workspace.Add(SolutionComponentTypes.Entity, new EntityMetadata { LogicalName = "account" });
        workspace.Add(SolutionComponentTypes.Entity, new EntityMetadata { LogicalName = "contact" });
        workspace.Add(SolutionComponentTypes.RibbonCustomization, new RibbonMetadata { EntityLogicalName = "account" });
        workspace.Add(SolutionComponentTypes.RibbonCustomization, new RibbonMetadata { EntityLogicalName = "contact" });
        workspace.Add(SolutionComponentTypes.GenericComponent, new GenericComponentMetadata
        {
            ComponentTypeName = "CustomComponent",
            FilePath = "Other/First.xml"
        });
        workspace.Add(SolutionComponentTypes.GenericComponent, new GenericComponentMetadata
        {
            ComponentTypeName = "CustomComponent",
            FilePath = "Other/Second.xml"
        });

        Assert.Equal(2, workspace.GetComponents(SolutionComponentTypes.Entity).Count);
        Assert.Equal(2, workspace.GetComponents(SolutionComponentTypes.RibbonCustomization).Count);
        Assert.Equal(2, workspace.GetComponents(SolutionComponentTypes.GenericComponent).Count);
    }

    [Fact]
    public void AddGenericComponent_MissingFilePath_Throws()
    {
        var workspace = new Workspace("/tmp/workspace");

        var exception = Assert.Throws<InvalidOperationException>(() =>
            workspace.Add(SolutionComponentTypes.GenericComponent, new GenericComponentMetadata
            {
                ComponentTypeName = "Connector"
            }));

        Assert.Contains("GenericComponent must have a key", exception.Message);
        Assert.Empty(workspace.GetComponents(SolutionComponentTypes.GenericComponent));
    }

    [Fact]
    public void AddRibbon_MissingEntityLogicalName_Throws()
    {
        var workspace = new Workspace("/tmp/workspace");

        var exception = Assert.Throws<InvalidOperationException>(() =>
            workspace.Add(SolutionComponentTypes.RibbonCustomization, new RibbonMetadata()));

        Assert.Contains("RibbonCustomization must have a key", exception.Message);
        Assert.Empty(workspace.GetComponents(SolutionComponentTypes.RibbonCustomization));
    }

    [Fact]
    public void Add_KeysThatAreTheSameGuid_AreDuplicates()
    {
        var workspace = new Workspace("/tmp/workspace");
        workspace.Add(SolutionComponentTypes.Workflow, new WorkflowMetadata { WorkflowId = "{AAAAAAAA-0000-0000-0000-000000000001}" });

        Assert.Throws<InvalidOperationException>(() =>
            workspace.Add(SolutionComponentTypes.Workflow, new WorkflowMetadata { WorkflowId = "aaaaaaaa-0000-0000-0000-000000000001" }));
        Assert.NotNull(workspace.Find(SolutionComponentTypes.Workflow, "AAAAAAAA-0000-0000-0000-000000000001"));
    }

    [Fact]
    public void Add_UnregisteredType_Throws()
    {
        var workspace = new Workspace("/tmp/workspace");
        var unregistered = new SolutionComponentType<GenericComponentMetadata>("Connector", c => c.FilePath);

        Assert.Throws<InvalidOperationException>(() =>
            workspace.Add(unregistered, new GenericComponentMetadata { ComponentTypeName = "Connector", FilePath = "a.xml" }));

        workspace.Types.Register(unregistered);
        workspace.Add(unregistered, new GenericComponentMetadata { ComponentTypeName = "Connector", FilePath = "a.xml" });
        Assert.Single(workspace.GetComponents(unregistered));
    }

    [Fact]
    public void Remove_RemovesTheComponentsThatBelongToIt()
    {
        var workspace = new Workspace("/tmp/workspace");
        workspace.Add(SolutionComponentTypes.Entity, new EntityMetadata { LogicalName = "account" });
        workspace.Add(SolutionComponentTypes.Entity, new EntityMetadata { LogicalName = "contact" });
        workspace.Add(SolutionComponentTypes.SystemForm, new FormMetadata { FormId = "f1", EntityLogicalName = "account" });
        workspace.Add(SolutionComponentTypes.SystemForm, new FormMetadata { FormId = "f2", EntityLogicalName = "contact" });
        workspace.Add(SolutionComponentTypes.SavedQuery, new SavedQueryMetadata { SavedQueryId = "v1", EntityLogicalName = "ACCOUNT" });
        workspace.Add(SolutionComponentTypes.RibbonCustomization, new RibbonMetadata { EntityLogicalName = "account" });

        Assert.True(workspace.Remove(SolutionComponentTypes.Entity, "account"));

        Assert.Equal("contact", Assert.Single(workspace.GetComponents(SolutionComponentTypes.Entity)).LogicalName);
        Assert.Equal("f2", Assert.Single(workspace.GetComponents(SolutionComponentTypes.SystemForm)).FormId);
        Assert.Empty(workspace.GetComponents(SolutionComponentTypes.SavedQuery));
        Assert.Empty(workspace.GetComponents(SolutionComponentTypes.RibbonCustomization));
        Assert.False(workspace.Remove(SolutionComponentTypes.Entity, "account"));
    }

    [Fact]
    public void Registry_RejectsDuplicateNamesAndUnregisteredParents()
    {
        var registry = new SolutionComponentTypeRegistry();
        var parent = new SolutionComponentType<GenericComponentMetadata>("Parent", c => c.FilePath);
        var child = new SolutionComponentType<GenericComponentMetadata>("Child", c => c.FilePath, parent, c => c.Name);

        Assert.Throws<InvalidOperationException>(() => registry.Register(new SolutionComponentType<EntityMetadata>("entity", e => e.LogicalName)));
        Assert.Throws<InvalidOperationException>(() => registry.Register(child));
        registry.Register(parent);
        registry.Register(child);
        Assert.Same(child, Assert.Single(registry.ChildrenOf(parent)));
    }

    private static int GetCount(Workspace workspace, string componentType) =>
        workspace.GetComponents(workspace.Types.Find(componentType)!).Count;

    private static void AddDuplicateEntity(Workspace workspace)
    {
        workspace.Add(SolutionComponentTypes.Entity, new EntityMetadata { LogicalName = "account" });
        workspace.Add(SolutionComponentTypes.Entity, new EntityMetadata { LogicalName = "ACCOUNT" });
    }

    private static void AddDuplicateOptionSet(Workspace workspace)
    {
        workspace.Add(SolutionComponentTypes.OptionSet, new OptionSetMetadata { Name = "status" });
        workspace.Add(SolutionComponentTypes.OptionSet, new OptionSetMetadata { Name = "STATUS" });
    }

    private static void AddDuplicateRelationship(Workspace workspace)
    {
        workspace.Add(SolutionComponentTypes.EntityRelationship, new OneToManyRelationshipMetadata
        {
            SchemaName = "account_primary_contact",
            ReferencedEntity = "account",
            ReferencedAttribute = "primarycontactid",
            ReferencingEntity = "contact",
            ReferencingAttribute = "contactid"
        });
        workspace.Add(SolutionComponentTypes.EntityRelationship, new OneToManyRelationshipMetadata
        {
            SchemaName = "ACCOUNT_PRIMARY_CONTACT",
            ReferencedEntity = "account",
            ReferencedAttribute = "primarycontactid",
            ReferencingEntity = "contact",
            ReferencingAttribute = "contactid"
        });
    }

    private static void AddDuplicateForm(Workspace workspace)
    {
        workspace.Add(SolutionComponentTypes.SystemForm, new FormMetadata { FormId = "{11111111-1111-1111-1111-111111111111}" });
        workspace.Add(SolutionComponentTypes.SystemForm, new FormMetadata { FormId = "{11111111-1111-1111-1111-111111111111}" });
    }

    private static void AddDuplicateView(Workspace workspace)
    {
        workspace.Add(SolutionComponentTypes.SavedQuery, new SavedQueryMetadata { SavedQueryId = "{22222222-2222-2222-2222-222222222222}" });
        workspace.Add(SolutionComponentTypes.SavedQuery, new SavedQueryMetadata { SavedQueryId = "{22222222-2222-2222-2222-222222222222}" });
    }

    private static void AddDuplicatePluginAssembly(Workspace workspace)
    {
        workspace.Add(SolutionComponentTypes.PluginAssembly, new PluginAssemblyMetadata { PluginAssemblyId = "{33333333-3333-3333-3333-333333333333}" });
        workspace.Add(SolutionComponentTypes.PluginAssembly, new PluginAssemblyMetadata { PluginAssemblyId = "{33333333-3333-3333-3333-333333333333}" });
    }

    private static void AddDuplicateStep(Workspace workspace)
    {
        workspace.Add(SolutionComponentTypes.SdkMessageProcessingStep, new SdkMessageProcessingStepMetadata { SdkMessageProcessingStepId = "{44444444-4444-4444-4444-444444444444}" });
        workspace.Add(SolutionComponentTypes.SdkMessageProcessingStep, new SdkMessageProcessingStepMetadata { SdkMessageProcessingStepId = "{44444444-4444-4444-4444-444444444444}" });
    }

    private static void AddDuplicateSecurityRole(Workspace workspace)
    {
        workspace.Add(SolutionComponentTypes.Role, new SecurityRoleMetadata { RoleId = "{55555555-5555-5555-5555-555555555555}", Name = "Salesperson" });
        workspace.Add(SolutionComponentTypes.Role, new SecurityRoleMetadata { RoleId = "{55555555-5555-5555-5555-555555555555}", Name = "Salesperson" });
    }

    private static void AddDuplicateAppModule(Workspace workspace)
    {
        workspace.Add(SolutionComponentTypes.AppModule, new AppModuleMetadata { UniqueName = "sales_app" });
        workspace.Add(SolutionComponentTypes.AppModule, new AppModuleMetadata { UniqueName = "SALES_APP" });
    }

    private static void AddDuplicateSiteMap(Workspace workspace)
    {
        workspace.Add(SolutionComponentTypes.SiteMap, new SiteMapMetadata { UniqueName = "main_navigation" });
        workspace.Add(SolutionComponentTypes.SiteMap, new SiteMapMetadata { UniqueName = "MAIN_NAVIGATION" });
    }

    private static void AddDuplicateWebResource(Workspace workspace)
    {
        workspace.Add(SolutionComponentTypes.WebResource, new WebResourceMetadata { WebResourceId = "{66666666-6666-6666-6666-666666666666}", Name = "new_/script.js" });
        workspace.Add(SolutionComponentTypes.WebResource, new WebResourceMetadata { WebResourceId = "{66666666-6666-6666-6666-666666666666}", Name = "new_/script.js" });
    }

    private static void AddDuplicateWorkflow(Workspace workspace)
    {
        workspace.Add(SolutionComponentTypes.Workflow, new WorkflowMetadata { WorkflowId = "{77777777-7777-7777-7777-777777777777}" });
        workspace.Add(SolutionComponentTypes.Workflow, new WorkflowMetadata { WorkflowId = "{77777777-7777-7777-7777-777777777777}" });
    }

    private static void AddDuplicateRibbon(Workspace workspace)
    {
        workspace.Add(SolutionComponentTypes.RibbonCustomization, new RibbonMetadata { EntityLogicalName = "account" });
        workspace.Add(SolutionComponentTypes.RibbonCustomization, new RibbonMetadata { EntityLogicalName = "ACCOUNT" });
    }

    private static void AddDuplicateGenericComponent(Workspace workspace)
    {
        workspace.Add(SolutionComponentTypes.GenericComponent, new GenericComponentMetadata
        {
            ComponentTypeName = "Connector",
            FilePath = "Other/Connector.xml"
        });
        workspace.Add(SolutionComponentTypes.GenericComponent, new GenericComponentMetadata
        {
            ComponentTypeName = "Connector",
            FilePath = "other/connector.xml"
        });
    }
}
