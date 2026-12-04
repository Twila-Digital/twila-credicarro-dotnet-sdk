namespace Credicarro.Http;

/// <summary>
/// Reconhece as rotas da API pelo caminho (sem o prefixo <c>/integration</c>), para decidir idempotência e retry.
/// </summary>
internal static class ApiRoutes
{
    private static readonly string[] AutomaticIdempotencyRoutes =
    [
        "v1/customer",
        "v1/customer/address",
        "v1/customer/professional",
        "v1/proposal/simulation/financing",
        "v1/proposal/simulation/refinancing",
        "v2/proposal/simulation/financing",
        "v2/proposal/simulation/refinancing",
        "v1/proposal",
        "v2/proposal"
    ];

    /// <summary>
    /// Caminho a partir da versão da API (<c>v1/...</c> ou <c>v2/...</c>), sem barras nas pontas e sem query string.
    /// </summary>
    public static string GetApiPath(HttpRequestMessage request)
    {
        var uri = request.RequestUri;
        if (uri is null)
            return string.Empty;

        var rawPath = uri.IsAbsoluteUri ? uri.AbsolutePath : uri.OriginalString.Split('?')[0];
        var trimmed = rawPath.Trim('/');
        var padded = "/" + trimmed + "/";

        var v1 = padded.IndexOf("/v1/", StringComparison.OrdinalIgnoreCase);
        var v2 = padded.IndexOf("/v2/", StringComparison.OrdinalIgnoreCase);
        var index = FirstFound(v1, v2);

        return index < 0 ? trimmed : padded.Substring(index + 1).TrimEnd('/');
    }

    /// <summary>A menor das duas posições encontradas por IndexOf, ou -1 se nenhuma foi encontrada.</summary>
    private static int FirstFound(int first, int second)
    {
        if (first < 0)
            return second;

        if (second < 0)
            return first;

        return Math.Min(first, second);
    }

    public static bool IsAuthentication(string path) =>
        string.Equals(path, "v1/authentication/accesstoken", StringComparison.OrdinalIgnoreCase);

    /// <summary><c>POST v1/proposal/simulation/{financing|refinancing}/without-cpf</c>: só calcula, não grava nada e não usa chave.</summary>
    public static bool IsStatelessCalculation(string path) =>
        string.Equals(path, "v1/proposal/simulation/financing/without-cpf", StringComparison.OrdinalIgnoreCase)
        || string.Equals(path, "v1/proposal/simulation/refinancing/without-cpf", StringComparison.OrdinalIgnoreCase);

    public static bool RequiresAutomaticIdempotencyKey(string path) =>
        Array.Exists(AutomaticIdempotencyRoutes, route => string.Equals(path, route, StringComparison.OrdinalIgnoreCase))
        || IsDocumentUpload(path);

    /// <summary><c>POST v2/proposal/{id}/document</c></summary>
    public static bool IsDocumentUpload(string path) => IsProposalAction(path, "document");

    /// <summary>
    /// <c>POST v2/proposal/{id}/vehicle-detail</c>, <c>deposit-account</c> e <c>seller/deposit-account</c> (semântica de substituição).
    /// </summary>
    public static bool IsReplaceSemantics(string path) =>
        IsProposalAction(path, "vehicle-detail") || IsProposalAction(path, "deposit-account") || IsSellerAction(path, "deposit-account");

    /// <summary><c>POST v1/webhook/audit/{id}/resend</c></summary>
    public static bool IsWebhookResend(string path)
    {
        var segments = path.Split('/');

        return segments.Length == 5
            && string.Equals(segments[0], "v1", StringComparison.OrdinalIgnoreCase)
            && string.Equals(segments[1], "webhook", StringComparison.OrdinalIgnoreCase)
            && string.Equals(segments[2], "audit", StringComparison.OrdinalIgnoreCase)
            && segments[3].Length > 0
            && string.Equals(segments[4], "resend", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary><c>PUT/DELETE v1/webhook/{id}</c></summary>
    public static bool IsWebhookResource(string path)
    {
        var segments = path.Split('/');

        return segments.Length == 3
            && string.Equals(segments[0], "v1", StringComparison.OrdinalIgnoreCase)
            && string.Equals(segments[1], "webhook", StringComparison.OrdinalIgnoreCase)
            && segments[2].Length > 0;
    }

    private static bool IsSellerAction(string path, string action)
    {
        var segments = path.Split('/');

        return segments.Length == 5
            && string.Equals(segments[0], "v2", StringComparison.OrdinalIgnoreCase)
            && string.Equals(segments[1], "proposal", StringComparison.OrdinalIgnoreCase)
            && segments[2].Length > 0
            && string.Equals(segments[3], "seller", StringComparison.OrdinalIgnoreCase)
            && string.Equals(segments[4], action, StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsProposalAction(string path, string action)
    {
        var segments = path.Split('/');

        return segments.Length == 4
            && string.Equals(segments[0], "v2", StringComparison.OrdinalIgnoreCase)
            && string.Equals(segments[1], "proposal", StringComparison.OrdinalIgnoreCase)
            && segments[2].Length > 0
            && string.Equals(segments[3], action, StringComparison.OrdinalIgnoreCase);
    }
}
