using TALXIS.Platform.Metadata;
using TALXIS.Platform.Metadata.Components;
using TALXIS.Platform.Metadata.Components.Attributes;
using TALXIS.Platform.Metadata.Merging;
using TALXIS.Platform.Metadata.Serialization.Xml;
using TALXIS.Platform.Metadata.Solutions;

namespace TALXIS.Platform.Metadata.Tests;

public class SolutionLayeringTests
{
    [Fact]
    public void LayerStack_TopWins()
    {
        var stack = new LayerStack { Identity = new ComponentIdentity("Entity", "account") };
        stack.AddLayer(new ComponentLayer { LayerSolutionUniqueName = "Base", LayerOrder = 0, IsManaged = true });
        stack.AddLayer(new ComponentLayer { LayerSolutionUniqueName = "ISV", LayerOrder = 1, IsManaged = true });
        stack.AddLayer(new ComponentLayer { LayerSolutionUniqueName = "Active", LayerOrder = 2, IsManaged = false, LayerKind = SolutionLayerKind.Active });

        Assert.Equal(3, stack.Layers.Count);
        Assert.Equal("Active", stack.TopLayer!.LayerSolutionUniqueName);
        Assert.Equal("Base", stack.BaseLayer!.LayerSolutionUniqueName);
    }

    [Fact]
    public void LayerStack_RemoveLayer()
    {
        var stack = new LayerStack { Identity = new ComponentIdentity("Entity", "contact") };
        stack.AddLayer(new ComponentLayer { LayerSolutionUniqueName = "Base", LayerOrder = 0, IsManaged = true });
        stack.AddLayer(new ComponentLayer { LayerSolutionUniqueName = "ISV", LayerOrder = 1, IsManaged = true });

        var removed = stack.RemoveLayersForSolution("ISV");

        Assert.True(removed);
        Assert.Single(stack.Layers);
        Assert.Equal("Base", stack.Layers[0].LayerSolutionUniqueName);
        Assert.False(stack.RemoveLayersForSolution("NonExistent"));
    }

    [Fact]
    public void LayerStack_ResolveTopWins_ReturnsTopComponent()
    {
        var baseForm = new FormMetadata { FormId = "form-1", DisplayName = new Label("Base Form") };
        var customForm = new FormMetadata { FormId = "form-1", DisplayName = new Label("Custom Form") };

        var stack = new LayerStack { Identity = new ComponentIdentity("SystemForm", "form-1") };
        stack.AddLayer(new ComponentLayer { LayerSolutionUniqueName = "Base", LayerOrder = 0, IsManaged = true, Metadata = baseForm });
        stack.AddLayer(new ComponentLayer { LayerSolutionUniqueName = "Active", LayerOrder = 1, IsManaged = false, LayerKind = SolutionLayerKind.Active, Metadata = customForm });

        var resolved = stack.ResolveTopWins<FormMetadata>();
        Assert.NotNull(resolved);
        Assert.Equal("Custom Form", resolved!.DisplayName.Default);
    }

    [Fact]
    public void LayerStack_ResolveTopWins_ReturnsNull_WhenTopDeleted()
    {
        var entity = new EntityMetadata { LogicalName = "account" };

        var stack = new LayerStack { Identity = new ComponentIdentity("WebResource", "wr-1") };
        stack.AddLayer(new ComponentLayer
        {
            LayerSolutionUniqueName = "Active", LayerOrder = 0, Metadata = entity,
            LayerKind = SolutionLayerKind.Active,
            State = ComponentState.Delete
        });

        Assert.Null(stack.ResolveTopWins<EntityMetadata>());
    }

    [Fact]
    public void SolutionLayerManager_ImportAndFind()
    {
        var mgr = new SolutionLayerManager();
        var accountEntity = new EntityMetadata { LogicalName = "account" };
        var mainForm = new FormMetadata { FormId = "form-1", DisplayName = new Label("Main") };

        var components = new[]
        {
            new LayerComponentDescriptor(new ComponentIdentity("Entity", "account"), accountEntity),
            new LayerComponentDescriptor(new ComponentIdentity("SystemForm", "form-1"), mainForm)
        };

        mgr.ImportManagedLayer(new Solution { UniqueName = "MySolution", IsManaged = true }, 1, components);

        var entityStack = mgr.FindStack(new ComponentIdentity("Entity", "account"));
        Assert.NotNull(entityStack);
        Assert.Single(entityStack!.Layers);
        Assert.Equal("MySolution", entityStack.Layers[0].LayerSolutionUniqueName);
        Assert.True(entityStack.Layers[0].IsManaged);
        var resolvedEntity = entityStack.Layers[0].Metadata as EntityMetadata;
        Assert.NotNull(resolvedEntity);
        Assert.Equal("account", resolvedEntity!.LogicalName);

        var formStack = mgr.FindStack(new ComponentIdentity("SystemForm", "form-1"));
        Assert.NotNull(formStack);
        var resolvedForm = formStack!.Layers[0].Metadata as FormMetadata;
        Assert.NotNull(resolvedForm);
        Assert.Equal("Main", resolvedForm!.DisplayName.Default);

        Assert.Null(mgr.FindStack(new ComponentIdentity("Entity", "nonexistent")));
    }

    [Fact]
    public void SolutionLayerManager_RemoveSolution()
    {
        var mgr = new SolutionLayerManager();

        var sol1Entity = new EntityMetadata { LogicalName = "account" };
        var sol1Attr = new StringAttributeMetadata { LogicalName = "name" };
        var sol2Entity = new EntityMetadata { LogicalName = "account" };

        mgr.ImportManagedLayer(new Solution { UniqueName = "Sol1", IsManaged = true }, 0, new[]
        {
            new LayerComponentDescriptor(new ComponentIdentity("Entity", "account"), sol1Entity),
            new LayerComponentDescriptor(new ComponentIdentity("Attribute", "name"), sol1Attr)
        });
        mgr.ImportManagedLayer(new Solution { UniqueName = "Sol2", IsManaged = true }, 1, new[]
        {
            new LayerComponentDescriptor(new ComponentIdentity("Entity", "account"), sol2Entity)
        });

        mgr.RemoveSolutionLayers("Sol1");

        // account stack still exists (has Sol2 layer)
        var accountStack = mgr.FindStack(new ComponentIdentity("Entity", "account"));
        Assert.NotNull(accountStack);
        Assert.Single(accountStack!.Layers);
        Assert.Equal("Sol2", accountStack.Layers[0].LayerSolutionUniqueName);

        // name stack was emptied and cleaned up
        Assert.Null(mgr.FindStack(new ComponentIdentity("Attribute", "name")));
        Assert.Single(mgr.Stacks);
    }

    [Fact]
    public void SolutionLayerManager_GetOrCreate_ReturnsSameInstance()
    {
        var mgr = new SolutionLayerManager();

        var stack1 = mgr.GetOrCreateStack(new ComponentIdentity("Entity", "account"));
        var stack2 = mgr.GetOrCreateStack(new ComponentIdentity("Entity", "account"));

        Assert.Same(stack1, stack2);
    }

    [Fact]
    public void SolutionLayerManager_Resolve_TopWins_ForNonMergeableType()
    {
        var mgr = new SolutionLayerManager();
        var baseEntity = new EntityMetadata { LogicalName = "account" };
        var activeEntity = new EntityMetadata { LogicalName = "account", IsAuditEnabled = true };

        mgr.ImportManagedLayer(new Solution { UniqueName = "Base", IsManaged = true }, 0, new[]
        {
            new LayerComponentDescriptor(new ComponentIdentity("Entity", "account"), baseEntity)
        });
        mgr.ImportActiveLayerSnapshot(new Solution { UniqueName = "Active", IsManaged = false }, 1, new[]
        {
            new LayerComponentDescriptor(new ComponentIdentity("Entity", "account"), activeEntity)
        });

        var stack = mgr.FindStack(new ComponentIdentity("Entity", "account"))!;
        var resolved = mgr.Resolve(stack) as EntityMetadata;

        Assert.NotNull(resolved);
        Assert.True(resolved!.IsAuditEnabled);
    }

    [Fact]
    public void SolutionLayerManager_TopLayer_SortsAboveManagedLayer()
    {
        var mgr = new SolutionLayerManager();
        var managedSolution = new Solution { UniqueName = "ManagedBase", IsManaged = true };
        var unmanagedSolution = new Solution { UniqueName = "UnmanagedEdits", IsManaged = false };
        var managedEntity = new EntityMetadata { LogicalName = "account", DisplayName = new Label("Managed") };
        var activeEntity = new EntityMetadata { LogicalName = "account", DisplayName = new Label("Active") };

        mgr.ImportManagedLayer(managedSolution, 100, new[]
        {
            new LayerComponentDescriptor(new ComponentIdentity("Entity", "account"), managedEntity)
        });
        mgr.ImportActiveLayerSnapshot(unmanagedSolution, 0, new[]
        {
            new LayerComponentDescriptor(new ComponentIdentity("Entity", "account"), activeEntity)
        });

        var stack = mgr.FindStack(new ComponentIdentity("Entity", "account"))!;

        Assert.Equal("ManagedBase", stack.BaseLayer!.LayerSolutionUniqueName);
        Assert.Equal(SolutionLayerManager.ActiveSolutionName, stack.TopLayer!.LayerSolutionUniqueName);
        Assert.Equal("UnmanagedEdits", stack.TopLayer.SourceSolutionUniqueName);
        Assert.Equal("Active", ((EntityMetadata)mgr.Resolve(stack)!).DisplayName.Default);
    }

    [Fact]
    public void Workspace_AddSolution_RejectsDuplicateUniqueName()
    {
        var workspace = new Workspace("/tmp/workspace");
        workspace.AddSolution(new Solution { UniqueName = "Core" });

        var ex = Assert.Throws<InvalidOperationException>(() => workspace.AddSolution(new Solution { UniqueName = "core" }));

        Assert.Contains("solution", ex.Message);
    }

    [Fact]
    public void Workspace_RegisterSolutionSource_TracksMembershipAndUnmanagedActiveSnapshotSeparately()
    {
        var workspace = new Workspace("/tmp/workspace");
        var solution = new Solution { UniqueName = "UnmanagedUi", IsManaged = false };
        solution.AddRootComponent(new RootComponent
        {
            Type = ComponentType.Entity,
            SchemaName = "account",
            BehaviorOption = RootComponentBehavior.DoNotIncludeSubcomponents
        });
        workspace.AddSolution(solution);

        workspace.RegisterSolutionSource(solution, 7, "/tmp/workspace", new[]
        {
            new LayerComponentDescriptor(new ComponentIdentity("Entity", "account"), new EntityMetadata { LogicalName = "account" })
        });

        var membership = Assert.Single(workspace.SolutionComponentMemberships);
        Assert.Equal("UnmanagedUi", membership.SolutionUniqueName);
        Assert.Equal("Entity", membership.Identity.TypeName);
        Assert.Equal("account", membership.Identity.Key);

        var snapshot = Assert.Single(workspace.ComponentSourceSnapshots);
        Assert.Equal("UnmanagedUi", snapshot.SourceSolutionUniqueName);
        Assert.False(snapshot.IsManaged);

        var layer = workspace.Layers.FindStack(new ComponentIdentity("Entity", "account"))!.TopLayer!;
        Assert.Equal(SolutionLayerManager.ActiveSolutionName, layer.LayerSolutionUniqueName);
        Assert.Equal("UnmanagedUi", layer.SourceSolutionUniqueName);
        Assert.Equal(SolutionLayerKind.Active, layer.LayerKind);

        Assert.True(workspace.RemoveSolution("UnmanagedUi"));
        Assert.Empty(workspace.SolutionComponentMemberships);
        Assert.Empty(workspace.ComponentSourceSnapshots);
        Assert.Null(workspace.Layers.FindStack(new ComponentIdentity("Entity", "account")));
    }

    [Fact]
    public void Workspace_RegisterSolutionSource_RetainsMultipleUnmanagedActiveSnapshots()
    {
        var workspace = new Workspace("/tmp/workspace");
        var firstSolution = new Solution { UniqueName = "UnmanagedOne", IsManaged = false };
        var secondSolution = new Solution { UniqueName = "UnmanagedTwo", IsManaged = false };
        workspace.AddSolution(firstSolution);
        workspace.AddSolution(secondSolution);

        workspace.RegisterSolutionSource(firstSolution, 0, "/tmp/one", new[]
        {
            new LayerComponentDescriptor(new ComponentIdentity("Entity", "account"), new EntityMetadata { LogicalName = "account", DisplayName = new Label("One") })
        });
        workspace.RegisterSolutionSource(firstSolution, 1, "/tmp/one", new[]
        {
            new LayerComponentDescriptor(new ComponentIdentity("Entity", "account"), new EntityMetadata { LogicalName = "account", DisplayName = new Label("One Again") })
        });
        workspace.RegisterSolutionSource(secondSolution, 1, "/tmp/two", new[]
        {
            new LayerComponentDescriptor(new ComponentIdentity("Entity", "account"), new EntityMetadata { LogicalName = "account", DisplayName = new Label("Two") })
        });

        var stack = workspace.Layers.FindStack(new ComponentIdentity("Entity", "account"))!;

        Assert.Equal(3, stack.Layers.Count);
        Assert.All(stack.Layers, layer => Assert.Equal(SolutionLayerKind.Active, layer.LayerKind));
        Assert.Equal("UnmanagedTwo", stack.TopLayer!.SourceSolutionUniqueName);
        Assert.Equal("Two", ((EntityMetadata)workspace.Layers.Resolve(stack)!).DisplayName.Default);

        Assert.True(workspace.RemoveSolution("UnmanagedTwo"));
        stack = workspace.Layers.FindStack(new ComponentIdentity("Entity", "account"))!;

        Assert.Equal(2, stack.Layers.Count);
        Assert.Equal("UnmanagedOne", stack.TopLayer!.SourceSolutionUniqueName);
        Assert.Equal("One Again", ((EntityMetadata)workspace.Layers.Resolve(stack)!).DisplayName.Default);

        Assert.True(workspace.RemoveSolution("UnmanagedOne"));
        Assert.Null(workspace.Layers.FindStack(new ComponentIdentity("Entity", "account")));
    }

    [Fact]
    public void SolutionLayerManager_Resolve_UsesMerger_ForMergeableType()
    {
        var mgr = new SolutionLayerManager();
        mgr.RegisterMerger(new StubFormMerger());

        var baseForm = new FormMetadata { FormId = "form-1", DisplayName = new Label("Base") };
        var activeForm = new FormMetadata { FormId = "form-1", DisplayName = new Label("Active") };

        mgr.ImportManagedLayer(new Solution { UniqueName = "Base", IsManaged = true }, 0, new[]
        {
            new LayerComponentDescriptor(new ComponentIdentity("SystemForm", "form-1"), baseForm)
        });
        mgr.ImportActiveLayerSnapshot(new Solution { UniqueName = "Active", IsManaged = false }, 1, new[]
        {
            new LayerComponentDescriptor(new ComponentIdentity("SystemForm", "form-1"), activeForm)
        });

        var stack = mgr.FindStack(new ComponentIdentity("SystemForm", "form-1"))!;

        var resolved = mgr.Resolve(stack) as FormMetadata;
        Assert.NotNull(resolved);
        Assert.Equal("Merged(2)", resolved!.DisplayName.Default);
    }

    [Fact]
    public void Workspace_EnumerateLayerComponents_UsesStableLayerIdentities()
    {
        var workspace = new Workspace("/tmp/workspace");
        workspace.Add(SolutionComponentTypes.EntityRelationship, new OneToManyRelationshipMetadata
        {
            SchemaName = "account_contact",
            ReferencedEntity = "account",
            ReferencedAttribute = "accountid",
            ReferencingEntity = "contact",
            ReferencingAttribute = "parentcustomerid"
        });
        workspace.Add(SolutionComponentTypes.SystemForm, new FormMetadata { FormId = "form-1", EntityLogicalName = "account" });
        workspace.Add(SolutionComponentTypes.SiteMap, new SiteMapMetadata { UniqueName = "app_sitemap" });
        workspace.Add(SolutionComponentTypes.AppModule, new AppModuleMetadata { UniqueName = "app" });
        workspace.Add(SolutionComponentTypes.RibbonCustomization, new RibbonMetadata { EntityLogicalName = "account" });

        var components = workspace.EnumerateLayerComponents().ToArray();

        Assert.Contains(components, c => c.Identity.Equals(new ComponentIdentity("EntityRelationship", "account_contact")));
        Assert.Contains(components, c => c.Identity.Equals(new ComponentIdentity("SystemForm", "form-1")));
        Assert.Contains(components, c => c.Identity.Equals(new ComponentIdentity("SiteMap", "app_sitemap")));
        Assert.Contains(components, c => c.Identity.Equals(new ComponentIdentity("AppModule", "app")));
        Assert.Contains(components, c => c.Identity.Equals(new ComponentIdentity("RibbonCustomization", "account")));
    }

    /// <summary>Stub merger that returns a FormMetadata indicating how many layers were merged.</summary>
    private sealed class StubFormMerger : IComponentMerger
    {
        public SolutionComponentType ComponentType => SolutionComponentTypes.SystemForm;

        public MetadataBase? Merge(IReadOnlyList<ComponentLayer> layers)
        {
            return new FormMetadata
            {
                FormId = "merged",
                DisplayName = new Label($"Merged({layers.Count})")
            };
        }
    }
}
