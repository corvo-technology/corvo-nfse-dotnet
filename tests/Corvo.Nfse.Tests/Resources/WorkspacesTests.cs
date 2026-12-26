using System.Collections.Concurrent;
using System.Net;
using System.Text.Json;

namespace Corvo.Nfse.Tests.Resources;

public class WorkspacesTests
{
    private const string WsA = "11111111-1111-4111-8111-111111111111";
    private const string WsB = "22222222-2222-4222-8222-222222222222";
    private const string Header = "Corvo-Workspace";

    private const string WorkspaceJson =
        """{"data":{"id":"11111111-1111-4111-8111-111111111111","name":"Cliente Exemplo","externalId":"client-42","monthlyLimit":100,"used":3,"remaining":97,"createdAt":"2026-12-25T12:00:00.000Z"}}""";

    private static CorvoClient Client(HttpMessageHandler handler, string? workspaceId = null)
        => new(new CorvoOptions
        {
            ApiKey = TestClient.ApiKey,
            BaseUrl = TestClient.BaseUrl,
            WorkspaceId = workspaceId,
            HttpMessageHandler = handler,
        });

    private static string? Sent(CapturedRequest request) => request.Headers.GetValueOrDefault(Header);

    [Fact]
    public async Task Create_posts_the_fields_and_the_idempotency_key_and_returns_the_workspace()
    {
        var handler = TestHandler.RespondJson(WorkspaceJson, HttpStatusCode.Created);
        using var client = Client(handler, WsB);

        var result = await client.Workspaces.CreateAsync(
            new WorkspaceCreateParams { Name = "Cliente Exemplo", ExternalId = "client-42", MonthlyLimit = 100 },
            idempotencyKey: "create-42");

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("https://api.test.local/v1/workspaces", request.Url);
        Assert.Equal("""{"name":"Cliente Exemplo","externalId":"client-42","monthlyLimit":100}""", request.Body);
        Assert.Equal("create-42", request.Headers["Idempotency-Key"]);
        Assert.Equal(TestClient.ApiKey, request.Headers["X-API-Key"]);
        Assert.Null(Sent(request));
        Assert.Equal(WsA, result.Data!.Id);
        Assert.Equal(97, result.Data.Remaining);
    }

    [Fact]
    public async Task Create_omits_the_optional_fields_and_the_idempotency_key()
    {
        var handler = TestHandler.RespondJson(WorkspaceJson);
        using var client = Client(handler);

        await client.Workspaces.CreateAsync(new WorkspaceCreateParams { Name = "Cliente Exemplo" });

        var request = Assert.Single(handler.Requests);
        Assert.Equal("""{"name":"Cliente Exemplo"}""", request.Body);
        Assert.False(request.Headers.ContainsKey("Idempotency-Key"));
    }

    [Fact]
    public async Task List_sends_the_filters()
    {
        var handler = TestHandler.RespondJson("""{"data":[],"pagination":{"limit":10,"hasMore":false,"nextCursor":null}}""");
        using var client = Client(handler, WsA);

        await client.Workspaces.ListAsync(externalId: "client 42", limit: 10, cursor: "c1");

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal("https://api.test.local/v1/workspaces?externalId=client%2042&limit=10&cursor=c1", request.Url);
        Assert.Null(request.Body);
        Assert.Null(Sent(request));
    }

    [Fact]
    public async Task Iterate_walks_the_pages_without_the_header()
    {
        var handler = TestHandler.Sequence(
            """{"data":[{"id":"w1"}],"pagination":{"limit":1,"hasMore":true,"nextCursor":"n1"}}""",
            """{"data":[{"id":"w2"}],"pagination":{"limit":1,"hasMore":false,"nextCursor":null}}""");
        using var client = Client(handler, WsA);
        var ids = new List<string>();

        await foreach (var item in client.Workspaces.IterateAsync(limit: 1))
            ids.Add(item.Data!.Id);

        Assert.Equal(["w1", "w2"], ids);
        Assert.EndsWith("cursor=n1", handler.Requests[1].Url);
        Assert.All(handler.Requests, r => Assert.Null(Sent(r)));
    }

    [Fact]
    public async Task Get_and_usage_read_without_body_or_header()
    {
        var handler = TestHandler.Sequence(
            WorkspaceJson,
            """{"data":{"periodStart":"2026-12-01T00:00:00.000Z","periodEnd":"2027-01-01T00:00:00.000Z","included":null,"used":3,"remaining":null,"workspaces":[{"id":"w1","name":"Cliente Exemplo","externalId":null,"monthlyLimit":null,"used":3,"remaining":null,"isPrincipal":false}]}}""");
        using var client = Client(handler, WsA);

        await client.Workspaces.GetAsync(WsA);
        var usage = await client.Workspaces.UsageAsync();

        Assert.Equal($"https://api.test.local/v1/workspaces/{WsA}", handler.Requests[0].Url);
        Assert.Equal("https://api.test.local/v1/workspaces/usage", handler.Requests[1].Url);
        Assert.All(handler.Requests, r =>
        {
            Assert.Equal(HttpMethod.Get, r.Method);
            Assert.Null(r.Body);
            Assert.Null(Sent(r));
        });
        Assert.Null(usage.Data!.Included);
        Assert.Equal(3, Assert.Single(usage.Data.Workspaces).Used);
    }

    public static TheoryData<WorkspaceUpdateParams, string> Updates => new()
    {
        { new WorkspaceUpdateParams { Name = "Novo Nome" }, """{"name":"Novo Nome"}""" },
        { new WorkspaceUpdateParams { MonthlyLimit = null }, """{"monthlyLimit":null}""" },
        { new WorkspaceUpdateParams { MonthlyLimit = 50 }, """{"monthlyLimit":50}""" },
        { new WorkspaceUpdateParams { ExternalId = "client-43" }, """{"externalId":"client-43"}""" },
        { new WorkspaceUpdateParams(), "{}" },
    };

    [Theory]
    [MemberData(nameof(Updates))]
    public async Task Update_tells_an_absent_limit_from_a_null_one(WorkspaceUpdateParams parameters, string json)
    {
        var handler = TestHandler.RespondJson(WorkspaceJson);
        using var client = Client(handler, WsB);

        await client.Workspaces.UpdateAsync(WsA, parameters);

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Patch, request.Method);
        Assert.Equal($"https://api.test.local/v1/workspaces/{WsA}", request.Url);
        Assert.Equal(json, request.Body);
        Assert.Null(Sent(request));
    }

    [Fact]
    public async Task The_header_follows_the_client_and_is_absent_by_default()
    {
        var handler = TestHandler.Sequence("""{"data":null}""");
        using var plain = Client(handler);
        var derived = plain.WithWorkspace(WsA);

        await plain.Invoices.GetAsync("inv_1");
        await derived.Invoices.GetAsync("inv_1");
        await derived.WithWorkspace(WsB).Invoices.GetAsync("inv_1"); // override
        await derived.Invoices.GetAsync("inv_1");
        await plain.Invoices.GetAsync("inv_1");

        Assert.Equal([null, WsA, WsB, WsA, null], handler.Requests.Select(Sent));
        Assert.Null(plain.WorkspaceId);
        Assert.Equal(WsA, derived.WorkspaceId);
    }

    [Fact]
    public async Task The_client_option_is_the_default_and_can_be_overridden()
    {
        var handler = TestHandler.Sequence("""{"data":null}""");
        using var client = Client(handler, WsA);

        await client.Billing.UsageAsync();
        await client.WithWorkspace(WsB).Billing.UsageAsync();
        await client.Billing.UsageAsync();

        Assert.Equal([WsA, WsB, WsA], handler.Requests.Select(Sent));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("client-42")]
    public void A_workspace_id_that_is_not_a_uuid_is_refused(string id)
    {
        var handler = TestHandler.Sequence("""{"data":null}""");
        using var client = Client(handler);

        Assert.Throws<ArgumentException>(() => client.WithWorkspace(id));
        Assert.Throws<ArgumentException>(() => Client(TestHandler.RespondJson("{}"), id));
    }

    [Fact]
    public async Task Disposing_a_derived_client_keeps_the_shared_http_client()
    {
        var handler = TestHandler.Sequence("""{"data":null}""");
        using var client = Client(handler);
        var derived = client.WithWorkspace(WsA);

        derived.Dispose();
        var fromParent = await client.Billing.UsageAsync();
        var fromDerived = await derived.Billing.UsageAsync();

        Assert.True(fromParent.IsSuccess);
        Assert.True(fromDerived.IsSuccess);
        Assert.Equal(2, handler.Requests.Count);
    }

    [Fact]
    public async Task Every_page_of_an_iterator_keeps_the_workspace()
    {
        var handler = TestHandler.Sequence(
            """{"data":[{"id":"a"}],"pagination":{"limit":1,"hasMore":true,"nextCursor":"n1"}}""",
            """{"data":[{"id":"b"}],"pagination":{"limit":1,"hasMore":false,"nextCursor":null}}""");
        using var client = Client(handler);

        await foreach (var item in client.WithWorkspace(WsA).Invoices.IterateAsync())
            Assert.True(item.IsSuccess);

        Assert.Equal([WsA, WsA], handler.Requests.Select(Sent));
    }

    [Fact]
    public async Task Retrying_after_a_rate_limit_keeps_the_workspace()
    {
        var calls = 0;
        var handler = new FuncHandler((_, _) => Task.FromResult(
            ++calls == 1
                ? TestHandler.Response("""{"code":"ERROR_RATE_LIMIT"}""", HttpStatusCode.TooManyRequests)
                : TestHandler.Response("""{"data":null}""")));
        using var client = Client(handler);
        var derived = client.WithWorkspace(WsA);
        var parameters = new InvoiceCreateParams { Service = new InvoiceServiceInput { Description = "Consultoria" }, Amount = 1m, CompetenceDate = "2026-12-01" };

        var first = await derived.Invoices.CreateAsync(parameters, idempotencyKey: "k1");
        var second = await derived.Invoices.CreateAsync(parameters, idempotencyKey: "k1");

        Assert.Equal(429, first.Error!.Status);
        Assert.True(second.IsSuccess);
        Assert.Equal([WsA, WsA], handler.Workspaces);
    }

    [Fact]
    public async Task Concurrent_calls_for_different_workspaces_do_not_mix()
    {
        var handler = new FuncHandler(async (_, ct) =>
        {
            await Task.Delay(5, ct);
            return TestHandler.Response("""{"data":null}""");
        });
        using var client = Client(handler);
        var ids = Enumerable.Range(0, 50).Select(_ => Guid.NewGuid().ToString("D")).ToArray();

        await Task.WhenAll(ids.Select(id => client.WithWorkspace(id).Invoices.GetAsync(id)));

        Assert.Equal(ids.Length, handler.Requests.Count);
        Assert.All(handler.Requests, r => Assert.EndsWith("/invoices/" + r.Workspace, r.Path));
    }

    [Theory]
    [InlineData(403, "ERROR_WORKSPACE_PLAN_REQUIRED")]
    [InlineData(404, "ERROR_WORKSPACE_NOT_FOUND")]
    [InlineData(409, "ERROR_WORKSPACE_EXTERNAL_ID_TAKEN")]
    public async Task Workspace_errors_reach_the_caller(int status, string code)
    {
        var handler = TestHandler.RespondJson(
            $$"""{"code":"{{code}}","message":"nope","requestId":"req_1"}""", (HttpStatusCode)status);
        using var client = Client(handler);

        var result = await client.Workspaces.CreateAsync(new WorkspaceCreateParams { Name = "Cliente Exemplo" });

        Assert.Equal(status, result.Error!.Status);
        Assert.Equal(code, result.Error.Code);
        Assert.Equal("req_1", result.Error.RequestId);
    }

    [Fact]
    public void Webhook_events_and_deliveries_carry_the_workspace()
    {
        var body = $$$"""{"id":"evt_1","type":"nfse.invoice.authorized","environment":"test","createdAt":"2026-12-25T12:00:00.000Z","workspaceId":"{{{WsA}}}","data":{"id":"inv_1"}}""";

        var evt = JsonSerializer.Deserialize<WebhookEvent>(body)!;
        var old = JsonSerializer.Deserialize<WebhookEvent>("""{"id":"evt_0","data":{}}""")!;
        var delivery = JsonSerializer.Deserialize<WebhookDelivery>($$"""{"workspaceId":"{{WsA}}"}""", new JsonSerializerOptions(JsonSerializerDefaults.Web))!;

        Assert.Equal(WsA, evt.WorkspaceId);
        Assert.Equal("inv_1", evt.Data.GetProperty("id").GetString());
        Assert.Null(old.WorkspaceId);
        Assert.Equal(WsA, delivery.WorkspaceId);
    }

    /// <summary>A thread-safe handler for the tests that need more than <see cref="TestHandler"/>.</summary>
    private sealed class FuncHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> respond) : HttpMessageHandler
    {
        public ConcurrentQueue<(string Path, string? Workspace)> Requests { get; } = new();

        public IEnumerable<string?> Workspaces => Requests.Select(r => r.Workspace);

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var workspace = request.Headers.TryGetValues(Header, out var values) ? values.Single() : null;
            Requests.Enqueue((request.RequestUri!.AbsolutePath, workspace));
            return respond(request, cancellationToken);
        }
    }
}
