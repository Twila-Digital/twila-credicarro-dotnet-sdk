using Credicarro.Serialization;

namespace Credicarro.Proposals.Models;

/// <summary>
/// Tipo de pessoa do vendedor da intermediação (<c>tipo_pessoa</c>).
/// </summary>
public enum SellerPersonType
{
    /// <summary><c>FISICA</c></summary>
    Individual = 1,

    /// <summary><c>JURIDICA</c> (lojista)</summary>
    Company = 2,

    [UnknownValue]
    Unknown = -1
}
