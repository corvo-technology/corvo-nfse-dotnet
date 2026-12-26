using System.Text.Json;
using Corvo.Nfse.Transport;

namespace Corvo.Nfse;

/// <summary>Companies: create, list, iterate, get, update, remove, NF-e settings.</summary>
public sealed class CompaniesResource
{
    private readonly HttpTransport _http;

    internal CompaniesResource(HttpTransport http) => _http = http;

    /// <summary>Creates a company (<c>POST /v1/companies</c>).</summary>
    public Task<Result<Company>> CreateAsync(CompanyCreateParams parameters, CancellationToken ct = default)
        => _http.RequestAsync<Company>(HttpMethod.Post, "/companies", body: parameters, ct: ct);

    /// <summary>Lists companies (<c>GET /v1/companies</c>).</summary>
    public Task<Result<Paginated<Company>>> ListAsync(int? limit = null, string? cursor = null, CancellationToken ct = default)
        => _http.ListAsync<Company>(
            "/companies",
            HttpTransport.Query(("limit", limit), ("cursor", cursor)),
            HttpTransport.MapPlain<Company>(),
            ct);

    /// <summary>Walks every page of companies; a page failure is yielded as an error result.</summary>
    public IAsyncEnumerable<Result<Company>> IterateAsync(int? limit = null, string? cursor = null, CancellationToken ct = default)
        => _http.IterateAsync<Company>(
            "/companies",
            HttpTransport.Query(("limit", limit), ("cursor", cursor)),
            HttpTransport.MapPlain<Company>(),
            ct);

    /// <summary>Lists the companies in a power of attorney state (<see cref="ProxyStatuses"/>).</summary>
    public Task<Result<Paginated<Company>>> ListByProxyStatusAsync(
        string proxyStatus,
        int? limit = null,
        string? cursor = null,
        CancellationToken ct = default)
        => _http.ListAsync<Company>(
            "/companies",
            HttpTransport.Query(("proxyStatus", proxyStatus), ("limit", limit), ("cursor", cursor)),
            HttpTransport.MapPlain<Company>(),
            ct);

    /// <summary>Walks every page of <see cref="ListByProxyStatusAsync"/>; a page failure is yielded as an error result.</summary>
    public IAsyncEnumerable<Result<Company>> IterateByProxyStatusAsync(
        string proxyStatus,
        int? limit = null,
        string? cursor = null,
        CancellationToken ct = default)
        => _http.IterateAsync<Company>(
            "/companies",
            HttpTransport.Query(("proxyStatus", proxyStatus), ("limit", limit), ("cursor", cursor)),
            HttpTransport.MapPlain<Company>(),
            ct);

    /// <summary>
    /// Office mode: registers up to 100 companies from their CNPJ (<c>POST /v1/companies/batch</c>). Each row
    /// is answered on its own, so a success result can still hold rows with <c>error</c>.
    /// </summary>
    public Task<Result<CompanyBatchResult>> CreateBatchAsync(CompanyBatchCreateParams parameters, CancellationToken ct = default)
        => _http.RequestAsync<CompanyBatchResult>(HttpMethod.Post, "/companies/batch", body: parameters, ct: ct);

    /// <summary>Fetches one company (<c>GET /v1/companies/{id}</c>).</summary>
    public Task<Result<Company>> GetAsync(string id, CancellationToken ct = default)
        => _http.RequestAsync<Company>(HttpMethod.Get, $"/companies/{Uri.EscapeDataString(id)}", ct: ct);

    /// <summary>
    /// Updates a company (<c>PATCH /v1/companies/{id}</c>). Unset fields are omitted;
    /// assign <c>null</c> to <see cref="Optional{T}"/> fields to clear them server-side.
    /// </summary>
    public Task<Result<Company>> UpdateAsync(string id, CompanyUpdateParams parameters, CancellationToken ct = default)
        => _http.RequestAsync<Company>(HttpMethod.Patch, $"/companies/{Uri.EscapeDataString(id)}", body: parameters.ToJson(), ct: ct);

    /// <summary>The NF-e settings of a company and what it still lacks to issue (<c>GET /v1/companies/{id}/nfe-settings</c>).</summary>
    public Task<Result<NfeSettings>> GetNfeSettingsAsync(string id, CancellationToken ct = default)
        => _http.RequestAsync<NfeSettings>(HttpMethod.Get, $"/companies/{Uri.EscapeDataString(id)}/nfe-settings", ct: ct);

    /// <summary>
    /// Sets the IE, tax regime (CRT), series and defaults for NF-e and NFC-e (<c>PUT /v1/companies/{id}/nfe-settings</c>).
    /// A wrong IE answers <c>422 STATE_REGISTRATION_INVALID</c>.
    /// </summary>
    public Task<Result<NfeSettings>> UpdateNfeSettingsAsync(string id, NfeSettingsUpdateParams parameters, CancellationToken ct = default)
        => _http.RequestAsync<NfeSettings>(
            HttpMethod.Put,
            $"/companies/{Uri.EscapeDataString(id)}/nfe-settings",
            body: parameters.ToJson(),
            ct: ct);

    /// <summary>Soft-deletes a company (<c>DELETE /v1/companies/{id}</c>).</summary>
    public async Task<Result<bool>> RemoveAsync(string id, CancellationToken ct = default)
    {
        var result = await _http
            .RequestAsync<JsonElement>(HttpMethod.Delete, $"/companies/{Uri.EscapeDataString(id)}", ct: ct)
            .ConfigureAwait(false);
        return result.Error is null
            ? new Result<bool>(true, null)
            : new Result<bool>(false, result.Error);
    }
}
