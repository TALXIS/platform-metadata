using TALXIS.Platform.Metadata;
using TALXIS.Platform.Metadata.Components;
using TALXIS.Platform.Metadata.Merging;
using TALXIS.Platform.Metadata.Serialization.Xml;

namespace TALXIS.Platform.Metadata.Tests;

public class ExpandedReaderTests
{
    private const string MinimalSolutionXml =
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
        """;

    private static string CreateTempDir() =>
        Path.Combine(Path.GetTempPath(), $"expanded-test-{Guid.NewGuid():N}");

    private static IEnumerable<FlowDefinitionMetadata> Flows(Workspace workspace) =>
        workspace.GetComponents(SolutionComponentTypes.Workflow).Select(w => w.FlowDefinition).OfType<FlowDefinitionMetadata>();

    // A cloud flow's definition belongs to its workflow; the workflow is found by unique name.
    private static void WriteWorkflowFor(string flowFile)
    {
        var name = Path.GetFileNameWithoutExtension(flowFile);
        File.WriteAllText(Path.Combine(Path.GetDirectoryName(flowFile)!, name + ".data.xml"),
            $"<Workflow WorkflowId=\"{{{Guid.NewGuid()}}}\"><Category>5</Category><UniqueName>{name}</UniqueName></Workflow>");
    }

    private static void WriteSolution(string dir)
    {
        Directory.CreateDirectory(Path.Combine(dir, "Other"));
        File.WriteAllText(Path.Combine(dir, "Other", "Solution.xml"), MinimalSolutionXml);
    }

    [Fact]
    public void LoadForms_ParsesFormMetadata()
    {
        var dir = CreateTempDir();
        try
        {
            WriteSolution(dir);
            var formDir = Path.Combine(dir, "Entities", "test_entity", "FormXml", "main");
            Directory.CreateDirectory(formDir);
            File.WriteAllText(Path.Combine(formDir, "{a1b2c3d4-0000-0000-0000-000000000001}.xml"),
                """
                <?xml version="1.0" encoding="utf-8"?>
                <forms>
                  <systemform>
                    <formid>{a1b2c3d4-0000-0000-0000-000000000001}</formid>
                    <IntroducedVersion>1.0.0.0</IntroducedVersion>
                    <FormPresentation>1</FormPresentation>
                    <FormActivationState>1</FormActivationState>
                    <LocalizedNames>
                      <LocalizedName description="Main Form" languagecode="1033" />
                    </LocalizedNames>
                    <Descriptions>
                      <Description description="Primary form" languagecode="1033" />
                    </Descriptions>
                  </systemform>
                </forms>
                """);

            var workspace = new XmlWorkspaceReader().Load(dir);

            Assert.Single(workspace.GetComponents(SolutionComponentTypes.SystemForm));
            var form = workspace.GetComponents(SolutionComponentTypes.SystemForm)[0];
            Assert.Equal("{a1b2c3d4-0000-0000-0000-000000000001}", form.FormId);
            Assert.Equal("main", form.FormType);
            Assert.Equal("test_entity", form.EntityLogicalName);
            Assert.Equal("Main Form", form.DisplayName.Default);
            Assert.Equal(1, form.FormPresentation);
            Assert.Equal(1, form.FormActivationState);
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact]
    public void LoadForms_PrefersManagedVariantWhenBothExist()
    {
        var dir = CreateTempDir();
        try
        {
            WriteSolution(dir);
            var formDir = Path.Combine(dir, "Entities", "test_entity", "FormXml", "main");
            Directory.CreateDirectory(formDir);

            File.WriteAllText(Path.Combine(formDir, "{a1b2c3d4-0000-0000-0000-000000000001}.xml"),
                """
                <?xml version="1.0" encoding="utf-8"?>
                <forms>
                  <systemform>
                    <formid>{a1b2c3d4-0000-0000-0000-000000000001}</formid>
                    <LocalizedNames>
                      <LocalizedName description="Base Form" languagecode="1033" />
                    </LocalizedNames>
                  </systemform>
                </forms>
                """);
            File.WriteAllText(Path.Combine(formDir, "{a1b2c3d4-0000-0000-0000-000000000001}_managed.xml"),
                """
                <?xml version="1.0" encoding="utf-8"?>
                <forms>
                  <systemform>
                    <formid>{a1b2c3d4-0000-0000-0000-000000000001}</formid>
                    <LocalizedNames>
                      <LocalizedName description="Managed Form" languagecode="1033" />
                    </LocalizedNames>
                  </systemform>
                </forms>
                """);

            var workspace = new XmlWorkspaceReader().Load(dir);

            Assert.Single(workspace.GetComponents(SolutionComponentTypes.SystemForm));
            Assert.Equal("Managed Form", workspace.GetComponents(SolutionComponentTypes.SystemForm)[0].DisplayName.Default);
            Assert.EndsWith("_managed.xml", workspace.GetComponents(SolutionComponentTypes.SystemForm)[0].Source!.FilePath, StringComparison.OrdinalIgnoreCase);
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact]
    public void LoadForms_SetsSourceLocationToSystemFormElement()
    {
        var dir = CreateTempDir();
        try
        {
            WriteSolution(dir);
            var formDir = Path.Combine(dir, "Entities", "test_entity", "FormXml", "main");
            Directory.CreateDirectory(formDir);

            var formFile = Path.Combine(formDir, "{a1b2c3d4-0000-0000-0000-000000000001}.xml");
            File.WriteAllText(formFile, string.Join(Environment.NewLine, new[]
            {
                "<?xml version=\"1.0\" encoding=\"utf-8\"?>",
                "<forms>",
                "  <systemform>",
                "    <formid>{a1b2c3d4-0000-0000-0000-000000000001}</formid>",
                "    <IntroducedVersion>1.0.0.0</IntroducedVersion>",
                "    <FormPresentation>1</FormPresentation>",
                "    <FormActivationState>1</FormActivationState>",
                "  </systemform>",
                "</forms>"
            }));

            var workspace = new XmlWorkspaceReader().Load(dir);

            Assert.Equal(new SourceLocation(formFile, 3, 4), workspace.GetComponents(SolutionComponentTypes.SystemForm)[0].Source);
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact]
    public void LoadViews_ParsesSavedQueryMetadata()
    {
        var dir = CreateTempDir();
        try
        {
            WriteSolution(dir);
            var viewsDir = Path.Combine(dir, "Entities", "test_entity", "SavedQueries");
            Directory.CreateDirectory(viewsDir);
            File.WriteAllText(Path.Combine(viewsDir, "{b1b2c3d4-0000-0000-0000-000000000002}.xml"),
                """
                <?xml version="1.0" encoding="utf-8"?>
                <savedqueries>
                  <savedquery>
                    <savedqueryid>{b1b2c3d4-0000-0000-0000-000000000002}</savedqueryid>
                    <querytype>0</querytype>
                    <isdefault>1</isdefault>
                    <IntroducedVersion>1.0.0.0</IntroducedVersion>
                    <fetchxml><![CDATA[<fetch><entity name="test_entity"><attribute name="test_name" /></entity></fetch>]]></fetchxml>
                    <layoutxml><![CDATA[<grid><row><cell name="test_name" width="200" /></row></grid>]]></layoutxml>
                    <LocalizedNames>
                      <LocalizedName description="Active Records" languagecode="1033" />
                    </LocalizedNames>
                    <Descriptions>
                      <Description description="View of active records" languagecode="1033" />
                    </Descriptions>
                  </savedquery>
                </savedqueries>
                """);

            var workspace = new XmlWorkspaceReader().Load(dir);

            Assert.Single(workspace.GetComponents(SolutionComponentTypes.SavedQuery));
            var view = workspace.GetComponents(SolutionComponentTypes.SavedQuery)[0];
            Assert.Equal("{b1b2c3d4-0000-0000-0000-000000000002}", view.SavedQueryId);
            Assert.Equal(0, view.QueryType);
            Assert.True(view.IsDefault);
            Assert.Equal("test_entity", view.EntityLogicalName);
            Assert.Equal("Active Records", view.DisplayName.Default);
            Assert.Contains("test_entity", view.FetchXml);
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact]
    public void LoadWebResources_ParsesWebResourceMetadata()
    {
        var dir = CreateTempDir();
        try
        {
            WriteSolution(dir);
            var wrDir = Path.Combine(dir, "WebResources");
            Directory.CreateDirectory(wrDir);
            File.WriteAllText(Path.Combine(wrDir, "test_resource.data.xml"),
                """
                <?xml version="1.0" encoding="utf-8"?>
                <WebResource>
                  <WebResourceId>{c1b2c3d4-0000-0000-0000-000000000003}</WebResourceId>
                  <Name>test_resource.js</Name>
                  <DisplayName>Test Resource</DisplayName>
                  <WebResourceType>3</WebResourceType>
                  <IntroducedVersion>1.0.0.0</IntroducedVersion>
                  <IsCustomizable>1</IsCustomizable>
                  <CanBeDeleted>1</CanBeDeleted>
                  <IsHidden>0</IsHidden>
                  <IsEnabledForMobileClient>0</IsEnabledForMobileClient>
                </WebResource>
                """);

            var workspace = new XmlWorkspaceReader().Load(dir);

            Assert.Single(workspace.GetComponents(SolutionComponentTypes.WebResource));
            var wr = workspace.GetComponents(SolutionComponentTypes.WebResource)[0];
            Assert.Equal("{c1b2c3d4-0000-0000-0000-000000000003}", wr.WebResourceId);
            Assert.Equal("test_resource.js", wr.Name);
            Assert.Equal("Test Resource", wr.DisplayName.Default);
            Assert.Equal(3, wr.WebResourceType);
            Assert.True(wr.IsCustomizable);
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact]
    public void LoadWorkflows_ParsesWorkflowMetadata()
    {
        var dir = CreateTempDir();
        try
        {
            WriteSolution(dir);
            var wfDir = Path.Combine(dir, "Workflows");
            Directory.CreateDirectory(wfDir);
            File.WriteAllText(Path.Combine(wfDir, "test-d1b2c3d4-0000-0000-0000-000000000004.xaml.data.xml"),
                """
                <?xml version="1.0" encoding="utf-8"?>
                <Workflow WorkflowId="{d1b2c3d4-0000-0000-0000-000000000004}">
                  <Category>0</Category>
                  <Type>1</Type>
                  <PrimaryEntity>test_entity</PrimaryEntity>
                  <Mode>0</Mode>
                  <Scope>1</Scope>
                  <UniqueName>test_workflow</UniqueName>
                  <IntroducedVersion>1.0.0.0</IntroducedVersion>
                  <IsCustomizable>1</IsCustomizable>
                  <TriggerOnCreate>1</TriggerOnCreate>
                  <TriggerOnDelete>0</TriggerOnDelete>
                  <OnDemand>0</OnDemand>
                  <LocalizedNames>
                    <LocalizedName description="Test Workflow" languagecode="1033" />
                  </LocalizedNames>
                </Workflow>
                """);

            var workspace = new XmlWorkspaceReader().Load(dir);

            Assert.Single(workspace.GetComponents(SolutionComponentTypes.Workflow));
            var wf = workspace.GetComponents(SolutionComponentTypes.Workflow)[0];
            Assert.Equal("{d1b2c3d4-0000-0000-0000-000000000004}", wf.WorkflowId);
            Assert.Equal(0, wf.Category);
            Assert.Equal("test_entity", wf.PrimaryEntity);
            Assert.Equal("Test Workflow", wf.DisplayName.Default);
            Assert.True(wf.TriggerOnCreate);
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact]
    public void LoadFlowDefinitions_ParsesJsonAndAttachesToWorkflow()
    {
        var dir = CreateTempDir();
        try
        {
            WriteSolution(dir);
            var workflowsDir = Path.Combine(dir, "Workflows");
            Directory.CreateDirectory(workflowsDir);

            File.WriteAllText(Path.Combine(workflowsDir, "test_flow.data.xml"),
                """
                <?xml version="1.0" encoding="utf-8"?>
                <Workflow WorkflowId="{d1b2c3d4-0000-0000-0000-000000000004}">
                  <Category>5</Category>
                  <Type>1</Type>
                  <PrimaryEntity>test_entity</PrimaryEntity>
                  <UniqueName>test_flow</UniqueName>
                  <IntroducedVersion>1.0.0.0</IntroducedVersion>
                  <IsCustomizable>1</IsCustomizable>
                  <LocalizedNames>
                    <LocalizedName description="Test Flow" languagecode="1033" />
                  </LocalizedNames>
                </Workflow>
                """);

            var flowFile = Path.Combine(workflowsDir, "test_flow.json");
            File.WriteAllText(flowFile, string.Join(Environment.NewLine, new[]
            {
                "{",
                "  \"properties\": {",
                "    \"connectionReferences\": {",
                "      \"shared_commondataserviceforapps\": {",
                "        \"api\": {",
                "          \"id\": \"/providers/Microsoft.PowerApps/apis/shared_commondataserviceforapps\"",
                "        },",
                "        \"connection\": {",
                "          \"connectionReferenceLogicalName\": \"tp_sharedcommondataserviceforapps\"",
                "        },",
                "        \"connectionName\": \"shared-commondataserviceforapps-1\"",
                "      }",
                "    },",
                "    \"definition\": {",
                "      \"$schema\": \"https://schema.management.azure.com/providers/Microsoft.Logic/schemas/2016-06-01/workflowdefinition.json#\",",
                "      \"contentVersion\": \"1.0.0.0\",",
                "      \"triggers\": {",
                "        \"When_a_row_is_added\": {",
                "          \"type\": \"OpenApiConnection\"",
                "        }",
                "      },",
                "      \"actions\": {",
                "        \"Compose\": {",
                "          \"type\": \"Compose\"",
                "        }",
                "      }",
                "    }",
                "  },",
                "  \"schemaVersion\": \"1.0.0.0\"",
                "}"
            }));

            var workspace = new XmlWorkspaceReader().Load(dir);

            var flow = Assert.Single(Flows(workspace));
            Assert.Equal("Workflows" + Path.DirectorySeparatorChar + "test_flow.json", flow.FilePath);
            Assert.Equal("1.0.0.0", flow.SchemaVersion);
            Assert.Equal("1.0.0.0", flow.ContentVersion);
            Assert.Equal(new SourceLocation(flowFile, 1, 1), flow.Source);
            Assert.Single(flow.ConnectionReferences);
            Assert.Equal(new SourceLocation(flowFile, 4, 40), flow.ConnectionReferences[0].Source);
            Assert.Single(flow.Triggers);
            Assert.Equal(new SourceLocation(flowFile, 18, 30), flow.Triggers[0].Source);
            Assert.Single(flow.Actions);
            Assert.Equal(new SourceLocation(flowFile, 23, 18), flow.Actions[0].Source);
            Assert.Same(flow, workspace.GetComponents(SolutionComponentTypes.Workflow)[0].FlowDefinition);
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact]
    public void LoadFlowDefinitions_ParsesNestedActionsAndDerivedReferences()
    {
        var dir = CreateTempDir();
        try
        {
            WriteSolution(dir);
            var workflowsDir = Path.Combine(dir, "Workflows");
            Directory.CreateDirectory(workflowsDir);

            var flowFile = Path.Combine(workflowsDir, "nested_flow.json");
            WriteWorkflowFor(flowFile);
            File.WriteAllText(flowFile, """
                {
                  "properties": {
                    "connectionReferences": {
                      "shared_commondataserviceforapps": {
                        "api": {
                          "id": "/providers/Microsoft.PowerApps/apis/shared_commondataserviceforapps"
                        },
                        "connection": {
                          "connectionReferenceLogicalName": "tp_sharedcommondataserviceforapps"
                        }
                      }
                    },
                    "definition": {
                      "$schema": "https://schema.management.azure.com/providers/Microsoft.Logic/schemas/2016-06-01/workflowdefinition.json#",
                      "contentVersion": "1.0.0.0",
                      "triggers": {
                        "Request": {
                          "type": "Request"
                        }
                      },
                      "actions": {
                        "Scope": {
                          "type": "Scope",
                          "actions": {
                            "Get_row": {
                              "type": "OpenApiConnection",
                              "inputs": {
                                "host": {
                                  "operationId": "GetItem",
                                  "connectionReferenceName": "shared_commondataserviceforapps"
                                }
                              }
                            },
                            "Compose": {
                              "type": "Compose",
                              "inputs": "@outputs('Get_row')",
                              "runAfter": {
                                "Get_row": [
                                  "Succeeded"
                                ]
                              }
                            }
                          }
                        },
                        "Condition": {
                          "type": "If",
                          "expression": "@equals(parameters('enabled'), true)",
                          "actions": {
                            "When_true": {
                              "type": "Compose",
                              "inputs": "@triggerBody()"
                            }
                          },
                          "else": {
                            "actions": {
                              "When_false": {
                                "type": "Terminate"
                              }
                            }
                          }
                        },
                        "Switch": {
                          "type": "Switch",
                          "expression": "@variables('status')",
                          "runAfter": {
                            "Condition": [
                              "Succeeded"
                            ]
                          },
                          "cases": {
                            "CaseA": {
                              "actions": {
                                "Case_action": {
                                  "type": "Compose",
                                  "inputs": "@items('Apply_to_each')"
                                }
                              }
                            }
                          },
                          "default": {
                            "actions": {
                              "Default_action": {
                                "type": "Compose",
                                "inputs": "@triggerOutputs()"
                              }
                            }
                          }
                        }
                      }
                    }
                  }
                }
                """);

            var workspace = new XmlWorkspaceReader().Load(dir);

            var flow = Assert.Single(Flows(workspace));
            Assert.Empty(workspace.Diagnostics);
            Assert.Equal(10, flow.EnumerateNodes().Count());

            var scope = Assert.Single(flow.Actions, a => a.Name == "Scope");
            Assert.Equal("properties.definition.actions.Scope", scope.JsonPath);
            Assert.Equal(2, scope.Children.Count);
            Assert.Empty(scope.ExpressionReferences);

            var getRow = Assert.Single(scope.Children, a => a.Name == "Get_row");
            Assert.Equal("GetItem", getRow.OperationId);
            Assert.Equal("shared_commondataserviceforapps", Assert.Single(getRow.ConnectionReferenceNames));

            var compose = Assert.Single(scope.Children, a => a.Name == "Compose");
            Assert.Equal("Get_row", Assert.Single(compose.RunAfter).TargetName);
            Assert.Contains(compose.ExpressionReferences, r => r.Kind == "outputs" && r.Name == "Get_row");

            var condition = Assert.Single(flow.Actions, a => a.Name == "Condition");
            Assert.Contains(condition.ExpressionReferences, r => r.Kind == "parameters" && r.Name == "enabled");
            Assert.DoesNotContain(condition.ExpressionReferences, r => r.Kind == "triggerBody");
            Assert.Contains(condition.Children, c => c.Name == "When_true" && c.ContainerPath == "actions");
            Assert.Contains(condition.Children, c => c.Name == "When_false" && c.BranchName == "else");

            var @switch = Assert.Single(flow.Actions, a => a.Name == "Switch");
            Assert.Equal("Condition", Assert.Single(@switch.RunAfter).TargetName);
            Assert.Contains(@switch.ExpressionReferences, r => r.Kind == "variables" && r.Name == "status");
            Assert.DoesNotContain(@switch.ExpressionReferences, r => r.Kind == "items" || r.Kind == "triggerOutputs");
            Assert.Contains(@switch.Children, c => c.Name == "Case_action" && c.BranchName == "CaseA");
            Assert.Contains(@switch.Children, c => c.Name == "Default_action" && c.BranchName == "default");
            Assert.Contains(@switch.Children.SelectMany(c => c.ExpressionReferences), r => r.Kind == "triggerOutputs");
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact]
    public void LoadFlowDefinitions_ReportsLongNodeDescriptions()
    {
        var dir = CreateTempDir();
        try
        {
            WriteSolution(dir);
            var workflowsDir = Path.Combine(dir, "Workflows");
            Directory.CreateDirectory(workflowsDir);

            var longDescription = new string('x', 300);
            var okDescription = new string('y', 256);
            var flowFile = Path.Combine(workflowsDir, "long_description.json");
            WriteWorkflowFor(flowFile);
            File.WriteAllText(flowFile, $$"""
                {
                  "properties": {
                    "connectionReferences": {},
                    "definition": {
                      "triggers": {
                        "Request": {
                          "type": "Request",
                          "description": "{{okDescription}}"
                        }
                      },
                      "actions": {
                        "Scope": {
                          "type": "Scope",
                          "actions": {
                            "Compose": {
                              "type": "Compose",
                              "description": "{{longDescription}}"
                            }
                          }
                        }
                      }
                    }
                  }
                }
                """);

            var workspace = new XmlWorkspaceReader().Load(dir);

            var flow = Assert.Single(Flows(workspace));
            var diagnostic = Assert.Single(workspace.Diagnostics, d => d.Code == "FLOW011");
            Assert.Equal(DiagnosticSeverity.Error, diagnostic.Severity);
            Assert.Contains("'Compose'", diagnostic.Message);
            Assert.True(diagnostic.Location!.Line > 0);

            var compose = Assert.Single(Assert.Single(flow.Actions, a => a.Name == "Scope").Children);
            Assert.Equal(longDescription, compose.Description);
            Assert.Equal(okDescription, Assert.Single(flow.Triggers).Description);
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact]
    public void LoadFlowDefinitions_ReportsFlowDiagnosticsForBrokenReferences()
    {
        var dir = CreateTempDir();
        try
        {
            WriteSolution(dir);
            var workflowsDir = Path.Combine(dir, "Workflows");
            Directory.CreateDirectory(workflowsDir);

            var flowFile = Path.Combine(workflowsDir, "broken_references.json");
            WriteWorkflowFor(flowFile);
            File.WriteAllText(flowFile, """
                {
                  "properties": {
                    "connectionReferences": {},
                    "definition": {
                      "triggers": {
                        "Request": {
                          "type": "Request"
                        }
                      },
                      "actions": {
                        "Get_row": {
                          "type": "OpenApiConnection",
                          "inputs": {
                            "host": {
                              "connectionReferenceName": "missing_connection"
                            }
                          }
                        },
                        "Compose": {
                          "type": "Compose",
                          "runAfter": {
                            "Missing_action": [
                              "Succeeded"
                            ]
                          }
                        }
                      }
                    }
                  }
                }
                """);

            var workspace = new XmlWorkspaceReader().Load(dir);

            var flow = Assert.Single(Flows(workspace));
            Assert.Contains(workspace.Diagnostics, f => f.Code == "FLOW010" && f.Message.Contains("'missing_connection'") && f.Location!.Line > 0 && f.Location.Column > 0);
            Assert.Contains(workspace.Diagnostics, f => f.Code == "FLOW009" && f.Message.Contains("'Missing_action'") && f.Location!.Line > 0 && f.Location.Column > 0);
            Assert.All(workspace.Diagnostics, f => Assert.Equal(flowFile, f.Location!.FilePath));
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact]
    public void LoadFlowDefinitions_AttachesWorkflowByJsonFileName()
    {
        var dir = CreateTempDir();
        try
        {
            WriteSolution(dir);
            var workflowsDir = Path.Combine(dir, "Workflows");
            Directory.CreateDirectory(workflowsDir);

            File.WriteAllText(Path.Combine(workflowsDir, "logical_flow.data.xml"),
                """
                <?xml version="1.0" encoding="utf-8"?>
                <Workflow WorkflowId="{d1b2c3d4-0000-0000-0000-000000000004}">
                  <Category>5</Category>
                  <Type>1</Type>
                  <UniqueName>logical_flow</UniqueName>
                  <JsonFileName>exported-file-name.json</JsonFileName>
                </Workflow>
                """);

            File.WriteAllText(Path.Combine(workflowsDir, "exported-file-name.json"),
                """
                {
                  "properties": {
                    "connectionReferences": {},
                    "definition": {
                      "triggers": {
                        "Request": {
                          "type": "Request"
                        }
                      },
                      "actions": {}
                    }
                  }
                }
                """);

            var workspace = new XmlWorkspaceReader().Load(dir);

            var flow = Assert.Single(Flows(workspace));
            Assert.Same(flow, Assert.Single(workspace.GetComponents(SolutionComponentTypes.Workflow)).FlowDefinition);
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact]
    public void LoadFlowDefinitions_RunAfterToMalformedSiblingReportsUnresolvedDependency()
    {
        var dir = CreateTempDir();
        try
        {
            WriteSolution(dir);
            var workflowsDir = Path.Combine(dir, "Workflows");
            Directory.CreateDirectory(workflowsDir);

            var flowFile = Path.Combine(workflowsDir, "malformed_sibling.json");
            WriteWorkflowFor(flowFile);
            File.WriteAllText(flowFile, """
                {
                  "properties": {
                    "connectionReferences": {},
                    "definition": {
                      "triggers": {
                        "Request": {
                          "type": "Request"
                        }
                      },
                      "actions": {
                        "Malformed": true,
                        "Compose": {
                          "type": "Compose",
                          "runAfter": {
                            "Malformed": [
                              "Succeeded"
                            ]
                          }
                        }
                      }
                    }
                  }
                }
                """);

            var workspace = new XmlWorkspaceReader().Load(dir);

            var flow = Assert.Single(Flows(workspace));
            Assert.Contains(workspace.Diagnostics, f => f.Code == "FLOW006" && f.Message.Contains("'Malformed'"));
            Assert.Contains(workspace.Diagnostics, f => f.Code == "FLOW009" && f.Message.Contains("'Malformed'"));
            Assert.All(workspace.Diagnostics, f => Assert.Equal(flowFile, f.Location!.FilePath));
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact]
    public void LoadPluginAssemblies_ParsesWithPluginTypes()
    {
        var dir = CreateTempDir();
        try
        {
            WriteSolution(dir);
            var pluginsDir = Path.Combine(dir, "PluginAssemblies");
            Directory.CreateDirectory(pluginsDir);
            File.WriteAllText(Path.Combine(pluginsDir, "Test.dll.data.xml"),
                """
                <?xml version="1.0" encoding="utf-8"?>
                <PluginAssembly PluginAssemblyId="{e1b2c3d4-0000-0000-0000-000000000005}" FullName="Test, Version=1.0.0.0">
                  <IsolationMode>2</IsolationMode>
                  <SourceType>0</SourceType>
                  <IntroducedVersion>1.0.0.0</IntroducedVersion>
                  <PluginTypes>
                    <PluginType PluginTypeId="{f1b2c3d4-0000-0000-0000-000000000006}" Name="Test.Plugins.OnCreate">
                      <FriendlyName>On Create</FriendlyName>
                      <TypeName>Test.Plugins.OnCreate</TypeName>
                    </PluginType>
                  </PluginTypes>
                </PluginAssembly>
                """);

            var workspace = new XmlWorkspaceReader().Load(dir);

            Assert.Single(workspace.GetComponents(SolutionComponentTypes.PluginAssembly));
            var asm = workspace.GetComponents(SolutionComponentTypes.PluginAssembly)[0];
            Assert.Equal("{e1b2c3d4-0000-0000-0000-000000000005}", asm.PluginAssemblyId);
            Assert.Equal(2, asm.IsolationMode);
            Assert.Single(asm.PluginTypes);
            Assert.Equal("{f1b2c3d4-0000-0000-0000-000000000006}", asm.PluginTypes[0].PluginTypeId);
            Assert.Equal("Test.Plugins.OnCreate", asm.PluginTypes[0].TypeName);
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact]
    public void LoadSdkMessageProcessingSteps_ParsesStepMetadata()
    {
        var dir = CreateTempDir();
        try
        {
            WriteSolution(dir);
            var stepsDir = Path.Combine(dir, "SdkMessageProcessingSteps");
            Directory.CreateDirectory(stepsDir);
            File.WriteAllText(Path.Combine(stepsDir, "{01020304-0000-0000-0000-000000000007}.xml"),
                """
                <?xml version="1.0" encoding="utf-8"?>
                <SdkMessageProcessingStep SdkMessageProcessingStepId="{01020304-0000-0000-0000-000000000007}" Name="Test.OnCreate: Create of test_entity">
                  <SdkMessageId>{11111111-1111-1111-1111-111111111111}</SdkMessageId>
                  <PluginTypeName>Test.Plugins.OnCreate</PluginTypeName>
                  <PluginTypeId>{f1b2c3d4-0000-0000-0000-000000000006}</PluginTypeId>
                  <Stage>20</Stage>
                  <Mode>0</Mode>
                  <Rank>1</Rank>
                  <IntroducedVersion>1.0.0.0</IntroducedVersion>
                  <IsCustomizable>1</IsCustomizable>
                  <IsHidden>0</IsHidden>
                </SdkMessageProcessingStep>
                """);

            var workspace = new XmlWorkspaceReader().Load(dir);

            Assert.Single(workspace.GetComponents(SolutionComponentTypes.SdkMessageProcessingStep));
            var step = workspace.GetComponents(SolutionComponentTypes.SdkMessageProcessingStep)[0];
            Assert.Equal("{01020304-0000-0000-0000-000000000007}", step.SdkMessageProcessingStepId);
            Assert.Equal(20, step.Stage);
            Assert.Equal(0, step.Mode);
            Assert.Equal("Test.Plugins.OnCreate", step.PluginTypeName);
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact]
    public void LoadSecurityRoles_ParsesRoleWithPrivileges()
    {
        var dir = CreateTempDir();
        try
        {
            WriteSolution(dir);
            var rolesDir = Path.Combine(dir, "Roles");
            Directory.CreateDirectory(rolesDir);
            File.WriteAllText(Path.Combine(rolesDir, "TestRole.xml"),
                """
                <?xml version="1.0" encoding="utf-8"?>
                <Role id="{a0a0a0a0-0000-0000-0000-000000000008}" name="Test Role" isinherited="0">
                  <IntroducedVersion>1.0.0.0</IntroducedVersion>
                  <RolePrivileges>
                    <RolePrivilege name="prvCreatetest_entity" level="Global" />
                    <RolePrivilege name="prvReadtest_entity" level="Organization" />
                  </RolePrivileges>
                </Role>
                """);

            var workspace = new XmlWorkspaceReader().Load(dir);

            Assert.Single(workspace.GetComponents(SolutionComponentTypes.Role));
            var role = workspace.GetComponents(SolutionComponentTypes.Role)[0];
            Assert.Equal("{a0a0a0a0-0000-0000-0000-000000000008}", role.RoleId);
            Assert.Equal("Test Role", role.Name);
            Assert.False(role.IsInherited);
            Assert.Equal(2, role.Privileges.Count);
            Assert.Equal("prvCreatetest_entity", role.Privileges[0].Name);
            Assert.Equal("Global", role.Privileges[0].Level);
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact]
    public void LoadAppModules_ParsesAppModuleMetadata()
    {
        var dir = CreateTempDir();
        try
        {
            WriteSolution(dir);
            var appDir = Path.Combine(dir, "AppModules", "test_app");
            Directory.CreateDirectory(appDir);
            File.WriteAllText(Path.Combine(appDir, "AppModule.xml"),
                """
                <?xml version="1.0" encoding="utf-8"?>
                <AppModule>
                  <UniqueName>test_app</UniqueName>
                  <IntroducedVersion>1.0.0.0</IntroducedVersion>
                  <FormFactor>3</FormFactor>
                  <ClientType>4</ClientType>
                  <LocalizedNames>
                    <LocalizedName description="Test App" languagecode="1033" />
                  </LocalizedNames>
                  <AppModuleComponents>
                    <AppModuleComponent type="1" schemaName="test_entity" />
                    <AppModuleComponent type="26" id="{a1b2c3d4-0000-0000-0000-000000000001}" solutionaction="Added" ordinalvalue="10" />
                  </AppModuleComponents>
                  <AppModuleRoleMaps>
                    <Role id="{a0a0a0a0-0000-0000-0000-000000000008}" />
                    <Role id="{b0b0b0b0-0000-0000-0000-000000000009}" />
                  </AppModuleRoleMaps>
                </AppModule>
                """);

            var workspace = new XmlWorkspaceReader().Load(dir);

            Assert.Single(workspace.GetComponents(SolutionComponentTypes.AppModule));
            var app = workspace.GetComponents(SolutionComponentTypes.AppModule)[0];
            Assert.Equal("test_app", app.UniqueName);
            Assert.Equal("Test App", app.DisplayName.Default);
            Assert.Equal(2, app.Components.Count);
            Assert.Equal(2, app.RoleIds.Count);
            Assert.NotNull(app.Body);
            var addedComponent = FindAll(app.Body!, "AppModuleComponent").First(c => c.GetAttribute("id") == "{a1b2c3d4-0000-0000-0000-000000000001}");
            Assert.Equal(MergeAction.Added, addedComponent.Action);
            Assert.Equal("10", addedComponent.GetAttribute("ordinalvalue"));
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact]
    public void LoadAppModules_PrefersManagedVariantWhenBothExist()
    {
        var dir = CreateTempDir();
        try
        {
            WriteSolution(dir);
            var appDir = Path.Combine(dir, "AppModules", "test_app");
            Directory.CreateDirectory(appDir);

            File.WriteAllText(Path.Combine(appDir, "AppModule.xml"),
                """
                <?xml version="1.0" encoding="utf-8"?>
                <AppModule>
                  <UniqueName>test_app</UniqueName>
                  <LocalizedNames>
                    <LocalizedName description="Base App" languagecode="1033" />
                  </LocalizedNames>
                </AppModule>
                """);
            File.WriteAllText(Path.Combine(appDir, "AppModule_managed.xml"),
                """
                <?xml version="1.0" encoding="utf-8"?>
                <AppModule>
                  <UniqueName>test_app</UniqueName>
                  <LocalizedNames>
                    <LocalizedName description="Managed App" languagecode="1033" />
                  </LocalizedNames>
                </AppModule>
                """);

            var workspace = new XmlWorkspaceReader().Load(dir);

            Assert.Single(workspace.GetComponents(SolutionComponentTypes.AppModule));
            Assert.Equal("Managed App", workspace.GetComponents(SolutionComponentTypes.AppModule)[0].DisplayName.Default);
            Assert.EndsWith("_managed.xml", workspace.GetComponents(SolutionComponentTypes.AppModule)[0].Source!.FilePath, StringComparison.OrdinalIgnoreCase);
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact]
    public void LoadSiteMaps_ParsesSiteMapMetadata()
    {
        var dir = CreateTempDir();
        try
        {
            WriteSolution(dir);
            var smDir = Path.Combine(dir, "AppModuleSiteMaps", "test_app");
            Directory.CreateDirectory(smDir);
            File.WriteAllText(Path.Combine(smDir, "AppModuleSiteMap.xml"),
                """
                <?xml version="1.0" encoding="utf-8"?>
                <AppModuleSiteMap>
                  <SiteMapUniqueName>test_app_sitemap</SiteMapUniqueName>
                  <ShowHome>True</ShowHome>
                  <ShowPinned>False</ShowPinned>
                  <ShowRecents>True</ShowRecents>
                  <EnableCollapsibleGroups>True</EnableCollapsibleGroups>
                  <LocalizedNames>
                    <LocalizedName description="Test SiteMap" languagecode="1033" />
                  </LocalizedNames>
                  <SiteMap IntroducedVersion="1.0.0.0">
                    <Area Id="Main">
                      <Group Id="Group1">
                        <SubArea Id="test_entity" Entity="test_entity" solutionaction="Added" ordinalvalue="10" />
                      </Group>
                    </Area>
                  </SiteMap>
                </AppModuleSiteMap>
                """);

            var workspace = new XmlWorkspaceReader().Load(dir);

            Assert.Single(workspace.GetComponents(SolutionComponentTypes.SiteMap));
            var sm = workspace.GetComponents(SolutionComponentTypes.SiteMap)[0];
            Assert.Equal("test_app_sitemap", sm.UniqueName);
            Assert.True(sm.ShowHome);
            Assert.False(sm.ShowPinned);
            Assert.True(sm.ShowRecents);
            Assert.Equal("Test SiteMap", sm.DisplayName.Default);
            Assert.NotNull(sm.Body);
            var subArea = FindAll(sm.Body!, "SubArea").Single();
            Assert.Equal(MergeAction.Added, subArea.Action);
            Assert.Equal("10", subArea.GetAttribute("ordinalvalue"));
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact]
    public void LoadSiteMaps_PrefersManagedVariantWhenBothExist()
    {
        var dir = CreateTempDir();
        try
        {
            WriteSolution(dir);
            var smDir = Path.Combine(dir, "AppModuleSiteMaps", "test_app");
            Directory.CreateDirectory(smDir);

            File.WriteAllText(Path.Combine(smDir, "AppModuleSiteMap.xml"),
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
            File.WriteAllText(Path.Combine(smDir, "AppModuleSiteMap_managed.xml"),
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

            var workspace = new XmlWorkspaceReader().Load(dir);

            Assert.Single(workspace.GetComponents(SolutionComponentTypes.SiteMap));
            Assert.Equal("Managed SiteMap", workspace.GetComponents(SolutionComponentTypes.SiteMap)[0].DisplayName.Default);
            Assert.EndsWith("_managed.xml", workspace.GetComponents(SolutionComponentTypes.SiteMap)[0].Source!.FilePath, StringComparison.OrdinalIgnoreCase);
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact]
    public void LoadSiteMaps_PrefersLegacyManagedVariantWhenBothExist()
    {
        var dir = CreateTempDir();
        try
        {
            WriteSolution(dir);
            var otherDir = Path.Combine(dir, "Other");

            File.WriteAllText(Path.Combine(otherDir, "SiteMap.xml"),
                """
                <?xml version="1.0" encoding="utf-8"?>
                <AppModuleSiteMap>
                  <SiteMapUniqueName>SiteMap</SiteMapUniqueName>
                  <LocalizedNames>
                    <LocalizedName description="Base Legacy SiteMap" languagecode="1033" />
                  </LocalizedNames>
                  <SiteMap />
                </AppModuleSiteMap>
                """);
            File.WriteAllText(Path.Combine(otherDir, "SiteMap_managed.xml"),
                """
                <?xml version="1.0" encoding="utf-8"?>
                <AppModuleSiteMap>
                  <SiteMapUniqueName>SiteMap</SiteMapUniqueName>
                  <LocalizedNames>
                    <LocalizedName description="Managed Legacy SiteMap" languagecode="1033" />
                  </LocalizedNames>
                  <SiteMap />
                </AppModuleSiteMap>
                """);

            var workspace = new XmlWorkspaceReader().Load(dir);

            Assert.Single(workspace.GetComponents(SolutionComponentTypes.SiteMap));
            Assert.Equal("Managed Legacy SiteMap", workspace.GetComponents(SolutionComponentTypes.SiteMap)[0].DisplayName.Default);
            Assert.EndsWith("_managed.xml", workspace.GetComponents(SolutionComponentTypes.SiteMap)[0].Source!.FilePath, StringComparison.OrdinalIgnoreCase);
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    private static List<MergeableNode> FindAll(MergeableNode root, string name)
    {
        var result = new List<MergeableNode>();
        Visit(root);
        return result;

        void Visit(MergeableNode node)
        {
            if (node.Name == name) result.Add(node);
            foreach (var child in node.Children) Visit(child);
        }
    }
}
