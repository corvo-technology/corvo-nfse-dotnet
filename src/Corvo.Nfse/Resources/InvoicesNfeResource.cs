using System.Text.Json;
using System.Text.Json.Nodes;
using Corvo.Nfse.Transport;

namespace Corvo.Nfse;

// NF-e (model 55) and NFC-e (model 65) on the same /v1/invoices routes: the methods below take and return
// the product-invoice types. NF-e and NFC-e are issued in test only for now; live answers NFE_PRODUCTION_DISABLED.
public sealed partial class InvoicesResource
{
    /// <summary>
    /// Issues an NF-e (<c>POST /v1/invoices</c> with <c>type: "nfe"</c>, <c>202</c>). The <c>Idempotency-Key</c> is
    /// <b>required</b>: without it the API answers <c>400 IDEMPOTENCY_KEY_REQUIRED</c>. Repeating a key with the same
    /// body returns the same <c>Id</c> with <c>Replayed = true</c>. With <see cref="NfeCreateParams.Options"/> set to
    /// <c>SCHEDULE</c> or <c>RECURRING</c> the result is a <see cref="Schedule"/>. Check a note first with <see cref="ValidateAsync(NfeCreateParams, bool, CancellationToken)"/>.
    /// </summary>
    public Task<Result<NfeCreateResult>> CreateNfeAsync(
        NfeCreateParams parameters,
        string idempotencyKey,
        CancellationToken ct = default)
        => CreateProductAsync(parameters, idempotencyKey, ct);

    /// <summary>
    /// Issues an NFC-e (<c>POST /v1/invoices</c> with <c>type: "nfce"</c>). The <c>Idempotency-Key</c> is
    /// <b>required</b>. With <see cref="NfceCreateParams.Contingency"/> <c>offline</c> (or when Corvo goes offline by
    /// itself) the answer is <c>201</c> with the key, QR Code and links already filled in <see cref="NfeAccepted"/>.
    /// An NFC-e cannot be scheduled.
    /// </summary>
    public async Task<Result<NfeAccepted>> CreateNfceAsync(
        NfceCreateParams parameters,
        string idempotencyKey,
        CancellationToken ct = default)
    {
        var result = await CreateProductAsync(parameters, idempotencyKey, ct).ConfigureAwait(false);
        return new Result<NfeAccepted>(result.Data?.Accepted, result.Error);
    }

    private async Task<Result<NfeCreateResult>> CreateProductAsync(object parameters, string idempotencyKey, CancellationToken ct)
    {
        var result = await _http
            .RequestAsync<JsonElement>(HttpMethod.Post, "/invoices", body: parameters, idempotencyKey: idempotencyKey, ct: ct)
            .ConfigureAwait(false);
        if (result.Error is not null)
        {
            return new Result<NfeCreateResult>(default, result.Error);
        }

        if (result.Data.ValueKind != JsonValueKind.Object)
        {
            return new Result<NfeCreateResult>(default, null);
        }

        try
        {
            var created = result.Data.TryGetProperty("anchor_on", out _)
                ? new NfeCreateResult { Schedule = HttpTransport.Deserialize<Schedule>(result.Data) }
                : new NfeCreateResult { Accepted = HttpTransport.Deserialize<NfeAccepted>(result.Data) };
            return new Result<NfeCreateResult>(created, null);
        }
        catch (JsonException)
        {
            return new Result<NfeCreateResult>(default, new CorvoApiError(202, "invalid_json", "Invalid JSON in response"));
        }
    }

    /// <summary>
    /// Dry-run of an NF-e (<c>POST /v1/invoices/validate</c>): runs every check and the official XSD without saving,
    /// sending or charging anything. Success is <c>Valid == true</c> with the key the note would get; a refusal is an
    /// error with <c>422</c> and all the problems in <c>Details</c> (<c>NFE_VALIDATION_FAILED</c>).
    /// <paramref name="includeXml"/> adds the preview XML.
    /// </summary>
    public Task<Result<NfeValidation>> ValidateAsync(NfeCreateParams parameters, bool includeXml = false, CancellationToken ct = default)
        => ValidateProductAsync(parameters, includeXml, ct);

    /// <summary>Dry-run of an NFC-e (<c>POST /v1/invoices/validate</c> with <c>type: "nfce"</c>); see the NF-e overload.</summary>
    public Task<Result<NfeValidation>> ValidateAsync(NfceCreateParams parameters, bool includeXml = false, CancellationToken ct = default)
        => ValidateProductAsync(parameters, includeXml, ct);

    private Task<Result<NfeValidation>> ValidateProductAsync(object parameters, bool includeXml, CancellationToken ct)
        => _http.RequestAsync<NfeValidation>(
            HttpMethod.Post,
            "/invoices/validate",
            body: parameters,
            query: includeXml ? HttpTransport.Query(("includeXml", "true")) : null,
            ct: ct);

    /// <summary>
    /// Estimates the taxes of an NF-e or NFC-e (<c>POST /v1/invoices/calculate</c> with <c>type: "nfe"</c> or
    /// <c>"nfce"</c>). The answer is a <see cref="ProductCalculation"/>
    /// (items, totals, warnings), not the NFS-e calculation.
    /// </summary>
    public Task<Result<ProductCalculation>> CalculateAsync(ProductCalculateParams parameters, CancellationToken ct = default)
        => _http.RequestAsync<ProductCalculation>(HttpMethod.Post, "/invoices/calculate", body: parameters, ct: ct);

    /// <summary>
    /// Fetches any invoice by id (<c>GET /v1/invoices/{id}</c>) as an <see cref="InvoiceDocument"/>: the
    /// <c>type</c> tells an NFS-e from an NF-e or NFC-e.
    /// </summary>
    public async Task<Result<InvoiceDocument>> GetDocumentAsync(string id, CancellationToken ct = default)
        => ToDocument(await _http
            .RequestAsync<JsonElement>(HttpMethod.Get, $"/invoices/{Uri.EscapeDataString(id)}", ct: ct)
            .ConfigureAwait(false));

    /// <summary>
    /// Fetches an invoice by your own reference (<c>GET /v1/invoices/external/{externalId}</c>), exact match, for
    /// any type. <c>404</c> when none; <c>409 EXTERNAL_ID_AMBIGUOUS</c> when the same reference is on more than one note
    /// (then <c>Error.Matches</c> lists them: id, type, status, createdAt).
    /// </summary>
    public async Task<Result<InvoiceDocument>> GetByExternalIdAsync(string externalId, CancellationToken ct = default)
        => ToDocument(await _http
            .RequestAsync<JsonElement>(HttpMethod.Get, $"/invoices/external/{Uri.EscapeDataString(externalId)}", ct: ct)
            .ConfigureAwait(false));

    private static Result<InvoiceDocument> ToDocument(Result<JsonElement> result)
    {
        if (result.Error is not null)
        {
            return new Result<InvoiceDocument>(default, result.Error);
        }

        if (result.Data.ValueKind != JsonValueKind.Object)
        {
            return new Result<InvoiceDocument>(default, null);
        }

        try
        {
            var type = result.Data.TryGetProperty("type", out var t) && t.ValueKind == JsonValueKind.String
                ? t.GetString()!
                : DocumentTypes.Nfse;
            var document = type is DocumentTypes.Nfe or DocumentTypes.Nfce
                ? new InvoiceDocument { Type = type, Nfe = HttpTransport.Deserialize<Nfe>(result.Data) }
                : new InvoiceDocument { Type = type, Nfse = HttpTransport.Deserialize<Invoice>(result.Data) };
            return new Result<InvoiceDocument>(document, null);
        }
        catch (JsonException)
        {
            return new Result<InvoiceDocument>(default, new CorvoApiError(200, "invalid_json", "Invalid JSON in response"));
        }
    }

    /// <summary>
    /// Lists NF-e or NFC-e (<c>GET /v1/invoices?type=nfe</c>). <paramref name="type"/> is <c>nfe</c> (default) or
    /// <c>nfce</c>; the filters of <see cref="InvoiceListParams"/> apply.
    /// </summary>
    public Task<Result<Paginated<Nfe>>> ListNfeAsync(
        InvoiceListParams? parameters = null,
        string type = DocumentTypes.Nfe,
        CancellationToken ct = default)
        => _http.ListAsync<Nfe>("/invoices", ListQuery(parameters, type), HttpTransport.MapPlain<Nfe>(), ct);

    /// <summary>Walks every page of <see cref="ListNfeAsync"/>; a page failure is yielded as an error result.</summary>
    public IAsyncEnumerable<Result<Nfe>> IterateNfeAsync(
        InvoiceListParams? parameters = null,
        string type = DocumentTypes.Nfe,
        CancellationToken ct = default)
        => _http.IterateAsync<Nfe>("/invoices", ListQuery(parameters, type), HttpTransport.MapPlain<Nfe>(), ct);

    /// <summary>Lists invoices of every type at once (<c>GET /v1/invoices?type=all</c>) as short <see cref="InvoiceSummary"/> items.</summary>
    public Task<Result<Paginated<InvoiceSummary>>> ListAllAsync(InvoiceListParams? parameters = null, CancellationToken ct = default)
        => _http.ListAsync<InvoiceSummary>("/invoices", ListQuery(parameters, DocumentTypes.All), HttpTransport.MapPlain<InvoiceSummary>(), ct);

    /// <summary>Walks every page of <see cref="ListAllAsync"/>; a page failure is yielded as an error result.</summary>
    public IAsyncEnumerable<Result<InvoiceSummary>> IterateAllAsync(InvoiceListParams? parameters = null, CancellationToken ct = default)
        => _http.IterateAsync<InvoiceSummary>("/invoices", ListQuery(parameters, DocumentTypes.All), HttpTransport.MapPlain<InvoiceSummary>(), ct);

    /// <summary>The history of an NF-e or NFC-e (<c>GET /v1/invoices/{id}/events</c>): status changes and events, oldest first, without pages.</summary>
    public Task<Result<IReadOnlyList<NfeTimelineEntry>>> NfeEventsAsync(string id, CancellationToken ct = default)
        => _http.RequestAsync<IReadOnlyList<NfeTimelineEntry>>(HttpMethod.Get, $"/invoices/{Uri.EscapeDataString(id)}/events", ct: ct);

    /// <summary>
    /// Cancels an NF-e or NFC-e (<c>POST /v1/invoices/{id}/cancel</c>, <c>202</c>). <paramref name="justification"/> has
    /// 15 to 255 characters. The note moves to <c>cancelling</c> and becomes <c>cancelled</c> when the SEFAZ registers
    /// the event (webhook <c>nfe.document.cancelled</c>). An NFC-e can be cancelled within 30 minutes of the authorization.
    /// </summary>
    public Task<Result<Nfe>> CancelNfeAsync(string id, string justification, CancellationToken ct = default)
        => _http.RequestAsync<Nfe>(
            HttpMethod.Post,
            $"/invoices/{Uri.EscapeDataString(id)}/cancel",
            body: new JsonObject { ["justification"] = justification },
            ct: ct);

    /// <summary>
    /// Sends a correction letter (CC-e) for an authorized NF-e (<c>POST /v1/invoices/{id}/corrections</c>, <c>202</c>).
    /// <paramref name="correction"/> has 15 to 1000 characters; it cannot change values, taxes, parties or dates. Up to 20
    /// letters per note. The event comes back <c>pending</c>; the result is in the webhook <c>nfe.document.corrected</c>
    /// and in <see cref="NfeEventsAsync"/>. An NFC-e has no correction letter (<c>422 INVOICE_OPERATION_NOT_SUPPORTED</c>).
    /// </summary>
    public Task<Result<NfeEvent>> CorrectAsync(string id, string correction, CancellationToken ct = default)
        => _http.RequestAsync<NfeEvent>(
            HttpMethod.Post,
            $"/invoices/{Uri.EscapeDataString(id)}/corrections",
            body: new JsonObject { ["correction"] = correction },
            ct: ct);

    /// <summary>Gives up a rejected NF-e or NFC-e (<c>POST /v1/invoices/{id}/discard</c>); its number can then be inutilized.</summary>
    public Task<Result<Nfe>> DiscardAsync(string id, CancellationToken ct = default)
        => _http.RequestAsync<Nfe>(HttpMethod.Post, $"/invoices/{Uri.EscapeDataString(id)}/discard", ct: ct);

    /// <summary>Asks the SEFAZ about a note by its access key (<c>POST /v1/invoices/{id}/sync</c>), for example one in <c>manual_review</c>.</summary>
    public Task<Result<Nfe>> SyncAsync(string id, CancellationToken ct = default)
        => _http.RequestAsync<Nfe>(HttpMethod.Post, $"/invoices/{Uri.EscapeDataString(id)}/sync", ct: ct);

    /// <summary>
    /// Corrects a rejected NF-e and sends it again (<c>PUT /v1/invoices/{id}</c>): the body replaces the content, the
    /// number is kept and a new key is drawn. <c>202</c> (<c>queued</c>); the same body again returns <c>Replayed = true</c>.
    /// Any other state answers <c>409 NFE_INVALID_STATE</c>.
    /// </summary>
    public Task<Result<NfeAccepted>> ResubmitAsync(string id, NfeCreateParams parameters, CancellationToken ct = default)
        => _http.RequestAsync<NfeAccepted>(HttpMethod.Put, $"/invoices/{Uri.EscapeDataString(id)}", body: parameters, ct: ct);

    /// <summary>Corrects a rejected NFC-e and sends it again (<c>PUT /v1/invoices/{id}</c>); see the NF-e overload.</summary>
    public Task<Result<NfeAccepted>> ResubmitAsync(string id, NfceCreateParams parameters, CancellationToken ct = default)
        => _http.RequestAsync<NfeAccepted>(HttpMethod.Put, $"/invoices/{Uri.EscapeDataString(id)}", body: parameters, ct: ct);

    /// <summary>
    /// Voids a range of numbers that will never be used (<c>POST /v1/invoices/inutilizations</c>), optionally idempotent.
    /// The request comes back <c>pending</c> (<c>202</c>); the result is in the webhooks <c>nfe.inutilization.*</c> /
    /// <c>nfce.inutilization.*</c> and in <see cref="ListInutilizationsAsync"/>. It cannot be undone.
    /// </summary>
    public Task<Result<NfeInutilization>> CreateInutilizationAsync(
        NfeInutilizationParams parameters,
        string? idempotencyKey = null,
        CancellationToken ct = default)
        => _http.RequestAsync<NfeInutilization>(
            HttpMethod.Post,
            "/invoices/inutilizations",
            body: parameters,
            idempotencyKey: idempotencyKey,
            ct: ct);

    /// <summary>Lists the inutilization requests (<c>GET /v1/invoices/inutilizations</c>).</summary>
    public Task<Result<Paginated<NfeInutilization>>> ListInutilizationsAsync(NfeInutilizationListParams parameters, CancellationToken ct = default)
        => _http.ListAsync<NfeInutilization>(
            "/invoices/inutilizations",
            HttpTransport.Query(
                ("type", parameters.Type),
                ("companyId", parameters.CompanyId),
                ("status", parameters.Status),
                ("limit", parameters.Limit),
                ("cursor", parameters.Cursor)),
            HttpTransport.MapPlain<NfeInutilization>(),
            ct);

    /// <summary>
    /// Lists the numbers that were skipped per company and series (<c>GET /v1/invoices/number-gaps</c>);
    /// <paramref name="type"/> is <c>nfe</c> or <c>nfce</c>.
    /// </summary>
    public Task<Result<IReadOnlyList<NfeNumberGap>>> NumberGapsAsync(string type, string? companyId = null, CancellationToken ct = default)
        => _http.RequestAsync<IReadOnlyList<NfeNumberGap>>(
            HttpMethod.Get,
            "/invoices/number-gaps",
            query: HttpTransport.Query(("type", type), ("companyId", companyId)),
            ct: ct);

    private static Dictionary<string, string?> ListQuery(InvoiceListParams? parameters, string type)
    {
        parameters ??= new InvoiceListParams();
        return HttpTransport.Query(
            ("type", type),
            ("companyId", parameters.CompanyId),
            ("status", parameters.Status),
            ("from", parameters.From),
            ("to", parameters.To),
            ("externalId", parameters.ExternalId),
            ("customerTaxId", parameters.CustomerTaxId),
            ("origin", parameters.Origin),
            ("limit", parameters.Limit),
            ("cursor", parameters.Cursor));
    }
}
