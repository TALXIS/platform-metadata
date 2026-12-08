using System.Xml.Linq;
using TALXIS.Platform.Metadata.Components;
using TALXIS.Platform.Metadata.Components.Attributes;
using TALXIS.Platform.Metadata.Merging;
using TALXIS.Platform.Metadata.Serialization.Xml;
using TALXIS.Platform.Metadata.Solutions;

namespace TALXIS.Platform.Metadata.Tests;

public class XmlWorkspaceWriterTests
{
    private static readonly string SamplePath = Path.Combine(AppContext.BaseDirectory, "TestData", "SampleWorkspace");

    
    [Fact]
    public void RoundtripSampleRepo()
    {
        var reader = new XmlWorkspaceReader();
        var workspace = reader.Load(SamplePath);

        var outputPath = Path.Combine(Path.GetTempPath(), $"roundtrip-{Guid.NewGuid():N}");
        try
        {
            var writer = new XmlWorkspaceWriter();
            writer.Write(workspace, outputPath);

            // Verify key files exist
            Assert.True(File.Exists(Path.Combine(outputPath, "Other", "Solution.xml")));
            Assert.True(Directory.Exists(Path.Combine(outputPath, "Entities")));
            Assert.True(File.Exists(Path.Combine(outputPath, "Entities", "test_entity", "Entity.xml")));
            Assert.True(File.Exists(Path.Combine(outputPath, "OptionSets", "tp_teststatus.xml")));
            Assert.True(File.Exists(Path.Combine(outputPath, "Other", "Relationships.xml")));
        }
        finally
        {
            if (Directory.Exists(outputPath))
                Directory.Delete(outputPath, true);
        }
    }

    [Fact]
    public void RoundtripSampleRepo_SolutionXmlPreservesStructure()
    {
        var reader = new XmlWorkspaceReader();
        var workspace = reader.Load(SamplePath);

        var outputPath = Path.Combine(Path.GetTempPath(), $"roundtrip-{Guid.NewGuid():N}");
        try
        {
            var writer = new XmlWorkspaceWriter();
            writer.Write(workspace, outputPath);

            var originalDoc = XDocument.Load(Path.Combine(SamplePath, "Other", "Solution.xml"));
            var writtenDoc = XDocument.Load(Path.Combine(outputPath, "Other", "Solution.xml"));

            var origManifest = originalDoc.Root!.Element("SolutionManifest")!;
            var writtenManifest = writtenDoc.Root!.Element("SolutionManifest")!;

            // Core values preserved
            Assert.Equal(origManifest.Element("UniqueName")!.Value, writtenManifest.Element("UniqueName")!.Value);
            Assert.Equal(origManifest.Element("Version")!.Value, writtenManifest.Element("Version")!.Value);

            // Publisher preserved
            var origPub = origManifest.Element("Publisher")!;
            var writtenPub = writtenManifest.Element("Publisher")!;
            Assert.Equal(origPub.Element("UniqueName")!.Value, writtenPub.Element("UniqueName")!.Value);
            Assert.Equal(origPub.Element("CustomizationPrefix")!.Value, writtenPub.Element("CustomizationPrefix")!.Value);
            Assert.Equal(origPub.Element("CustomizationOptionValuePrefix")!.Value, writtenPub.Element("CustomizationOptionValuePrefix")!.Value);

            // Unknown elements preserved (EMailAddress, SupportingWebsiteUrl, Addresses, etc.)
            Assert.NotNull(writtenPub.Element("EMailAddress"));
            Assert.NotNull(writtenPub.Element("Addresses"));
            Assert.NotNull(writtenPub.Element("SupportingWebsiteUrl"));

            // Root components preserved
            var origComponents = origManifest.Element("RootComponents")!.Elements("RootComponent").ToList();
            var writtenComponents = writtenManifest.Element("RootComponents")!.Elements("RootComponent").ToList();
            Assert.Equal(origComponents.Count, writtenComponents.Count);
        }
        finally
        {
            if (Directory.Exists(outputPath))
                Directory.Delete(outputPath, true);
        }
    }

    [Fact]
    public void RoundtripSampleRepo_EntityXmlPreservesUnknownElements()
    {
        var reader = new XmlWorkspaceReader();
        var workspace = reader.Load(SamplePath);

        var outputPath = Path.Combine(Path.GetTempPath(), $"roundtrip-{Guid.NewGuid():N}");
        try
        {
            var writer = new XmlWorkspaceWriter();
            writer.Write(workspace, outputPath);

            var originalDoc = XDocument.Load(Path.Combine(SamplePath, "Entities", "test_entity", "Entity.xml"));
            var writtenDoc = XDocument.Load(Path.Combine(outputPath, "Entities", "test_entity", "Entity.xml"));

            var origEntity = originalDoc.Root!.Element("EntityInfo")!.Element("entity")!;
            var writtenEntity = writtenDoc.Root!.Element("EntityInfo")!.Element("entity")!;

            // Known values preserved
            Assert.Equal(origEntity.Attribute("Name")!.Value, writtenEntity.Attribute("Name")!.Value);
            Assert.Equal(origEntity.Element("EntitySetName")!.Value, writtenEntity.Element("EntitySetName")!.Value);
            Assert.Equal(origEntity.Element("OwnershipTypeMask")!.Value, writtenEntity.Element("OwnershipTypeMask")!.Value);

            // Unknown elements preserved (e.g. IsDuplicateCheckSupported, IsCollaboration)
            Assert.NotNull(writtenEntity.Element("IsDuplicateCheckSupported"));
            Assert.NotNull(writtenEntity.Element("IsCollaboration"));
            Assert.NotNull(writtenEntity.Element("IntroducedVersion"));

            // Attribute count preserved
            var origAttrs = origEntity.Element("attributes")!.Elements("attribute").Count();
            var writtenAttrs = writtenEntity.Element("attributes")!.Elements("attribute").Count();
            Assert.Equal(origAttrs, writtenAttrs);

            // Unknown attribute child elements preserved
            var origFirstAttr = origEntity.Element("attributes")!.Elements("attribute").First();
            var writtenFirstAttr = writtenEntity.Element("attributes")!.Elements("attribute").First();
            Assert.NotNull(writtenFirstAttr.Element("ImeMode"));
            Assert.NotNull(writtenFirstAttr.Element("ValidForUpdateApi"));
            Assert.NotNull(writtenFirstAttr.Element("SourceType"));
        }
        finally
        {
            if (Directory.Exists(outputPath))
                Directory.Delete(outputPath, true);
        }
    }

    [Fact]
    public void RoundtripSampleRepo_OptionSetXmlPreservesStructure()
    {
        var reader = new XmlWorkspaceReader();
        var workspace = reader.Load(SamplePath);

        var outputPath = Path.Combine(Path.GetTempPath(), $"roundtrip-{Guid.NewGuid():N}");
        try
        {
            var writer = new XmlWorkspaceWriter();
            writer.Write(workspace, outputPath);

            var originalDoc = XDocument.Load(Path.Combine(SamplePath, "OptionSets", "tp_teststatus.xml"));
            var writtenDoc = XDocument.Load(Path.Combine(outputPath, "OptionSets", "tp_teststatus.xml"));

            // Root attributes preserved
            Assert.Equal(originalDoc.Root!.Attribute("Name")!.Value, writtenDoc.Root!.Attribute("Name")!.Value);
            Assert.Equal(originalDoc.Root!.Attribute("localizedName")!.Value, writtenDoc.Root!.Attribute("localizedName")!.Value);

            // Unknown elements preserved
            Assert.NotNull(writtenDoc.Root!.Element("OptionSetType"));
            Assert.Equal("picklist", writtenDoc.Root!.Element("OptionSetType")!.Value);
            Assert.NotNull(writtenDoc.Root!.Element("IntroducedVersion"));
            Assert.NotNull(writtenDoc.Root!.Element("ExternalTypeName"));

            // Options preserved
            var origOptions = originalDoc.Root!.Element("options")!.Elements("option").ToList();
            var writtenOptions = writtenDoc.Root!.Element("options")!.Elements("option").ToList();
            Assert.Equal(origOptions.Count, writtenOptions.Count);
            Assert.Equal(origOptions[0].Attribute("value")!.Value, writtenOptions[0].Attribute("value")!.Value);

            // Option ExternalValue and IsHidden preserved
            Assert.NotNull(writtenOptions[0].Attribute("ExternalValue"));
            Assert.NotNull(writtenOptions[0].Attribute("IsHidden"));
        }
        finally
        {
            if (Directory.Exists(outputPath))
                Directory.Delete(outputPath, true);
        }
    }

    [Fact]
    public void RoundtripSampleRepo_PreservesOptionLabelIndentation()
    {
        var reader = new XmlWorkspaceReader();
        var workspace = reader.Load(SamplePath);

        var outputPath = Path.Combine(Path.GetTempPath(), $"roundtrip-indent-{Guid.NewGuid():N}");
        try
        {
            var writer = new XmlWorkspaceWriter();
            writer.Write(workspace, outputPath);

            var writtenXml = File.ReadAllText(Path.Combine(outputPath, "OptionSets", "tp_teststatus.xml"));
            Assert.Contains(
                """
                  <options>
                    <option value="100000000" ExternalValue="" IsHidden="0">
                """.ReplaceLineEndings(),
                writtenXml.ReplaceLineEndings());
            Assert.Contains(
                """
                      <labels>
                        <label description="Active" languagecode="1033" />
                      </labels>
                """.ReplaceLineEndings(),
                writtenXml.ReplaceLineEndings());
        }
        finally
        {
            if (Directory.Exists(outputPath))
                Directory.Delete(outputPath, true);
        }
    }

    [Fact]
    public void RoundtripSampleRepo_LoadWrittenOutput()
    {
        var reader = new XmlWorkspaceReader();
        var workspace = reader.Load(SamplePath);

        var outputPath = Path.Combine(Path.GetTempPath(), $"roundtrip-{Guid.NewGuid():N}");
        try
        {
            var writer = new XmlWorkspaceWriter();
            writer.Write(workspace, outputPath);

            // Re-read the written output and verify it loads correctly
            var workspace2 = reader.Load(outputPath);
            var solution = Assert.Single(workspace.Solutions);
            var solution2 = Assert.Single(workspace2.Solutions);

            Assert.Equal(solution.UniqueName, solution2.UniqueName);
            Assert.Equal(solution.Version, solution2.Version);
            Assert.Equal(workspace.GetComponents(SolutionComponentTypes.Entity).Count, workspace2.GetComponents(SolutionComponentTypes.Entity).Count);
            Assert.Equal(workspace.GetComponents(SolutionComponentTypes.OptionSet).Count, workspace2.GetComponents(SolutionComponentTypes.OptionSet).Count);
            Assert.Equal(workspace.GetComponents(SolutionComponentTypes.EntityRelationship).Count, workspace2.GetComponents(SolutionComponentTypes.EntityRelationship).Count);

            // Entity details
            var entity1 = workspace.Find(SolutionComponentTypes.Entity, "test_entity")!;
            var entity2 = workspace2.Find(SolutionComponentTypes.Entity, "test_entity")!;
            Assert.Equal(entity1.DisplayName.Default, entity2.DisplayName.Default);
            Assert.Equal(entity1.PluralName.Default, entity2.PluralName.Default);
            Assert.Equal(entity1.EntitySetName, entity2.EntitySetName);
            Assert.Equal(entity1.Attributes.Count, entity2.Attributes.Count);
        }
        finally
        {
            if (Directory.Exists(outputPath))
                Directory.Delete(outputPath, true);
        }
    }

    [Fact]
    public void Write_InMemoryEntity_ProducesValidXml()
    {
        var workspace = new Workspace("in-memory");
        workspace.AddSolution(new Solution
        {
            UniqueName = "InMemorySolution",
            Version = "2.0",
            Publisher = new Publisher { UniqueName = "test", Prefix = "test" }
        });

        var entity = new EntityMetadata
        {
            LogicalName = "test_contact",
            SchemaName = "test_contact",
            DisplayName = new Label("Test Contact"),
            PluralName = new Label("Test Contacts"),
            EntitySetName = "test_contacts",
            Ownership = OwnershipType.UserOwned,
            IsCustomEntity = true
        };
        entity.AddAttribute(new StringAttributeMetadata
        {
            LogicalName = "test_fullname",
            SchemaName = "test_fullname",
            DisplayName = new Label("Full Name"),
            IsCustomAttribute = true
        });
        workspace.Add(SolutionComponentTypes.Entity, entity);

        var outputPath = Path.Combine(Path.GetTempPath(), $"writer-inmemory-{Guid.NewGuid():N}");
        try
        {
            var writer = new XmlWorkspaceWriter();
            writer.Write(workspace, outputPath);

            Assert.True(File.Exists(Path.Combine(outputPath, "Other", "Solution.xml")));
            Assert.True(File.Exists(Path.Combine(outputPath, "Entities", "test_contact", "Entity.xml")));

            // Verify it's valid XML that can be re-loaded
            var reader = new XmlWorkspaceReader();
            var reloaded = reader.Load(outputPath);
            var reloadedEntity = reloaded.Find(SolutionComponentTypes.Entity, "test_contact");
            Assert.NotNull(reloadedEntity);
            Assert.Equal("Test Contact", reloadedEntity.DisplayName.Default);
            Assert.Single(reloadedEntity.Attributes);
            Assert.Equal("test_fullname", reloadedEntity.Attributes[0].LogicalName);
        }
        finally
        {
            if (Directory.Exists(outputPath)) Directory.Delete(outputPath, true);
        }
    }

    [Fact]
    public void Write_SolutionWithNoEntities_OnlySolutionXmlCreated()
    {
        var workspace = new Workspace("empty");
        workspace.AddSolution(new Solution
        {
            UniqueName = "EmptySolution",
            Version = "1.0",
            Publisher = new Publisher { UniqueName = "test", Prefix = "test" }
        });

        var outputPath = Path.Combine(Path.GetTempPath(), $"writer-noentities-{Guid.NewGuid():N}");
        try
        {
            var writer = new XmlWorkspaceWriter();
            writer.Write(workspace, outputPath);

            Assert.True(File.Exists(Path.Combine(outputPath, "Other", "Solution.xml")));
            Assert.False(Directory.Exists(Path.Combine(outputPath, "Entities")));
        }
        finally
        {
            if (Directory.Exists(outputPath)) Directory.Delete(outputPath, true);
        }
    }

    [Fact]
    public void Write_MultipleEntities_OneFolderPerEntity()
    {
        var workspace = new Workspace("multi");
        workspace.AddSolution(new Solution
        {
            UniqueName = "MultiEntitySolution",
            Version = "1.0",
            Publisher = new Publisher { UniqueName = "test", Prefix = "test" }
        });

        workspace.Add(SolutionComponentTypes.Entity, new EntityMetadata
        {
            LogicalName = "test_alpha",
            DisplayName = new Label("Alpha"),
            PluralName = new Label("Alphas"),
            EntitySetName = "test_alphas"
        });
        workspace.Add(SolutionComponentTypes.Entity, new EntityMetadata
        {
            LogicalName = "test_beta",
            DisplayName = new Label("Beta"),
            PluralName = new Label("Betas"),
            EntitySetName = "test_betas"
        });
        workspace.Add(SolutionComponentTypes.Entity, new EntityMetadata
        {
            LogicalName = "test_gamma",
            DisplayName = new Label("Gamma"),
            PluralName = new Label("Gammas"),
            EntitySetName = "test_gammas"
        });

        var outputPath = Path.Combine(Path.GetTempPath(), $"writer-multi-{Guid.NewGuid():N}");
        try
        {
            var writer = new XmlWorkspaceWriter();
            writer.Write(workspace, outputPath);

            var entityDirs = Directory.GetDirectories(Path.Combine(outputPath, "Entities"));
            Assert.Equal(3, entityDirs.Length);
            Assert.True(File.Exists(Path.Combine(outputPath, "Entities", "test_alpha", "Entity.xml")));
            Assert.True(File.Exists(Path.Combine(outputPath, "Entities", "test_beta", "Entity.xml")));
            Assert.True(File.Exists(Path.Combine(outputPath, "Entities", "test_gamma", "Entity.xml")));
        }
        finally
        {
            if (Directory.Exists(outputPath)) Directory.Delete(outputPath, true);
        }
    }

    [Fact]
    public void Roundtrip_LoadWriteReload_EntityAndAttributeCountsMatch()
    {
        var reader = new XmlWorkspaceReader();
        var original = reader.Load(SamplePath);

        var outputPath = Path.Combine(Path.GetTempPath(), $"roundtrip-full-{Guid.NewGuid():N}");
        try
        {
            var writer = new XmlWorkspaceWriter();
            writer.Write(original, outputPath);

            var reloaded = reader.Load(outputPath);

            Assert.Equal(Assert.Single(original.Solutions).UniqueName, Assert.Single(reloaded.Solutions).UniqueName);
            Assert.Equal(original.GetComponents(SolutionComponentTypes.Entity).Count, reloaded.GetComponents(SolutionComponentTypes.Entity).Count);
            Assert.Equal(original.GetComponents(SolutionComponentTypes.OptionSet).Count, reloaded.GetComponents(SolutionComponentTypes.OptionSet).Count);
            Assert.Equal(original.GetComponents(SolutionComponentTypes.EntityRelationship).Count, reloaded.GetComponents(SolutionComponentTypes.EntityRelationship).Count);

            foreach (var origEntity in original.GetComponents(SolutionComponentTypes.Entity))
            {
                var reloadedEntity = reloaded.Find(SolutionComponentTypes.Entity, origEntity.LogicalName);
                Assert.NotNull(reloadedEntity);
                Assert.Equal(origEntity.Attributes.Count, reloadedEntity.Attributes.Count);
                Assert.Equal(origEntity.DisplayName.Default, reloadedEntity.DisplayName.Default);
                Assert.Equal(origEntity.EntitySetName, reloadedEntity.EntitySetName);
            }
        }
        finally
        {
            if (Directory.Exists(outputPath)) Directory.Delete(outputPath, true);
        }
    }

    [Fact]
    public void RoundtripPreservesUnknownElements()
    {
        // Create an Entity.xml with extra unknown elements
        var dir = Path.Combine(Path.GetTempPath(), $"roundtrip-unknown-{Guid.NewGuid():N}");
        try
        {
            Directory.CreateDirectory(Path.Combine(dir, "Other"));
            Directory.CreateDirectory(Path.Combine(dir, "Entities", "test_entity"));

            File.WriteAllText(Path.Combine(dir, "Other", "Solution.xml"),
                """
                <?xml version="1.0" encoding="utf-8"?>
                <ImportExportXml version="9.1">
                  <SolutionManifest>
                    <UniqueName>TestSolution</UniqueName>
                    <Version>1.0</Version>
                    <Managed>0</Managed>
                    <Publisher>
                      <UniqueName>test</UniqueName>
                      <CustomizationPrefix>test</CustomizationPrefix>
                    </Publisher>
                    <RootComponents />
                  </SolutionManifest>
                </ImportExportXml>
                """);

            File.WriteAllText(Path.Combine(dir, "Entities", "test_entity", "Entity.xml"),
                """
                <?xml version="1.0" encoding="utf-8"?>
                <Entity>
                  <EntityInfo>
                    <entity Name="test_entity">
                      <EntitySetName>test_entities</EntitySetName>
                      <LocalizedNames><LocalizedName description="Test Entity" languagecode="1033" /></LocalizedNames>
                      <LocalizedCollectionNames><LocalizedCollectionName description="Test Entities" languagecode="1033" /></LocalizedCollectionNames>
                      <OwnershipTypeMask>UserOwned</OwnershipTypeMask>
                      <IsCustomEntity>1</IsCustomEntity>
                      <CustomUnknownElement>preserve-this-value</CustomUnknownElement>
                      <AnotherUnknown flag="true">data</AnotherUnknown>
                      <attributes>
                        <attribute PhysicalName="test_name">
                          <Type>nvarchar</Type>
                          <LogicalName>test_name</LogicalName>
                          <MaxLength>100</MaxLength>
                          <IsCustomField>1</IsCustomField>
                          <displaynames><displayname description="Name" languagecode="1033" /></displaynames>
                          <MyCustomAttrElement>keep-me</MyCustomAttrElement>
                        </attribute>
                      </attributes>
                    </entity>
                  </EntityInfo>
                </Entity>
                """);

            // Load → Write → verify unknown elements are preserved
            var reader = new XmlWorkspaceReader();
            var workspace = reader.Load(dir);

            var outputPath = Path.Combine(Path.GetTempPath(), $"roundtrip-unknown-out-{Guid.NewGuid():N}");
            try
            {
                var writer = new XmlWorkspaceWriter();
                writer.Write(workspace, outputPath);

                var writtenDoc = System.Xml.Linq.XDocument.Load(
                    Path.Combine(outputPath, "Entities", "test_entity", "Entity.xml"));
                var writtenEntity = writtenDoc.Root!.Element("EntityInfo")!.Element("entity")!;

                // Unknown entity-level elements preserved
                Assert.Equal("preserve-this-value",
                    writtenEntity.Element("CustomUnknownElement")?.Value);
                var anotherUnknown = writtenEntity.Element("AnotherUnknown");
                Assert.NotNull(anotherUnknown);
                Assert.Equal("data", anotherUnknown.Value);
                Assert.Equal("true", anotherUnknown.Attribute("flag")?.Value);

                // Unknown attribute-level elements preserved
                var writtenAttr = writtenEntity.Element("attributes")!.Elements("attribute").First();
                Assert.Equal("keep-me", writtenAttr.Element("MyCustomAttrElement")?.Value);
            }
            finally
            {
                if (Directory.Exists(outputPath)) Directory.Delete(outputPath, true);
            }
        }
        finally
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void Roundtrip_PreservesDistinctRequiredLevelValues()
    {
        var inputPath = Path.Combine(Path.GetTempPath(), $"roundtrip-requiredlevel-in-{Guid.NewGuid():N}");
        var outputPath = Path.Combine(Path.GetTempPath(), $"roundtrip-requiredlevel-out-{Guid.NewGuid():N}");

        try
        {
            CopyDirectory(SamplePath, inputPath);

            var entityFile = Path.Combine(inputPath, "Entities", "test_entity", "Entity.xml");
            var entityDoc = XDocument.Load(entityFile);
            var attributesByLogicalName = entityDoc.Root!
                .Element("EntityInfo")!
                .Element("entity")!
                .Element("attributes")!
                .Elements("attribute")
                .ToDictionary(
                    attribute => attribute.Element("LogicalName")!.Value,
                    attribute => attribute);
            attributesByLogicalName["tp_name"].Element("RequiredLevel")!.Value = "systemrequired";
            attributesByLogicalName["tp_count"].Element("RequiredLevel")!.Value = "applicationrequired";
            entityDoc.Save(entityFile);

            var reader = new XmlWorkspaceReader();
            var workspace = reader.Load(inputPath);

            var writer = new XmlWorkspaceWriter();
            writer.Write(workspace, outputPath);

            var writtenDoc = XDocument.Load(Path.Combine(outputPath, "Entities", "test_entity", "Entity.xml"));
            var writtenRequiredLevels = writtenDoc.Root!
                .Element("EntityInfo")!
                .Element("entity")!
                .Element("attributes")!
                .Elements("attribute")
                .Select(attribute => attribute.Element("RequiredLevel")!.Value)
                .ToList();

            Assert.Contains("systemrequired", writtenRequiredLevels);
            Assert.Contains("applicationrequired", writtenRequiredLevels);
        }
        finally
        {
            if (Directory.Exists(inputPath)) Directory.Delete(inputPath, true);
            if (Directory.Exists(outputPath)) Directory.Delete(outputPath, true);
        }
    }

    [Fact]
    public void Roundtrip_PreservesNonBooleanManagedValue()
    {
        var inputPath = Path.Combine(Path.GetTempPath(), $"roundtrip-managed-in-{Guid.NewGuid():N}");
        var outputPath = Path.Combine(Path.GetTempPath(), $"roundtrip-managed-out-{Guid.NewGuid():N}");

        try
        {
            CopyDirectory(SamplePath, inputPath);

            var solutionFile = Path.Combine(inputPath, "Other", "Solution.xml");
            var solutionDoc = XDocument.Load(solutionFile);
            solutionDoc.Root!
                .Element("SolutionManifest")!
                .Element("Managed")!
                .Value = "2";
            solutionDoc.Save(solutionFile);

            var reader = new XmlWorkspaceReader();
            var workspace = reader.Load(inputPath);

            var writer = new XmlWorkspaceWriter();
            writer.Write(workspace, outputPath);

            var writtenManagedValue = XDocument.Load(Path.Combine(outputPath, "Other", "Solution.xml"))
                .Root!
                .Element("SolutionManifest")!
                .Element("Managed")!
                .Value;

            Assert.Equal("2", writtenManagedValue);
        }
        finally
        {
            if (Directory.Exists(inputPath)) Directory.Delete(inputPath, true);
            if (Directory.Exists(outputPath)) Directory.Delete(outputPath, true);
        }
    }

    // A rollup or read-only column that comes back as a plain writable one would be picked up by the CMT schema builder.
    [Fact]
    public void Roundtrip_PreservesApiFlagsAndSourceType()
    {
        var inMemoryPath = Path.Combine(Path.GetTempPath(), $"roundtrip-apiflags-new-{Guid.NewGuid():N}");
        var patchedPath = Path.Combine(Path.GetTempPath(), $"roundtrip-apiflags-patch-{Guid.NewGuid():N}");

        try
        {
            var inMemory = new Workspace("in-memory");
            inMemory.AddSolution(new Solution { UniqueName = "InMemorySolution", Version = "1.0", Publisher = new Publisher { UniqueName = "test", Prefix = "test" } });
            var table = new EntityMetadata { LogicalName = "test_order", SchemaName = "test_order", DisplayName = new Label("Order"), IsCustomEntity = true };
            table.AddAttribute(new MoneyAttributeMetadata
            {
                LogicalName = "test_total", IsCustomAttribute = true, IsValidForCreate = false, IsValidForUpdate = false, IsValidForRead = true,
                SourceType = AttributeSourceType.Rollup
            });
            table.AddAttribute(new StringAttributeMetadata { LogicalName = "test_name", IsCustomAttribute = true });
            inMemory.Add(SolutionComponentTypes.Entity, table);
            var patched = new XmlWorkspaceReader().Load(SamplePath);
            var name = patched.Find(SolutionComponentTypes.Entity, "test_entity")!.FindAttribute("tp_name")!;
            name.IsValidForCreate = false;
            name.IsValidForUpdate = false;
            name.SourceType = AttributeSourceType.Calculated;

            new XmlWorkspaceWriter().Write(inMemory, inMemoryPath);
            new XmlWorkspaceWriter().Write(patched, patchedPath);

            var reloaded = new XmlWorkspaceReader().Load(inMemoryPath).Find(SolutionComponentTypes.Entity, "test_order")!;
            var total = reloaded.FindAttribute("test_total")!;
            Assert.Equal((false, false, true, AttributeSourceType.Rollup), (total.IsValidForCreate, total.IsValidForUpdate, total.IsValidForRead, total.SourceType));
            var plain = reloaded.FindAttribute("test_name")!;
            Assert.Equal((true, true, true, AttributeSourceType.Simple), (plain.IsValidForCreate, plain.IsValidForUpdate, plain.IsValidForRead, plain.SourceType));
            var reloadedName = new XmlWorkspaceReader().Load(patchedPath).Find(SolutionComponentTypes.Entity, "test_entity")!.FindAttribute("tp_name")!;
            Assert.Equal((false, false, null, AttributeSourceType.Calculated), (reloadedName.IsValidForCreate, reloadedName.IsValidForUpdate, reloadedName.IsValidForRead, reloadedName.SourceType));
        }
        finally
        {
            if (Directory.Exists(inMemoryPath)) Directory.Delete(inMemoryPath, true);
            if (Directory.Exists(patchedPath)) Directory.Delete(patchedPath, true);
        }
    }

    [Fact]
    public void Roundtrip_PreservesOwnerAndCustomerLookups()
    {
        var inMemoryPath = Path.Combine(Path.GetTempPath(), $"roundtrip-lookupkind-new-{Guid.NewGuid():N}");
        var inputPath = Path.Combine(Path.GetTempPath(), $"roundtrip-lookupkind-in-{Guid.NewGuid():N}");
        var patchedPath = Path.Combine(Path.GetTempPath(), $"roundtrip-lookupkind-patch-{Guid.NewGuid():N}");

        try
        {
            var inMemory = new Workspace("in-memory");
            inMemory.AddSolution(new Solution { UniqueName = "InMemorySolution", Version = "1.0", Publisher = new Publisher { UniqueName = "test", Prefix = "test" } });
            var table = new EntityMetadata { LogicalName = "test_order", SchemaName = "test_order", DisplayName = new Label("Order"), IsCustomEntity = true };
            table.AddAttribute(new LookupAttributeMetadata { LogicalName = "ownerid", LookupKind = LookupKind.Owner });
            table.AddAttribute(new LookupAttributeMetadata { LogicalName = "test_customerid", LookupKind = LookupKind.Customer, IsCustomAttribute = true });
            table.AddAttribute(new LookupAttributeMetadata { LogicalName = "test_projectid", IsCustomAttribute = true });
            inMemory.Add(SolutionComponentTypes.Entity, table);
            CopyDirectory(SamplePath, inputPath);
            var entityFile = Path.Combine(inputPath, "Entities", "test_entity", "Entity.xml");
            File.WriteAllText(entityFile, File.ReadAllText(entityFile).Replace("</attributes>", """
                <attribute PhysicalName="tp_customerid">
                  <Type>lookup</Type>
                  <LogicalName>tp_customerid</LogicalName>
                </attribute>
              </attributes>
              """));
            var patched = new XmlWorkspaceReader().Load(inputPath);
            ((LookupAttributeMetadata)patched.Find(SolutionComponentTypes.Entity, "test_entity")!.FindAttribute("tp_customerid")!).LookupKind = LookupKind.Customer;

            new XmlWorkspaceWriter().Write(inMemory, inMemoryPath);
            new XmlWorkspaceWriter().Write(patched, patchedPath);

            var reloaded = new XmlWorkspaceReader().Load(inMemoryPath).Find(SolutionComponentTypes.Entity, "test_order")!;
            Assert.Equal(LookupKind.Owner, Assert.IsType<LookupAttributeMetadata>(reloaded.FindAttribute("ownerid")).LookupKind);
            Assert.Equal(LookupKind.Customer, Assert.IsType<LookupAttributeMetadata>(reloaded.FindAttribute("test_customerid")).LookupKind);
            Assert.Equal(LookupKind.Lookup, Assert.IsType<LookupAttributeMetadata>(reloaded.FindAttribute("test_projectid")).LookupKind);
            var reloadedCustomer = new XmlWorkspaceReader().Load(patchedPath).Find(SolutionComponentTypes.Entity, "test_entity")!.FindAttribute("tp_customerid");
            Assert.Equal(LookupKind.Customer, Assert.IsType<LookupAttributeMetadata>(reloadedCustomer).LookupKind);
        }
        finally
        {
            if (Directory.Exists(inMemoryPath)) Directory.Delete(inMemoryPath, true);
            if (Directory.Exists(inputPath)) Directory.Delete(inputPath, true);
            if (Directory.Exists(patchedPath)) Directory.Delete(patchedPath, true);
        }
    }

    [Fact]
    public void Roundtrip_PreservesPassthroughWorkspaceFiles()
    {
        var inputPath = Path.Combine(Path.GetTempPath(), $"roundtrip-passthrough-in-{Guid.NewGuid():N}");
        var outputPath = Path.Combine(Path.GetTempPath(), $"roundtrip-passthrough-out-{Guid.NewGuid():N}");

        try
        {
            Directory.CreateDirectory(Path.Combine(inputPath, "Other"));
            Directory.CreateDirectory(Path.Combine(inputPath, "Entities", "account", "RibbonDiffXml"));

            File.WriteAllText(Path.Combine(inputPath, "Other", "Solution.xml"),
                """
                <?xml version="1.0" encoding="utf-8"?>
                <ImportExportXml>
                  <SolutionManifest>
                    <UniqueName>TestSolution</UniqueName>
                    <Version>1.0.0.0</Version>
                    <Managed>0</Managed>
                    <Publisher>
                      <UniqueName>test</UniqueName>
                      <CustomizationPrefix>test</CustomizationPrefix>
                    </Publisher>
                  </SolutionManifest>
                </ImportExportXml>
                """);

            var customizationsXml =
                """
                <?xml version="1.0" encoding="utf-8"?>
                <ImportExportXml xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance">
                  <Entities />
                  <RibbonDiffXml />
                </ImportExportXml>
                """;
            File.WriteAllText(Path.Combine(inputPath, "Other", "Customizations.xml"), customizationsXml);

            var ribbonDiffXml =
                """
                <?xml version="1.0" encoding="utf-8"?>
                <RibbonDiffXml>
                  <CustomActions />
                </RibbonDiffXml>
                """;
            File.WriteAllText(Path.Combine(inputPath, "Entities", "account", "RibbonDiffXml", "RibbonDiff.xml"), ribbonDiffXml);

            var reader = new XmlWorkspaceReader();
            var workspace = reader.Load(inputPath);
            var ribbon = Assert.Single(workspace.GetComponents(SolutionComponentTypes.RibbonCustomization));
            Assert.Equal("account", ribbon.EntityLogicalName);
            Assert.Equal("RibbonDiffXml", ribbon.Body?.Name);

            var writer = new XmlWorkspaceWriter();
            writer.Write(workspace, outputPath);

            Assert.Equal(customizationsXml.ReplaceLineEndings(), File.ReadAllText(Path.Combine(outputPath, "Other", "Customizations.xml")).ReplaceLineEndings());
            Assert.Equal(ribbonDiffXml.ReplaceLineEndings(), File.ReadAllText(Path.Combine(outputPath, "Entities", "account", "RibbonDiffXml", "RibbonDiff.xml")).ReplaceLineEndings());
        }
        finally
        {
            if (Directory.Exists(inputPath)) Directory.Delete(inputPath, true);
            if (Directory.Exists(outputPath)) Directory.Delete(outputPath, true);
        }
    }

    [Fact]
    public void Roundtrip_PerEntityRelationships_PreservesStructuredDetails()
    {
        var inputPath = Path.Combine(Path.GetTempPath(), $"roundtrip-relationships-in-{Guid.NewGuid():N}");
        var outputPath = Path.Combine(Path.GetTempPath(), $"roundtrip-relationships-out-{Guid.NewGuid():N}");

        try
        {
            Directory.CreateDirectory(Path.Combine(inputPath, "Other", "Relationships"));
            File.WriteAllText(Path.Combine(inputPath, "Other", "Solution.xml"),
                """
                <?xml version="1.0" encoding="utf-8"?>
                <ImportExportXml>
                  <SolutionManifest>
                    <UniqueName>TestSolution</UniqueName>
                    <Version>1.0.0.0</Version>
                    <Managed>0</Managed>
                    <Publisher>
                      <UniqueName>test</UniqueName>
                      <CustomizationPrefix>test</CustomizationPrefix>
                    </Publisher>
                  </SolutionManifest>
                </ImportExportXml>
                """);
            File.WriteAllText(Path.Combine(inputPath, "Other", "Relationships.xml"),
                """
                <?xml version="1.0" encoding="utf-8"?>
                <EntityRelationships>
                  <EntityRelationship Name="account_contact_parentcustomerid" />
                </EntityRelationships>
                """);
            File.WriteAllText(Path.Combine(inputPath, "Other", "Relationships", "account.xml"),
                """
                <?xml version="1.0" encoding="utf-8"?>
                <EntityRelationships>
                  <EntityRelationship Name="account_contact_parentcustomerid">
                    <EntityRelationshipType>OneToMany</EntityRelationshipType>
                    <IsCustomizable>1</IsCustomizable>
                    <IntroducedVersion>1.0.0.0</IntroducedVersion>
                    <IsHierarchical>0</IsHierarchical>
                    <ReferencingEntityName>contact</ReferencingEntityName>
                    <ReferencedEntityName>account</ReferencedEntityName>
                    <CascadeAssign>NoCascade</CascadeAssign>
                    <CascadeDelete>Cascade</CascadeDelete>
                    <CascadeArchive>RemoveLink</CascadeArchive>
                    <CascadeReparent>NoCascade</CascadeReparent>
                    <CascadeShare>NoCascade</CascadeShare>
                    <CascadeUnshare>NoCascade</CascadeUnshare>
                    <CascadeRollupView>NoCascade</CascadeRollupView>
                    <IsValidForAdvancedFind>1</IsValidForAdvancedFind>
                    <ReferencingAttributeName>parentcustomerid</ReferencingAttributeName>
                    <EntityRelationshipRoles>
                      <EntityRelationshipRole>
                        <NavPaneDisplayOption>UseCollectionName</NavPaneDisplayOption>
                        <NavPaneArea>Details</NavPaneArea>
                        <NavPaneOrder>10000</NavPaneOrder>
                        <NavigationPropertyName>parentcustomerid_account</NavigationPropertyName>
                        <RelationshipRoleType>1</RelationshipRoleType>
                      </EntityRelationshipRole>
                    </EntityRelationshipRoles>
                  </EntityRelationship>
                </EntityRelationships>
                """);

            var reader = new XmlWorkspaceReader();
            var workspace = reader.Load(inputPath);
            var writer = new XmlWorkspaceWriter();
            writer.Write(workspace, outputPath);

            var writtenDoc = XDocument.Load(Path.Combine(outputPath, "Other", "Relationships", "account.xml"));
            var relationship = writtenDoc.Root!.Element("EntityRelationship")!;
            Assert.Equal("OneToMany", relationship.Element("EntityRelationshipType")!.Value);
            Assert.Equal("contact", relationship.Element("ReferencingEntityName")!.Value);
            Assert.Equal("account", relationship.Element("ReferencedEntityName")!.Value);
            Assert.Equal("Cascade", relationship.Element("CascadeDelete")!.Value);
            Assert.Equal("parentcustomerid_account", relationship.Element("EntityRelationshipRoles")!.Element("EntityRelationshipRole")!.Element("NavigationPropertyName")!.Value);
        }
        finally
        {
            if (Directory.Exists(inputPath)) Directory.Delete(inputPath, true);
            if (Directory.Exists(outputPath)) Directory.Delete(outputPath, true);
        }
    }

    [Fact]
    public void Roundtrip_PerEntityRelationships_WritesWithoutSolutionXml()
    {
        var inputPath = Path.Combine(Path.GetTempPath(), $"roundtrip-relationships-nosolution-in-{Guid.NewGuid():N}");
        var outputPath = Path.Combine(Path.GetTempPath(), $"roundtrip-relationships-nosolution-out-{Guid.NewGuid():N}");

        try
        {
            Directory.CreateDirectory(Path.Combine(inputPath, "Other", "Relationships"));
            File.WriteAllText(Path.Combine(inputPath, "Other", "Relationships", "account.xml"),
                """
                <?xml version="1.0" encoding="utf-8"?>
                <EntityRelationships>
                  <EntityRelationship Name="account_contact_parentcustomerid">
                    <EntityRelationshipType>OneToMany</EntityRelationshipType>
                    <ReferencingEntityName>contact</ReferencingEntityName>
                    <ReferencedEntityName>account</ReferencedEntityName>
                    <ReferencingAttributeName>parentcustomerid</ReferencingAttributeName>
                    <ReferencedAttributeName>accountid</ReferencedAttributeName>
                  </EntityRelationship>
                </EntityRelationships>
                """);

            var workspace = new XmlWorkspaceReader().Load(inputPath);

            Assert.Empty(workspace.Solutions);
            new XmlWorkspaceWriter().Write(workspace, outputPath);

            Assert.True(File.Exists(Path.Combine(outputPath, "Other", "Relationships", "account.xml")));
        }
        finally
        {
            if (Directory.Exists(inputPath)) Directory.Delete(inputPath, true);
            if (Directory.Exists(outputPath)) Directory.Delete(outputPath, true);
        }
    }

    [Fact]
    public void Write_RibbonWithoutSource_UsesRibbonDiffXmlFolder()
    {
        var outputPath = Path.Combine(Path.GetTempPath(), $"write-ribbon-default-path-out-{Guid.NewGuid():N}");

        try
        {
            var workspace = new Workspace(Path.GetTempPath());
            workspace.Add(SolutionComponentTypes.RibbonCustomization, new RibbonMetadata
            {
                EntityLogicalName = "account",
                Body = new MergeableNode { Name = "RibbonDiffXml" }
            });

            new XmlWorkspaceWriter().Write(workspace, outputPath);

            Assert.True(File.Exists(Path.Combine(outputPath, "Entities", "account", "RibbonDiffXml", "RibbonDiff.xml")));
            Assert.False(File.Exists(Path.Combine(outputPath, "Entities", "account", "RibbonDiff.xml")));
        }
        finally
        {
            if (Directory.Exists(outputPath)) Directory.Delete(outputPath, true);
        }
    }

    [Fact]
    public void Roundtrip_Forms_WritesMergeableBodyFromModel()
    {
        var inputPath = Path.Combine(Path.GetTempPath(), $"roundtrip-form-body-in-{Guid.NewGuid():N}");
        var outputPath = Path.Combine(Path.GetTempPath(), $"roundtrip-form-body-out-{Guid.NewGuid():N}");

        try
        {
            Directory.CreateDirectory(Path.Combine(inputPath, "Other"));
            Directory.CreateDirectory(Path.Combine(inputPath, "Entities", "account", "FormXml", "main"));
            File.WriteAllText(Path.Combine(inputPath, "Other", "Solution.xml"),
                """
                <?xml version="1.0" encoding="utf-8"?>
                <ImportExportXml>
                  <SolutionManifest>
                    <UniqueName>TestSolution</UniqueName>
                    <Version>1.0.0.0</Version>
                    <Managed>0</Managed>
                    <Publisher>
                      <UniqueName>test</UniqueName>
                      <CustomizationPrefix>test</CustomizationPrefix>
                    </Publisher>
                  </SolutionManifest>
                </ImportExportXml>
                """);
            File.WriteAllText(Path.Combine(inputPath, "Entities", "account", "FormXml", "main", "{11111111-1111-1111-1111-111111111111}.xml"),
                """
                <?xml version="1.0" encoding="utf-8"?>
                <forms>
                  <systemform>
                    <formid>{11111111-1111-1111-1111-111111111111}</formid>
                    <form>
                      <tabs>
                        <tab id="base-tab" />
                      </tabs>
                    </form>
                  </systemform>
                </forms>
                """);

            var workspace = new XmlWorkspaceReader().Load(inputPath);
            var form = Assert.Single(workspace.GetComponents(SolutionComponentTypes.SystemForm));
            var tabs = FindFirst(form.Body!, "tabs")!;
            var addedTab = new MergeableNode { Name = "tab" };
            addedTab.SetAttribute("id", "added-tab");
            addedTab.SetAttribute("ordinalvalue", "10");
            tabs.AddChild(addedTab);

            new XmlWorkspaceWriter().Write(workspace, outputPath);

            var written = XDocument.Load(Path.Combine(outputPath, "Entities", "account", "FormXml", "main", "{11111111-1111-1111-1111-111111111111}.xml"));
            var writtenTabs = written.Descendants("tab").ToList();
            Assert.Equal(2, writtenTabs.Count);
            Assert.Equal("added-tab", writtenTabs[1].Attribute("id")?.Value);
            Assert.Equal("10", writtenTabs[1].Attribute("ordinalvalue")?.Value);
        }
        finally
        {
            if (Directory.Exists(inputPath)) Directory.Delete(inputPath, true);
            if (Directory.Exists(outputPath)) Directory.Delete(outputPath, true);
        }
    }

    [Fact]
    public void Roundtrip_InPlace_KeepsUnchangedFormAndRibbonFilesByteForByte()
    {
        var path = Path.Combine(Path.GetTempPath(), $"roundtrip-inplace-{Guid.NewGuid():N}");
        var withBom = new System.Text.UTF8Encoding(true);

        try
        {
            Directory.CreateDirectory(Path.Combine(path, "Other"));
            Directory.CreateDirectory(Path.Combine(path, "Entities", "account", "FormXml", "main"));
            File.WriteAllText(Path.Combine(path, "Other", "Solution.xml"),
                """
                <?xml version="1.0" encoding="utf-8"?>
                <ImportExportXml>
                  <SolutionManifest>
                    <UniqueName>TestSolution</UniqueName>
                    <Version>1.0.0.0</Version>
                    <Managed>0</Managed>
                    <Publisher>
                      <UniqueName>test</UniqueName>
                      <CustomizationPrefix>test</CustomizationPrefix>
                    </Publisher>
                  </SolutionManifest>
                </ImportExportXml>
                """);
            var formPath = Path.Combine(path, "Entities", "account", "FormXml", "main", "{11111111-1111-1111-1111-111111111111}.xml");
            File.WriteAllText(formPath,
                """
                <?xml version="1.0" encoding="utf-8"?>
                <forms xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance">
                  <systemform>
                    <formid>{11111111-1111-1111-1111-111111111111}</formid>
                    <form>
                      <tabs>
                        <tab id="added-tab" solutionaction="Added" ordinalvalue="10">
                          <labels>
                            <label description="General" languagecode="1033" />
                          </labels>
                        </tab>
                      </tabs>
                    </form>
                  </systemform>
                </forms>
                """, withBom);
            var ribbonPath = Path.Combine(path, "Entities", "account", "RibbonDiff.xml");
            File.WriteAllText(ribbonPath,
                """
                <?xml version="1.0" encoding="utf-8"?>
                <RibbonDiffXml xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance">
                  <CustomActions />
                  <Templates>
                    <RibbonTemplates Id="Mscrm.Templates"></RibbonTemplates>
                  </Templates>
                </RibbonDiffXml>
                """, withBom);
            var originalForm = File.ReadAllBytes(formPath);
            var originalRibbon = File.ReadAllBytes(ribbonPath);

            var workspace = new XmlWorkspaceReader().Load(path);
            new XmlWorkspaceWriter().Write(workspace, path);

            Assert.Equal(originalForm, File.ReadAllBytes(formPath));
            Assert.Equal(originalRibbon, File.ReadAllBytes(ribbonPath));
        }
        finally
        {
            if (Directory.Exists(path)) Directory.Delete(path, true);
        }
    }

    [Fact]
    public void Roundtrip_SystemEntity_KeepsEmptyOriginalName()
    {
        var path = Path.Combine(Path.GetTempPath(), $"roundtrip-original-name-{Guid.NewGuid():N}");

        try
        {
            Directory.CreateDirectory(Path.Combine(path, "Entities", "Account"));
            var entityPath = Path.Combine(path, "Entities", "Account", "Entity.xml");
            File.WriteAllText(entityPath,
                """
                <?xml version="1.0" encoding="utf-8"?>
                <Entity xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance">
                  <Name LocalizedName="Account" OriginalName="">Account</Name>
                  <EntityInfo>
                    <entity Name="Account">
                      <LocalizedNames>
                        <LocalizedName description="Account" languagecode="1033" />
                      </LocalizedNames>
                      <attributes />
                    </entity>
                  </EntityInfo>
                </Entity>
                """);

            var workspace = new XmlWorkspaceReader().Load(path);
            new XmlWorkspaceWriter().Write(workspace, path);

            var name = XDocument.Load(entityPath).Root!.Element("Name")!;
            Assert.Equal("", name.Attribute("OriginalName")?.Value);
            Assert.Equal("Account", name.Attribute("LocalizedName")?.Value);
        }
        finally
        {
            if (Directory.Exists(path)) Directory.Delete(path, true);
        }
    }

    [Fact]
    public void Write_ChangedRibbon_KeepsNamespaceDeclaration()
    {
        var path = Path.Combine(Path.GetTempPath(), $"write-ribbon-ns-{Guid.NewGuid():N}");

        try
        {
            Directory.CreateDirectory(Path.Combine(path, "Entities", "account"));
            var ribbonPath = Path.Combine(path, "Entities", "account", "RibbonDiff.xml");
            File.WriteAllText(ribbonPath,
                """
                <?xml version="1.0" encoding="utf-8"?>
                <RibbonDiffXml xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance">
                  <CustomActions />
                </RibbonDiffXml>
                """);

            var workspace = new XmlWorkspaceReader().Load(path);
            var ribbon = Assert.Single(workspace.GetComponents(SolutionComponentTypes.RibbonCustomization));
            ribbon.Body!.AddChild(new MergeableNode { Name = "Templates" });
            new XmlWorkspaceWriter().Write(workspace, path);

            var root = XDocument.Load(ribbonPath).Root!;
            Assert.Equal("http://www.w3.org/2001/XMLSchema-instance", root.Attribute(XNamespace.Xmlns + "xsi")?.Value);
            Assert.Null(root.Attribute("xsi"));
            Assert.NotNull(root.Element("Templates"));
        }
        finally
        {
            if (Directory.Exists(path)) Directory.Delete(path, true);
        }
    }

    [Fact]
    public void Roundtrip_ManagedFilesWriteBackToManagedPaths()
    {
        var inputPath = Path.Combine(Path.GetTempPath(), $"roundtrip-managed-choice-in-{Guid.NewGuid():N}");
        var outputPath = Path.Combine(Path.GetTempPath(), $"roundtrip-managed-choice-out-{Guid.NewGuid():N}");

        try
        {
            Directory.CreateDirectory(Path.Combine(inputPath, "Other"));
            Directory.CreateDirectory(Path.Combine(inputPath, "Entities", "account", "FormXml", "main"));
            Directory.CreateDirectory(Path.Combine(inputPath, "AppModules", "test_app"));
            Directory.CreateDirectory(Path.Combine(inputPath, "AppModuleSiteMaps", "test_app"));

            File.WriteAllText(Path.Combine(inputPath, "Other", "Solution.xml"),
                """
                <?xml version="1.0" encoding="utf-8"?>
                <ImportExportXml>
                  <SolutionManifest>
                    <UniqueName>TestSolution</UniqueName>
                    <Version>1.0.0.0</Version>
                    <Managed>0</Managed>
                    <Publisher>
                      <UniqueName>test</UniqueName>
                      <CustomizationPrefix>test</CustomizationPrefix>
                    </Publisher>
                  </SolutionManifest>
                </ImportExportXml>
                """);

            File.WriteAllText(Path.Combine(inputPath, "Entities", "account", "FormXml", "main", "{11111111-1111-1111-1111-111111111111}.xml"),
                """
                <?xml version="1.0" encoding="utf-8"?>
                <forms>
                  <systemform>
                    <formid>{11111111-1111-1111-1111-111111111111}</formid>
                    <LocalizedNames>
                      <LocalizedName description="Base Form" languagecode="1033" />
                    </LocalizedNames>
                  </systemform>
                </forms>
                """);
            File.WriteAllText(Path.Combine(inputPath, "Entities", "account", "FormXml", "main", "{11111111-1111-1111-1111-111111111111}_managed.xml"),
                """
                <?xml version="1.0" encoding="utf-8"?>
                <forms>
                  <systemform>
                    <formid>{11111111-1111-1111-1111-111111111111}</formid>
                    <LocalizedNames>
                      <LocalizedName description="Managed Form" languagecode="1033" />
                    </LocalizedNames>
                  </systemform>
                </forms>
                """);

            File.WriteAllText(Path.Combine(inputPath, "AppModules", "test_app", "AppModule.xml"),
                """
                <?xml version="1.0" encoding="utf-8"?>
                <AppModule>
                  <UniqueName>test_app</UniqueName>
                  <LocalizedNames>
                    <LocalizedName description="Base App" languagecode="1033" />
                  </LocalizedNames>
                </AppModule>
                """);
            File.WriteAllText(Path.Combine(inputPath, "AppModules", "test_app", "AppModule_managed.xml"),
                """
                <?xml version="1.0" encoding="utf-8"?>
                <AppModule>
                  <UniqueName>test_app</UniqueName>
                  <LocalizedNames>
                    <LocalizedName description="Managed App" languagecode="1033" />
                  </LocalizedNames>
                </AppModule>
                """);

            File.WriteAllText(Path.Combine(inputPath, "AppModuleSiteMaps", "test_app", "AppModuleSiteMap.xml"),
                """
                <?xml version="1.0" encoding="utf-8"?>
                <AppModuleSiteMap>
                  <SiteMapUniqueName>test_app_sitemap</SiteMapUniqueName>
                  <LocalizedNames>
                    <LocalizedName description="Base SiteMap" languagecode="1033" />
                  </LocalizedNames>
                  <SiteMap />
                </AppModuleSiteMap>
                """);
            File.WriteAllText(Path.Combine(inputPath, "AppModuleSiteMaps", "test_app", "AppModuleSiteMap_managed.xml"),
                """
                <?xml version="1.0" encoding="utf-8"?>
                <AppModuleSiteMap>
                  <SiteMapUniqueName>test_app_sitemap</SiteMapUniqueName>
                  <LocalizedNames>
                    <LocalizedName description="Managed SiteMap" languagecode="1033" />
                  </LocalizedNames>
                  <SiteMap />
                </AppModuleSiteMap>
                """);

            var reader = new XmlWorkspaceReader();
            var workspace = reader.Load(inputPath);
            workspace.GetComponents(SolutionComponentTypes.SystemForm)[0].DisplayName = new Label("Updated Managed Form");
            workspace.GetComponents(SolutionComponentTypes.AppModule)[0].DisplayName = new Label("Updated Managed App");
            workspace.GetComponents(SolutionComponentTypes.SiteMap)[0].DisplayName = new Label("Updated Managed SiteMap");

            var writer = new XmlWorkspaceWriter();
            writer.Write(workspace, outputPath);

            Assert.True(File.Exists(Path.Combine(outputPath, "Entities", "account", "FormXml", "main", "{11111111-1111-1111-1111-111111111111}_managed.xml")));
            Assert.True(File.Exists(Path.Combine(outputPath, "AppModules", "test_app", "AppModule_managed.xml")));
            Assert.True(File.Exists(Path.Combine(outputPath, "AppModuleSiteMaps", "test_app", "AppModuleSiteMap_managed.xml")));

            Assert.False(File.Exists(Path.Combine(outputPath, "Entities", "account", "FormXml", "main", "{11111111-1111-1111-1111-111111111111}.xml")));
            Assert.False(File.Exists(Path.Combine(outputPath, "AppModules", "test_app", "AppModule.xml")));
            Assert.False(File.Exists(Path.Combine(outputPath, "AppModuleSiteMaps", "test_app", "AppModuleSiteMap.xml")));

            Assert.Contains("Updated Managed Form", File.ReadAllText(Path.Combine(outputPath, "Entities", "account", "FormXml", "main", "{11111111-1111-1111-1111-111111111111}_managed.xml")));
            Assert.Contains("Updated Managed App", File.ReadAllText(Path.Combine(outputPath, "AppModules", "test_app", "AppModule_managed.xml")));
            Assert.Contains("Updated Managed SiteMap", File.ReadAllText(Path.Combine(outputPath, "AppModuleSiteMaps", "test_app", "AppModuleSiteMap_managed.xml")));
        }
        finally
        {
            if (Directory.Exists(inputPath)) Directory.Delete(inputPath, true);
            if (Directory.Exists(outputPath)) Directory.Delete(outputPath, true);
        }
    }

    [Fact]
    public void Roundtrip_WebResourceWithBlankDisplayName_RemovesDisplayNameElement()
    {
        var inputPath = Path.Combine(Path.GetTempPath(), $"roundtrip-webresource-in-{Guid.NewGuid():N}");
        var outputPath = Path.Combine(Path.GetTempPath(), $"roundtrip-webresource-out-{Guid.NewGuid():N}");

        try
        {
            Directory.CreateDirectory(Path.Combine(inputPath, "Other"));
            Directory.CreateDirectory(Path.Combine(inputPath, "WebResources"));

            File.WriteAllText(Path.Combine(inputPath, "Other", "Solution.xml"),
                """
                <?xml version="1.0" encoding="utf-8"?>
                <ImportExportXml>
                  <SolutionManifest>
                    <UniqueName>TestSolution</UniqueName>
                    <Version>1.0.0.0</Version>
                    <Managed>0</Managed>
                    <Publisher>
                      <UniqueName>test</UniqueName>
                      <CustomizationPrefix>test</CustomizationPrefix>
                    </Publisher>
                  </SolutionManifest>
                </ImportExportXml>
                """);

            File.WriteAllText(Path.Combine(inputPath, "WebResources", "test_resource.js.data.xml"),
                """
                <?xml version="1.0" encoding="utf-8"?>
                <WebResource>
                  <WebResourceId>{c1b2c3d4-0000-0000-0000-000000000003}</WebResourceId>
                  <Name>test_resource.js</Name>
                  <DisplayName>Test Resource</DisplayName>
                  <WebResourceType>3</WebResourceType>
                  <IsCustomizable>1</IsCustomizable>
                  <CanBeDeleted>1</CanBeDeleted>
                  <IsHidden>0</IsHidden>
                  <IsEnabledForMobileClient>0</IsEnabledForMobileClient>
                  <IsAvailableForMobileOffline>0</IsAvailableForMobileOffline>
                </WebResource>
                """);

            var reader = new XmlWorkspaceReader();
            var workspace = reader.Load(inputPath);
            workspace.GetComponents(SolutionComponentTypes.WebResource)[0].DisplayName = new Label("");

            var writer = new XmlWorkspaceWriter();
            writer.Write(workspace, outputPath);

            var writtenDoc = XDocument.Load(Path.Combine(outputPath, "WebResources", "test_resource.js.data.xml"));
            Assert.Null(writtenDoc.Root!.Element("DisplayName"));
        }
        finally
        {
            if (Directory.Exists(inputPath)) Directory.Delete(inputPath, true);
            if (Directory.Exists(outputPath)) Directory.Delete(outputPath, true);
        }
    }

    [Fact]
    public void Write_InMemoryWebResourceWithBlankDisplayName_DoesNotWriteDisplayNameElement()
    {
        var workspace = new Workspace("in-memory");
        workspace.AddSolution(new Solution
        {
            UniqueName = "InMemorySolution",
            Version = "1.0",
            Publisher = new Publisher { UniqueName = "test", Prefix = "test" }
        });
        workspace.Add(SolutionComponentTypes.WebResource, new WebResourceMetadata
        {
            WebResourceId = "{c1b2c3d4-0000-0000-0000-000000000003}",
            Name = "test_resource.js",
            DisplayName = new Label(""),
            WebResourceType = 3,
            IsCustomizable = true,
            CanBeDeleted = true
        });

        var outputPath = Path.Combine(Path.GetTempPath(), $"writer-webresource-{Guid.NewGuid():N}");
        try
        {
            var writer = new XmlWorkspaceWriter();
            writer.Write(workspace, outputPath);

            var writtenDoc = XDocument.Load(Path.Combine(outputPath, "WebResources", "test_resource.js.data.xml"));
            Assert.Null(writtenDoc.Root!.Element("DisplayName"));
        }
        finally
        {
            if (Directory.Exists(outputPath)) Directory.Delete(outputPath, true);
        }
    }

    [Fact]
    public void Write_MultiSolutionWorkspace_RequiresExplicitSolution()
    {
        var workspace = new Workspace("multi");
        workspace.AddSolution(new Solution { UniqueName = "One" });
        workspace.AddSolution(new Solution { UniqueName = "Two" });

        var outputPath = Path.Combine(Path.GetTempPath(), $"writer-multisolution-{Guid.NewGuid():N}");
        try
        {
            var ex = Assert.Throws<InvalidOperationException>(() => new XmlWorkspaceWriter().Write(workspace, outputPath));

            Assert.Contains("multiple solutions", ex.Message);
        }
        finally
        {
            if (Directory.Exists(outputPath)) Directory.Delete(outputPath, true);
        }
    }

    [Fact]
    public void WriteSolution_MultiSolutionWithoutSourceOwnership_Throws()
    {
        var workspace = new Workspace("multi");
        workspace.AddSolution(new Solution { UniqueName = "One" });
        workspace.AddSolution(new Solution { UniqueName = "Two" });
        workspace.Add(SolutionComponentTypes.Entity, new EntityMetadata { LogicalName = "account", DisplayName = new Label("Account") });

        var outputPath = Path.Combine(Path.GetTempPath(), $"writer-no-source-{Guid.NewGuid():N}");
        try
        {
            var ex = Assert.Throws<InvalidOperationException>(() => new XmlWorkspaceWriter().WriteSolution(workspace, "One", outputPath));

            Assert.Contains("source ownership", ex.Message);
        }
        finally
        {
            if (Directory.Exists(outputPath)) Directory.Delete(outputPath, true);
        }
    }

    [Fact]
    public void WriteSolution_ExportsSelectedSourceProject()
    {
        var root = Path.Combine(Path.GetTempPath(), $"writer-solution-export-{Guid.NewGuid():N}");
        var firstPath = Path.Combine(root, "first");
        var secondPath = Path.Combine(root, "second");
        var outputPath = Path.Combine(root, "out");

        try
        {
            WriteMinimalEntityWorkspace(firstPath, "FirstSolution", "First Account");
            WriteMinimalEntityWorkspace(secondPath, "SecondSolution", "Second Account");

            var workspace = new XmlWorkspaceReader().LoadMany(new[]
            {
                new SolutionWorkspaceSource(firstPath, 0),
                new SolutionWorkspaceSource(secondPath, 1)
            });
            workspace.Find(SolutionComponentTypes.Entity, "account")!.DisplayName = new Label("Updated Second Account");

            new XmlWorkspaceWriter().WriteSolution(workspace, "SecondSolution", outputPath);

            var writtenSolution = XDocument.Load(Path.Combine(outputPath, "Other", "Solution.xml"));
            Assert.Equal("SecondSolution", writtenSolution.Root!.Element("SolutionManifest")!.Element("UniqueName")!.Value);

            var writtenEntity = XDocument.Load(Path.Combine(outputPath, "Entities", "account", "Entity.xml"));
            Assert.Equal("Updated Second Account", writtenEntity.Root!.Element("EntityInfo")!.Element("entity")!
                .Element("LocalizedNames")!.Element("LocalizedName")!.Attribute("description")!.Value);
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    private static void CopyDirectory(string sourcePath, string destinationPath)
    {
        Directory.CreateDirectory(destinationPath);

        foreach (var directory in Directory.GetDirectories(sourcePath, "*", SearchOption.AllDirectories))
        {
            Directory.CreateDirectory(directory.Replace(sourcePath, destinationPath, StringComparison.Ordinal));
        }

        foreach (var file in Directory.GetFiles(sourcePath, "*", SearchOption.AllDirectories))
        {
            var destinationFile = file.Replace(sourcePath, destinationPath, StringComparison.Ordinal);
            var destinationDirectory = Path.GetDirectoryName(destinationFile);
            if (destinationDirectory != null)
            {
                Directory.CreateDirectory(destinationDirectory);
            }

            File.Copy(file, destinationFile);
        }
    }

    private static MergeableNode? FindFirst(MergeableNode root, string name)
    {
        if (root.Name == name) return root;
        foreach (var child in root.Children)
        {
            var result = FindFirst(child, name);
            if (result != null) return result;
        }

        return null;
    }

    private static readonly string CrlfBomPath = Path.Combine(AppContext.BaseDirectory, "TestData", "CrlfBomWorkspace");

    public static TheoryData<string> CrlfBomFiles => new()
    {
        Path.Combine("Other", "Solution.xml"),
        Path.Combine("Entities", "lab_warehouseitem", "Entity.xml"),
        Path.Combine("Entities", "lab_warehouseitem", "SavedQueries", "{bb01fb09-4170-4450-a3d5-5e320048ecb2}.xml"),
        Path.Combine("Entities", "lab_warehouseitem", "FormXml", "main", "{6f1d3b6e-2c4a-4f5e-9b1d-7a8c9e0f1a2b}.xml"),
    };

    [Theory]
    [MemberData(nameof(CrlfBomFiles))]
    public void Roundtrip_InPlace_KeepsCrlfAndBomByteForByte(string relativePath)
    {
        var path = CopyFixture(CrlfBomPath);
        try
        {
            var original = File.ReadAllBytes(Path.Combine(path, relativePath));
            AssertCrlfWithBom(original);

            var workspace = new XmlWorkspaceReader().Load(path);
            Assert.Empty(workspace.Diagnostics);
            new XmlWorkspaceWriter().Write(workspace, path);

            Assert.Equal(original, File.ReadAllBytes(Path.Combine(path, relativePath)));
        }
        finally
        {
            if (Directory.Exists(path)) Directory.Delete(path, true);
        }
    }

    [Theory]
    [MemberData(nameof(CrlfBomFiles))]
    public void Roundtrip_ToNewDirectory_KeepsCrlfAndBomByteForByte(string relativePath)
    {
        var outputPath = Path.Combine(Path.GetTempPath(), $"roundtrip-crlf-{Guid.NewGuid():N}");
        try
        {
            var workspace = new XmlWorkspaceReader().Load(CrlfBomPath);
            new XmlWorkspaceWriter().Write(workspace, outputPath);

            Assert.Equal(
                File.ReadAllBytes(Path.Combine(CrlfBomPath, relativePath)),
                File.ReadAllBytes(Path.Combine(outputPath, relativePath)));
        }
        finally
        {
            if (Directory.Exists(outputPath)) Directory.Delete(outputPath, true);
        }
    }

    [Fact]
    public void Roundtrip_ChangedCrlfView_WritesNewNodesWithCrlf()
    {
        var path = CopyFixture(CrlfBomPath);
        try
        {
            var viewPath = Path.Combine(path, "Entities", "lab_warehouseitem", "SavedQueries", "{bb01fb09-4170-4450-a3d5-5e320048ecb2}.xml");
            const string createdOn = "<attribute name=\"createdon\" />";
            var expected = File.ReadAllText(viewPath).Replace(
                createdOn,
                createdOn + "\r\n          <attribute name=\"modifiedon\" />");

            var workspace = new XmlWorkspaceReader().Load(path);
            var view = Assert.Single(workspace.GetComponents(SolutionComponentTypes.SavedQuery));
            view.FetchXml = view.FetchXml!.Replace(createdOn, createdOn + "\n          <attribute name=\"modifiedon\" />");
            new XmlWorkspaceWriter().Write(workspace, path);

            var written = File.ReadAllBytes(viewPath);
            AssertCrlfWithBom(written);
            Assert.Equal(expected, System.Text.Encoding.UTF8.GetString(written, 3, written.Length - 3));
        }
        finally
        {
            if (Directory.Exists(path)) Directory.Delete(path, true);
        }
    }

    [Fact]
    public void Roundtrip_InPlace_KeepsLfWithoutBomByteForByte()
    {
        var path = CopyFixture(Path.Combine(AppContext.BaseDirectory, "TestData", "SavedQueryWorkspace"));
        try
        {
            var viewPath = Path.Combine(path, "Entities", "lab_warehouseitem", "SavedQueries", "{bb01fb09-4170-4450-a3d5-5e320048ecb2}.xml");
            var original = File.ReadAllBytes(viewPath);
            Assert.DoesNotContain((byte)'\r', original);

            new XmlWorkspaceWriter().Write(new XmlWorkspaceReader().Load(path), path);

            Assert.Equal(original, File.ReadAllBytes(viewPath));
        }
        finally
        {
            if (Directory.Exists(path)) Directory.Delete(path, true);
        }
    }

    [Theory]
    [InlineData("\r\n")]
    [InlineData("\n")]
    public void Roundtrip_InPlace_KeepsCharacterReferenceCarriageReturns(string newLine)
    {
        var path = CopyFixture(CrlfBomPath);
        try
        {
            var entityPath = Path.Combine(path, "Entities", "lab_warehouseitem", "Entity.xml");
            // &#xA; loads the same as a literal line break, so only &#xD; can come back byte-for-byte.
            var text = File.ReadAllText(entityPath)
                .Replace("<EntityColor></EntityColor>", "<EntityColor>one&#xD;two&#xD;\r\nthree</EntityColor>")
                .Replace("\r\n", newLine);
            File.WriteAllText(entityPath, text, new System.Text.UTF8Encoding(true));
            var original = File.ReadAllBytes(entityPath);

            new XmlWorkspaceWriter().Write(new XmlWorkspaceReader().Load(path), path);

            Assert.Equal(original, File.ReadAllBytes(entityPath));
            Assert.Equal("one\rtwo\r\nthree", XDocument.Load(entityPath).Descendants("EntityColor").Single().Value);
        }
        finally
        {
            if (Directory.Exists(path)) Directory.Delete(path, true);
        }
    }

    [Fact]
    public void Write_IndentedDocument_KeepsCharacterReferenceCarriageReturns()
    {
        var path = Path.Combine(Path.GetTempPath(), $"roundtrip-cr-{Guid.NewGuid():N}");
        try
        {
            WriteMinimalEntityWorkspace(path, "TestSolution", "Account");
            var entityPath = Path.Combine(path, "Entities", "account", "Entity.xml");
            File.WriteAllText(entityPath,
                """<?xml version="1.0" encoding="utf-8"?><Entity><EntityInfo><entity Name="account"><EntitySetName>accounts</EntitySetName><EntityColor>one&#xD;two&#xD;&#xA;three</EntityColor><attributes /></entity></EntityInfo></Entity>""");

            new XmlWorkspaceWriter().Write(new XmlWorkspaceReader().Load(path), path);

            Assert.Equal("one\rtwo\r\nthree", XDocument.Load(entityPath).Descendants("EntityColor").Single().Value);
        }
        finally
        {
            if (Directory.Exists(path)) Directory.Delete(path, true);
        }
    }

    // The same repository checked out on Windows (CRLF) and on macOS or Linux (LF), with and without a BOM.
    [Theory]
    [InlineData("\r\n", true)]
    [InlineData("\r\n", false)]
    [InlineData("\n", true)]
    [InlineData("\n", false)]
    public void Roundtrip_InPlace_AnyCheckout_KeepsEveryFileByteForByte(string newLine, bool withBom)
    {
        var path = CopyFixture(CrlfBomPath, newLine, withBom);
        try
        {
            var files = Directory.GetFiles(path, "*.xml", SearchOption.AllDirectories);
            var original = files.ToDictionary(file => file, File.ReadAllBytes);

            new XmlWorkspaceWriter().Write(new XmlWorkspaceReader().Load(path), path);

            Assert.Equal(files.OrderBy(f => f), Directory.GetFiles(path, "*.xml", SearchOption.AllDirectories).OrderBy(f => f));
            Assert.All(files, file => Assert.Equal(original[file], File.ReadAllBytes(file)));
        }
        finally
        {
            if (Directory.Exists(path)) Directory.Delete(path, true);
        }
    }

    // A caller on Windows builds values with Environment.NewLine (CRLF); the file must not depend on that.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Write_ValueWithWindowsLineBreaks_WritesSameBytesAsWithLineFeeds(bool cdata)
    {
        var fromWindows = WriteViewWithFetchXml(cdata, "\r\n");
        var fromUnix = WriteViewWithFetchXml(cdata, "\n");

        Assert.Equal(fromUnix, fromWindows);
        AssertCrlfWithBom(fromWindows);
        Assert.DoesNotContain("&#xD;", System.Text.Encoding.UTF8.GetString(fromWindows));
    }

    [Fact]
    public void Write_NewFilesInWorkspaceWithoutFiles_UseCrlfWithBom()
    {
        var workspace = new Workspace("in-memory");
        workspace.AddSolution(new Solution
        {
            UniqueName = "InMemorySolution",
            Version = "1.0",
            Publisher = new Publisher { UniqueName = "test", Prefix = "test" }
        });
        workspace.Add(SolutionComponentTypes.Entity, NewEntity("test_contact"));

        var outputPath = Path.Combine(Path.GetTempPath(), $"writer-new-{Guid.NewGuid():N}");
        try
        {
            new XmlWorkspaceWriter().Write(workspace, outputPath);

            AssertCrlfWithBom(File.ReadAllBytes(Path.Combine(outputPath, "Other", "Solution.xml")));
            AssertCrlfWithBom(File.ReadAllBytes(Path.Combine(outputPath, "Entities", "test_contact", "Entity.xml")));
        }
        finally
        {
            if (Directory.Exists(outputPath)) Directory.Delete(outputPath, true);
        }
    }

    [Theory]
    [InlineData("\r\n", true)]
    [InlineData("\n", false)]
    public void Write_NewFileInLoadedWorkspace_FollowsTheWorkspaceFiles(string newLine, bool withBom)
    {
        var path = CopyFixture(CrlfBomPath, newLine, withBom);
        try
        {
            var workspace = new XmlWorkspaceReader().Load(path);
            workspace.Add(SolutionComponentTypes.Entity, NewEntity("lab_shelf"));
            new XmlWorkspaceWriter().Write(workspace, path);

            var written = File.ReadAllBytes(Path.Combine(path, "Entities", "lab_shelf", "Entity.xml"));
            Assert.Equal(withBom, written.Length >= 3 && written[0] == 0xEF && written[1] == 0xBB && written[2] == 0xBF);
            var text = System.Text.Encoding.UTF8.GetString(written);
            Assert.Contains(newLine, text);
            Assert.Equal(newLine == "\n", text.IndexOf('\r') < 0);
        }
        finally
        {
            if (Directory.Exists(path)) Directory.Delete(path, true);
        }
    }

    private static EntityMetadata NewEntity(string logicalName) => new()
    {
        LogicalName = logicalName,
        SchemaName = logicalName,
        DisplayName = new Label("New Table"),
        PluralName = new Label("New Tables"),
        EntitySetName = logicalName + "s",
        Ownership = OwnershipType.UserOwned,
        IsCustomEntity = true
    };

    /// <summary>Rewrites the fixture view's fetchxml as escaped text or CDATA, then sets it from the model.</summary>
    private static byte[] WriteViewWithFetchXml(bool cdata, string newLine)
    {
        var path = CopyFixture(CrlfBomPath);
        try
        {
            var viewPath = Path.Combine(path, "Entities", "lab_warehouseitem", "SavedQueries", "{bb01fb09-4170-4450-a3d5-5e320048ecb2}.xml");
            var text = File.ReadAllText(viewPath);
            var start = text.IndexOf("<fetchxml>", StringComparison.Ordinal) + "<fetchxml>".Length;
            var end = text.IndexOf("</fetchxml>", StringComparison.Ordinal);
            const string fetch = "<fetch><entity name=\"lab_warehouseitem\" /></fetch>";
            var content = cdata ? $"<![CDATA[{fetch}]]>" : System.Security.SecurityElement.Escape(fetch);
            File.WriteAllText(viewPath, text[..start] + content + text[end..], new System.Text.UTF8Encoding(true));

            var workspace = new XmlWorkspaceReader().Load(path);
            var view = Assert.Single(workspace.GetComponents(SolutionComponentTypes.SavedQuery));
            view.FetchXml = string.Join(newLine, "<fetch>", "  <entity name=\"lab_warehouseitem\" />", "</fetch>");
            new XmlWorkspaceWriter().Write(workspace, path);

            return File.ReadAllBytes(viewPath);
        }
        finally
        {
            if (Directory.Exists(path)) Directory.Delete(path, true);
        }
    }

    private static void AssertCrlfWithBom(byte[] bytes)
    {
        Assert.True(bytes.Length > 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF, "Expected a UTF-8 BOM.");
        var text = System.Text.Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
        Assert.Contains("\r\n", text);
        Assert.DoesNotContain("\n", text.Replace("\r\n", string.Empty));
        Assert.DoesNotContain("\r", text.Replace("\r\n", string.Empty));
    }

    private static string CopyFixture(string source)
    {
        var target = Path.Combine(Path.GetTempPath(), $"roundtrip-fixture-{Guid.NewGuid():N}");
        foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
        {
            var destination = Path.Combine(target, Path.GetRelativePath(source, file));
            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            File.Copy(file, destination);
        }

        return target;
    }

    /// <summary>Copies a fixture and rewrites every XML file in it with the given line break and BOM.</summary>
    private static string CopyFixture(string source, string newLine, bool withBom)
    {
        var target = CopyFixture(source);
        foreach (var file in Directory.EnumerateFiles(target, "*.xml", SearchOption.AllDirectories))
        {
            var text = File.ReadAllText(file).Replace("\r\n", "\n").Replace("\n", newLine);
            File.WriteAllText(file, text, new System.Text.UTF8Encoding(withBom));
        }

        return target;
    }

    private static void WriteMinimalEntityWorkspace(string path, string solutionName, string entityDisplayName)
    {
        Directory.CreateDirectory(Path.Combine(path, "Other"));
        Directory.CreateDirectory(Path.Combine(path, "Entities", "account"));
        File.WriteAllText(Path.Combine(path, "Other", "Solution.xml"),
            $$"""
            <?xml version="1.0" encoding="utf-8"?>
            <ImportExportXml>
              <SolutionManifest>
                <UniqueName>{{solutionName}}</UniqueName>
                <Version>1.0</Version>
                <Managed>0</Managed>
                <Publisher>
                  <UniqueName>test</UniqueName>
                  <CustomizationPrefix>test</CustomizationPrefix>
                </Publisher>
                <RootComponents>
                  <RootComponent type="1" schemaName="account" behavior="2" />
                </RootComponents>
              </SolutionManifest>
            </ImportExportXml>
            """);
        File.WriteAllText(Path.Combine(path, "Entities", "account", "Entity.xml"),
            $$"""
            <?xml version="1.0" encoding="utf-8"?>
            <Entity>
              <EntityInfo>
                <entity Name="account">
                  <EntitySetName>accounts</EntitySetName>
                  <LocalizedNames><LocalizedName description="{{entityDisplayName}}" languagecode="1033" /></LocalizedNames>
                  <LocalizedCollectionNames><LocalizedCollectionName description="Accounts" languagecode="1033" /></LocalizedCollectionNames>
                  <attributes />
                </entity>
              </EntityInfo>
            </Entity>
            """);
    }
}
