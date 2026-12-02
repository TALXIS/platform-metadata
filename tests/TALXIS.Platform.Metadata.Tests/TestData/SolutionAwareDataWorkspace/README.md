A solution with one organization-owned, solution-aware custom table, in the shape a Dataverse export unpacks to:
`Entities/<table>/Entity.xml` says `<OwnershipTypeMask>OrgOwned</OwnershipTypeMask>`, and the table's record
(`<entity set>/<key>/<table>.xml`) and `Assets/solutioncomponentconfigurations.xml` have no XML declaration. The record
file ends without a line break and the configuration file with one. Line endings are LF; a test also runs a CRLF copy.
