Every XML file here is UTF-8 with a byte order mark and CRLF line endings, the way the `pp-entity` and
`pp-entity-view` templates (TALXIS.DevKit.Templates.Dataverse) render them. Tests load and rewrite this folder and
expect the same bytes back, so edit these files with a tool that keeps the BOM and CRLF.
