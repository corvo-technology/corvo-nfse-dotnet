namespace Corvo.Nfse;

/// <summary>
/// Allowed tax regimes (pass-through string). Corvo serves only MEI and Simples Nacional: any other
/// value is rejected with <c>422 ERROR_TAX_REGIME_NOT_SUPPORTED</c>.
/// </summary>
public static class TaxRegimes
{
    public const string Mei = "MEI";
    public const string SimplesNacional = "Simples Nacional";
    public const string LucroPresumido = "Lucro Presumido";
    public const string LucroReal = "Lucro Real";
}

/// <summary>Company address. Every field is optional; <c>State</c> is the two-letter UF and <c>Zip</c> has 8 digits.</summary>
public sealed record CompanyAddressInput
{
    public string? Street { get; init; }
    public string? Number { get; init; }
    public string? Complement { get; init; }
    public string? District { get; init; }
    public string? City { get; init; }
    public string? State { get; init; }
    public string? Zip { get; init; }
}

/// <summary>The body of <c>POST /v1/companies</c>.</summary>
public sealed record CompanyCreateParams
{
    public required string LegalName { get; init; }

    /// <summary>CNPJ.</summary>
    public required string TaxId { get; init; }

    public required string TaxRegime { get; init; }

    /// <summary>IBGE code of the company's city (7 digits).</summary>
    public required string MunicipalityCode { get; init; }

    public string? TradeName { get; init; }

    /// <summary>Stored, but only sent on the invoice when <see cref="SendMunicipalReg"/> is true.</summary>
    public string? MunicipalReg { get; init; }

    /// <summary>Default false: turn it on only if the city registered the company in the national registry.</summary>
    public bool? SendMunicipalReg { get; init; }

    /// <summary>National service code (6 digits) used when an invoice omits <c>Service.Code</c>.</summary>
    public string? DefaultServiceCode { get; init; }

    public bool? SimpleNational { get; init; }
    public string? SpecialRegime { get; init; }

    /// <summary>
    /// Required for <c>Simples Nacional</c>, ignored for <c>MEI</c>: the effective total rate (%) of
    /// your DAS, as in the PGDAS-D, e.g. <c>"6.54"</c> (0 to 100, at most 2 decimals).
    /// </summary>
    public string? SimplesRate { get; init; }

    /// <summary>
    /// <c>Simples Nacional</c> only: the effective ISS rate (%) of your bracket (1.80 to 5.00), needed
    /// when a customer withholds ISS.
    /// </summary>
    public string? SimplesIssRate { get; init; }

    public CompanyAddressInput? Address { get; init; }

    /// <summary>DPS series, 1 to 99999; the workspace default when omitted.</summary>
    public string? DpsSeries { get; init; }

    /// <summary>Day the company opened (<c>YYYY-MM-DD</c>), used by the MEI yearly limit.</summary>
    public string? OpeningDate { get; init; }
}

/// <summary>A fiscal company (emitente).</summary>
public sealed record Company
{
    public string Id { get; init; } = string.Empty;
    public string TenantId { get; init; } = string.Empty;
    public string LegalName { get; init; } = string.Empty;
    public string? TradeName { get; init; }
    public string TaxId { get; init; } = string.Empty;
    public string? MunicipalReg { get; init; }
    public bool? SendMunicipalReg { get; init; }
    public string? MunicipalityCode { get; init; }
    public string? DefaultServiceCode { get; init; }
    public string? TaxRegime { get; init; }
    public bool SimpleNational { get; init; }
    public string? SpecialRegime { get; init; }
    public string? AddressStreet { get; init; }
    public string? AddressNumber { get; init; }
    public string? AddressComplement { get; init; }
    public string? AddressDistrict { get; init; }
    public string? AddressCity { get; init; }
    public string? AddressState { get; init; }
    public string? AddressZip { get; init; }
    public string FiscalSchemaVersion { get; init; } = string.Empty;
    public string Environment { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public string CreatedAt { get; init; } = string.Empty;
    public string UpdatedAt { get; init; } = string.Empty;
    public string? DeletedAt { get; init; }
    /// <summary>What is still pending: <c>municipality_code</c>, <c>certificate</c>.</summary>
    public IReadOnlyList<string> SetupGaps { get; init; } = Array.Empty<string>();

    /// <summary>Effective total rate (%) of the DAS, e.g. <c>"6.54"</c>.</summary>
    public string? SimplesRate { get; init; }

    /// <summary>Effective ISS rate (%) of the Simples bracket.</summary>
    public string? SimplesIssRate { get; init; }

    /// <summary>What the Receita says about the municipality's adhesion to the national system.</summary>
    public MunicipalityAgreement? MunicipalityAgreement { get; init; }

    /// <summary>Registry mismatches found for the company (<c>TAX_REGIME_REGISTRY_MISMATCH</c>, <c>MEI_MUNICIPALITY_MISMATCH</c>).</summary>
    public IReadOnlyList<RegistryWarning>? Warnings { get; init; }

    /// <summary>The certificate the company issues with, or null.</summary>
    public string? CertificateId { get; init; }

    public string? DpsSeries { get; init; }

    /// <summary>Day the company opened (<c>YYYY-MM-DD</c>), or null.</summary>
    public string? OpeningDate { get; init; }

    /// <summary>State of the power of attorney in the office mode (<see cref="ProxyStatuses"/>).</summary>
    public string? ProxyStatus { get; init; }

    public string? ProxyCheckedAt { get; init; }

    /// <summary>A readable text; any CPF or CNPJ in it is hidden.</summary>
    public string? ProxyLastError { get; init; }
}

/// <summary>The municipality's adhesion to the national NFS-e system, as reported by the Receita.</summary>
public sealed record MunicipalityAgreement
{
    /// <summary><c>not_checked</c>, <c>active</c>, <c>inactive</c>, <c>unknown</c> or <c>not_found</c>.</summary>
    public string Status { get; init; } = string.Empty;

    public string? AgreementType { get; init; }
    public string? CheckedAt { get; init; }
}

/// <summary>A registry warning on a company.</summary>
public sealed record RegistryWarning
{
    /// <summary><c>TAX_REGIME_REGISTRY_MISMATCH</c> or <c>MEI_MUNICIPALITY_MISMATCH</c>.</summary>
    public string Code { get; init; } = string.Empty;

    public string Message { get; init; } = string.Empty;
}

/// <summary>Values of <see cref="Company.ProxyStatus"/> (pass-through strings).</summary>
public static class ProxyStatuses
{
    public const string Unknown = "unknown";
    public const string Ok = "ok";
    public const string Problem = "problem";
}

/// <summary>One company of <c>Companies.CreateBatchAsync</c>.</summary>
public sealed record CompanyBatchItem
{
    /// <summary>CNPJ, punctuation optional.</summary>
    public required string Cnpj { get; init; }

    /// <summary><see cref="TaxRegimes"/>; taken from the CNPJ registry when omitted.</summary>
    public string? Regime { get; init; }

    /// <summary>Simples Nacional only: effective total rate (%) of the DAS, e.g. <c>"6.54"</c>.</summary>
    public string? Aliquota { get; init; }
}

/// <summary>Body of <c>POST /v1/companies/batch</c> (office mode).</summary>
public sealed record CompanyBatchCreateParams
{
    /// <summary>Up to 100 companies.</summary>
    public required IReadOnlyList<CompanyBatchItem> Items { get; init; }

    /// <summary>The office certificate every company of the call issues with.</summary>
    public string? CertificateId { get; init; }
}

/// <summary>The answer for one row of <c>Companies.CreateBatchAsync</c>.</summary>
public sealed record CompanyBatchRow
{
    public string Cnpj { get; init; } = string.Empty;

    /// <summary><c>created</c>, <c>exists</c> or <c>error</c>.</summary>
    public string Status { get; init; } = string.Empty;

    public string? CompanyId { get; init; }
    public string? Code { get; init; }
    public string? Message { get; init; }
}

/// <summary>Result of <c>Companies.CreateBatchAsync</c>.</summary>
public sealed record CompanyBatchResult
{
    public int Created { get; init; }
    public int Exists { get; init; }
    public int Errors { get; init; }
    public IReadOnlyList<CompanyBatchRow> Results { get; init; } = Array.Empty<CompanyBatchRow>();
}

/// <summary>The yearly MEI revenue limit of a company (<c>GET /v1/companies/{id}/mei-limit</c>).</summary>
public sealed record MeiLimit
{
    /// <summary>False when the company is not a MEI: then only <see cref="Year"/> comes with it.</summary>
    public bool Applicable { get; init; }

    public int Year { get; init; }

    /// <summary>Limit of the year in reais; proportional in the year the company opened.</summary>
    public decimal? Limit { get; init; }

    /// <summary>20% above the limit.</summary>
    public decimal? ToleranceLimit { get; init; }

    public MeiRevenue? Revenue { get; init; }
    public decimal? Remaining { get; init; }
    public decimal? PercentUsed { get; init; }

    /// <summary><c>ok</c>, <c>near</c>, <c>exceeded</c> or <c>tolerance_exceeded</c>.</summary>
    public string? Status { get; init; }

    public bool? Proportional { get; init; }
    public string? OpeningDate { get; init; }
    public string? Note { get; init; }
}

/// <summary>The revenue counted against the MEI limit, in reais.</summary>
public sealed record MeiRevenue
{
    /// <summary>Notes issued by Corvo.</summary>
    public decimal Corvo { get; init; }

    /// <summary>NFS-e issued elsewhere, seen on the national portal.</summary>
    public decimal Portal { get; init; }

    /// <summary>What you typed in.</summary>
    public decimal Manual { get; init; }

    public decimal Total { get; init; }
}

/// <summary>A warning that the MEI limit was passed; it never blocks the note.</summary>
public sealed record MeiLimitWarning
{
    /// <summary><c>MEI_LIMIT_EXCEEDED</c> or <c>MEI_LIMIT_TOLERANCE_EXCEEDED</c>.</summary>
    public string Code { get; init; } = string.Empty;

    public string Message { get; init; } = string.Empty;
}

/// <summary>A marketplace a company sells on, used to fill the NF-e <c>intermediary</c>.</summary>
public sealed record NfeMarketplace
{
    public string Id { get; init; } = string.Empty;
    public string CompanyId { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;

    /// <summary>CNPJ of the platform, without punctuation.</summary>
    public string Cnpj { get; init; } = string.Empty;

    /// <summary>Your store id on the platform (<c>idCadIntTran</c>).</summary>
    public string StoreId { get; init; } = string.Empty;

    public string CreatedAt { get; init; } = string.Empty;
}

/// <summary>Body of <c>POST /v1/companies/{companyId}/nfe-marketplaces</c>.</summary>
public sealed record NfeMarketplaceSaveParams
{
    public required string Name { get; init; }

    /// <summary>CNPJ of the platform; punctuation is accepted.</summary>
    public required string Cnpj { get; init; }

    public required string StoreId { get; init; }
}

/// <summary>Error codes of the NF-e marketplaces.</summary>
public static class NfeMarketplaceErrorCodes
{
    public const string CnpjInvalid = "ERROR_MARKETPLACE_CNPJ_INVALID";
    public const string LimitReached = "ERROR_MARKETPLACES_LIMIT";
    public const string NotFound = "ERROR_MARKETPLACE_NOT_FOUND";
}

/// <summary>The office mode settings of the workspace (<c>GET /v1/settings</c>).</summary>
public sealed record OfficeSettings
{
    /// <summary>True when companies can issue with a certificate shared by the office.</summary>
    public bool ProxyMode { get; init; }

    /// <summary>Whether this installation lets the office mode be turned on.</summary>
    public bool ProxyModeAvailable { get; init; }

    /// <summary>The series new companies start with, as you set it; null is the default of the mode.</summary>
    public string? DefaultDpsSeries { get; init; }

    public string EffectiveDefaultDpsSeries { get; init; } = string.Empty;
}

/// <summary>Body of <c>PATCH /v1/settings</c>. Unset fields are kept; a <c>null</c> series goes back to the default.</summary>
public sealed record OfficeSettingsUpdateParams
{
    public bool? ProxyMode { get; init; }
    public Optional<string> DefaultDpsSeries { get; init; }

    internal System.Text.Json.Nodes.JsonObject ToJson()
    {
        var body = new System.Text.Json.Nodes.JsonObject();
        if (ProxyMode is { } mode)
        {
            body["proxyMode"] = mode;
        }

        if (DefaultDpsSeries.IsSet)
        {
            body["defaultDpsSeries"] = DefaultDpsSeries.Value;
        }

        return body;
    }
}

/// <summary>Error codes of the office mode. <see cref="NfseProxyNotAuthorized"/> is a note's <c>LastErrorCode</c>.</summary>
public static class OfficeErrorCodes
{
    public const string ProxyModeUnavailable = "ERROR_PROXY_MODE_UNAVAILABLE";
    public const string ProxyModeDisabled = "ERROR_PROXY_MODE_DISABLED";
    public const string ProxyModeInUse = "ERROR_PROXY_MODE_IN_USE";
    public const string CertificateInUse = "ERROR_CERTIFICATE_IN_USE";
    public const string CertificateNotInTenant = "ERROR_CERTIFICATE_NOT_IN_TENANT";
    public const string CertificateNotActive = "ERROR_CERTIFICATE_NOT_ACTIVE";
    public const string CertificateAlreadyExists = "ERROR_CERTIFICATE_ALREADY_EXISTS";
    public const string ProxyCertificateNotAllowed = "ERROR_PROXY_CERTIFICATE_NOT_ALLOWED";
    public const string CertificateDetachNotAllowed = "ERROR_CERTIFICATE_DETACH_NOT_ALLOWED";
    public const string DpsSeriesLocked = "ERROR_DPS_SERIES_LOCKED";
    public const string DpsSeriesInvalid = "ERROR_DPS_SERIES_INVALID";
    public const string BatchTooLarge = "ERROR_BATCH_TOO_LARGE";
    public const string NfseProxyNotAuthorized = "NFSE_PROXY_NOT_AUTHORIZED";
}
