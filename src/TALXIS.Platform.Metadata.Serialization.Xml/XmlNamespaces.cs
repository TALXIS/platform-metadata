using System.Xml.Linq;

namespace TALXIS.Platform.Metadata.Serialization.Xml;

/// <summary>
/// The W3C schema namespaces the Dataverse and CMT XML formats use.
/// </summary>
internal static class XmlNamespaces
{
    public static readonly XNamespace Xsd = "http://www.w3.org/2001/XMLSchema";
    public static readonly XNamespace Xsi = "http://www.w3.org/2001/XMLSchema-instance";
}
