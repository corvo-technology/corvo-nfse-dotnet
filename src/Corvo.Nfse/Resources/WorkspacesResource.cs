using Corvo.Nfse.Transport;

namespace Corvo.Nfse;

/// <summary>
/// The workspaces that use your plan: create, list, iterate, get, update, usage. These routes need a
/// <c>full_access</c> key and never take <c>Corvo-Workspace</c>, so the client's workspace is not sent.
/// </summary>
public sealed class WorkspacesResource
{
    private readonly HttpTransport _http;

    internal WorkspacesResource(HttpTransport http) => _http = http;

    /// <summary>
    /// Creates a workspace (<c>POST /v1/workspaces</c>). Needs an active paid plan, with a test key too. No API key
    /// is created: keep using yours with <see cref="CorvoClient.WithWorkspace"/>. The same
    /// <see cref="WorkspaceCreateParams.ExternalId"/> or <paramref name="idempotencyKey"/> again answers the
    /// existing workspace, unchanged.
    /// </summary>
    public Task<Result<Workspace>> CreateAsync(
        WorkspaceCreateParams parameters,
        string? idempotencyKey = null,
        CancellationToken ct = default)
        => _http.RequestAsync<Workspace>(HttpMethod.Post, "/workspaces", body: parameters, idempotencyKey: idempotencyKey, ct: ct);

    /// <summary>
    /// Lists the workspaces that use your plan, newest first (<c>GET /v1/workspaces</c>); the workspace of the plan
    /// itself is not listed. <paramref name="externalId"/> keeps only the one with that reference.
    /// </summary>
    public Task<Result<Paginated<Workspace>>> ListAsync(
        string? externalId = null,
        int? limit = null,
        string? cursor = null,
        CancellationToken ct = default)
        => _http.ListAsync<Workspace>(
            "/workspaces",
            HttpTransport.Query(("externalId", externalId), ("limit", limit), ("cursor", cursor)),
            HttpTransport.MapPlain<Workspace>(),
            ct);

    /// <summary>Walks every page of <see cref="ListAsync"/>; a page failure is yielded as an error result.</summary>
    public IAsyncEnumerable<Result<Workspace>> IterateAsync(
        string? externalId = null,
        int? limit = null,
        string? cursor = null,
        CancellationToken ct = default)
        => _http.IterateAsync<Workspace>(
            "/workspaces",
            HttpTransport.Query(("externalId", externalId), ("limit", limit), ("cursor", cursor)),
            HttpTransport.MapPlain<Workspace>(),
            ct);

    /// <summary>Fetches a workspace (<c>GET /v1/workspaces/{id}</c>).</summary>
    public Task<Result<Workspace>> GetAsync(string id, CancellationToken ct = default)
        => _http.RequestAsync<Workspace>(HttpMethod.Get, $"/workspaces/{Uri.EscapeDataString(id)}", ct: ct);

    /// <summary>Changes the name, the monthly limit or the reference (<c>PATCH /v1/workspaces/{id}</c>).</summary>
    public Task<Result<Workspace>> UpdateAsync(string id, WorkspaceUpdateParams parameters, CancellationToken ct = default)
        => _http.RequestAsync<Workspace>(
            HttpMethod.Patch,
            $"/workspaces/{Uri.EscapeDataString(id)}",
            body: parameters.ToJson(),
            ct: ct);

    /// <summary>Notes used by your plan and by each workspace (<c>GET /v1/workspaces/usage</c>).</summary>
    public Task<Result<WorkspaceUsageReport>> UsageAsync(CancellationToken ct = default)
        => _http.RequestAsync<WorkspaceUsageReport>(HttpMethod.Get, "/workspaces/usage", ct: ct);
}
