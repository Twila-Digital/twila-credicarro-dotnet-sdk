using Credicarro.Proposals.Models;

namespace Credicarro.Proposals;

/// <summary>
/// Propostas de financiamento e refinanciamento (rotas v2, que acompanham etapas e documentos) e a listagem v1.
/// </summary>
public interface IProposalsClient
{
    /// <summary>
    /// Cria a proposta a partir de uma opção de simulação (<c>POST v2/proposal</c>). A simulação precisa ter sido feita com
    /// <c>cnpjLoja</c>, e o cliente precisa ter o cadastro completo (endereço, ocupação e renda).
    /// A <c>Idempotency-Key</c> é automática e repetida em todas as tentativas.
    /// </summary>
    /// <returns>O identificador da proposta (<c>id_proposta</c>).</returns>
    Task<Guid> CreateAsync(CreateProposalRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Consulta o retrato atual da proposta (<c>GET v2/proposal/{id}</c>). Use
    /// <see cref="ProposalDetails.GetPendingActions"/> para saber o que o seu sistema precisa enviar.
    /// </summary>
    Task<ProposalDetails> GetAsync(Guid proposalId, CancellationToken cancellationToken = default);

    /// <summary>Lista as propostas do parceiro, em formato resumido (<c>GET v1/proposal</c>).</summary>
    Task<PagedResult<ProposalSummary>> ListAsync(ListRequest? request = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Envia os dados do veículo (<c>POST v2/proposal/{id}/vehicle-detail</c>, resposta <c>204</c>), aceitos enquanto a
    /// etapa <c>DADOS_VEICULO</c> estiver ativa. Reenviar substitui os dados, então o SDK repete a chamada em falhas transitórias.
    /// </summary>
    Task SendVehicleDetailsAsync(Guid proposalId, VehicleDetails details, CancellationToken cancellationToken = default);

    /// <summary>
    /// Envia a conta de recebimento de uma proposta de refinanciamento (<c>POST v2/proposal/{id}/deposit-account</c>, resposta
    /// <c>204</c>). Reenviar substitui a conta, então o SDK repete a chamada em falhas transitórias.
    /// </summary>
    Task SendDepositAccountAsync(Guid proposalId, DepositAccount account, CancellationToken cancellationToken = default);

    /// <summary>
    /// Envia um documento de um participante (<c>POST v2/proposal/{id}/document</c>, resposta <c>204</c>), um arquivo por chamada.
    /// <para>
    /// O header <c>Idempotency-Key</c> é obrigatório: gere a chave <b>uma vez por envio</b>, guarde-a junto ao registro do
    /// documento no seu sistema e passe a mesma em <paramref name="idempotencyKey"/> ao repetir esse envio (com a mesma
    /// chave e o mesmo conteúdo, um envio bem-sucedido nas últimas 24 horas não é processado de novo). Use uma chave
    /// <b>nova</b> ao reenviar uma correção, porque uma chave nova substitui o documento.
    /// </para>
    /// <para>
    /// Sem <paramref name="idempotencyKey"/>, o SDK gera uma chave por chamada e a repete em todas as tentativas automáticas
    /// dessa chamada (retry de rede, <c>429</c>, <c>500</c>, <c>502</c>, <c>503</c>, <c>504</c>).
    /// </para>
    /// </summary>
    Task UploadDocumentAsync(Guid proposalId, ProposalDocumentUpload upload, string? idempotencyKey = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Pede à Credicarro que convide o vendedor da intermediação (<c>POST v2/proposal/{id}/seller/notification</c>, resposta
    /// <c>202</c>), com a loja na etapa <c>NOTIFICACAO_VENDEDOR</c> e a notificação pela Credicarro. Use esta rota ou
    /// <see cref="SendSellerAsync"/>, não as duas. Não é repetida automaticamente.
    /// </summary>
    Task RequestSellerNotificationAsync(Guid proposalId, SellerNotificationRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Informa o vendedor da intermediação (<c>POST v2/proposal/{id}/seller</c>, resposta <c>201</c>), com a loja na etapa
    /// <c>NOTIFICACAO_VENDEDOR</c>. O vendedor pessoa física precisa estar cadastrado antes. Não é repetida automaticamente.
    /// </summary>
    Task SendSellerAsync(Guid proposalId, ProposalSeller seller, CancellationToken cancellationToken = default);

    /// <summary>
    /// Registra o aceite ou a recusa do vendedor (<c>POST v2/proposal/{id}/seller/decision</c>, resposta <c>204</c>), só na
    /// notificação própria e com o vendedor na etapa <c>ACEITE_VENDEDOR</c>. Aceita <see cref="SellerDecision.Accepted"/> ou
    /// <see cref="SellerDecision.Refused"/>. Não é repetida automaticamente.
    /// </summary>
    Task SendSellerDecisionAsync(Guid proposalId, SellerDecision decision, CancellationToken cancellationToken = default);

    /// <summary>
    /// Envia a conta de recebimento do vendedor da intermediação (<c>POST v2/proposal/{id}/seller/deposit-account</c>, resposta
    /// <c>204</c>). Reenviar substitui a conta, então o SDK repete a chamada em falhas transitórias.
    /// </summary>
    Task SendSellerDepositAccountAsync(Guid proposalId, SellerDepositAccount account, CancellationToken cancellationToken = default);

    /// <summary>
    /// Envia os dados da empresa do vendedor lojista (<c>POST v2/proposal/{id}/seller/company</c>, resposta <c>204</c>), com o
    /// vendedor na etapa <c>DADOS_EMPRESA</c>. Não é repetida automaticamente.
    /// </summary>
    Task SendSellerCompanyAsync(Guid proposalId, SellerCompany company, CancellationToken cancellationToken = default);
}
