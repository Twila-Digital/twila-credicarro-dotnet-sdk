using Credicarro.Internal;

namespace Credicarro.Proposals.Models;

/// <summary>
/// Dados do vendedor da intermediação (<c>vendedor</c>), além das etapas e dos documentos de <see cref="ProposalParticipantState"/>.
/// </summary>
/// <param name="PersonType">Tipo de pessoa (<c>tipo_pessoa</c>).</param>
/// <param name="PersonTypeName">Nome do tipo de pessoa como veio da API.</param>
/// <param name="Cpf">CPF do vendedor pessoa física (<c>cpf</c>).</param>
/// <param name="Cnpj">CNPJ do lojista (<c>cnpj</c>).</param>
/// <param name="Decision">Decisão do vendedor (<c>decisao</c>).</param>
/// <param name="DecisionName">Nome da decisão como veio da API.</param>
/// <param name="DecisionDate">Data da decisão (<c>data_decisao</c>), quando o vendedor já decidiu.</param>
/// <param name="BiometryLink">Link de biometria do vendedor pessoa física (<c>link_biometria</c>).</param>
/// <param name="Company">Dados da empresa do lojista (<c>empresa</c>), depois da etapa <c>DADOS_EMPRESA</c>.</param>
public sealed record IntermediationSeller(
    SellerPersonType PersonType,
    string? PersonTypeName,
    string? Cpf,
    string? Cnpj,
    SellerDecision Decision,
    string? DecisionName,
    DateTimeOffset? DecisionDate,
    string? BiometryLink,
    SellerCompanyDetails? Company)
{
    /// <summary>Sem CPF nem link de biometria.</summary>
    public override string ToString() =>
        $"IntermediationSeller {{ PersonType = {PersonType}, Cpf = {(Cpf is null ? "null" : Masking.Cpf(Cpf))}, Cnpj = {Cnpj ?? "null"}, " +
        $"Decision = {Decision}, DecisionDate = {DecisionDate:o}, BiometryLink = {Masking.Hidden}, Company = {Company} }}";
}

/// <summary>
/// Dados da empresa do vendedor lojista (<c>empresa</c>).
/// </summary>
/// <param name="LegalName">Razão social (<c>razao_social</c>).</param>
/// <param name="TradeName">Nome fantasia (<c>nome_fantasia</c>).</param>
/// <param name="Cnpj">CNPJ (<c>cnpj</c>).</param>
/// <param name="OpeningDate">Data de abertura como veio da API (<c>data_abertura</c>).</param>
public sealed record SellerCompanyDetails(string? LegalName, string? TradeName, string? Cnpj, string? OpeningDate);
