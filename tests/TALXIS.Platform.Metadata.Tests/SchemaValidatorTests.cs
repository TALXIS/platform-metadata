using System.Xml.Linq;
using TALXIS.Platform.Metadata.Validation;

namespace TALXIS.Platform.Metadata.Tests;

public class SchemaValidatorTests
{
    private readonly SchemaValidator _validator = new();

    // Entity.xsd requires <Name OriginalName="..." LocalizedName="...">value</Name> (minOccurs=1).
    // EntityInfo and everything else is optional.
    private const string ValidEntityXml = """
        <?xml version="1.0" encoding="utf-8"?>
        <Entity xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance">
          <Name OriginalName="test_entity" LocalizedName="Test Entity">test_entity</Name>
          <EntityInfo>
            <entity Name="test_entity">
              <LocalizedNames>
                <LocalizedName description="Test" languagecode="1033" />
              </LocalizedNames>
              <LocalizedCollectionNames>
                <LocalizedCollectionName description="Tests" languagecode="1033" />
              </LocalizedCollectionNames>
              <Descriptions>
                <Description description="" languagecode="1033" />
              </Descriptions>
              <attributes />
              <EntitySetName>test_entities</EntitySetName>
            </entity>
          </EntityInfo>
        </Entity>
        """;

    private const string ValidSolutionXml = """
        <?xml version="1.0" encoding="utf-8"?>
        <ImportExportXml version="9.2" SolutionPackageVersion="9.2" languagecode="1033">
          <SolutionManifest>
            <UniqueName>TestSolution</UniqueName>
            <LocalizedNames>
              <LocalizedName description="Test Solution" languagecode="1033" />
            </LocalizedNames>
            <Descriptions></Descriptions>
            <Version>1.0.0.0</Version>
            <Managed>0</Managed>
            <Publisher>
              <UniqueName>test</UniqueName>
              <LocalizedNames>
                <LocalizedName description="Test Publisher" languagecode="1033" />
              </LocalizedNames>
              <Descriptions>
                <Description description="" languagecode="1033" />
              </Descriptions>
              <EMailAddress />
              <SupportingWebsiteUrl />
              <CustomizationPrefix>test</CustomizationPrefix>
              <CustomizationOptionValuePrefix>10000</CustomizationOptionValuePrefix>
              <Addresses>
                <Address>
                  <AddressNumber>1</AddressNumber>
                  <AddressTypeCode>1</AddressTypeCode>
                </Address>
              </Addresses>
            </Publisher>
            <RootComponents />
            <MissingDependencies />
          </SolutionManifest>
        </ImportExportXml>
        """;

    [Fact]
    public void ValidEntityXml_PassesValidation()
    {
        var doc = XDocument.Parse(ValidEntityXml);
        var results = _validator.ValidateXml(doc, "Entity.xml");

        Assert.Empty(results);
    }

    [Fact]
    public void InvalidEntityXml_MissingRequiredElement_FailsValidation()
    {
        // Missing required <Name> element
        var xml = """
            <?xml version="1.0" encoding="utf-8"?>
            <Entity xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance">
              <EntityInfo>
                <entity Name="test_entity">
                  <attributes />
                </entity>
              </EntityInfo>
            </Entity>
            """;

        var doc = XDocument.Parse(xml);
        var results = _validator.ValidateXml(doc, "Entity.xml");

        Assert.NotEmpty(results);
        Assert.Contains(results, r => r.Severity == ValidationSeverity.Error);
    }

    [Fact]
    public void ValidationResult_ContainsFilePathAndMessage()
    {
        var xml = """
            <?xml version="1.0" encoding="utf-8"?>
            <Entity xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance">
              <UnknownElement>bad</UnknownElement>
            </Entity>
            """;

        var doc = XDocument.Parse(xml);
        var results = _validator.ValidateXml(doc, "src/Entities/Entity.xml");

        Assert.NotEmpty(results);
        var first = results[0];
        Assert.Equal("src/Entities/Entity.xml", first.FilePath);
        Assert.False(string.IsNullOrWhiteSpace(first.Message));
    }

    [Fact]
    public void MultipleErrors_AllCollected()
    {
        // Solution.xsd uses xs:sequence — wrong element order and wrong types
        // produce separate validation events
        var xml = """
            <?xml version="1.0" encoding="utf-8"?>
            <ImportExportXml>
              <SolutionManifest>
                <UniqueName>!!!INVALID!!!</UniqueName>
                <LocalizedNames />
                <Descriptions />
                <Version>1.0</Version>
                <Managed>999</Managed>
                <Publisher>
                  <UniqueName>!!!ALSO INVALID!!!</UniqueName>
                  <LocalizedNames />
                  <Descriptions />
                  <EMailAddress />
                  <SupportingWebsiteUrl />
                  <CustomizationPrefix>x</CustomizationPrefix>
                  <CustomizationOptionValuePrefix>10000</CustomizationOptionValuePrefix>
                  <Addresses />
                </Publisher>
                <RootComponents />
              </SolutionManifest>
            </ImportExportXml>
            """;

        var doc = XDocument.Parse(xml);
        var results = _validator.ValidateXml(doc, "Solution.xml");

        Assert.True(results.Count > 1, $"Expected multiple errors but got {results.Count}: {string.Join("; ", results.Select(r => r.Message))}");
    }

    [Fact]
    public void ValidSolutionXml_PassesValidation()
    {
        var doc = XDocument.Parse(ValidSolutionXml);
        var results = _validator.ValidateXml(doc, "Solution.xml");

        Assert.Empty(results);
    }

    [Fact]
    public void ResidualCustomizationsXml_PassesValidation()
    {
        var xml = """
            <?xml version="1.0" encoding="utf-8"?>
            <ImportExportXml xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance">
              <Entities />
              <Roles />
              <Workflows />
              <FieldSecurityProfiles />
              <Templates />
              <EntityMaps />
              <EntityRelationships />
              <OrganizationSettings />
              <optionsets />
              <CustomControls />
              <SolutionPluginAssemblies />
              <EntityDataProviders />
              <Languages>
                <Language>1033</Language>
              </Languages>
            </ImportExportXml>
            """;

        var doc = XDocument.Parse(xml);
        var results = _validator.ValidateXml(doc, "Customizations.xml");

        var errors = results.Where(r => r.Severity == ValidationSeverity.Error).ToList();
        Assert.Empty(errors);
    }

    [Fact]
    public void SolutionXml_MissingDependencyWithAlternateKeyAttributes_ProducesNoErrorsOrWarnings()
    {
        var xml = ValidSolutionXml.Replace("<MissingDependencies />", """
            <MissingDependencies>
                  <MissingDependency>
                    <Required type="SettingDefinition" displayName="AppChannel" solution="msdyn_AppFrameworkInfraExtensions (1.0.0.27)" id.uniquename="AppChannel" />
                    <Dependent type="AppSetting" displayName="AppChannel" id.parentappmoduleid.uniquename="test_app" id.settingdefinitionid.uniquename="AppChannel" />
                  </MissingDependency>
                </MissingDependencies>
            """);

        var doc = XDocument.Parse(xml);
        var results = _validator.ValidateXml(doc, "Solution.xml");

        Assert.Empty(results);
    }

    [Fact]
    public void CustomizationsXml_WithConnectionReferences_ProducesNoErrorsOrWarnings()
    {
        var xml = """
            <?xml version="1.0" encoding="utf-8"?>
            <ImportExportXml xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance">
              <connectionreferences>
                <connectionreference connectionreferencelogicalname="ntg_sharedcommondataserviceforapps_dataverse">
                  <connectionreferencedisplayname>Common Data Service (current environment)</connectionreferencedisplayname>
                  <connectorid>/providers/Microsoft.PowerApps/apis/shared_commondataserviceforapps</connectorid>
                  <iscustomizable>1</iscustomizable>
                  <statecode>0</statecode>
                  <statuscode>1</statuscode>
                </connectionreference>
                <connectionreference connectionreferencelogicalname="ntg_sharedcustomconnector_execution">
                  <connectionreferencedisplayname>Custom connector</connectionreferencedisplayname>
                  <connectorid>/providers/Microsoft.PowerApps/apis/shared_ntg-5fcustom-5fconnector</connectorid>
                  <customconnectorid>
                    <connectorid>459eb939-4dec-4a58-9959-3595796a1ea9</connectorid>
                  </customconnectorid>
                  <description>Used by the execution flows</description>
                  <iscustomizable>1</iscustomizable>
                  <promptingbehavior>0</promptingbehavior>
                  <statecode>0</statecode>
                  <statuscode>1</statuscode>
                </connectionreference>
              </connectionreferences>
              <Languages>
                <Language>1033</Language>
              </Languages>
            </ImportExportXml>
            """;

        var doc = XDocument.Parse(xml);
        var results = _validator.ValidateXml(doc, "Customizations.xml");

        Assert.Empty(results);
    }

    [Fact]
    public void CustomizationsXml_WithAIModels_ProducesNoErrors()
    {
        // Dataverse exports AI Builder prompts inline in customizations.xml, between EntityDataProviders and Languages.
        var xml = """
            <?xml version="1.0" encoding="utf-8"?>
            <ImportExportXml xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance">
              <EntityDataProviders />
              <AIModels>
                <AIModel>
                  <msdyn_aimodelid>{185d6793-8d6a-423c-b3f9-c7ee32fce974}</msdyn_aimodelid>
                  <msdyn_name>Classifier - Email case needed</msdyn_name>
                  <msdyn_templateid>{edfdb190-3791-45d8-9a6c-8f90a37c278a}</msdyn_templateid>
                  <statecode>1</statecode>
                  <statuscode>1</statuscode>
                  <IsCustomizable>1</IsCustomizable>
                  <AIConfigurations>
                    <AIConfiguration>
                      <msdyn_aiconfigurationid>{70a72ace-bc3d-45dd-9e66-0d35ec81aa25}</msdyn_aiconfigurationid>
                      <msdyn_majoriterationnumber>2</msdyn_majoriterationnumber>
                    </AIConfiguration>
                  </AIConfigurations>
                </AIModel>
              </AIModels>
              <Languages>
                <Language>1033</Language>
              </Languages>
            </ImportExportXml>
            """;

        var doc = XDocument.Parse(xml);
        var results = _validator.ValidateXml(doc, "Customizations.xml");

        Assert.DoesNotContain(results, r => r.Severity == ValidationSeverity.Error);
    }

    [Fact]
    public void CustomizationsXml_ConnectionReferenceWithoutLogicalName_FailsValidation()
    {
        var xml = """
            <?xml version="1.0" encoding="utf-8"?>
            <ImportExportXml xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance">
              <connectionreferences>
                <connectionreference>
                  <connectorid>/providers/Microsoft.PowerApps/apis/shared_commondataserviceforapps</connectorid>
                </connectionreference>
              </connectionreferences>
            </ImportExportXml>
            """;

        var doc = XDocument.Parse(xml);
        var results = _validator.ValidateXml(doc, "Customizations.xml");

        Assert.Contains(results, r => r.Severity == ValidationSeverity.Error && r.Message.Contains("connectionreferencelogicalname"));
    }

    [Fact]
    public void CustomControlDataXml_PassesValidation()
    {
        var xml = """
            <?xml version="1.0" encoding="utf-8"?>
            <CustomControl xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance">
              <Name>fx_Fx.SampleControl</Name>
              <FileName>/Controls/fx_Fx.SampleControl/ControlManifest.xml</FileName>
            </CustomControl>
            """;

        var doc = XDocument.Parse(xml);
        var results = _validator.ValidateXml(doc, "Controls/fx_Fx.SampleControl/ControlManifest.xml.data.xml");

        Assert.Empty(results);
    }

    [Fact]
    public void CustomControlDataXml_WithoutName_FailsValidation()
    {
        var xml = """
            <?xml version="1.0" encoding="utf-8"?>
            <CustomControl>
              <FileName>/Controls/fx_Fx.SampleControl/ControlManifest.xml</FileName>
            </CustomControl>
            """;

        var doc = XDocument.Parse(xml);
        var results = _validator.ValidateXml(doc, "Controls/fx_Fx.SampleControl/ControlManifest.xml.data.xml");

        Assert.Contains(results, r => r.Severity == ValidationSeverity.Error);
    }

    [Fact]
    public void SkeletalRelationshipXml_PassesValidation()
    {
        var xml = """
            <?xml version="1.0" encoding="utf-8"?>
            <EntityRelationships xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance">
              <EntityRelationship Name="test_relationship" />
            </EntityRelationships>
            """;

        var doc = XDocument.Parse(xml);
        var results = _validator.ValidateXml(doc, "Relationships.xml");

        var errors = results.Where(r => r.Severity == ValidationSeverity.Error).ToList();
        Assert.Empty(errors);
    }

    [Fact]
    public void SdkMessageProcessingStep_RealFormat_PassesValidation()
    {
        var xml = """
            <?xml version="1.0" encoding="utf-8"?>
            <SdkMessageProcessingStep Name="Test: Create of entity" SdkMessageProcessingStepId="{8972dfad-506c-45b8-a6fa-83747f170734}" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance">
              <SdkMessageId>9ebdbb1b-ea3e-db11-86a7-000a3a5473e8</SdkMessageId>
              <PluginTypeName>Plugins.Test, TestAssembly, Version=1.0.0.0, Culture=neutral, PublicKeyToken=abc123</PluginTypeName>
              <PrimaryEntity>test_entity</PrimaryEntity>
              <PluginTypeId>c7d1ad26-47c5-4774-99b1-aa6203d1a169</PluginTypeId>
              <AsyncAutoDelete>0</AsyncAutoDelete>
              <FilteringAttributes></FilteringAttributes>
              <InvocationSource>0</InvocationSource>
              <Mode>0</Mode>
              <Rank>1</Rank>
              <EventHandlerTypeCode>4602</EventHandlerTypeCode>
              <Stage>10</Stage>
              <IsCustomizable>1</IsCustomizable>
              <IsHidden>0</IsHidden>
              <SupportedDeployment>0</SupportedDeployment>
              <IntroducedVersion>1.0</IntroducedVersion>
              <SdkMessageProcessingStepImages />
            </SdkMessageProcessingStep>
            """;

        var doc = XDocument.Parse(xml);
        var results = _validator.ValidateXml(doc, "SdkMessageProcessingStep.xml");

        var errors = results.Where(r => r.Severity == ValidationSeverity.Error).ToList();
        Assert.Empty(errors);
    }

    [Fact]
    public void AppModule_WithAppSettings_PassesValidation()
    {
        var xml = """
            <?xml version="1.0" encoding="utf-8"?>
            <AppModule>
              <UniqueName>test_app</UniqueName>
              <IntroducedVersion>1.0</IntroducedVersion>
              <WebResourceId>953b9fac-1e5e-e611-80d6-00155ded156f</WebResourceId>
              <statecode>0</statecode>
              <statuscode>1</statuscode>
              <FormFactor>1</FormFactor>
              <ClientType>4</ClientType>
              <AppModuleComponents>
                <AppModuleComponent type="1" schemaName="test_entity" />
              </AppModuleComponents>
              <LocalizedNames>
                <LocalizedName description="Test App" languagecode="1033" />
              </LocalizedNames>
              <appsettings>
                <appsetting settingdefinitionid.uniquename="AppChannel">
                  <iscustomizable>1</iscustomizable>
                  <value>1</value>
                </appsetting>
              </appsettings>
            </AppModule>
            """;

        var doc = XDocument.Parse(xml);
        var results = _validator.ValidateXml(doc, "AppModule.xml");

        var errors = results.Where(r => r.Severity == ValidationSeverity.Error).ToList();
        Assert.Empty(errors);
    }

    [Fact]
    public void ValidateSampleRepo_AllSolutions()
    {
        var basePath = Path.Combine(AppContext.BaseDirectory, "TestData");
        if (!Directory.Exists(basePath)) return;

        var solutions = new[] { "Solutions.DataModel", "Solutions.UI", "Solutions.Logic", "Solutions.Security" };
        var allErrors = new List<ValidationResult>();

        foreach (var solution in solutions)
        {
            var solutionPath = Path.Combine(basePath, solution);
            if (!Directory.Exists(solutionPath)) continue;

            foreach (var xmlFile in Directory.EnumerateFiles(solutionPath, "*.xml", SearchOption.AllDirectories))
            {
                allErrors.AddRange(_validator.ValidateFile(xmlFile));
            }
        }

        var errors = allErrors.Where(r => r.Severity == ValidationSeverity.Error).ToList();
        Assert.Empty(errors);
    }



    [Fact]
    public void EnvironmentVariable_WithApiId_PassesValidation()
    {
        var xml = """
            <?xml version="1.0" encoding="utf-8"?>
            <environmentvariabledefinition schemaname="tp_SomeVar">
              <displayname default="Some Var">
                <label description="Some Var" languagecode="1033" />
              </displayname>
              <introducedversion>1.0</introducedversion>
              <iscustomizable>1</iscustomizable>
              <isrequired>0</isrequired>
              <type>100000000</type>
              <apiid>some-api-id</apiid>
            </environmentvariabledefinition>
            """;

        var doc = XDocument.Parse(xml);
        var results = _validator.ValidateXml(doc, "EnvironmentVariable.xml");

        var errors = results.Where(r => r.Severity == ValidationSeverity.Error).ToList();
        Assert.Empty(errors);
    }

    // Mirrors the customapi.xml emitted by the pp-api-endpoint template / SolutionPackager.
    [Fact]
    public void CustomApi_GeneratedFormat_ProducesNoErrorsOrWarnings()
    {
        var xml = """
            <?xml version="1.0" encoding="utf-8"?>
            <customapi uniquename="example_customapiexamplename">
              <allowedcustomprocessingsteptype>0</allowedcustomprocessingsteptype>
              <bindingtype>0</bindingtype>
              <boundentitylogicalname />
              <description default="customapiexampledescription">
                <label description="customapiexampledescription" languagecode="1033" />
              </description>
              <displayname default="customapiexampledisplayname">
                <label description="customapiexampledisplayname" languagecode="1033" />
              </displayname>
              <executeprivilegename />
              <iscustomizable>1</iscustomizable>
              <isfunction>0</isfunction>
              <isprivate>0</isprivate>
              <name>example_customapiexamplename</name>
              <plugintypeid />
              <workflowsdkstepenabled>0</workflowsdkstepenabled>
            </customapi>
            """;

        var doc = XDocument.Parse(xml);
        var results = _validator.ValidateXml(doc, "customapi.xml");

        // Issue #77: generated Custom API metadata must validate without schema-info noise.
        Assert.Empty(results);
    }

    [Fact]
    public void CustomApiRequestParameter_GeneratedFormat_ProducesNoErrorsOrWarnings()
    {
        var xml = """
            <?xml version="1.0" encoding="utf-8"?>
            <customapirequestparameter uniquename="StringParameter">
              <description default="The StringParameter request parameter for customapiexampledisplayname">
                <label description="The StringParameter request parameter for customapiexampledisplayname" languagecode="1033" />
              </description>
              <displayname default="StringParameter">
                <label description="StringParameter" languagecode="1033" />
              </displayname>
              <iscustomizable>0</iscustomizable>
              <isoptional>0</isoptional>
              <logicalentityname />
              <name>example_customapiexamplename.StringParameter</name>
              <type>10</type>
            </customapirequestparameter>
            """;

        var doc = XDocument.Parse(xml);
        var results = _validator.ValidateXml(doc, "customapirequestparameter.xml");

        Assert.Empty(results);
    }

    [Fact]
    public void CustomApiResponseProperty_GeneratedFormat_ProducesNoErrorsOrWarnings()
    {
        var xml = """
            <?xml version="1.0" encoding="utf-8"?>
            <customapiresponseproperty uniquename="StringProperty">
              <description default="The StringProperty response property for customapiexampledisplayname">
                <label description="The StringProperty response property for customapiexampledisplayname" languagecode="1033" />
              </description>
              <displayname default="StringProperty">
                <label description="StringProperty" languagecode="1033" />
              </displayname>
              <iscustomizable>0</iscustomizable>
              <logicalentityname />
              <name>example_customapiexamplename.StringProperty</name>
              <type>10</type>
            </customapiresponseproperty>
            """;

        var doc = XDocument.Parse(xml);
        var results = _validator.ValidateXml(doc, "customapiresponseproperty.xml");

        Assert.Empty(results);
    }

    [Fact]
    public void PluginType_WithDuplicateWorkflowActivityGroupName_PassesValidation()
    {
        var xml = """
            <?xml version="1.0" encoding="utf-8"?>
            <PluginAssembly FullName="Test.Assembly, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null">
              <PluginTypes>
                <PluginType AssemblyQualifiedName="Test.Workflow, Test.Assembly">
                  <FriendlyName>Test Workflow</FriendlyName>
                  <WorkflowActivityGroupName>Test Group</WorkflowActivityGroupName>
                  <WorkflowActivityGroupName>Test Group</WorkflowActivityGroupName>
                </PluginType>
              </PluginTypes>
            </PluginAssembly>
            """;

        var doc = XDocument.Parse(xml);
        var results = _validator.ValidateXml(doc, "PluginAssembly.xml");

        var errors = results.Where(r => r.Severity == ValidationSeverity.Error).ToList();
        Assert.Empty(errors);
    }

    [Fact]
    public void Descriptions_WithDisplayname_PassesValidation()
    {
        var xml = """
            <?xml version="1.0" encoding="utf-8"?>
            <Entity xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance">
              <Name OriginalName="test_entity" LocalizedName="Test Entity">test_entity</Name>
              <EntityInfo>
                <entity Name="test_entity">
                  <Descriptions>
                    <Description description="Test" languagecode="1033" />
                    <displayname description="Test Name" languagecode="1033" />
                  </Descriptions>
                  <attributes />
                  <EntitySetName>test_entities</EntitySetName>
                </entity>
              </EntityInfo>
            </Entity>
            """;

        var doc = XDocument.Parse(xml);
        var results = _validator.ValidateXml(doc, "Entity.xml");

        var errors = results.Where(r => r.Severity == ValidationSeverity.Error).ToList();
        Assert.Empty(errors);
    }

    [Fact]
    public void ResidualCustomizations_WithRibbonDiffXmlAndDashboards_PassesValidation()
    {
        var xml = """
            <?xml version="1.0" encoding="utf-8"?>
            <ImportExportXml xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance">
              <Entities />
              <Roles />
              <Workflows />
              <RibbonDiffXml />
              <Dashboards />
              <AppModuleSiteMaps />
              <AppModules />
              <Languages>
                <Language>1033</Language>
              </Languages>
            </ImportExportXml>
            """;

        var doc = XDocument.Parse(xml);
        var results = _validator.ValidateXml(doc, "Customizations.xml");

        var errors = results.Where(r => r.Severity == ValidationSeverity.Error).ToList();
        Assert.Empty(errors);
    }

    [Fact]
    public void FormCell_WithContentTypeAndTypeAttributes_PassesValidation()
    {
        var xml = """
            <?xml version="1.0" encoding="utf-8"?>
            <forms>
              <systemform>
                <formid>{12345678-1234-1234-1234-123456789012}</formid>
                <form>
                  <tabs>
                    <tab name="general" id="{00000000-0000-0000-0000-000000000001}">
                      <columns>
                        <column width="100%">
                          <sections>
                            <section name="sec" columns="1">
                              <rows>
                                <row>
                                  <cell id="{00000000-0000-0000-0000-000000000002}" contenttype="cardSections" type="something">
                                    <control id="field1" classid="{00000000-0000-0000-0000-000000000003}" datafieldname="field1" />
                                  </cell>
                                </row>
                              </rows>
                            </section>
                          </sections>
                        </column>
                      </columns>
                    </tab>
                  </tabs>
                </form>
              </systemform>
            </forms>
            """;

        var doc = XDocument.Parse(xml);
        var results = _validator.ValidateXml(doc, "SystemForms.xml");

        var errors = results.Where(r => r.Severity == ValidationSeverity.Error).ToList();
        Assert.Empty(errors);
    }

    [Fact]
    public void FormTab_WithContentTypeAttribute_PassesValidation()
    {
        var xml = """
            <?xml version="1.0" encoding="utf-8"?>
            <forms>
              <systemform>
                <formid>{12345678-1234-1234-1234-123456789012}</formid>
                <form>
                  <tabs>
                    <tab name="voucherstab" id="{00000000-0000-0000-0000-000000000001}" contenttype="singleComponent" showlabel="true">
                      <columns>
                        <column width="100%">
                          <sections>
                            <section name="sec" columns="1">
                              <rows />
                            </section>
                          </sections>
                        </column>
                      </columns>
                    </tab>
                  </tabs>
                </form>
              </systemform>
            </forms>
            """;

        var doc = XDocument.Parse(xml);
        var results = _validator.ValidateXml(doc, "SystemForms.xml");

        var errors = results.Where(r => r.Severity == ValidationSeverity.Error).ToList();
        Assert.Empty(errors);
    }

    [Fact]
    public void Forms_WithTypeAttribute_PassesValidation()
    {
        var xml = """
            <?xml version="1.0" encoding="utf-8"?>
            <forms type="card">
              <systemform>
                <formid>{12345678-1234-1234-1234-123456789012}</formid>
                <form>
                  <tabs>
                    <tab name="general" id="{00000000-0000-0000-0000-000000000001}">
                      <columns>
                        <column width="100%">
                          <sections>
                            <section name="sec" columns="1">
                              <rows />
                            </section>
                          </sections>
                        </column>
                      </columns>
                    </tab>
                  </tabs>
                </form>
              </systemform>
            </forms>
            """;

        var doc = XDocument.Parse(xml);
        var results = _validator.ValidateXml(doc, "SystemForms.xml");

        var errors = results.Where(r => r.Severity == ValidationSeverity.Error).ToList();
        Assert.Empty(errors);
    }

    [Fact]
    public void Connector_RootElement_PassesValidation()
    {
        var xml = """
            <?xml version="1.0" encoding="utf-8"?>
            <Connector xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance">
              <connectorid>12896af7-da5f-4734-b86a-48d95997ca31</connectorid>
              <description>ComposeLine</description>
              <displayname>ntg_composeoutputlinetxt</displayname>
              <name>ntg_ntg-5fcomposeoutputlinetxt</name>
              <connectortype>1</connectortype>
            </Connector>
            """;

        var doc = XDocument.Parse(xml);
        var results = _validator.ValidateXml(doc, "Connector.xml");

        var errors = results.Where(r => r.Severity == ValidationSeverity.Error).ToList();
        Assert.Empty(errors);
    }

    [Fact]
    public void EnvironmentVariable_WithParameterKey_PassesValidation()
    {
        var xml = """
            <?xml version="1.0" encoding="utf-8"?>
            <environmentvariabledefinition schemaname="tp_SomeVar">
              <displayname default="Some Var">
                <label description="Some Var" languagecode="1033" />
              </displayname>
              <introducedversion>1.0</introducedversion>
              <iscustomizable>1</iscustomizable>
              <isrequired>0</isrequired>
              <type>100000000</type>
              <parameterkey>dataset</parameterkey>
            </environmentvariabledefinition>
            """;

        var doc = XDocument.Parse(xml);
        var results = _validator.ValidateXml(doc, "EnvironmentVariable.xml");

        var errors = results.Where(r => r.Severity == ValidationSeverity.Error).ToList();
        Assert.Empty(errors);
    }

    [Fact]
    public void Descriptions_WithMixedOrder_PassesValidation()
    {
        var xml = """
            <?xml version="1.0" encoding="utf-8"?>
            <Entity xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance">
              <Name OriginalName="test_entity" LocalizedName="Test Entity">test_entity</Name>
              <EntityInfo>
                <entity Name="test_entity">
                  <Descriptions>
                    <displayname description="Test Name" languagecode="1033" />
                    <Description description="Test" languagecode="1033" />
                    <displayname description="Another Name" languagecode="1029" />
                  </Descriptions>
                  <attributes />
                  <EntitySetName>test_entities</EntitySetName>
                </entity>
              </EntityInfo>
            </Entity>
            """;

        var doc = XDocument.Parse(xml);
        var results = _validator.ValidateXml(doc, "Entity.xml");

        var errors = results.Where(r => r.Severity == ValidationSeverity.Error).ToList();
        Assert.Empty(errors);
    }

    [Fact]
    public void AppModule_WithUniquenameAndSettingDefinitionId_PassesValidation()
    {
        var xml = """
            <?xml version="1.0" encoding="utf-8"?>
            <AppModule>
              <UniqueName>test_app</UniqueName>
              <IntroducedVersion>1.0</IntroducedVersion>
              <WebResourceId>953b9fac-1e5e-e611-80d6-00155ded156f</WebResourceId>
              <AppModuleComponents>
                <AppModuleComponent type="1" schemaName="test_entity" />
              </AppModuleComponents>
              <LocalizedNames>
                <LocalizedName description="Test App" languagecode="1033" />
              </LocalizedNames>
              <appsettings>
                <appsetting uniquename="test_AllowNotifications">
                  <iscustomizable>1</iscustomizable>
                  <settingdefinitionid>
                    <uniquename>AllowNotificationsEarlyAccess</uniquename>
                  </settingdefinitionid>
                  <value>true</value>
                </appsetting>
              </appsettings>
            </AppModule>
            """;

        var doc = XDocument.Parse(xml);
        var results = _validator.ValidateXml(doc, "AppModule.xml");

        var errors = results.Where(r => r.Severity == ValidationSeverity.Error).ToList();
        Assert.Empty(errors);
    }

    [Fact]
    public void FieldSecurityProfile_WithCanReadUnmasked_PassesValidation()
    {
        // CanReadUnmasked is a valid FieldPermission element (column masking feature).
        var xml = """
            <?xml version="1.0" encoding="utf-8"?>
            <FieldSecurityProfiles xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance">
              <FieldSecurityProfile name="Test" fieldsecurityprofileid="{67560be0-fd60-ee11-8df0-000d3adf7d8e}">
                <FieldPermissions>
                  <FieldPermission>
                    <EntityName>pba_projekt</EntityName>
                    <AttributeName>pba_field</AttributeName>
                    <CanRead>4</CanRead>
                    <CanUpdate>0</CanUpdate>
                    <CanCreate>0</CanCreate>
                    <CanReadUnmasked>0</CanReadUnmasked>
                  </FieldPermission>
                </FieldPermissions>
              </FieldSecurityProfile>
            </FieldSecurityProfiles>
            """;

        var doc = XDocument.Parse(xml);
        var results = _validator.ValidateXml(doc, "FieldSecurityProfiles.xml");

        var errors = results.Where(r => r.Severity == ValidationSeverity.Error).ToList();
        Assert.Empty(errors);
    }

    [Fact]
    public void Customizations_WithImageConfigs_PassesValidation()
    {
        // EntityImageConfigs / AttributeImageConfigs appear when an entity has an image/file column.
        var xml = """
            <?xml version="1.0" encoding="utf-8"?>
            <ImportExportXml xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance">
              <Entities />
              <EntityImageConfigs>
                <EntityImageConfig>
                  <parententitylogicalname>pba_nahlasenechyby</parententitylogicalname>
                  <primaryimageattribute>pba_screenshot</primaryimageattribute>
                </EntityImageConfig>
              </EntityImageConfigs>
              <AttributeImageConfigs>
                <AttributeImageConfig>
                  <attributelogicalname>pba_screenshot</attributelogicalname>
                  <parententitylogicalname>pba_nahlasenechyby</parententitylogicalname>
                  <canstorefullimage>1</canstorefullimage>
                </AttributeImageConfig>
              </AttributeImageConfigs>
              <Languages>
                <Language>1033</Language>
              </Languages>
            </ImportExportXml>
            """;

        var doc = XDocument.Parse(xml);
        var results = _validator.ValidateXml(doc, "Customizations.xml");

        var errors = results.Where(r => r.Severity == ValidationSeverity.Error).ToList();
        Assert.Empty(errors);
        // The image-config elements must be fully modeled — no "could not find
        // schema information" warnings for them or their children.
        Assert.DoesNotContain(results, r =>
            r.Severity == ValidationSeverity.Warning &&
            (r.Message.Contains("ImageConfig") || r.Message.Contains("primaryimageattribute")
             || r.Message.Contains("attributelogicalname") || r.Message.Contains("canstorefullimage")
             || r.Message.Contains("parententitylogicalname")));
    }

    [Fact]
    public void OptionSet_StateAndStatus_WithIsHidden_PassesValidation()
    {
        // IsHidden is valid on statecode <state> and statuscode <status> values.
        var xml = """
            <?xml version="1.0" encoding="utf-8"?>
            <optionset Name="pba_test_statecode">
              <OptionSetType>state</OptionSetType>
              <states>
                <state value="0" defaultstatus="1" invariantname="Active" IsHidden="0">
                  <labels>
                    <label description="Active" languagecode="1033" />
                  </labels>
                </state>
              </states>
              <statuses>
                <status value="1" state="0" IsHidden="0">
                  <labels>
                    <label description="Active" languagecode="1033" />
                  </labels>
                </status>
              </statuses>
            </optionset>
            """;

        var doc = XDocument.Parse(xml);
        var results = _validator.ValidateXml(doc, "OptionSet.xml");

        var errors = results.Where(r => r.Severity == ValidationSeverity.Error).ToList();
        Assert.Empty(errors);
    }

    [Fact]
    public void UndeclaredRootElement_ReportsSingleNoSchemaWarning()
    {
        var doc = XDocument.Parse("""
            <tst_unknown>
              <tst_child>1</tst_child>
            </tst_unknown>
            """);

        var results = _validator.ValidateXml(doc, "tst_unknown.xml");

        var result = Assert.Single(results);
        Assert.Equal(ValidationSeverity.Warning, result.Severity);
        Assert.Equal(ValidationDiagnostics.SchemaNotFound, result.Code);
        Assert.Contains("tst_unknown", result.Message);
    }

    private const string ValidSolutionComponentConfigurationsXml = """
        <solutioncomponentconfigurations>
          <solutioncomponentconfiguration entityid.logicalname="tst_widget">
            <allowexportkeywithoutprefix>0</allowexportkeywithoutprefix>
            <fileformat>0</fileformat>
            <filescope>1</filescope>
            <invokesubstitution>0</invokesubstitution>
            <iscustomizable>0</iscustomizable>
            <isdisplayable>1</isdisplayable>
            <isonetoonechildcomponent>0</isonetoonechildcomponent>
            <issoftdeleteenabled>0</issoftdeleteenabled>
            <isversioningenabled>0</isversioningenabled>
            <keepactivecustomizationafterconversion>0</keepactivecustomizationafterconversion>
            <name>tst_widget</name>
            <statecode>0</statecode>
            <statuscode>1</statuscode>
          </solutioncomponentconfiguration>
          <solutioncomponentconfiguration entityid.logicalname="tst_gadget">
            <fileformat>1</fileformat>
            <filescope>2</filescope>
            <iscustomizable>1</iscustomizable>
            <name>tst_gadget</name>
          </solutioncomponentconfiguration>
        </solutioncomponentconfigurations>
        """;

    [Fact]
    public void SolutionComponentConfigurations_ExportFormat_PassesValidation()
    {
        var doc = XDocument.Parse(ValidSolutionComponentConfigurationsXml);

        var results = _validator.ValidateXml(doc, "solutioncomponentconfigurations.xml");

        Assert.Empty(results);
    }

    [Fact]
    public void EntityKey_WithIsSynchronousAndIsExportKey_PassesValidation()
    {
        // Solution-aware tables export their export key with IsExportKey; IsSynchronous also
        // appears on plain keys. Element order matches a Dataverse export.
        var xml = """
            <?xml version="1.0" encoding="utf-8"?>
            <Entity xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance">
              <Name OriginalName="test_widget" LocalizedName="Widget">test_widget</Name>
              <EntityInfo>
                <entity Name="test_widget">
                  <attributes />
                  <EntitySetName>test_widgets</EntitySetName>
                  <EntityKeys>
                    <EntityKey>
                      <Name>test_unique_name</Name>
                      <LogicalName>test_unique_name</LogicalName>
                      <IntroducedVersion>1.0.0.0</IntroducedVersion>
                      <IsSynchronous>1</IsSynchronous>
                      <IsExportKey>1</IsExportKey>
                      <IsCustomizable>1</IsCustomizable>
                      <EntityKeyAttributes>
                        <AttributeName>test_unique_name</AttributeName>
                      </EntityKeyAttributes>
                      <displaynames>
                        <displayname description="Unique name" languagecode="1033" />
                      </displaynames>
                    </EntityKey>
                  </EntityKeys>
                  <IsSolutionAware>1</IsSolutionAware>
                </entity>
              </EntityInfo>
            </Entity>
            """;

        var doc = XDocument.Parse(xml);
        var results = _validator.ValidateXml(doc, "Entity.xml");

        Assert.Empty(results);
    }

    [Theory]
    [InlineData("<isdisplayble>1</isdisplayble>", "isdisplayble")]
    [InlineData("<filescope>3</filescope>", "filescope")]
    [InlineData("<fileformat>2</fileformat>", "fileformat")]
    [InlineData("<issoftdeleteenabled>true</issoftdeleteenabled>", "issoftdeleteenabled")]
    public void SolutionComponentConfigurations_InvalidColumn_FailsValidation(string column, string expectedInMessage)
    {
        var doc = XDocument.Parse($"""
            <solutioncomponentconfigurations>
              <solutioncomponentconfiguration entityid.logicalname="tst_widget">
                {column}
                <name>tst_widget</name>
              </solutioncomponentconfiguration>
            </solutioncomponentconfigurations>
            """);

        var results = _validator.ValidateXml(doc, "solutioncomponentconfigurations.xml");

        Assert.Contains(results, r => r.Severity == ValidationSeverity.Error && r.Message.Contains(expectedInMessage));
    }

    [Fact]
    public void SolutionComponentConfigurations_MissingEntityReference_FailsValidation()
    {
        var doc = XDocument.Parse("""
            <solutioncomponentconfigurations>
              <solutioncomponentconfiguration>
                <name>tst_widget</name>
              </solutioncomponentconfiguration>
            </solutioncomponentconfigurations>
            """);

        var results = _validator.ValidateXml(doc, "solutioncomponentconfigurations.xml");

        Assert.Contains(results, r => r.Severity == ValidationSeverity.Error && r.Message.Contains("entityid.logicalname"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void SolutionComponentConfigurations_BlankEntityReference_FailsValidation(string logicalName)
    {
        var doc = XDocument.Parse($"""
            <solutioncomponentconfigurations>
              <solutioncomponentconfiguration entityid.logicalname="{logicalName}">
                <name>tst_widget</name>
              </solutioncomponentconfiguration>
            </solutioncomponentconfigurations>
            """);

        var results = _validator.ValidateXml(doc, "solutioncomponentconfigurations.xml");

        Assert.Contains(results, r => r.Severity == ValidationSeverity.Error && r.Message.Contains("entityid.logicalname"));
    }

    [Fact]
    public void EntityKey_WithNonBooleanIsExportKey_FailsValidation()
    {
        var xml = """
            <?xml version="1.0" encoding="utf-8"?>
            <Entity xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance">
              <Name OriginalName="test_widget" LocalizedName="Widget">test_widget</Name>
              <EntityInfo>
                <entity Name="test_widget">
                  <attributes />
                  <EntityKeys>
                    <EntityKey>
                      <Name>test_unique_name</Name>
                      <IsExportKey>yes</IsExportKey>
                      <EntityKeyAttributes>
                        <AttributeName>test_unique_name</AttributeName>
                      </EntityKeyAttributes>
                    </EntityKey>
                  </EntityKeys>
                </entity>
              </EntityInfo>
            </Entity>
            """;

        var doc = XDocument.Parse(xml);
        var results = _validator.ValidateXml(doc, "Entity.xml");

        Assert.Contains(results, r => r.Severity == ValidationSeverity.Error && r.Message.Contains("IsExportKey"));
    }

    private static XDocument OneToManyRelationship(string extraElements) => XDocument.Parse($"""
        <EntityRelationships xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance">
          <EntityRelationship Name="lk_udpp_fileexplorerconfiguration_createdby">
            <EntityRelationshipType>OneToMany</EntityRelationshipType>
            <IsCustomizable>1</IsCustomizable>
            <IntroducedVersion>1.0.0.0</IntroducedVersion>
            <IsHierarchical>0</IsHierarchical>
            <ReferencingEntityName>udpp_FileExplorerConfiguration</ReferencingEntityName>
            <ReferencedEntityName>SystemUser</ReferencedEntityName>
            {extraElements}
            <CascadeAssign>NoCascade</CascadeAssign>
            <CascadeDelete>NoCascade</CascadeDelete>
            <CascadeArchive>NoCascade</CascadeArchive>
            <CascadeReparent>NoCascade</CascadeReparent>
            <CascadeShare>NoCascade</CascadeShare>
            <CascadeUnshare>NoCascade</CascadeUnshare>
            <ReferencingAttributeName>CreatedBy</ReferencingAttributeName>
          </EntityRelationship>
        </EntityRelationships>
        """);

    [Theory]
    [InlineData("<RelationshipBehavior>None</RelationshipBehavior>")]
    [InlineData("<RelationshipBehavior>Append, Pointer</RelationshipBehavior>")]
    [InlineData("<RelationshipBehavior>ParentChild</RelationshipBehavior><RelationType>ParentChild</RelationType>")]
    [InlineData("<RelationType>Append|Pointer</RelationType>")]
    public void Relationship_WithRelationshipBehavior_PassesValidation(string extraElements)
    {
        // Exports of solution-aware tables write the relationship's RelationshipTypes flags.
        var results = _validator.ValidateXml(OneToManyRelationship(extraElements), "SystemUser.xml");

        Assert.Empty(results);
    }

    [Theory]
    [InlineData("<RelationshipBehavior>Parental</RelationshipBehavior>", "RelationshipBehavior")]
    [InlineData("<RelationshipBehavior>Append|Pointer</RelationshipBehavior>", "RelationshipBehavior")]
    [InlineData("<RelationType>Append, Pointer</RelationType>", "RelationType")]
    public void Relationship_WithUnknownRelationshipBehavior_FailsValidation(string extraElements, string expectedInMessage)
    {
        var results = _validator.ValidateXml(OneToManyRelationship(extraElements), "SystemUser.xml");

        Assert.Contains(results, r => r.Severity == ValidationSeverity.Error && r.Message.Contains(expectedInMessage));
    }

    private static XDocument RibbonWithCustomRule(string customRule) => XDocument.Parse($"""
        <RibbonDiffXml>
          <CustomActions />
          <Templates>
            <RibbonTemplates Id="Mscrm.Templates" />
          </Templates>
          <CommandDefinitions />
          <RuleDefinitions>
            <TabDisplayRules />
            <DisplayRules />
            <EnableRules>
              <EnableRule Id="loadlibrary">
                {customRule}
              </EnableRule>
            </EnableRules>
          </RuleDefinitions>
          <LocLabels />
        </RibbonDiffXml>
        """);

    [Fact]
    public void RibbonCustomRule_WithLibraryOnly_PassesValidation()
    {
        // Ribbons load a script library this way without calling a function; the platform imports it.
        var results = _validator.ValidateXml(RibbonWithCustomRule("""<CustomRule Library="$webresource:talxis_tokenmanagement.js" Default="false" />"""), "RibbonCustomization.xml");

        Assert.Empty(results);
    }

    [Fact]
    public void RibbonCustomRule_WithoutLibrary_FailsValidation()
    {
        var results = _validator.ValidateXml(RibbonWithCustomRule("""<CustomRule FunctionName="Load" Default="false" />"""), "RibbonCustomization.xml");

        Assert.Contains(results, r => r.Severity == ValidationSeverity.Error && r.Message.Contains("Library"));
    }

    [Fact]
    public void ManagedForm_WithSolutionActionOnLibraryAndNavigation_PassesValidation()
    {
        // Managed form exports mark the library and the navigation a layer adds with solutionaction.
        var xml = """
            <?xml version="1.0" encoding="utf-8"?>
            <forms>
              <systemform>
                <formid>{12345678-1234-1234-1234-123456789012}</formid>
                <form>
                  <tabs>
                    <tab name="general" id="{00000000-0000-0000-0000-000000000001}">
                      <columns>
                        <column width="100%">
                          <sections>
                            <section name="sec" columns="1">
                              <rows />
                            </section>
                          </sections>
                        </column>
                      </columns>
                    </tab>
                  </tabs>
                  <formLibraries>
                    <Library name="talxis_bootstrapappsdefault.js" libraryUniqueId="{9f5a0287-76f7-4523-ac03-4757f913de81}" solutionaction="Added" />
                  </formLibraries>
                  <Navigation solutionaction="Added">
                    <NavBar></NavBar>
                  </Navigation>
                </form>
              </systemform>
            </forms>
            """;

        var results = _validator.ValidateXml(XDocument.Parse(xml), "{12345678-1234-1234-1234-123456789012}_managed.xml");

        Assert.DoesNotContain(results, r => r.Severity == ValidationSeverity.Error);
    }

    [Fact]
    public void ManagedForm_WithMisspelledSolutionAction_FailsValidation()
    {
        var xml = """
            <?xml version="1.0" encoding="utf-8"?>
            <forms>
              <systemform>
                <formid>{12345678-1234-1234-1234-123456789012}</formid>
                <form>
                  <tabs>
                    <tab name="general" id="{00000000-0000-0000-0000-000000000001}">
                      <columns>
                        <column width="100%">
                          <sections>
                            <section name="sec" columns="1">
                              <rows />
                            </section>
                          </sections>
                        </column>
                      </columns>
                    </tab>
                  </tabs>
                  <formLibraries>
                    <Library name="talxis_bootstrapappsdefault.js" libraryUniqueId="{9f5a0287-76f7-4523-ac03-4757f913de81}" solutionAction="Added" />
                  </formLibraries>
                </form>
              </systemform>
            </forms>
            """;

        var results = _validator.ValidateXml(XDocument.Parse(xml), "{12345678-1234-1234-1234-123456789012}_managed.xml");

        var error = Assert.Single(results, r => r.Severity == ValidationSeverity.Error);
        Assert.Contains("solutionAction", error.Message);
    }
}
