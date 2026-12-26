namespace Corvo.Nfse.Tests.Resources;

/// <summary>New fields of the 0.5.0 and 0.6.0 contracts on operations that already existed.</summary>
public class Contract060FieldsTests
{
    [Fact]
    public async Task Company_create_and_update_send_the_new_fields()
    {
        var handler = TestHandler.Sequence("""{"data":{"id":"cmp_1"}}""");
        using var client = TestClient.Create(handler);

        await client.Companies.CreateAsync(new CompanyCreateParams
        {
            LegalName = "Empresa Exemplo Ltda",
            TaxId = "11222333000181",
            TaxRegime = TaxRegimes.Mei,
            MunicipalityCode = "3550308",
            DpsSeries = "3",
            OpeningDate = "2026-03-01",
        });
        Assert.Contains("\"dpsSeries\":\"3\",\"openingDate\":\"2026-03-01\"", handler.Requests[0].Body);

        await client.Companies.UpdateAsync("cmp_1", new CompanyUpdateParams { CertificateId = null, OpeningDate = "2026-03-02" });
        Assert.Equal("""{"certificateId":null,"openingDate":"2026-03-02"}""", handler.Requests[1].Body);
    }

    [Fact]
    public async Task Nullable_certificate_company_and_customer_tax_id_read_as_empty()
    {
        var certificates = TestHandler.RespondJson(
            """{"data":[{"id":"crt_1","companyId":null,"purpose":"proxy"}],"pagination":{"limit":50,"hasMore":false,"nextCursor":null}}""");
        using var certificateClient = TestClient.Create(certificates);
        var certificate = (await certificateClient.Certificates.ListAsync("cmp_1")).Data!.Data[0];
        Assert.Equal(string.Empty, certificate.CompanyId);
        Assert.Equal("proxy", certificate.Purpose);

        var customers = TestHandler.RespondJson(
            """{"data":{"id":"5f0c7a52-0000-4000-8000-000000000001","taxId":null,"name":"Example Inc","foreign":{"country":"US","noTaxIdReason":"not_required","postalCode":"10001","city":"New York","region":"NY","street":"Example St","number":"1","district":"Midtown"}}}""");
        using var customerClient = TestClient.Create(customers);
        var customer = (await customerClient.Customers.GetAsync("5f0c7a52-0000-4000-8000-000000000001")).Data!;
        Assert.Equal(string.Empty, customer.TaxId);
        Assert.Equal("US", customer.Foreign!.Country);
        Assert.Equal("not_required", customer.Foreign.NoTaxIdReason);
        Assert.EndsWith("/customers/5f0c7a52-0000-4000-8000-000000000001", customers.Requests[0].Url);
    }

    [Fact]
    public async Task Invoice_sends_address_and_foreign_trade_and_reads_the_new_fields()
    {
        var handler = TestHandler.RespondJson(
            """{"data":{"id":"inv_1","certificate":{"id":"crt_1"},"authorizedBy":{"type":"user","label":"Usuario"},"warnings":[{"code":"MEI_LIMIT_EXCEEDED","message":"m"}],"serviceSnapshot":{"foreignTrade":{"currency":"220"}}}}""");
        using var client = TestClient.Create(handler);

        var result = await client.Invoices.CreateAsync(new InvoiceCreateParams
        {
            CompanyId = "cmp_1",
            Amount = 100m,
            CompetenceDate = "2026-12-26",
            Customer = new InvoiceCustomerInput
            {
                TaxId = "52998224725",
                Name = "Cliente",
                Address = new InvoiceCustomerAddress { Number = "20", District = "Centro", CityCode = "3550308", Complement = "sala 1" },
            },
            Service = new InvoiceServiceInput
            {
                ForeignTrade = new ForeignTrade
                {
                    ServiceMode = "1",
                    Relationship = "0",
                    Currency = "220",
                    AmountInCurrency = 20.5m,
                    SupportMechanismProvider = "01",
                    SupportMechanismTaker = "01",
                    TemporaryGoodsMovement = "1",
                },
            },
        });

        var body = handler.Requests[0].Body!;
        Assert.Contains("\"number\":\"20\",\"complement\":\"sala 1\",\"district\":\"Centro\",\"cityCode\":\"3550308\"", body);
        Assert.Contains("\"foreignTrade\":{\"serviceMode\":\"1\",\"relationship\":\"0\",\"currency\":\"220\",\"amountInCurrency\":20.5", body);
        var invoice = result.Data!.Invoice!;
        Assert.Equal("crt_1", invoice.Certificate!.Id);
        Assert.Equal("user", invoice.AuthorizedBy!.Type);
        Assert.Equal("MEI_LIMIT_EXCEEDED", invoice.Warnings![0].Code);
        Assert.Equal("220", invoice.ServiceSnapshot.ForeignTrade!.Value.GetProperty("currency").GetString());
    }

    [Fact]
    public async Task Nfe_sends_presence_and_intermediary_and_reads_warnings()
    {
        var handler = TestHandler.RespondJson(
            """{"data":{"valid":true,"accessKeyPreview":"k","warnings":[{"code":"MEI_LIMIT_TOLERANCE_EXCEEDED","message":"m"}]}}""");
        using var client = TestClient.Create(handler);

        var result = await client.Invoices.ValidateAsync(new NfeCreateParams
        {
            CompanyId = "cmp_1",
            Recipient = new NfeRecipient
            {
                TaxId = "52998224725",
                Name = "Maria Exemplo",
                IndIeDest = IndIeDest.NonTaxpayer,
                Address = new NfeAddress
                {
                    Street = "Rua Exemplo",
                    Number = "1",
                    District = "Centro",
                    City = "Sao Paulo",
                    CityCode = "3550308",
                    State = "SP",
                    Zip = "01001000",
                },
            },
            Items = [],
            Payments = [],
            IndPres = 2,
            Intermediary = new NfeIntermediary { Cnpj = "11222333000181", Id = "loja-exemplo" },
        });

        Assert.Contains("\"indPres\":2,\"intermediary\":{\"cnpj\":\"11222333000181\",\"id\":\"loja-exemplo\"}", handler.Requests[0].Body);
        Assert.Equal("MEI_LIMIT_TOLERANCE_EXCEEDED", result.Data!.Warnings![0].Code);
    }

    [Fact]
    public async Task Service_tax_profile_sends_and_clears_the_new_fields()
    {
        var handler = TestHandler.RespondJson(
            """{"data":{"id":"svc_1","pisCofinsCst":"01","approximateTaxRates":{"federal":"13.45","municipal":"2.00"}}}""");
        using var client = TestClient.Create(handler);

        var updated = await client.ServiceTaxProfiles.UpdateAsync("cmp_1", "svc_1", new ServiceTaxProfileUpdateParams
        {
            PisCofinsCst = null,
            ApproximateTaxRates = new ApproximateTaxRates { Federal = "13.45", Municipal = "2.00" },
        });

        Assert.Equal(
            """{"pisCofinsCst":null,"approximateTaxRates":{"federal":"13.45","municipal":"2.00"}}""",
            handler.Requests[0].Body);
        Assert.Equal("13.45", updated.Data!.ApproximateTaxRates!.Federal);
    }

    [Fact]
    public async Task List_all_and_operation_detail_read_the_new_fields()
    {
        var all = TestHandler.RespondJson(
            """{"data":[{"id":"inv_1","type":"nfe","customerName":"Cliente","description":"Item","itemCount":2,"scheduledFor":null,"portalFlag":null,"errorCode":"X","errorMessage":"m"}],"pagination":{"limit":50,"hasMore":false,"nextCursor":null}}""");
        using var listClient = TestClient.Create(all);
        var item = (await listClient.Invoices.ListAllAsync(new InvoiceListParams { Origin = "import" })).Data!.Data[0];
        Assert.EndsWith("/invoices?type=all&origin=import", all.Requests[0].Url);
        Assert.Equal(2, item.ItemCount);
        Assert.Equal("Cliente", item.CustomerName);
        Assert.Equal("X", item.ErrorCode);

        var operation = TestHandler.RespondJson("""{"data":{"id":"op_1","remembersCustomer":true}}""");
        using var operationClient = TestClient.Create(operation);
        Assert.True((await operationClient.IntegrationOperations.GetAsync("op_1")).Data!.RemembersCustomer);
    }
}
