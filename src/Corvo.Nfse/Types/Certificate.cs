namespace Corvo.Nfse;

/// <summary>A digital certificate (A1 .p12) attached to a company.</summary>
public sealed record Certificate
{
    public string Id { get; init; } = string.Empty;
    /// <summary>The company it was uploaded for; empty for an office certificate.</summary>
    public string CompanyId
    {
        get => _companyId;
        init => _companyId = value ?? string.Empty;
    }

    private readonly string _companyId = string.Empty;

    /// <summary><c>company</c> (own certificate) or <c>proxy</c> (office certificate).</summary>
    public string Purpose { get; init; } = string.Empty;
    public string SerialNumber { get; init; } = string.Empty;
    public string Issuer { get; init; } = string.Empty;
    public string Subject { get; init; } = string.Empty;
    public string Fingerprint { get; init; } = string.Empty;
    public string ValidFrom { get; init; } = string.Empty;
    public string ValidUntil { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public string CreatedAt { get; init; } = string.Empty;
}

/// <summary>An office (proxy) certificate, shared by several companies (<c>/v1/certificates</c>).</summary>
public record ProxyCertificate
{
    public string Id { get; init; } = string.Empty;
    public string Purpose { get; init; } = string.Empty;

    /// <summary>Name of the holder, never the CPF or CNPJ.</summary>
    public string HolderName { get; init; } = string.Empty;

    /// <summary><c>cpf</c>, <c>cnpj</c> or <c>unknown</c>.</summary>
    public string HolderKind { get; init; } = string.Empty;

    public string Issuer { get; init; } = string.Empty;
    public string SerialNumber { get; init; } = string.Empty;
    public string ValidFrom { get; init; } = string.Empty;
    public string ValidUntil { get; init; } = string.Empty;

    /// <summary><c>active</c>, <c>expired</c> or <c>revoked</c>.</summary>
    public string Status { get; init; } = string.Empty;

    /// <summary>How many companies issue with it.</summary>
    public int CompaniesCount { get; init; }

    public string CreatedAt { get; init; } = string.Empty;
}

/// <summary>The new certificate after <c>Certificates.ReplaceOfficeAsync</c>.</summary>
public sealed record ReplacedProxyCertificate : ProxyCertificate
{
    /// <summary>True when the new holder differs: check that the power of attorney also covers it.</summary>
    public bool HolderChanged { get; init; }

    /// <summary>How many companies moved to the new certificate.</summary>
    public int MovedCompanies { get; init; }
}
