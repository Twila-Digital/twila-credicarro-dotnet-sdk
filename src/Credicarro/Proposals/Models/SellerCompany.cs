using Credicarro.Internal;

namespace Credicarro.Proposals.Models;

/// <summary>
/// Dados da empresa do vendedor lojista (<c>POST v2/proposal/{id}/seller/company</c>), aceitos enquanto a etapa
/// <c>DADOS_EMPRESA</c> do vendedor estiver ativa.
/// </summary>
/// <param name="LegalName">Razão social, até 150 caracteres (<c>razao_social</c>).</param>
/// <param name="TradeName">Nome fantasia, até 150 caracteres (<c>nome_fantasia</c>).</param>
/// <param name="Cnpj">CNPJ da empresa, o mesmo do titular da conta de recebimento do vendedor (<c>cnpj</c>).</param>
/// <param name="Email">E-mail da empresa (<c>email</c>).</param>
/// <param name="PhoneNumber">Telefone no formato <c>+55 (DD) 99999-9999</c> (<c>telefone</c>).</param>
/// <param name="OpeningDate">Data de abertura, que não pode ser futura; só a data é enviada (<c>data_abertura</c>).</param>
public sealed record SellerCompany(
    string LegalName,
    string TradeName,
    string Cnpj,
    string Email,
    string PhoneNumber,
    DateTime OpeningDate)
{
    public override string ToString() =>
        $"SellerCompany {{ LegalName = {LegalName}, TradeName = {TradeName}, Cnpj = {Cnpj}, Email = {Masking.Hidden}, PhoneNumber = {Masking.Hidden}, OpeningDate = {OpeningDate:yyyy-MM-dd} }}";
}
