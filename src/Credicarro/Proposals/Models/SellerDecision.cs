using Credicarro.Serialization;

namespace Credicarro.Proposals.Models;

/// <summary>
/// Decisão do vendedor da intermediação sobre a proposta (<c>decisao</c>).
/// </summary>
public enum SellerDecision
{
    /// <summary><c>INFORMADO</c></summary>
    Informed = 1,

    /// <summary><c>ACEITO</c></summary>
    Accepted = 2,

    /// <summary><c>RECUSADO</c></summary>
    Refused = 3,

    [UnknownValue]
    Unknown = -1
}
