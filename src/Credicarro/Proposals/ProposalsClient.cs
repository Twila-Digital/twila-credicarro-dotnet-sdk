using Credicarro.Http;
using Credicarro.Internal.Generated;
using Credicarro.Internal.Generated.Proposals;
using Credicarro.Internal.Mapping;
using Credicarro.Proposals.Models;

namespace Credicarro.Proposals;

internal sealed class ProposalsClient(HttpClient httpClient) : IProposalsClient
{
    public async Task<Guid> CreateAsync(CreateProposalRequest request, CancellationToken cancellationToken = default)
    {
        var wireRequest = ProposalMapper.ToWire(request);

        var wire = await ApiTransport
            .SendAsync<ProposalIdResponseWire>(
                httpClient,
                ApiTransport.CreateJsonRequest(HttpMethod.Post, "v2/proposal", wireRequest),
                cancellationToken)
            .ConfigureAwait(false);

        return wire.IdProposta;
    }

    public async Task<ProposalDetails> GetAsync(Guid proposalId, CancellationToken cancellationToken = default)
    {
        var wire = await ApiTransport
            .GetAsync<ProposalV2ResponseWire>(httpClient, $"v2/proposal/{proposalId}", cancellationToken)
            .ConfigureAwait(false);

        return ProposalMapper.ToPublic(wire);
    }

    public async Task<PagedResult<ProposalSummary>> ListAsync(ListRequest? request = null, CancellationToken cancellationToken = default)
    {
        var path = (request ?? new ListRequest()).ToPath("v1/proposal");

        var wire = await ApiTransport.GetAsync<PagedResultWire<ProposalResponseWire>>(httpClient, path, cancellationToken).ConfigureAwait(false);

        return PagedResultMapper.ToPublic(wire, ProposalMapper.ToPublic);
    }

    public Task SendVehicleDetailsAsync(Guid proposalId, VehicleDetails details, CancellationToken cancellationToken = default)
    {
        var wireRequest = ProposalMapper.ToWire(details);

        return ApiTransport.SendAsync(
            httpClient,
            ApiTransport.CreateJsonRequest(HttpMethod.Post, $"v2/proposal/{proposalId}/vehicle-detail", wireRequest),
            cancellationToken);
    }

    public Task SendDepositAccountAsync(Guid proposalId, DepositAccount account, CancellationToken cancellationToken = default)
    {
        var wireRequest = ProposalMapper.ToWire(account);

        return ApiTransport.SendAsync(
            httpClient,
            ApiTransport.CreateJsonRequest(HttpMethod.Post, $"v2/proposal/{proposalId}/deposit-account", wireRequest),
            cancellationToken);
    }

    public Task UploadDocumentAsync(Guid proposalId, ProposalDocumentUpload upload, string? idempotencyKey = null, CancellationToken cancellationToken = default)
    {
        var key = ApiTransport.ValidateIdempotencyKey(idempotencyKey, nameof(idempotencyKey)) ?? Guid.NewGuid().ToString();
        var wireRequest = ProposalMapper.ToWire(upload);

        return ApiTransport.SendAsync(
            httpClient,
            ApiTransport.CreateJsonRequest(HttpMethod.Post, $"v2/proposal/{proposalId}/document", wireRequest, key),
            cancellationToken);
    }

    public Task RequestSellerNotificationAsync(Guid proposalId, SellerNotificationRequest request, CancellationToken cancellationToken = default) =>
        PostAsync($"v2/proposal/{proposalId}/seller/notification", ProposalMapper.ToWire(request), cancellationToken);

    public Task SendSellerAsync(Guid proposalId, ProposalSeller seller, CancellationToken cancellationToken = default) =>
        PostAsync($"v2/proposal/{proposalId}/seller", ProposalMapper.ToWire(seller), cancellationToken);

    public Task SendSellerDecisionAsync(Guid proposalId, SellerDecision decision, CancellationToken cancellationToken = default) =>
        PostAsync($"v2/proposal/{proposalId}/seller/decision", ProposalMapper.ToWire(decision), cancellationToken);

    public Task SendSellerDepositAccountAsync(Guid proposalId, SellerDepositAccount account, CancellationToken cancellationToken = default) =>
        PostAsync($"v2/proposal/{proposalId}/seller/deposit-account", ProposalMapper.ToWire(account), cancellationToken);

    public Task SendSellerCompanyAsync(Guid proposalId, SellerCompany company, CancellationToken cancellationToken = default) =>
        PostAsync($"v2/proposal/{proposalId}/seller/company", ProposalMapper.ToWire(company), cancellationToken);

    private Task PostAsync<T>(string path, T body, CancellationToken cancellationToken) =>
        ApiTransport.SendAsync(httpClient, ApiTransport.CreateJsonRequest(HttpMethod.Post, path, body), cancellationToken);
}
