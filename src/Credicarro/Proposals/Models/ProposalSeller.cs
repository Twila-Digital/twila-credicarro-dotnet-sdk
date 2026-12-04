using Credicarro.Internal;

namespace Credicarro.Proposals.Models;

/// <summary>
/// Vendedor informado na proposta de intermediação (<c>POST v2/proposal/{id}/seller</c>). Use <see cref="Individual"/> ou
/// <see cref="Company"/>.
/// </summary>
/// <param name="PersonType">Tipo de pessoa do vendedor (<c>tipo_pessoa</c>).</param>
/// <param name="Name">Nome do vendedor ou razão social do lojista, até 150 caracteres (<c>nome</c>).</param>
/// <param name="Email">E-mail do vendedor (<c>email</c>).</param>
/// <param name="PhoneNumber">Celular do vendedor no formato <c>+55 (DD) 99999-9999</c> (<c>celular</c>).</param>
/// <param name="Cpf">CPF do vendedor pessoa física (<c>cpf</c>), obrigatório em <see cref="SellerPersonType.Individual"/>.</param>
/// <param name="Cnpj">CNPJ do lojista (<c>cnpj</c>), obrigatório em <see cref="SellerPersonType.Company"/>.</param>
public sealed record ProposalSeller(
    SellerPersonType PersonType,
    string Name,
    string Email,
    string PhoneNumber,
    string? Cpf = null,
    string? Cnpj = null)
{
    /// <summary>Vendedor pessoa física, já cadastrado em <c>POST v1/customer/unified</c>.</summary>
    public static ProposalSeller Individual(string name, string cpf, string email, string phoneNumber) =>
        new(SellerPersonType.Individual, name, email, phoneNumber, Cpf: cpf);

    /// <summary>Vendedor lojista (pessoa jurídica).</summary>
    public static ProposalSeller Company(string legalName, string cnpj, string email, string phoneNumber) =>
        new(SellerPersonType.Company, legalName, email, phoneNumber, Cnpj: cnpj);

    public override string ToString() =>
        $"ProposalSeller {{ PersonType = {PersonType}, Name = {Masking.Hidden}, Email = {Masking.Hidden}, PhoneNumber = {Masking.Hidden}, " +
        $"Cpf = {(Cpf is null ? "null" : Masking.Cpf(Cpf))}, Cnpj = {Cnpj ?? "null"} }}";
}
