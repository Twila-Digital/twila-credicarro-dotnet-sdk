using System.Net;
using System.Text.Json;
using Credicarro.Errors;
using Credicarro.Proposals;
using Credicarro.Proposals.Models;
using Credicarro.UnitTests.TestUtilities;
using Credicarro.Webhooks;
using Credicarro.Webhooks.Models;

namespace Credicarro.UnitTests.Proposals;

public class IntermediationTests
{
    private static readonly Guid ProposalId = Guid.Parse("bea8d060-f93d-48eb-b6c4-45f64483cdd9");
    private const string BasePath = "/integration/v2/proposal/bea8d060-f93d-48eb-b6c4-45f64483cdd9";

    private static IProposalsClient CreateClient(FakeHttpMessageHandler inner) =>
        new ProposalsClient(TestApiClientFactory.CreateApiHttpClient(inner, TestApiClientFactory.FastOptions()));

    private static FakeHttpMessageHandler RespondWith(string json, HttpStatusCode status = HttpStatusCode.OK) =>
        new((_, _) => Task.FromResult(TestApiClientFactory.Json(json, status)));

    private static FakeHttpMessageHandler Status(int status) =>
        new((_, _) => Task.FromResult(TestApiClientFactory.Status(status)));

    private const string SellerJson = """
        {
            "cnpj": "11222333000181",
            "enum_biometria": 0,
            "biometria": "NAO_INICIADA",
            "status_ativo": {
                "enum_etapa": 14, "etapa": "DADOS_EMPRESA",
                "enum_situacao": 1, "situacao": "AGUARDANDO_ENVIO",
                "enum_responsavel_acao": 2, "responsavel_acao": "INTEGRADOR"
            },
            "etapas_concluidas": [
                { "enum_etapa": 13, "etapa": "ACEITE_VENDEDOR", "data": "2026-10-12T15:10:00-03:00" }
            ],
            "documentos": [
                { "enum_tipo": 11, "tipo": "CARTAO_CNPJ", "enum_status": 1, "status": "VALIDO" }
            ],
            "tipo_pessoa": "JURIDICA",
            "decisao": "ACEITO",
            "data_decisao": "2026-10-12T15:10:00-03:00",
            "empresa": {
                "razao_social": "Loja Exemplo LTDA",
                "nome_fantasia": "Loja Exemplo",
                "cnpj": "11222333000181",
                "data_abertura": "2020-01-01"
            }
        }
        """;

    private static readonly string DetailsJson = $$"""
        {
            "id_proposta": "bea8d060-f93d-48eb-b6c4-45f64483cdd9",
            "numero": 171020250001,
            "id_simulacao": "123e4567-e89b-12d3-a456-426614174000",
            "enum_status": 2,
            "status": "APROVADA",
            "tipo": "Financing",
            "vendedor": {{SellerJson}},
            "loja": {
                "cnpj": "99888777000166",
                "status_ativo": {
                    "enum_etapa": 11, "etapa": "PAGAMENTO",
                    "enum_situacao": 3, "situacao": "EM_PROCESSAMENTO",
                    "enum_responsavel_acao": 3, "responsavel_acao": "CREDICARRO"
                },
                "etapas_concluidas": [],
                "documentos": []
            },
            "intermediacao": true
        }
        """;

    private static ProposalParticipantState State(ProposalStep step, ActionOwner owner) => new(
        "12345678909",
        null,
        null,
        null,
        new ActiveStep(step, (int)step, null, StepSituation.AwaitingSubmission, 1, null, owner, (int)owner, null),
        [],
        []);

    private static ProposalDetails Details(ProposalParticipantState? buyer, ProposalParticipantState? seller, ProposalParticipantState? store) =>
        new(ProposalId, 1, Guid.NewGuid(), ProposalStatus.Approved, 2, "APROVADA", ProposalType.Financing, null, null, null, buyer, seller, store);

    [Fact]
    public async Task GetAsync_MapeiaIntermediacaoEOsDadosDoVendedorLojista()
    {
        var details = await CreateClient(RespondWith(DetailsJson)).GetAsync(ProposalId);

        Assert.True(details.IsIntermediation);

        var seller = details.Seller!;
        Assert.Equal("11222333000181", seller.Document);
        Assert.Equal(ProposalStep.CompanyDetails, seller.ActiveStep!.Step);
        Assert.Equal(ProposalStep.SellerAcceptance, seller.CompletedSteps.Single().Step);
        Assert.Equal(DocumentType.CnpjCard, seller.Documents.Single().Type);

        var info = details.SellerDetails!;
        Assert.Equal(SellerPersonType.Company, info.PersonType);
        Assert.Equal("JURIDICA", info.PersonTypeName);
        Assert.Null(info.Cpf);
        Assert.Equal("11222333000181", info.Cnpj);
        Assert.Equal(SellerDecision.Accepted, info.Decision);
        Assert.Equal(new DateTimeOffset(2026, 10, 12, 15, 10, 0, TimeSpan.FromHours(-3)), info.DecisionDate);
        Assert.Null(info.BiometryLink);
        Assert.Equal(new SellerCompanyDetails("Loja Exemplo LTDA", "Loja Exemplo", "11222333000181", "2020-01-01"), info.Company);
    }

    [Fact]
    public async Task GetAsync_SemVendedor_NaoEIntermediacaoENaoTemDadosDoVendedor()
    {
        const string json = """{ "id_proposta": "bea8d060-f93d-48eb-b6c4-45f64483cdd9", "numero": 1, "id_simulacao": "123e4567-e89b-12d3-a456-426614174000", "enum_status": 1, "status": "EM_ANALISE", "tipo": "Financing" }""";

        var details = await CreateClient(RespondWith(json)).GetAsync(ProposalId);

        Assert.False(details.IsIntermediation);
        Assert.Null(details.Seller);
        Assert.Null(details.SellerDetails);
    }

    [Fact]
    public async Task GetAsync_ComVendedorPessoaFisicaInformado_MapeiaCpfDecisaoELinkDeBiometria()
    {
        const string json = """
            {
                "id_proposta": "bea8d060-f93d-48eb-b6c4-45f64483cdd9", "numero": 1, "id_simulacao": "123e4567-e89b-12d3-a456-426614174000",
                "enum_status": 2, "status": "APROVADA", "tipo": "Financing", "intermediacao": true,
                "vendedor": {
                    "cpf": "98765432100",
                    "status_ativo": {
                        "enum_etapa": 13, "etapa": "ACEITE_VENDEDOR",
                        "enum_situacao": 2, "situacao": "AGUARDANDO_CLIENTE",
                        "enum_responsavel_acao": 1, "responsavel_acao": "CLIENTE"
                    },
                    "tipo_pessoa": "FISICA",
                    "decisao": "INFORMADO",
                    "link_biometria": "https://onboarding.exemplo.com/sessao/def456"
                }
            }
            """;

        var details = await CreateClient(RespondWith(json)).GetAsync(ProposalId);

        Assert.Equal("98765432100", details.Seller!.Document);
        var info = details.SellerDetails!;
        Assert.Equal(SellerPersonType.Individual, info.PersonType);
        Assert.Equal(SellerDecision.Informed, info.Decision);
        Assert.Null(info.DecisionDate);
        Assert.Equal("https://onboarding.exemplo.com/sessao/def456", info.BiometryLink);
        Assert.Null(info.Company);
        Assert.DoesNotContain("98765432100", info.ToString());
        Assert.DoesNotContain("def456", info.ToString());
    }

    [Fact]
    public async Task GetAsync_ComTipoDePessoaEDecisaoNovos_MapeiaParaUnknown()
    {
        var json = DetailsJson.Replace("\"JURIDICA\"", "\"MEI\"").Replace("\"ACEITO\"", "\"EXPIRADO\"");

        var info = (await CreateClient(RespondWith(json)).GetAsync(ProposalId)).SellerDetails!;

        Assert.Equal(SellerPersonType.Unknown, info.PersonType);
        Assert.Equal("MEI", info.PersonTypeName);
        Assert.Equal(SellerDecision.Unknown, info.Decision);
        Assert.Equal("EXPIRADO", info.DecisionName);
    }

    [Fact]
    public async Task GetPendingActions_ComVendedorLojistaEmDadosDaEmpresa_PedeOsDadosDaEmpresa()
    {
        var details = await CreateClient(RespondWith(DetailsJson)).GetAsync(ProposalId);

        var action = Assert.Single(details.GetPendingActions());
        Assert.Equal(ProposalParticipant.Seller, action.Participant);
        Assert.Equal(ProposalStep.CompanyDetails, action.Step);
        Assert.Equal(PendingActionKind.SendSellerCompany, action.Kind);
        Assert.Empty(action.DocumentTypes);
    }

    [Fact]
    public void GetPendingActions_CobreAsEtapasDoVendedorEANotificacaoDaLoja()
    {
        Assert.Equal(
            PendingActionKind.NotifySeller,
            Assert.Single(Details(null, null, State(ProposalStep.SellerNotification, ActionOwner.Integrator)).GetPendingActions()).Kind);
        Assert.Equal(
            PendingActionKind.SendSellerDecision,
            Assert.Single(Details(null, State(ProposalStep.SellerAcceptance, ActionOwner.Customer), null).GetPendingActions()).Kind);
        Assert.Equal(
            PendingActionKind.SendSellerDepositAccount,
            Assert.Single(Details(null, State(ProposalStep.DepositAccount, ActionOwner.Integrator), null).GetPendingActions()).Kind);
        Assert.Equal(
            PendingActionKind.SendSellerCompany,
            Assert.Single(Details(null, State(ProposalStep.CompanyDetails, ActionOwner.Integrator), null).GetPendingActions()).Kind);
        Assert.Equal(
            PendingActionKind.SendVehicleDetails,
            Assert.Single(Details(null, State(ProposalStep.VehicleDetails, ActionOwner.Integrator), null).GetPendingActions()).Kind);
        Assert.Equal(
            PendingActionKind.SendDepositAccount,
            Assert.Single(Details(State(ProposalStep.DepositAccount, ActionOwner.Integrator), null, null).GetPendingActions()).Kind);
    }

    [Fact]
    public void GetPendingActions_EtapasDoVendedorForaDoParticipanteCerto_SaoIgnoradas()
    {
        Assert.Empty(Details(State(ProposalStep.SellerAcceptance, ActionOwner.Customer), null, null).GetPendingActions());
        Assert.Empty(Details(null, State(ProposalStep.SellerNotification, ActionOwner.Integrator), null).GetPendingActions());
        Assert.Empty(Details(null, null, State(ProposalStep.CompanyDetails, ActionOwner.Integrator)).GetPendingActions());
        Assert.Empty(Details(null, State(ProposalStep.Inspection, ActionOwner.Customer), null).GetPendingActions());
    }

    [Theory]
    [InlineData(ActionOwner.None)]
    [InlineData(ActionOwner.Credicarro)]
    [InlineData(ActionOwner.Integrator)]
    [InlineData(ActionOwner.Unknown)]
    public void GetPendingActions_AceiteDoVendedorSemResponsavelCliente_NaoListaADecisao(ActionOwner owner)
    {
        Assert.Empty(Details(null, State(ProposalStep.SellerAcceptance, owner), null).GetPendingActions());
    }

    [Theory]
    [InlineData(SellerPersonType.Individual, "FISICA")]
    [InlineData(SellerPersonType.Company, "JURIDICA")]
    public async Task RequestSellerNotificationAsync_EnviaTipoDePessoaEmailECelularSemChave(SellerPersonType type, string expected)
    {
        var inner = Status(202);

        await CreateClient(inner).RequestSellerNotificationAsync(ProposalId, new SellerNotificationRequest(type, "vendedor@exemplo.com", "+55 (11) 99999-9999"));

        var request = inner.Requests.Single();
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal(BasePath + "/seller/notification", request.Path);
        Assert.False(request.HasHeader("Idempotency-Key"));

        using var body = JsonDocument.Parse(request.Body);
        Assert.Equal(expected, body.RootElement.GetProperty("tipo_pessoa").GetString());
        Assert.Equal("vendedor@exemplo.com", body.RootElement.GetProperty("email").GetString());
        Assert.Equal("+55 (11) 99999-9999", body.RootElement.GetProperty("celular").GetString());
        Assert.Equal(3, body.RootElement.EnumerateObject().Count());
    }

    [Fact]
    public async Task SendSellerAsync_PessoaFisica_EnviaCpfSemCnpj()
    {
        var inner = Status(201);

        await CreateClient(inner).SendSellerAsync(ProposalId, ProposalSeller.Individual("Maria da Silva", "98765432100", "vendedor@exemplo.com", "+55 (11) 99999-9999"));

        var request = inner.Requests.Single();
        Assert.Equal(BasePath + "/seller", request.Path);
        Assert.False(request.HasHeader("Idempotency-Key"));

        using var body = JsonDocument.Parse(request.Body);
        Assert.Equal("FISICA", body.RootElement.GetProperty("tipo_pessoa").GetString());
        Assert.Equal("Maria da Silva", body.RootElement.GetProperty("nome").GetString());
        Assert.Equal("98765432100", body.RootElement.GetProperty("cpf").GetString());
        Assert.False(body.RootElement.TryGetProperty("cnpj", out _));
        Assert.Equal("vendedor@exemplo.com", body.RootElement.GetProperty("email").GetString());
        Assert.Equal("+55 (11) 99999-9999", body.RootElement.GetProperty("celular").GetString());
    }

    [Fact]
    public async Task SendSellerAsync_Lojista_EnviaCnpjSemCpf()
    {
        var inner = Status(201);

        await CreateClient(inner).SendSellerAsync(ProposalId, ProposalSeller.Company("Loja Exemplo LTDA", "11222333000181", "contato@exemplo.com", "+55 (11) 99999-9999"));

        using var body = JsonDocument.Parse(inner.Requests.Single().Body);
        Assert.Equal("JURIDICA", body.RootElement.GetProperty("tipo_pessoa").GetString());
        Assert.Equal("11222333000181", body.RootElement.GetProperty("cnpj").GetString());
        Assert.False(body.RootElement.TryGetProperty("cpf", out _));
    }

    [Fact]
    public async Task SendSellerAsync_SemODocumentoDoTipoDePessoa_LancaArgumentExceptionSemChamarAApi()
    {
        var inner = Status(201);
        var client = CreateClient(inner);

        await Assert.ThrowsAsync<ArgumentException>(
            () => client.SendSellerAsync(ProposalId, new ProposalSeller(SellerPersonType.Individual, "Maria", "a@b.com", "+55 (11) 99999-9999", Cnpj: "11222333000181")));
        await Assert.ThrowsAsync<ArgumentException>(
            () => client.SendSellerAsync(ProposalId, new ProposalSeller(SellerPersonType.Company, "Loja", "a@b.com", "+55 (11) 99999-9999", Cpf: "98765432100")));
        await Assert.ThrowsAsync<ArgumentException>(
            () => client.SendSellerAsync(ProposalId, new ProposalSeller(SellerPersonType.Unknown, "Loja", "a@b.com", "+55 (11) 99999-9999", Cpf: "98765432100")));

        Assert.Equal(0, inner.CallCount);
    }

    [Fact]
    public async Task SendSellerAsync_ComFalhaTransitoria_NaoRepete()
    {
        var inner = Status(503);

        await Assert.ThrowsAnyAsync<Exception>(
            () => CreateClient(inner).SendSellerAsync(ProposalId, ProposalSeller.Individual("Maria", "98765432100", "a@b.com", "+55 (11) 99999-9999")));

        Assert.Equal(1, inner.CallCount);
    }

    [Theory]
    [InlineData(SellerDecision.Accepted, "ACEITO")]
    [InlineData(SellerDecision.Refused, "RECUSADO")]
    public async Task SendSellerDecisionAsync_EnviaADecisaoEmTexto(SellerDecision decision, string expected)
    {
        var inner = Status(204);

        await CreateClient(inner).SendSellerDecisionAsync(ProposalId, decision);

        var request = inner.Requests.Single();
        Assert.Equal(BasePath + "/seller/decision", request.Path);
        Assert.False(request.HasHeader("Idempotency-Key"));

        using var body = JsonDocument.Parse(request.Body);
        Assert.Equal(expected, body.RootElement.GetProperty("decisao").GetString());
    }

    [Theory]
    [InlineData(SellerDecision.Informed)]
    [InlineData(SellerDecision.Unknown)]
    public async Task SendSellerDecisionAsync_ComDecisaoQueNaoEAceiteNemRecusa_LancaArgumentException(SellerDecision decision)
    {
        var inner = Status(204);

        await Assert.ThrowsAsync<ArgumentException>(() => CreateClient(inner).SendSellerDecisionAsync(ProposalId, decision));

        Assert.Equal(0, inner.CallCount);
    }

    [Fact]
    public async Task SendSellerDecisionAsync_NaNotificacaoPelaCredicarro_LancaBusinessRuleException()
    {
        const string json = """{ "tipo": "Seller.Integration.DecisionOnlySelfManaged", "titulo": "Regra de negócio não atendida", "status": 422 }""";

        var exception = await Assert.ThrowsAsync<CredicarroBusinessRuleException>(
            () => CreateClient(RespondWith(json, (HttpStatusCode)422)).SendSellerDecisionAsync(ProposalId, SellerDecision.Accepted));

        Assert.Equal("Seller.Integration.DecisionOnlySelfManaged", exception.ErrorCode);
    }

    [Fact]
    public async Task SendSellerDepositAccountAsync_EnviaODocumentoDoTitularEOTipoDeConta()
    {
        var inner = Status(204);

        await CreateClient(inner).SendSellerDepositAccountAsync(
            ProposalId, new SellerDepositAccount("11.222.333/0001-81", "001", "1234", "5", "123456", "7", DepositAccountType.Payment));

        var request = inner.Requests.Single();
        Assert.Equal(BasePath + "/seller/deposit-account", request.Path);
        Assert.False(request.HasHeader("Idempotency-Key"));

        using var body = JsonDocument.Parse(request.Body);
        Assert.Equal("11.222.333/0001-81", body.RootElement.GetProperty("documentoTitular").GetString());
        Assert.Equal("001", body.RootElement.GetProperty("codigoBanco").GetString());
        Assert.Equal("1234", body.RootElement.GetProperty("agencia").GetString());
        Assert.Equal("5", body.RootElement.GetProperty("digitoAgencia").GetString());
        Assert.Equal("123456", body.RootElement.GetProperty("conta").GetString());
        Assert.Equal("7", body.RootElement.GetProperty("digitoConta").GetString());
        Assert.Equal("PAGAMENTO", body.RootElement.GetProperty("tipoConta").GetString());
    }

    [Fact]
    public async Task SendSellerDepositAccountAsync_ComFalhaTransitoria_RepetePorqueReenviarSubstitui()
    {
        var inner = new FakeHttpMessageHandler((_, callIndex) => Task.FromResult(TestApiClientFactory.Status(callIndex == 1 ? 503 : 204)));

        await CreateClient(inner).SendSellerDepositAccountAsync(
            ProposalId, new SellerDepositAccount("98765432100", "001", "1234", "5", "123456", "7", DepositAccountType.Checking));

        Assert.Equal(2, inner.CallCount);
    }

    [Fact]
    public async Task SendSellerDepositAccountAsync_ComTipoInvalido_LancaArgumentException()
    {
        await Assert.ThrowsAsync<ArgumentException>(
            () => CreateClient(Status(204)).SendSellerDepositAccountAsync(
                ProposalId, new SellerDepositAccount("98765432100", "001", "1234", "5", "123456", "7", (DepositAccountType)99)));
    }

    [Fact]
    public async Task SendSellerCompanyAsync_EnviaOsDadosDaEmpresaComADataSemHorario()
    {
        var inner = Status(204);

        await CreateClient(inner).SendSellerCompanyAsync(
            ProposalId,
            new SellerCompany("Loja Exemplo LTDA", "Loja Exemplo", "11222333000181", "contato@exemplo.com", "+55 (11) 99999-9999", new DateTime(2020, 1, 1, 15, 30, 0)));

        var request = inner.Requests.Single();
        Assert.Equal(BasePath + "/seller/company", request.Path);
        Assert.False(request.HasHeader("Idempotency-Key"));

        using var body = JsonDocument.Parse(request.Body);
        Assert.Equal("Loja Exemplo LTDA", body.RootElement.GetProperty("razao_social").GetString());
        Assert.Equal("Loja Exemplo", body.RootElement.GetProperty("nome_fantasia").GetString());
        Assert.Equal("11222333000181", body.RootElement.GetProperty("cnpj").GetString());
        Assert.Equal("contato@exemplo.com", body.RootElement.GetProperty("email").GetString());
        Assert.Equal("+55 (11) 99999-9999", body.RootElement.GetProperty("telefone").GetString());
        Assert.Equal("2020-01-01", body.RootElement.GetProperty("data_abertura").GetString());
    }

    [Fact]
    public async Task SendSellerCompanyAsync_ComFalhaTransitoria_NaoRepete()
    {
        var inner = Status(503);

        await Assert.ThrowsAnyAsync<Exception>(
            () => CreateClient(inner).SendSellerCompanyAsync(
                ProposalId, new SellerCompany("Loja", "Loja", "11222333000181", "a@b.com", "+55 (11) 99999-9999", new DateTime(2020, 1, 1))));

        Assert.Equal(1, inner.CallCount);
    }

    [Fact]
    public async Task RotasDoVendedor_ComArgumentoNulo_LancamArgumentNullException()
    {
        var client = CreateClient(Status(204));

        await Assert.ThrowsAsync<ArgumentNullException>(() => client.RequestSellerNotificationAsync(ProposalId, null!));
        await Assert.ThrowsAsync<ArgumentNullException>(() => client.SendSellerAsync(ProposalId, null!));
        await Assert.ThrowsAsync<ArgumentNullException>(() => client.SendSellerDepositAccountAsync(ProposalId, null!));
        await Assert.ThrowsAsync<ArgumentNullException>(() => client.SendSellerCompanyAsync(ProposalId, null!));
    }

    [Fact]
    public void ToString_DosEnviosDoVendedor_NaoExpoeDadosPessoais()
    {
        var seller = ProposalSeller.Individual("Maria da Silva", "98765432100", "vendedor@exemplo.com", "+55 (11) 99999-9999").ToString();
        var notification = new SellerNotificationRequest(SellerPersonType.Individual, "vendedor@exemplo.com", "+55 (11) 99999-9999").ToString();
        var account = new SellerDepositAccount("98765432100", "001", "1234", "5", "123456", "7", DepositAccountType.Checking).ToString();

        foreach (var text in new[] { seller, notification, account })
        {
            Assert.DoesNotContain("98765432100", text);
            Assert.DoesNotContain("vendedor@exemplo.com", text);
            Assert.DoesNotContain("99999-9999", text);
            Assert.DoesNotContain("123456", text);
        }

        Assert.DoesNotContain("Maria", seller);
    }

    [Theory]
    [InlineData("VENDEDOR_ACEITOU", ProposalEventReason.SellerAccepted)]
    [InlineData("VENDEDOR_RECUSOU", ProposalEventReason.SellerRefused)]
    public void Webhook_ComMotivoDoVendedorEVendedor_MapeiaMotivoEDadosDoVendedor(string reason, ProposalEventReason expected)
    {
        var body = $$"""
            {
                "id_proposta": "bea8d060-f93d-48eb-b6c4-45f64483cdd9",
                "enum_status": 2,
                "status": "APROVADA",
                "motivo_evento": "{{reason}}",
                "motivo_recusa": null,
                "data_evento": "2026-10-12T17:20:31.512+00:00",
                "comprador": null,
                "loja": null,
                "vendedor": {{SellerJson}}
            }
            """;

        var evento = CredicarroWebhookEvent.ParseUnverified(body);

        Assert.Equal(expected, evento.EventReason);
        Assert.Equal("11222333000181", evento.Seller!.Document);
        Assert.Equal(SellerPersonType.Company, evento.SellerDetails!.PersonType);
        Assert.Equal(SellerDecision.Accepted, evento.SellerDetails.Decision);
        Assert.Equal(PendingActionKind.SendSellerCompany, Assert.Single(evento.GetPendingActions()).Kind);
    }
}
