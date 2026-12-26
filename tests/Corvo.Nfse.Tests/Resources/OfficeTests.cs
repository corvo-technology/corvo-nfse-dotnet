using System.Net;

namespace Corvo.Nfse.Tests.Resources;

public class OfficeTests
{
    private const string Base = "https://api.test.local/v1";

    private const string ProxyJson =
        """{"id":"crt_1","purpose":"proxy","holderName":"Contador Exemplo","holderKind":"cpf","issuer":"AC Teste","serialNumber":"01","validFrom":"2026-01-01","validUntil":"2027-01-01","status":"active","companiesCount":2,"createdAt":"2026-12-01T00:00:00.000Z"}""";

    private static TestHandler Error(string code, HttpStatusCode status)
        => TestHandler.RespondJson($$"""{"statusCode":{{(int)status}},"code":"{{code}}","message":"m","requestId":"r"}""", status);

    private static void AssertRequest(TestHandler handler, HttpMethod method, string path, string? body = null)
    {
        var request = Assert.Single(handler.Requests);
        Assert.Equal(method, request.Method);
        Assert.Equal(Base + path, request.Url);
        Assert.Equal(body, request.Body);
    }

    private static void AssertError<T>(Result<T> result, string code, int status)
    {
        Assert.Equal(code, result.Error!.Code);
        Assert.Equal(status, result.Error.Status);
    }

    [Fact]
    public async Task Settings_get()
    {
        var handler = TestHandler.RespondJson(
            """{"data":{"proxyMode":true,"proxyModeAvailable":true,"defaultDpsSeries":null,"effectiveDefaultDpsSeries":"2"}}""");
        using var client = TestClient.Create(handler);

        var result = await client.Settings.GetAsync();

        AssertRequest(handler, HttpMethod.Get, "/settings");
        Assert.True(result.Data!.ProxyMode);
        Assert.Null(result.Data.DefaultDpsSeries);
        Assert.Equal("2", result.Data.EffectiveDefaultDpsSeries);

        using var failing = TestClient.Create(Error("ERROR_FORBIDDEN", HttpStatusCode.Forbidden));
        AssertError(await failing.Settings.GetAsync(), "ERROR_FORBIDDEN", 403);
    }

    [Fact]
    public async Task Settings_update_sends_only_what_is_set()
    {
        var handler = TestHandler.RespondJson("""{"data":{"proxyMode":true,"effectiveDefaultDpsSeries":"2"}}""");
        using var client = TestClient.Create(handler);
        await client.Settings.UpdateAsync(new OfficeSettingsUpdateParams { ProxyMode = true });
        AssertRequest(handler, HttpMethod.Patch, "/settings", """{"proxyMode":true}""");

        var clearing = TestHandler.RespondJson("""{"data":{}}""");
        using var second = TestClient.Create(clearing);
        await second.Settings.UpdateAsync(new OfficeSettingsUpdateParams { DefaultDpsSeries = null });
        AssertRequest(clearing, HttpMethod.Patch, "/settings", """{"defaultDpsSeries":null}""");

        using var failing = TestClient.Create(Error(OfficeErrorCodes.ProxyModeInUse, HttpStatusCode.Conflict));
        AssertError(
            await failing.Settings.UpdateAsync(new OfficeSettingsUpdateParams { ProxyMode = false }),
            "ERROR_PROXY_MODE_IN_USE",
            409);
    }

    [Fact]
    public async Task Certificates_list_and_iterate_office()
    {
        var page = """{"data":[""" + ProxyJson + """],"pagination":{"limit":1,"hasMore":false,"nextCursor":null}}""";
        var handler = TestHandler.Sequence(page);
        using var client = TestClient.Create(handler);

        var result = await client.Certificates.ListOfficeAsync(limit: 1, cursor: "abc");

        AssertRequest(handler, HttpMethod.Get, "/certificates?limit=1&cursor=abc");
        Assert.Equal(2, result.Data!.Data[0].CompaniesCount);
        Assert.Equal("Contador Exemplo", result.Data.Data[0].HolderName);

        var seen = 0;
        await foreach (var item in client.Certificates.IterateOfficeAsync())
        {
            Assert.Equal("crt_1", item.Data!.Id);
            seen++;
        }

        Assert.Equal(1, seen);

        using var failing = TestClient.Create(Error("ERROR_FORBIDDEN", HttpStatusCode.Forbidden));
        AssertError(await failing.Certificates.ListOfficeAsync(), "ERROR_FORBIDDEN", 403);
    }

    [Fact]
    public async Task Certificates_upload_office_is_multipart()
    {
        var handler = TestHandler.RespondJson("""{"data":""" + ProxyJson + "}", HttpStatusCode.Created);
        using var client = TestClient.Create(handler);

        var result = await client.Certificates.UploadOfficeAsync("bytes"u8.ToArray(), "senha-ficticia", "office.pfx");

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal(Base + "/certificates", request.Url);
        Assert.StartsWith("multipart/form-data", request.Headers["Content-Type"]);
        Assert.Contains("name=\"file\"; filename=\"office.pfx\"", request.Body);
        Assert.Contains("name=\"password\"", request.Body);
        Assert.Contains("senha-ficticia", request.Body);
        Assert.Equal("proxy", result.Data!.Purpose);

        using var failing = TestClient.Create(Error(OfficeErrorCodes.CertificateAlreadyExists, HttpStatusCode.Conflict));
        AssertError(
            await failing.Certificates.UploadOfficeAsync([1], "x"),
            "ERROR_CERTIFICATE_ALREADY_EXISTS",
            409);
    }

    [Fact]
    public async Task Certificates_replace_office()
    {
        var json = ProxyJson[..^1] + ""","holderChanged":true,"movedCompanies":2}""";
        var handler = TestHandler.RespondJson("""{"data":""" + json + "}");
        using var client = TestClient.Create(handler);

        var result = await client.Certificates.ReplaceOfficeAsync("crt/1", [1, 2], "x");

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal(Base + "/certificates/crt%2F1/replace", request.Url);
        Assert.Contains("filename=\"certificate.p12\"", request.Body);
        Assert.True(result.Data!.HolderChanged);
        Assert.Equal(2, result.Data.MovedCompanies);
        Assert.Equal("crt_1", result.Data.Id);

        using var failing = TestClient.Create(Error(OfficeErrorCodes.ProxyModeDisabled, HttpStatusCode.UnprocessableEntity));
        AssertError(await failing.Certificates.ReplaceOfficeAsync("crt_1", [1], "x"), "ERROR_PROXY_MODE_DISABLED", 422);
    }

    [Fact]
    public async Task Certificates_remove_office()
    {
        var handler = TestHandler.Respond(TestHandler.Response(null, HttpStatusCode.NoContent));
        using var client = TestClient.Create(handler);

        var result = await client.Certificates.RemoveOfficeAsync("crt_1");

        AssertRequest(handler, HttpMethod.Delete, "/certificates/crt_1");
        Assert.True(result.Data);

        using var failing = TestClient.Create(Error(OfficeErrorCodes.CertificateInUse, HttpStatusCode.Conflict));
        AssertError(await failing.Certificates.RemoveOfficeAsync("crt_1"), "ERROR_CERTIFICATE_IN_USE", 409);
    }

    [Fact]
    public async Task Companies_create_batch()
    {
        var handler = TestHandler.RespondJson(
            """{"data":{"created":1,"exists":0,"errors":1,"results":[{"cnpj":"11222333000181","status":"created","companyId":"cmp_1"},{"cnpj":"11444777000161","status":"error","code":"SIMPLES_RATE_REQUIRED","message":"m"}]}}""");
        using var client = TestClient.Create(handler);

        var result = await client.Companies.CreateBatchAsync(new CompanyBatchCreateParams
        {
            CertificateId = "crt_1",
            Items =
            [
                new CompanyBatchItem { Cnpj = "11222333000181" },
                new CompanyBatchItem { Cnpj = "11444777000161", Regime = TaxRegimes.SimplesNacional, Aliquota = "6.54" },
            ],
        });

        AssertRequest(
            handler,
            HttpMethod.Post,
            "/companies/batch",
            """{"items":[{"cnpj":"11222333000181"},{"cnpj":"11444777000161","regime":"Simples Nacional","aliquota":"6.54"}],"certificateId":"crt_1"}""");
        Assert.Equal(1, result.Data!.Created);
        Assert.Equal("cmp_1", result.Data.Results[0].CompanyId);
        Assert.Equal("SIMPLES_RATE_REQUIRED", result.Data.Results[1].Code);

        using var failing = TestClient.Create(Error(OfficeErrorCodes.BatchTooLarge, HttpStatusCode.UnprocessableEntity));
        AssertError(
            await failing.Companies.CreateBatchAsync(new CompanyBatchCreateParams { Items = [] }),
            "ERROR_BATCH_TOO_LARGE",
            422);
    }

    [Fact]
    public async Task Companies_list_and_iterate_by_proxy_status()
    {
        var handler = TestHandler.Sequence(
            """{"data":[{"id":"cmp_1","certificateId":"crt_1","dpsSeries":"2","openingDate":"2026-03-01","proxyStatus":"something_new","proxyCheckedAt":null,"proxyLastError":"sem procuracao"}],"pagination":{"limit":5,"hasMore":false,"nextCursor":null}}""");
        using var client = TestClient.Create(handler);

        var result = await client.Companies.ListByProxyStatusAsync(ProxyStatuses.Problem, limit: 5);

        AssertRequest(handler, HttpMethod.Get, "/companies?proxyStatus=problem&limit=5");
        var company = result.Data!.Data[0];
        Assert.Equal("crt_1", company.CertificateId);
        Assert.Equal("2", company.DpsSeries);
        Assert.Equal("2026-03-01", company.OpeningDate);
        Assert.Equal("something_new", company.ProxyStatus);
        Assert.Equal("sem procuracao", company.ProxyLastError);

        await foreach (var item in client.Companies.IterateByProxyStatusAsync(ProxyStatuses.Ok))
        {
            Assert.Equal("cmp_1", item.Data!.Id);
        }

        Assert.Equal(Base + "/companies?proxyStatus=ok", handler.Requests[1].Url);

        using var failing = TestClient.Create(Error("ERROR_VALIDATION", HttpStatusCode.BadRequest));
        AssertError(await failing.Companies.ListByProxyStatusAsync("x"), "ERROR_VALIDATION", 400);
    }

    [Fact]
    public async Task DpsSequence_set_series()
    {
        var handler = TestHandler.RespondJson("""{"data":{"lastNumber":0,"series":"3"}}""");
        using var client = TestClient.Create(handler);

        var result = await client.DpsSequence.SetSeriesAsync("cmp_1", "3");

        AssertRequest(handler, HttpMethod.Put, "/companies/cmp_1/dps-sequence", """{"series":"3"}""");
        Assert.Equal("3", result.Data!.Series);

        var withNumber = TestHandler.RespondJson("""{"data":{"lastNumber":10,"series":"3"}}""");
        using var second = TestClient.Create(withNumber);
        await second.DpsSequence.SetSeriesAsync("cmp_1", "3", 10);
        AssertRequest(withNumber, HttpMethod.Put, "/companies/cmp_1/dps-sequence", """{"series":"3","lastNumber":10}""");

        using var failing = TestClient.Create(Error(OfficeErrorCodes.DpsSeriesLocked, HttpStatusCode.UnprocessableEntity));
        AssertError(await failing.DpsSequence.SetSeriesAsync("cmp_1", "3"), "ERROR_DPS_SERIES_LOCKED", 422);
    }

    [Fact]
    public async Task MeiLimit_get()
    {
        var handler = TestHandler.RespondJson(
            """{"data":{"applicable":true,"year":2026,"limit":81000,"toleranceLimit":97200,"revenue":{"corvo":100.5,"portal":0,"manual":50,"total":150.5},"remaining":80849.5,"percentUsed":0.2,"status":"ok","proportional":false,"openingDate":null,"note":"n"}}""");
        using var client = TestClient.Create(handler);

        var result = await client.MeiLimit.GetAsync("cmp_1", 2026);

        AssertRequest(handler, HttpMethod.Get, "/companies/cmp_1/mei-limit?year=2026");
        Assert.Equal(150.5m, result.Data!.Revenue!.Total);
        Assert.Equal(0.2m, result.Data.PercentUsed);

        var notMei = TestHandler.RespondJson("""{"data":{"applicable":false,"year":2026}}""");
        using var second = TestClient.Create(notMei);
        var other = await second.MeiLimit.GetAsync("cmp_1");
        AssertRequest(notMei, HttpMethod.Get, "/companies/cmp_1/mei-limit");
        Assert.False(other.Data!.Applicable);
        Assert.Null(other.Data.Limit);

        using var failing = TestClient.Create(Error("ERROR_NOT_FOUND", HttpStatusCode.NotFound));
        AssertError(await failing.MeiLimit.GetAsync("cmp_x"), "ERROR_NOT_FOUND", 404);
    }

    [Fact]
    public async Task MeiLimit_set_manual_revenue()
    {
        var handler = TestHandler.RespondJson("""{"data":{"applicable":true,"year":2026}}""");
        using var client = TestClient.Create(handler);

        var result = await client.MeiLimit.SetManualRevenueAsync("cmp_1", 2026, 1500.75m);

        AssertRequest(
            handler,
            HttpMethod.Put,
            "/companies/cmp_1/mei-limit/manual-revenue",
            """{"year":2026,"amount":1500.75}""");
        Assert.Equal(2026, result.Data!.Year);

        using var failing = TestClient.Create(Error("ERROR_VALIDATION", HttpStatusCode.BadRequest));
        AssertError(await failing.MeiLimit.SetManualRevenueAsync("cmp_1", 2026, -1m), "ERROR_VALIDATION", 400);
    }

    [Fact]
    public async Task NfeMarketplaces_list_save_and_delete()
    {
        const string item =
            """{"id":"mkt_1","companyId":"cmp_1","name":"Loja Exemplo","cnpj":"11222333000181","storeId":"store-1","createdAt":"2026-12-16T00:00:00.000Z"}""";

        var list = TestHandler.RespondJson("""{"data":[""" + item + "]}");
        using var listClient = TestClient.Create(list);
        var listed = await listClient.NfeMarketplaces.ListAsync("cmp_1");
        AssertRequest(list, HttpMethod.Get, "/companies/cmp_1/nfe-marketplaces");
        Assert.Equal("store-1", listed.Data![0].StoreId);

        var save = TestHandler.RespondJson("""{"data":""" + item + "}", HttpStatusCode.Created);
        using var saveClient = TestClient.Create(save);
        var parameters = new NfeMarketplaceSaveParams { Name = "Loja Exemplo", Cnpj = "11222333000181", StoreId = "store-1" };
        var saved = await saveClient.NfeMarketplaces.SaveAsync("cmp_1", parameters);
        AssertRequest(
            save,
            HttpMethod.Post,
            "/companies/cmp_1/nfe-marketplaces",
            """{"name":"Loja Exemplo","cnpj":"11222333000181","storeId":"store-1"}""");
        Assert.Equal("mkt_1", saved.Data!.Id);

        var delete = TestHandler.RespondJson("""{"data":{"deleted":true}}""");
        using var deleteClient = TestClient.Create(delete);
        var deleted = await deleteClient.NfeMarketplaces.DeleteAsync("cmp_1", "mkt_1");
        AssertRequest(delete, HttpMethod.Delete, "/companies/cmp_1/nfe-marketplaces/mkt_1");
        Assert.True(deleted.Data);

        using var forbidden = TestClient.Create(Error("ERROR_FORBIDDEN", HttpStatusCode.Forbidden));
        AssertError(await forbidden.NfeMarketplaces.ListAsync("cmp_1"), "ERROR_FORBIDDEN", 403);
        using var limit = TestClient.Create(Error(NfeMarketplaceErrorCodes.LimitReached, HttpStatusCode.Conflict));
        AssertError(await limit.NfeMarketplaces.SaveAsync("cmp_1", parameters), "ERROR_MARKETPLACES_LIMIT", 409);
        using var missing = TestClient.Create(Error(NfeMarketplaceErrorCodes.NotFound, HttpStatusCode.NotFound));
        AssertError(await missing.NfeMarketplaces.DeleteAsync("cmp_1", "x"), "ERROR_MARKETPLACE_NOT_FOUND", 404);
    }
}
