namespace Corvo.Nfse;

/// <summary>A customer saved from earlier invoices (<c>GET /v1/customers</c>).</summary>
public sealed record SavedCustomer
{
    public string Id { get; init; } = string.Empty;

    /// <summary>CPF or CNPJ; empty for a customer abroad (see <see cref="Foreign"/>).</summary>
    public string TaxId
    {
        get => _taxId;
        init => _taxId = value ?? string.Empty;
    }

    private readonly string _taxId = string.Empty;

    /// <summary>Set for a customer outside Brazil.</summary>
    public SavedForeignCustomer? Foreign { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Email { get; init; }

    /// <summary>State registration (IE), when saved from an NF-e.</summary>
    public string? StateRegistration { get; init; }

    /// <summary>NF-e: <c>1</c> taxpayer, <c>2</c> exempt, <c>9</c> non-taxpayer (<see cref="Nfse.IndIeDest"/>); null when unknown.</summary>
    public int? IndIeDest { get; init; }

    /// <summary>The address saved from an NF-e, or null.</summary>
    public SavedCustomerAddress? Address { get; init; }

    public string LastUsedAt { get; init; } = string.Empty;
    public string CreatedAt { get; init; } = string.Empty;
    public string UpdatedAt { get; init; } = string.Empty;
}

/// <summary>The saved data of a customer outside Brazil.</summary>
public sealed record SavedForeignCustomer
{
    /// <summary>ISO 3166-1 alpha-2.</summary>
    public string Country { get; init; } = string.Empty;

    /// <summary>Tax id in the customer's country (NIF).</summary>
    public string? TaxId { get; init; }

    /// <summary>One of <see cref="ForeignNoTaxIdReasons"/>.</summary>
    public string? NoTaxIdReason { get; init; }

    public string PostalCode { get; init; } = string.Empty;
    public string City { get; init; } = string.Empty;
    public string Region { get; init; } = string.Empty;
    public string Street { get; init; } = string.Empty;
    public string Number { get; init; } = string.Empty;
    public string District { get; init; } = string.Empty;
    public string? Complement { get; init; }
}

/// <summary>The address of a saved customer.</summary>
public sealed record SavedCustomerAddress
{
    public required string Street { get; init; }
    public required string Number { get; init; }
    public string? Complement { get; init; }
    public required string District { get; init; }
    public required string City { get; init; }

    /// <summary>IBGE city code (7 digits).</summary>
    public required string CityCode { get; init; }

    public required string State { get; init; }
    public required string Zip { get; init; }
}

/// <summary>
/// Body of <c>PATCH /v1/customers/{taxId}</c>. Unset fields are kept; an explicit <c>null</c> email, state registration,
/// <c>IndIeDest</c> or address clears it.
/// </summary>
public sealed record CustomerUpdateParams
{
    public string? Name { get; init; }
    public Optional<string> Email { get; init; }
    public Optional<string> StateRegistration { get; init; }
    public Optional<int?> IndIeDest { get; init; }
    public Optional<SavedCustomerAddress> Address { get; init; }

    internal System.Text.Json.Nodes.JsonObject ToJson()
    {
        var body = new System.Text.Json.Nodes.JsonObject();
        if (Name is not null)
        {
            body["name"] = Name;
        }

        if (Email.IsSet)
        {
            body["email"] = Email.Value;
        }

        if (StateRegistration.IsSet)
        {
            body["stateRegistration"] = StateRegistration.Value;
        }

        if (IndIeDest.IsSet)
        {
            body["indIeDest"] = IndIeDest.Value is { } ind ? System.Text.Json.Nodes.JsonValue.Create(ind) : null;
        }

        if (Address.IsSet)
        {
            body["address"] = Address.Value is null
                ? null
                : System.Text.Json.JsonSerializer.SerializeToNode(Address.Value, CorvoJson.Options);
        }

        return body;
    }
}

/// <summary>Registration data of a CNPJ (<c>GET /v1/cnpj/{cnpj}</c>).</summary>
public sealed record CnpjProfile
{
    public string LegalName { get; init; } = string.Empty;
    public string TradeName { get; init; } = string.Empty;

    /// <summary>The registration situation reported by the Receita.</summary>
    public string Situation { get; init; } = string.Empty;

    public bool Active { get; init; }
    public bool? Mei { get; init; }
    public bool? Simples { get; init; }
    public string? MunicipalityCode { get; init; }
    public CnpjAddress Address { get; init; } = new();

    /// <summary>Day the company opened (<c>YYYY-MM-DD</c>), or null.</summary>
    public string? OpeningDate { get; init; }

    /// <summary>The main activity (CNAE, 7 digits), or null.</summary>
    public CnaeActivity? Cnae { get; init; }

    public IReadOnlyList<CnaeActivity> SecondaryCnaes { get; init; } = Array.Empty<CnaeActivity>();

    /// <summary>The national service code that fits the main activity. Only a suggestion: confirm it before using it. Null when no code is a sure match.</summary>
    public SuggestedServiceCode? SuggestedServiceCode { get; init; }
}

/// <summary>An economic activity (CNAE).</summary>
public sealed record CnaeActivity
{
    public string Code { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
}

/// <summary>The suggested national service code of a CNPJ.</summary>
public sealed record SuggestedServiceCode
{
    public string Code { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
}

/// <summary>The postal address of a <see cref="CnpjProfile"/>.</summary>
public sealed record CnpjAddress
{
    public string Street { get; init; } = string.Empty;
    public string Number { get; init; } = string.Empty;
    public string? Complement { get; init; }
    public string District { get; init; } = string.Empty;
    public string City { get; init; } = string.Empty;
    public string State { get; init; } = string.Empty;
    public string Zip { get; init; } = string.Empty;
}

/// <summary>A favorite service of a company (<c>/v1/companies/{id}/service-favorites</c>).</summary>
public sealed record ServiceFavorite
{
    public string Id { get; init; } = string.Empty;
    public string TenantId { get; init; } = string.Empty;
    public string CompanyId { get; init; } = string.Empty;
    public string Label { get; init; } = string.Empty;
    public string ServiceCode { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public int? AmountCents { get; init; }
    public string? MunicipalityCode { get; init; }

    /// <summary><c>service</c> (fills the NFS-e) or <c>product</c> (fills the NF-e and NFC-e items).</summary>
    public string Kind { get; init; } = FavoriteKinds.Service;

    /// <summary>Product: your own code.</summary>
    public string? Code { get; init; }

    public string? Gtin { get; init; }

    /// <summary>Product: 8 digits.</summary>
    public string? Ncm { get; init; }

    public string? Cest { get; init; }
    public string? Cfop { get; init; }
    public string? Unit { get; init; }

    /// <summary>Product: price of one unit, in reais.</summary>
    public decimal? UnitPrice { get; init; }

    /// <summary>One of <see cref="Nfse.Csosn"/>, or null.</summary>
    public string? Csosn { get; init; }

    public int? Origin { get; init; }
    public string CreatedAt { get; init; } = string.Empty;
}

/// <summary>Kinds of <see cref="ServiceFavorite"/> (pass-through strings).</summary>
public static class FavoriteKinds
{
    public const string Service = "service";
    public const string Product = "product";
}

/// <summary>Body of <c>POST /v1/companies/{id}/service-favorites</c>.</summary>
public sealed record ServiceFavoriteCreateParams
{
    /// <summary>The short name shown in lists; defaults to the description.</summary>
    public string? Label { get; init; }

    /// <summary>National service code (6 digits). Service favorites only.</summary>
    public string? ServiceCode { get; init; }

    public required string Description { get; init; }
    public int? AmountCents { get; init; }
    public string? MunicipalityCode { get; init; }

    /// <summary>One of <see cref="FavoriteKinds"/>; <c>service</c> by default.</summary>
    public string? Kind { get; init; }

    /// <summary>Product: your own code.</summary>
    public string? Code { get; init; }

    public string? Gtin { get; init; }

    /// <summary>Product: 8 digits.</summary>
    public string? Ncm { get; init; }

    public string? Cest { get; init; }
    public string? Cfop { get; init; }
    public string? Unit { get; init; }

    /// <summary>Product: price of one unit, in reais.</summary>
    public decimal? UnitPrice { get; init; }

    /// <summary>One of <see cref="Nfse.Csosn"/>.</summary>
    public string? Csosn { get; init; }

    public int? Origin { get; init; }
}
