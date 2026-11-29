using System.Net;

namespace Corvo.Nfse.Tests.Resources;

public class NfeTests
{
    private const string NfeJson =
        """{"id":"nfe_1","type":"nfe","model":55,"companyId":"cmp_1","environment":"test","status":"authorized","stage":"completed","series":1,"number":12,"accessKey":"35260112345678000199550010000000121000000012","protocol":"135","cStat":"100","xMotivo":"Autorizado o uso da NF-e","natOp":"Venda de mercadoria","externalId":"PED-1","attempt":1,"documentsReady":true,"documentsStatus":"ready","emailStatus":null,"lastError":null,"totals":{"vProd":"100.00","vDesc":"0.00","vFrete":"5.00","vSeg":"0.00","vOutro":"0.00","vNF":"105.00"},"items":[{"code":"P1"}],"payment":{"x":1},"recipient":{"name":"X"},"fiscalEvents":[{"id":"ev_1","documentId":"nfe_1","type":"correction","tpEvento":"110110","sequence":1,"status":"registered","text":"Corrigir endereco de entrega","createdAt":"x","updatedAt":"x"}],"createdAt":"x","updatedAt":"x"}""";

    private static string Data(string json, bool paged = false)
        => paged
            ? "{\"data\":" + json + ",\"pagination\":{\"limit\":50,\"hasMore\":false,\"nextCursor\":null}}"
            : "{\"data\":" + json + "}";

    private static NfeCreateParams NfeParams() => new()
    {
        CompanyId = "cmp_1",
        ExternalId = "PED-1",
        Recipient = new NfeRecipient
        {
            TaxId = "52998224725",
            Name = "Maria",
            IndIeDest = IndIeDest.NonTaxpayer,
            Address = new NfeAddress
            {
                Street = "Rua A",
                Number = "1",
                District = "Centro",
                City = "Sao Paulo",
                CityCode = "3550308",
                State = "SP",
                Zip = "01001000",
            },
        },
        Items =
        [
            new NfeItem
            {
                Code = "P1",
                Description = "Camiseta",
                Ncm = "61091000",
                Cfop = "5102",
                Unit = "UN",
                Quantity = 2m,
                UnitPrice = 50m,
                Freight = 5m,
                Tax = new NfeItemTax { Csosn = Csosn.WithCredit, PCredSN = 1.5m, Origin = 0 },
            },
        ],
        Payments = [new NfePayment { TPag = "17", Amount = 105m }],
    };

    [Fact]
    public async Task CreateNfe_sends_the_type_and_a_required_idempotency_key()
    {
        var handler = TestHandler.RespondJson("""{"data":{"id":"nfe_1","type":"nfe","status":"queued"}}""", HttpStatusCode.Accepted);
        using var client = TestClient.Create(handler);

        var result = await client.Invoices.CreateNfeAsync(NfeParams(), "key-1");

        Assert.Null(result.Error);
        Assert.False(result.Data!.IsSchedule);
        Assert.Equal("nfe_1", result.Data.Accepted!.Id);
        Assert.Equal(NfeStatuses.Queued, result.Data.Accepted.Status);
        Assert.Equal("key-1", handler.Requests[0].Headers["Idempotency-Key"]);
        Assert.Equal("https://api.test.local/v1/invoices", handler.Requests[0].Url);
        Assert.Equal(
            """{"type":"nfe","companyId":"cmp_1","recipient":{"taxId":"52998224725","name":"Maria","indIeDest":9,"address":{"street":"Rua A","number":"1","district":"Centro","city":"Sao Paulo","cityCode":"3550308","state":"SP","zip":"01001000"}},"items":[{"code":"P1","description":"Camiseta","ncm":"61091000","cfop":"5102","unit":"UN","quantity":2,"unitPrice":50,"freight":5,"tax":{"csosn":"101","origin":0,"pCredSN":1.5}}],"payments":[{"tPag":"17","amount":105}],"externalId":"PED-1"}""",
            handler.Requests[0].Body);
    }

    [Fact]
    public async Task CreateNfe_scheduled_returns_the_schedule()
    {
        var handler = TestHandler.RespondJson(
            """{"data":{"id":"sch_1","kind":"once","type":"nfe","status":"active","company_id":"cmp_1","anchor_on":"2026-12-01","attempts":0,"invoice":{},"created_at":"x"}}""",
            HttpStatusCode.Accepted);
        using var client = TestClient.Create(handler);

        var result = await client.Invoices.CreateNfeAsync(
            NfeParams() with
            {
                CompetenceDate = "2026-12-01",
                Options = new NfeOptionsInput { Type = InvoiceTypes.Schedule },
            },
            "key-2");

        Assert.True(result.Data!.IsSchedule);
        Assert.Equal("nfe", result.Data.Schedule!.Type);
        Assert.Contains("\"options\":{\"type\":\"SCHEDULE\"}", handler.Requests[0].Body);
    }

    [Fact]
    public async Task CreateNfce_offline_returns_the_key_and_qr_code()
    {
        var handler = TestHandler.RespondJson(
            """{"data":{"id":"nfce_1","type":"nfce","status":"contingency_pending","accessKey":"35260112345678000199650010000000011000000012","qrCode":"https://qr","pdfUrl":"https://pdf","xmlUrl":"https://xml"}}""",
            HttpStatusCode.Created);
        using var client = TestClient.Create(handler);

        var result = await client.Invoices.CreateNfceAsync(
            new NfceCreateParams
            {
                CompanyId = "cmp_1",
                Contingency = "offline",
                IndPres = 1,
                Items = NfeParams().Items,
                Payments =
                [
                    new NfePayment
                    {
                        TPag = "03",
                        Amount = 105m,
                        Card = new NfceCard { TBand = "01", CAut = "123456", TpIntegra = 2 },
                    },
                ],
            },
            "key-3");

        Assert.Null(result.Error);
        Assert.Equal("https://qr", result.Data!.QrCode);
        Assert.Equal(NfeStatuses.ContingencyPending, result.Data.Status);
        var body = handler.Requests[0].Body!;
        Assert.StartsWith("""{"type":"nfce","companyId":"cmp_1",""", body);
        Assert.Contains("""\"card\":{"tBand":"01","cAut":"123456","tpIntegra":2}""".Replace("\\\"", "\""), body);
        Assert.Contains("\"contingency\":\"offline\"", body);
        Assert.Contains("\"indPres\":1", body);
    }

    [Fact]
    public async Task Validate_posts_to_validate_and_can_ask_for_the_xml()
    {
        var handler = TestHandler.Sequence("""{"data":{"accessKeyPreview":"3526","valid":true,"xml":"<NFe/>"}}""");
        using var client = TestClient.Create(handler);

        var result = await client.Invoices.ValidateAsync(NfeParams(), includeXml: true);

        Assert.Null(result.Error);
        Assert.True(result.Data!.Valid);
        Assert.Equal("<NFe/>", result.Data.Xml);
        Assert.Equal("https://api.test.local/v1/invoices/validate?includeXml=true", handler.Requests[0].Url);
    }

    [Fact]
    public async Task Validate_refusal_comes_as_an_error_with_the_issues()
    {
        var handler = TestHandler.RespondJson(
            """{"code":"NFE_VALIDATION_FAILED","message":"x","statusCode":422,"type":"validation","details":[{"field":"items[0].ncm","code":"INVALID","message":"NCM invalido"}]}""",
            HttpStatusCode.UnprocessableEntity);
        using var client = TestClient.Create(handler);

        var result = await client.Invoices.ValidateAsync(NfeParams());

        Assert.Equal(422, result.Error!.Status);
        Assert.Equal("NFE_VALIDATION_FAILED", result.Error.Code);
        Assert.Equal("items[0].ncm", result.Error.Details![0].Field);
        Assert.DoesNotContain("includeXml", handler.Requests[0].Url);
    }

    [Fact]
    public async Task Calculate_accepts_an_nfe_body()
    {
        var handler = TestHandler.RespondJson(
            """{"data":{"items":[{"nItem":1,"vProd":"10.00","vTotTrib":"1.50","icmsSn":{"csosn":"101","pCredSN":"1.25","vCredICMSSN":"0.12"},"approximateTaxes":null,"ibsCbs":null,"warnings":[{"code":"W2","message":"item"}]}],"totals":{"vProd":"10.00","vTotTrib":"1.50","vTotTribPercent":"15.00","vCredICMSSN":"0.12","ibsCbs":null},"warnings":[{"code":"W1","message":"m"}]}}""");
        using var client = TestClient.Create(handler);

        var result = await client.Invoices.CalculateAsync(new ProductCalculateParams
        {
            Type = DocumentTypes.Nfe,
            CompanyId = "cmp_1",
            Items = [new CalculateItem { Ncm = "61091000", Cfop = "5102", Quantity = 1m, UnitPrice = 10m }],
        });

        Assert.Null(result.Error);
        var calc = result.Data!;
        Assert.Equal(1, calc.Items[0].NItem);
        Assert.Equal("101", calc.Items[0].IcmsSn!.Csosn);
        Assert.Equal("1.25", calc.Items[0].IcmsSn!.PCredSN);
        Assert.Null(calc.Items[0].ApproximateTaxes);
        Assert.Equal("W2", calc.Items[0].Warnings[0].Code);
        Assert.Equal("15.00", calc.Totals.VTotTribPercent);
        Assert.Equal("W1", calc.Warnings[0].Code);
        Assert.Equal(
            """{"type":"nfe","companyId":"cmp_1","items":[{"ncm":"61091000","cfop":"5102","quantity":1,"unitPrice":10}]}""",
            handler.Requests[0].Body);
    }

    [Fact]
    public async Task GetDocument_tells_the_types_apart()
    {
        var handler = TestHandler.Sequence(Data(NfeJson), """{"data":{"id":"inv_1","type":"nfse","status":"authorized","amount":10}}""");
        using var client = TestClient.Create(handler);

        var nfe = await client.Invoices.GetDocumentAsync("nfe_1");
        var nfse = await client.Invoices.GetDocumentAsync("inv_1");

        Assert.Equal(DocumentTypes.Nfe, nfe.Data!.Type);
        Assert.False(nfe.Data.IsNfse);
        var note = nfe.Data.Nfe!;
        Assert.Equal(55, note.Model);
        Assert.Equal(12, note.Number);
        Assert.Equal("105.00", note.Totals.VNF);
        Assert.Equal("100", note.CStat);
        Assert.Equal("Autorizado o uso da NF-e", note.XMotivo);
        Assert.Single(note.FiscalEvents!);
        Assert.Equal("110110", note.FiscalEvents![0].TpEvento);
        Assert.True(nfse.Data!.IsNfse);
        Assert.Equal("inv_1", nfse.Data.Nfse!.Id);
    }

    [Fact]
    public async Task GetByExternalId_escapes_the_reference_and_surfaces_ambiguity()
    {
        var handler = TestHandler.Sequence(
            Data(NfeJson));
        using var client = TestClient.Create(handler);

        var found = await client.Invoices.GetByExternalIdAsync("PED 1/2");

        Assert.Equal("https://api.test.local/v1/invoices/external/PED%201%2F2", handler.Requests[0].Url);
        Assert.Equal("nfe_1", found.Data!.Nfe!.Id);

        var ambiguous = TestHandler.RespondJson(
            """{"code":"EXTERNAL_ID_AMBIGUOUS","message":"two notes","statusCode":409,"details":[{"id":"nfe_1","type":"nfe","status":"homologada","createdAt":"2026-11-01T10:00:00.000Z"},{"id":"inv_2","type":"nfse","status":"authorized","createdAt":"2026-11-02T10:00:00.000Z"}]}""", HttpStatusCode.Conflict);
        using var other = TestClient.Create(ambiguous);

        var conflict = await other.Invoices.GetByExternalIdAsync("PED-1");

        Assert.Equal(409, conflict.Error!.Status);
        Assert.Equal("EXTERNAL_ID_AMBIGUOUS", conflict.Error.Code);
        Assert.Null(conflict.Error.Details);
        Assert.Equal(
            [
                new CorvoExternalIdMatch("nfe_1", "nfe", "homologada", "2026-11-01T10:00:00.000Z"),
                new CorvoExternalIdMatch("inv_2", "nfse", "authorized", "2026-11-02T10:00:00.000Z"),
            ],
            conflict.Error.Matches);
    }

    [Fact]
    public async Task ListNfe_and_ListAll_send_the_type()
    {
        var handler = TestHandler.Sequence(Data("[" + NfeJson + "]", paged: true));
        using var client = TestClient.Create(handler);

        var page = await client.Invoices.ListNfeAsync(new InvoiceListParams { ExternalId = "PED-1", Origin = "api" }, DocumentTypes.Nfce);
        await client.Invoices.ListAllAsync();

        Assert.Equal("nfe_1", page.Data!.Data[0].Id);
        Assert.Equal("https://api.test.local/v1/invoices?type=nfce&externalId=PED-1&origin=api", handler.Requests[0].Url);
        Assert.Equal("https://api.test.local/v1/invoices?type=all", handler.Requests[1].Url);
    }

    [Fact]
    public async Task ListAll_reads_the_summaries()
    {
        var handler = TestHandler.RespondJson(
            """{"data":[{"id":"nfce_1","type":"nfce","companyId":"cmp_1","environment":"test","status":"authorized","externalId":null,"accessKey":"k","number":3,"amount":"10.00","issuedAt":null,"createdAt":"x"}],"pagination":{"limit":50,"hasMore":false,"nextCursor":null}}""");
        using var client = TestClient.Create(handler);

        var page = await client.Invoices.ListAllAsync();

        Assert.Equal("nfce", page.Data!.Data[0].Type);
        Assert.Equal("10.00", page.Data.Data[0].Amount);
        Assert.Equal(3, page.Data.Data[0].Number);
    }

    [Fact]
    public async Task NfeEvents_reads_the_timeline_without_pages()
    {
        var handler = TestHandler.RespondJson(
            """{"data":[{"at":"x","kind":"status","status":"authorized","from":"processing"},{"at":"y","kind":"event","status":"registered","eventId":"ev_1","sequence":1,"tpEvento":"110110","text":"t"}]}""");
        using var client = TestClient.Create(handler);

        var result = await client.Invoices.NfeEventsAsync("nfe_1");

        Assert.Equal(2, result.Data!.Count);
        Assert.Equal("110110", result.Data[1].TpEvento);
        Assert.Equal("https://api.test.local/v1/invoices/nfe_1/events", handler.Requests[0].Url);
    }

    [Fact]
    public async Task CancelNfe_sends_the_justification()
    {
        var handler = TestHandler.RespondJson(Data(NfeJson), HttpStatusCode.Accepted);
        using var client = TestClient.Create(handler);

        var result = await client.Invoices.CancelNfeAsync("nfe_1", "Pedido cancelado pelo cliente");

        Assert.Null(result.Error);
        Assert.Equal("https://api.test.local/v1/invoices/nfe_1/cancel", handler.Requests[0].Url);
        Assert.Equal("""{"justification":"Pedido cancelado pelo cliente"}""", handler.Requests[0].Body);
    }

    [Fact]
    public async Task Correct_sends_the_letter_and_returns_the_pending_event()
    {
        var handler = TestHandler.RespondJson(
            """{"data":{"id":"ev_2","documentId":"nfe_1","type":"correction","tpEvento":"110110","sequence":2,"status":"pending","createdAt":"x","updatedAt":"x"}}""",
            HttpStatusCode.Accepted);
        using var client = TestClient.Create(handler);

        var result = await client.Invoices.CorrectAsync("nfe_1", "Corrigir o endereco de entrega");

        Assert.Equal(2, result.Data!.Sequence);
        Assert.Equal("pending", result.Data.Status);
        Assert.Equal("https://api.test.local/v1/invoices/nfe_1/corrections", handler.Requests[0].Url);
        Assert.Equal("""{"correction":"Corrigir o endereco de entrega"}""", handler.Requests[0].Body);
    }

    [Fact]
    public async Task Discard_and_Sync_post_without_a_body()
    {
        var handler = TestHandler.Sequence(Data(NfeJson));
        using var client = TestClient.Create(handler);

        await client.Invoices.DiscardAsync("nfe_1");
        await client.Invoices.SyncAsync("nfe_1");

        Assert.Equal(HttpMethod.Post, handler.Requests[0].Method);
        Assert.Equal("https://api.test.local/v1/invoices/nfe_1/discard", handler.Requests[0].Url);
        Assert.Equal("https://api.test.local/v1/invoices/nfe_1/sync", handler.Requests[1].Url);
        Assert.True(string.IsNullOrEmpty(handler.Requests[0].Body));
    }

    [Fact]
    public async Task Resubmit_puts_the_whole_note()
    {
        var handler = TestHandler.Sequence("""{"data":{"id":"nfe_1","type":"nfe","status":"queued","replayed":true}}""");
        using var client = TestClient.Create(handler);

        var result = await client.Invoices.ResubmitAsync("nfe_1", NfeParams());

        Assert.True(result.Data!.Replayed);
        Assert.Equal(HttpMethod.Put, handler.Requests[0].Method);
        Assert.Equal("https://api.test.local/v1/invoices/nfe_1", handler.Requests[0].Url);
        Assert.StartsWith("""{"type":"nfe",""", handler.Requests[0].Body);
    }

    [Fact]
    public async Task Inutilization_create_list_and_gaps()
    {
        const string Inut =
            """{"id":"in_1","companyId":"cmp_1","environment":"test","model":55,"series":1,"start":10,"end":12,"justification":"Numeracao pulada por falha","status":"pending","createdAt":"x","updatedAt":"x","replayed":true}""";
        var handler = TestHandler.Sequence(
            Data(Inut),
            Data("[" + Inut + "]", paged: true),
            """{"data":[{"companyId":"cmp_1","series":1,"start":10,"end":12}]}""");
        using var client = TestClient.Create(handler);

        var created = await client.Invoices.CreateInutilizationAsync(
            new NfeInutilizationParams
            {
                Type = DocumentTypes.Nfe,
                CompanyId = "cmp_1",
                Series = 1,
                Start = 10,
                End = 12,
                Justification = "Numeracao pulada por falha",
            },
            "inut-1");
        var list = await client.Invoices.ListInutilizationsAsync(
            new NfeInutilizationListParams { Type = DocumentTypes.Nfe, Status = "pending" });
        var gaps = await client.Invoices.NumberGapsAsync(DocumentTypes.Nfe, "cmp_1");

        Assert.Equal("pending", created.Data!.Status);
        Assert.True(created.Data.Replayed);
        Assert.Equal("inut-1", handler.Requests[0].Headers["Idempotency-Key"]);
        Assert.Equal(
            """{"type":"nfe","companyId":"cmp_1","series":1,"start":10,"end":12,"justification":"Numeracao pulada por falha"}""",
            handler.Requests[0].Body);
        Assert.Equal("in_1", list.Data!.Data[0].Id);
        Assert.Equal("https://api.test.local/v1/invoices/inutilizations?type=nfe&status=pending", handler.Requests[1].Url);
        Assert.Equal(12, gaps.Data![0].End);
        Assert.Equal("https://api.test.local/v1/invoices/number-gaps?type=nfe&companyId=cmp_1", handler.Requests[2].Url);
    }

    [Fact]
    public async Task NfeSettings_get_and_update()
    {
        const string Settings =
            """{"companyId":"cmp_1","stateRegistration":"110042490114","crt":1,"defaultSeries":1,"nfceDefaultSeries":1,"defaultNatOp":"Venda de mercadoria","defaultCsosn":"102","defaultOrigin":0,"defaultPisCst":"49","defaultCofinsCst":"49","pCredSN":null,"nfceAutoOffline":false,"enabledAt":null,"registrationWarning":null,"missing":["crt"],"readiness":{"companyId":"cmp_1","ready":false,"status":"ie_suggested","message":"m","missing":[],"registrations":[{"stateRegistration":"1","enabled":true}],"suggestedStateRegistration":"1","checkedAt":null,"sefazCStat":null,"sefazReason":null,"stateRegistration":null}}""";
        var handler = TestHandler.Sequence(Data(Settings));
        using var client = TestClient.Create(handler);

        var got = await client.Companies.GetNfeSettingsAsync("cmp_1");
        var updated = await client.Companies.UpdateNfeSettingsAsync(
            "cmp_1",
            new NfeSettingsUpdateParams { StateRegistration = "110042490114", DefaultSeries = 2, PCredSN = null });

        Assert.Equal(1, got.Data!.Crt);
        Assert.Equal(["crt"], got.Data.Missing);
        Assert.Equal("ie_suggested", got.Data.Readiness!.Status);
        Assert.True(got.Data.Readiness.Registrations[0].Enabled);
        Assert.Null(updated.Error);
        Assert.Equal(HttpMethod.Put, handler.Requests[1].Method);
        Assert.Equal("https://api.test.local/v1/companies/cmp_1/nfe-settings", handler.Requests[1].Url);
        Assert.Equal("""{"stateRegistration":"110042490114","defaultSeries":2,"pCredSN":null}""", handler.Requests[1].Body);
    }

    [Fact]
    public async Task DpsSequence_check_and_confirm()
    {
        var handler = TestHandler.Sequence(
            """{"data":{"checkedAt":null,"moreMayBeUsed":true,"nextNumber":5,"series":"1","suggestedNext":9,"usedNumbers":[5,6,7,8]}}""",
            """{"data":{"lastNumber":8,"series":"1"}}""");
        using var client = TestClient.Create(handler);

        var check = await client.DpsSequence.CheckAsync("cmp_1");
        var confirmed = await client.DpsSequence.ConfirmAsync("cmp_1", 8);
        await client.DpsSequence.ConfirmAsync("cmp_1");

        Assert.Equal(9, check.Data!.SuggestedNext);
        Assert.True(check.Data.MoreMayBeUsed);
        Assert.Equal(4, check.Data.UsedNumbers.Count);
        Assert.Equal(8, confirmed.Data!.LastNumber);
        Assert.Equal("https://api.test.local/v1/companies/cmp_1/dps-sequence/check", handler.Requests[0].Url);
        Assert.Equal("""{"lastNumber":8}""", handler.Requests[1].Body);
        Assert.True(string.IsNullOrEmpty(handler.Requests[2].Body));
    }

    [Fact]
    public async Task IntegrationOperations_pending_get_ignore_and_resolve()
    {
        const string Op =
            """{"id":"op_1","connectionId":"c","provider":"x","environment":"test","operationKey":"k","commercialState":"paid","fiscalStatus":"blocked","blockReason":"customer_missing","amountCents":1000,"currency":"BRL","customer":{"name":"A","email":null,"taxId":null,"taxIdMasked":false},"invoiceId":null,"paidAt":null,"createdAt":"x","updatedAt":"x"}""";
        var handler = TestHandler.Sequence(
            Data("[" + Op + "]"),
            """{"data":{"id":"op_1","connectionId":"c","provider":"x","environment":"test","operationKey":"k","commercialState":"paid","fiscalStatus":"blocked","blockReason":null,"lastError":"boom","amountCents":1000,"currency":"BRL","customer":{"name":"A"},"service":{"code":"010101","description":"d"},"sendEmail":true,"invoiceId":null,"paidAt":null,"createdAt":"x","updatedAt":"x"}}""",
            Data(Op),
            Data("{\"operation\":" + Op + ",\"outcome\":{\"state\":\"processed\",\"operationId\":\"op_1\",\"lastError\":null}}"));
        using var client = TestClient.Create(handler);

        var pending = await client.IntegrationOperations.ListPendingAsync("test", 10);
        var detail = await client.IntegrationOperations.GetAsync("op_1");
        var ignored = await client.IntegrationOperations.IgnoreAsync("op_1", "venda de teste");
        var resolved = await client.IntegrationOperations.ResolveAsync(
            "op_1",
            new IntegrationResolveParams
            {
                Customer = new IntegrationSaleCustomer { TaxId = "52998224725", Name = "Maria" },
                Service = new IntegrationSaleService { Code = "010101", Description = "Consultoria" },
                SendEmail = true,
            });

        Assert.Equal("https://api.test.local/v1/integrations/operations?environment=test&limit=10", handler.Requests[0].Url);
        Assert.Equal("op_1", pending.Data![0].Id);
        Assert.Equal("boom", detail.Data!.LastError);
        Assert.Equal("010101", detail.Data.Service.Code);
        Assert.True(detail.Data.SendEmail);
        Assert.Equal("""{"reason":"venda de teste"}""", handler.Requests[2].Body);
        Assert.Equal("op_1", ignored.Data!.Id);
        Assert.Equal("processed", resolved.Data!.Outcome.State);
        Assert.Equal(
            """{"customer":{"taxId":"52998224725","name":"Maria"},"service":{"code":"010101","description":"Consultoria"},"sendEmail":true}""",
            handler.Requests[3].Body);
    }

    [Fact]
    public async Task Product_favorites_and_saved_customers_carry_the_nfe_fields()
    {
        var handler = TestHandler.Sequence(
            """{"data":{"id":"f1","tenantId":"t","companyId":"c","kind":"product","label":"Camiseta","description":"Camiseta","code":"P1","ncm":"61091000","cfop":"5102","unit":"UN","unitPrice":50,"csosn":"102","origin":0,"createdAt":"x"}}""",
            """{"data":{"taxId":"52998224725","name":"Maria","email":null,"stateRegistration":null,"indIeDest":9,"address":{"street":"Rua A","number":"1","district":"Centro","city":"SP","cityCode":"3550308","state":"SP","zip":"01001000"},"lastUsedAt":"x","createdAt":"x","updatedAt":"x"}}""");
        using var client = TestClient.Create(handler);

        var favorite = await client.ServiceFavorites.CreateAsync(
            "c",
            new ServiceFavoriteCreateParams
            {
                Kind = FavoriteKinds.Product,
                Label = "Camiseta",
                Description = "Camiseta",
                Code = "P1",
                Ncm = "61091000",
                Cfop = "5102",
                Unit = "UN",
                UnitPrice = 50m,
                Csosn = Csosn.NoCredit,
                Origin = 0,
            });
        var customer = await client.Customers.UpdateAsync(
            "52998224725",
            new CustomerUpdateParams { IndIeDest = 9, StateRegistration = null });

        Assert.Equal(FavoriteKinds.Product, favorite.Data!.Kind);
        Assert.Equal("61091000", favorite.Data.Ncm);
        Assert.Equal(50m, favorite.Data.UnitPrice);
        Assert.Equal(
            """{"label":"Camiseta","description":"Camiseta","kind":"product","code":"P1","ncm":"61091000","cfop":"5102","unit":"UN","unitPrice":50,"csosn":"102","origin":0}""",
            handler.Requests[0].Body);
        Assert.Equal(IndIeDest.NonTaxpayer, customer.Data!.IndIeDest);
        Assert.Equal("3550308", customer.Data.Address!.CityCode);
        Assert.Equal("""{"stateRegistration":null,"indIeDest":9}""", handler.Requests[1].Body);
    }

    [Fact]
    public async Task Schedules_filter_by_type_and_webhook_deliveries_by_document()
    {
        var handler = TestHandler.Sequence("""{"data":[],"pagination":{"limit":50,"hasMore":false,"nextCursor":null}}""");
        using var client = TestClient.Create(handler);

        await client.Schedules.ListAsync(new ScheduleListParams { Type = "nfe" });
        await client.Webhooks.Deliveries.ListAsync(new WebhookDeliveryListParams { DocumentId = "nfe_1", EventType = WebhookEvents.NfeCorrected });

        Assert.Equal("https://api.test.local/v1/schedules?type=nfe", handler.Requests[0].Url);
        Assert.Equal(
            "https://api.test.local/v1/webhooks/deliveries?document_id=nfe_1&event_type=nfe.document.corrected",
            handler.Requests[1].Url);
    }

    [Fact]
    public void Webhook_events_cover_the_whole_contract()
    {
        Assert.Equal(12, WebhookEvents.All.Count);
        Assert.Equal(42, WebhookEvents.AllEvents.Count);
        Assert.Equal(42, WebhookEvents.AllEvents.Distinct().Count());
    }

    [Fact]
    public async Task SendEmail_with_a_body_can_regenerate_the_link()
    {
        var handler = TestHandler.RespondJson("""{"data":{"emailId":"e","status":"queued"}}""", HttpStatusCode.Accepted);
        using var client = TestClient.Create(handler);

        await client.Invoices.SendEmailAsync("inv_1", new InvoiceEmailParams { Email = "a@b.com", RegenerateLink = true });

        Assert.Equal("""{"email":"a@b.com","regenerateLink":true}""", handler.Requests[0].Body);
    }
}
