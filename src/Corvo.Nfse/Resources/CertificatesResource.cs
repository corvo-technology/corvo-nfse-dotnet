using System.Net.Http.Headers;
using System.Text.Json;
using Corvo.Nfse.Transport;

namespace Corvo.Nfse;

/// <summary>Certificates of a company (upload, list, remove) and, in the office mode, of the office.</summary>
public sealed class CertificatesResource
{
    private readonly HttpTransport _http;

    internal CertificatesResource(HttpTransport http) => _http = http;

    /// <summary>
    /// Uploads an A1 certificate (<c>POST /v1/companies/{id}/certificates</c>) as
    /// <c>multipart/form-data</c> with a <c>file</c> part (application/x-pkcs12) and a
    /// <c>password</c> part.
    /// </summary>
    /// <param name="companyId">The company the certificate belongs to.</param>
    /// <param name="file">The raw .p12/.pfx bytes.</param>
    /// <param name="password">The certificate password.</param>
    /// <param name="fileName">File name for the part; defaults to <c>certificate.p12</c>.</param>
    /// <param name="ct">Cancellation token.</param>
    public async Task<Result<Certificate>> UploadAsync(
        string companyId,
        byte[] file,
        string password,
        string? fileName = null,
        CancellationToken ct = default)
        => await _http
            .SendMultipartAsync<Certificate>(
                $"/companies/{Uri.EscapeDataString(companyId)}/certificates",
                CertificateForm(file, password, fileName),
                ct)
            .ConfigureAwait(false);

    /// <summary>Office mode: lists the office certificates (<c>GET /v1/certificates</c>).</summary>
    public Task<Result<Paginated<ProxyCertificate>>> ListOfficeAsync(
        int? limit = null,
        string? cursor = null,
        CancellationToken ct = default)
        => _http.ListAsync<ProxyCertificate>(
            "/certificates",
            HttpTransport.Query(("limit", limit), ("cursor", cursor)),
            HttpTransport.MapPlain<ProxyCertificate>(),
            ct);

    /// <summary>Walks every page of <see cref="ListOfficeAsync"/>; a page failure is yielded as an error result.</summary>
    public IAsyncEnumerable<Result<ProxyCertificate>> IterateOfficeAsync(
        int? limit = null,
        string? cursor = null,
        CancellationToken ct = default)
        => _http.IterateAsync<ProxyCertificate>(
            "/certificates",
            HttpTransport.Query(("limit", limit), ("cursor", cursor)),
            HttpTransport.MapPlain<ProxyCertificate>(),
            ct);

    /// <summary>
    /// Office mode: uploads the certificate of the accountant (<c>POST /v1/certificates</c>), not tied to a
    /// company. Point companies to it with <c>Companies.UpdateAsync</c> or <c>Companies.CreateBatchAsync</c>.
    /// </summary>
    public Task<Result<ProxyCertificate>> UploadOfficeAsync(
        byte[] file,
        string password,
        string? fileName = null,
        CancellationToken ct = default)
        => _http.SendMultipartAsync<ProxyCertificate>("/certificates", CertificateForm(file, password, fileName), ct);

    /// <summary>
    /// Office mode: replaces an office certificate (<c>POST /v1/certificates/{id}/replace</c>); every company
    /// using the old one moves to the new one.
    /// </summary>
    public Task<Result<ReplacedProxyCertificate>> ReplaceOfficeAsync(
        string certificateId,
        byte[] file,
        string password,
        string? fileName = null,
        CancellationToken ct = default)
        => _http.SendMultipartAsync<ReplacedProxyCertificate>(
            $"/certificates/{Uri.EscapeDataString(certificateId)}/replace",
            CertificateForm(file, password, fileName),
            ct);

    /// <summary>
    /// Office mode: removes an office certificate (<c>DELETE /v1/certificates/{id}</c>). Fails with
    /// <see cref="OfficeErrorCodes.CertificateInUse"/> while a company still issues with it.
    /// </summary>
    public Task<Result<bool>> RemoveOfficeAsync(string certificateId, CancellationToken ct = default)
        => _http.RequestAckAsync(HttpMethod.Delete, $"/certificates/{Uri.EscapeDataString(certificateId)}", ct: ct);

    private static MultipartFormDataContent CertificateForm(byte[] file, string password, string? fileName)
    {
        var resolvedName = fileName ?? "certificate.p12";
        var form = new MultipartFormDataContent();

        // Pin each part's Content-Disposition explicitly instead of relying on
        // MultipartFormDataContent's name/filename overloads: the raw body must
        // carry the quoted RFC 7578 form (`name="file"; filename="..."`,
        // `name="password"`) exactly as the canonical Node SDK sends it.
        var fileContent = new ByteArrayContent(file);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/x-pkcs12");
        fileContent.Headers.TryAddWithoutValidation(
            "Content-Disposition",
            $"form-data; name=\"file\"; filename={QuoteHeaderValue(resolvedName)}");
        form.Add(fileContent);

        var passwordContent = new StringContent(password);
        passwordContent.Headers.TryAddWithoutValidation(
            "Content-Disposition",
            "form-data; name=\"password\"");
        form.Add(passwordContent);

        return form;
    }

    /// <summary>
    /// Wraps <paramref name="value"/> in double quotes for a Content-Disposition
    /// parameter, escaping per RFC 7578 and stripping CR/LF.
    /// </summary>
    private static string QuoteHeaderValue(string value)
    {
        var safe = value
            .Replace("\r", string.Empty, StringComparison.Ordinal)
            .Replace("\n", string.Empty, StringComparison.Ordinal)
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("\"", "\\\"", StringComparison.Ordinal);
        return $"\"{safe}\"";
    }

    /// <summary>Lists a company's certificates (<c>GET /v1/companies/{id}/certificates</c>).</summary>
    public Task<Result<Paginated<Certificate>>> ListAsync(
        string companyId,
        int? limit = null,
        string? cursor = null,
        CancellationToken ct = default)
        => _http.ListAsync<Certificate>(
            $"/companies/{Uri.EscapeDataString(companyId)}/certificates",
            HttpTransport.Query(("limit", limit), ("cursor", cursor)),
            HttpTransport.MapPlain<Certificate>(),
            ct);

    /// <summary>Removes a certificate (<c>DELETE /v1/companies/{cid}/certificates/{certId}</c>).</summary>
    public async Task<Result<bool>> RemoveAsync(string companyId, string certificateId, CancellationToken ct = default)
    {
        var result = await _http
            .RequestAsync<JsonElement>(
                HttpMethod.Delete,
                $"/companies/{Uri.EscapeDataString(companyId)}/certificates/{Uri.EscapeDataString(certificateId)}",
                ct: ct)
            .ConfigureAwait(false);
        return result.Error is null
            ? new Result<bool>(true, null)
            : new Result<bool>(false, result.Error);
    }
}
