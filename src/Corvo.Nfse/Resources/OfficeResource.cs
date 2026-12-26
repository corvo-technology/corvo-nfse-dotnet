using Corvo.Nfse.Transport;

namespace Corvo.Nfse;

/// <summary>The office mode settings of the workspace.</summary>
public sealed class SettingsResource
{
    private readonly HttpTransport _http;

    internal SettingsResource(HttpTransport http) => _http = http;

    /// <summary>Reads the office mode settings (<c>GET /v1/settings</c>).</summary>
    public Task<Result<OfficeSettings>> GetAsync(CancellationToken ct = default)
        => _http.RequestAsync<OfficeSettings>(HttpMethod.Get, "/settings", ct: ct);

    /// <summary>Turns the office mode on or off and sets the default DPS series (<c>PATCH /v1/settings</c>).</summary>
    public Task<Result<OfficeSettings>> UpdateAsync(OfficeSettingsUpdateParams parameters, CancellationToken ct = default)
        => _http.RequestAsync<OfficeSettings>(HttpMethod.Patch, "/settings", body: parameters.ToJson(), ct: ct);
}

/// <summary>The yearly revenue limit of a MEI company.</summary>
public sealed class MeiLimitResource
{
    private readonly HttpTransport _http;

    internal MeiLimitResource(HttpTransport http) => _http = http;

    /// <summary>The limit used in <paramref name="year"/>, the current one by default (<c>GET /v1/companies/{id}/mei-limit</c>).</summary>
    public Task<Result<MeiLimit>> GetAsync(string companyId, int? year = null, CancellationToken ct = default)
        => _http.RequestAsync<MeiLimit>(
            HttpMethod.Get,
            $"/companies/{Uri.EscapeDataString(companyId)}/mei-limit",
            query: HttpTransport.Query(("year", year)),
            ct: ct);

    /// <summary>
    /// Sets what was billed outside Corvo in a year, in reais; it replaces the previous value and 0 clears it
    /// (<c>PUT /v1/companies/{id}/mei-limit/manual-revenue</c>).
    /// </summary>
    public Task<Result<MeiLimit>> SetManualRevenueAsync(string companyId, int year, decimal amount, CancellationToken ct = default)
        => _http.RequestAsync<MeiLimit>(
            HttpMethod.Put,
            $"/companies/{Uri.EscapeDataString(companyId)}/mei-limit/manual-revenue",
            body: new { year, amount },
            ct: ct);
}

/// <summary>Marketplaces of a company, used to fill the NF-e <c>intermediary</c>.</summary>
public sealed class NfeMarketplacesResource
{
    private readonly HttpTransport _http;

    internal NfeMarketplacesResource(HttpTransport http) => _http = http;

    /// <summary>Lists the saved marketplaces (<c>GET /v1/companies/{companyId}/nfe-marketplaces</c>).</summary>
    public Task<Result<IReadOnlyList<NfeMarketplace>>> ListAsync(string companyId, CancellationToken ct = default)
        => _http.RequestAsync<IReadOnlyList<NfeMarketplace>>(HttpMethod.Get, Path(companyId), ct: ct);

    /// <summary>Saves a marketplace; the same CNPJ updates the saved one (<c>POST /v1/companies/{companyId}/nfe-marketplaces</c>).</summary>
    public Task<Result<NfeMarketplace>> SaveAsync(string companyId, NfeMarketplaceSaveParams parameters, CancellationToken ct = default)
        => _http.RequestAsync<NfeMarketplace>(HttpMethod.Post, Path(companyId), body: parameters, ct: ct);

    /// <summary>Removes a marketplace (<c>DELETE .../nfe-marketplaces/{marketplaceId}</c>); issued NF-e keep their intermediary.</summary>
    public Task<Result<bool>> DeleteAsync(string companyId, string marketplaceId, CancellationToken ct = default)
        => _http.RequestAckAsync(HttpMethod.Delete, $"{Path(companyId)}/{Uri.EscapeDataString(marketplaceId)}", ct: ct);

    private static string Path(string companyId) => $"/companies/{Uri.EscapeDataString(companyId)}/nfe-marketplaces";
}
