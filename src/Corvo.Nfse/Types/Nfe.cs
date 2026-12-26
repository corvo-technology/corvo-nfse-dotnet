using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace Corvo.Nfse;

/// <summary>Document types of <c>/v1/invoices</c> (pass-through strings).</summary>
public static class DocumentTypes
{
    /// <summary>NFS-e, the electronic service invoice (the default).</summary>
    public const string Nfse = "nfse";

    /// <summary>NF-e, model 55 (goods).</summary>
    public const string Nfe = "nfe";

    /// <summary>NFC-e, model 65 (sale to the final consumer).</summary>
    public const string Nfce = "nfce";

    /// <summary>Only for lists: every type at once, as <see cref="InvoiceSummary"/> items.</summary>
    public const string All = "all";
}

/// <summary>NF-e and NFC-e statuses (pass-through strings). They add a few to <see cref="InvoiceStatuses"/>.</summary>
public static class NfeStatuses
{
    public const string Queued = "queued";
    public const string ContingencyPending = "contingency_pending";
    public const string Processing = "processing";
    public const string Authorized = "authorized";
    public const string Rejected = "rejected";
    public const string Denied = "denied";
    public const string RetryPending = "retry_pending";
    public const string ReconciliationRequired = "reconciliation_required";
    public const string ManualReview = "manual_review";
    public const string Cancelling = "cancelling";
    public const string Cancelled = "cancelled";
    public const string Discarded = "discarded";
}

/// <summary>ICMS situations (CSOSN) an item can use in the Simples Nacional.</summary>
public static class Csosn
{
    /// <summary>No tax credit.</summary>
    public const string NoCredit = "102";

    /// <summary>With tax credit (needs <see cref="NfeItemTax.PCredSN"/>).</summary>
    public const string WithCredit = "101";

    /// <summary>Not taxed.</summary>
    public const string NotTaxed = "400";

    /// <summary>ICMS charged before by substitution.</summary>
    public const string ChargedBefore = "500";
}

/// <summary>An address of an NF-e or NFC-e recipient. All fields except <see cref="Complement"/> are required.</summary>
public sealed record NfeAddress
{
    public required string Street { get; init; }
    public required string Number { get; init; }
    public string? Complement { get; init; }
    public required string District { get; init; }
    public required string City { get; init; }

    /// <summary>IBGE city code (7 digits).</summary>
    public required string CityCode { get; init; }

    /// <summary>State (UF), 2 letters.</summary>
    public required string State { get; init; }

    public required string Zip { get; init; }
}

/// <summary>Tax data of an item (Simples Nacional). Unset fields use the defaults of the company (<see cref="NfeSettings"/>).</summary>
public sealed record NfeItemTax
{
    /// <summary>One of <see cref="Csosn"/>.</summary>
    public string? Csosn { get; init; }

    /// <summary>Origin of the goods, 0 to 8.</summary>
    public int? Origin { get; init; }

    /// <summary>Credit rate (%) for CSOSN 101.</summary>
    [JsonPropertyName("pCredSN")]
    public decimal? PCredSN { get; init; }

    [JsonPropertyName("vCredICMSSN")]
    public decimal? VCredICMSSN { get; init; }

    public string? PisCst { get; init; }
    public string? CofinsCst { get; init; }

    [JsonPropertyName("pST")]
    public decimal? PST { get; init; }

    [JsonPropertyName("vBCSTRet")]
    public decimal? VBCSTRet { get; init; }

    [JsonPropertyName("vICMSSTRet")]
    public decimal? VICMSSTRet { get; init; }

    [JsonPropertyName("vICMSSubstituto")]
    public decimal? VICMSSubstituto { get; init; }
}

/// <summary>An item of an NF-e or NFC-e. Corvo does not calculate taxes: you inform CFOP, NCM and the CSOSN.</summary>
public sealed record NfeItem
{
    /// <summary>Your own code of the product.</summary>
    public required string Code { get; init; }

    public required string Description { get; init; }
    public required string Ncm { get; init; }
    public required string Cfop { get; init; }

    /// <summary>Commercial unit, for example <c>UN</c>.</summary>
    public required string Unit { get; init; }

    public required decimal Quantity { get; init; }
    public required decimal UnitPrice { get; init; }

    /// <summary>Bar code (GTIN/EAN).</summary>
    public string? Gtin { get; init; }

    public string? Cest { get; init; }
    public decimal? Discount { get; init; }
    public decimal? Freight { get; init; }
    public decimal? Insurance { get; init; }

    /// <summary>Other accessory expenses.</summary>
    public decimal? Other { get; init; }

    /// <summary>Approximate total of taxes (Lei da Transparencia).</summary>
    [JsonPropertyName("vTotTrib")]
    public decimal? VTotTrib { get; init; }

    public NfeItemTax? Tax { get; init; }
}

/// <summary>The card of a payment (<c>tPag</c> 03 or 04).</summary>
public sealed record NfceCard
{
    /// <summary>Card network code, for example <c>01</c> (Visa).</summary>
    [JsonPropertyName("tBand")]
    public required string TBand { get; init; }

    /// <summary>Authorization code.</summary>
    [JsonPropertyName("cAut")]
    public required string CAut { get; init; }

    /// <summary>CNPJ of the acquirer.</summary>
    public string? Cnpj { get; init; }

    /// <summary><c>1</c> (integrated with the POS) or <c>2</c> (not integrated).</summary>
    [JsonPropertyName("tpIntegra")]
    public int? TpIntegra { get; init; }
}

/// <summary>A payment of an NF-e or NFC-e.</summary>
public sealed record NfePayment
{
    /// <summary>Payment means code, for example <c>01</c> (cash), <c>03</c> (credit card), <c>17</c> (Pix).</summary>
    [JsonPropertyName("tPag")]
    public required string TPag { get; init; }

    public required decimal Amount { get; init; }

    public NfceCard? Card { get; init; }
}

/// <summary>Values for <see cref="NfeRecipient.IndIeDest"/>.</summary>
public static class IndIeDest
{
    /// <summary>Taxpayer with a state registration.</summary>
    public const int Taxpayer = 1;

    /// <summary>Taxpayer exempt from the state registration.</summary>
    public const int Exempt = 2;

    /// <summary>Not a taxpayer (an individual, for example).</summary>
    public const int NonTaxpayer = 9;
}

/// <summary>The recipient (destinatario) of an NF-e.</summary>
public sealed record NfeRecipient
{
    /// <summary>CPF or CNPJ.</summary>
    public required string TaxId { get; init; }

    public required string Name { get; init; }

    /// <summary>One of <see cref="Nfse.IndIeDest"/>.</summary>
    public required int IndIeDest { get; init; }

    public required NfeAddress Address { get; init; }
    public string? StateRegistration { get; init; }
    public string? Email { get; init; }
}

/// <summary>The consumer of an NFC-e. Optional: the CPF or CNPJ is required only above the limit of the state.</summary>
public sealed record NfceRecipient
{
    public string? TaxId { get; init; }
    public string? Name { get; init; }
    public string? Email { get; init; }
    public NfeAddress? Address { get; init; }
}

/// <summary>How an NF-e is scheduled (<c>options</c>): <c>SCHEDULE</c> (once) or <c>RECURRING</c>.</summary>
public sealed record NfeOptionsInput
{
    /// <summary>One of <see cref="InvoiceTypes"/> (<c>SCHEDULE</c> or <c>RECURRING</c>).</summary>
    public string? Type { get; init; }

    /// <summary>Required when <see cref="Type"/> is <c>RECURRING</c>.</summary>
    public InvoiceRecurrence? Recurrence { get; init; }
}

/// <summary>
/// The body of an NF-e (<c>POST /v1/invoices</c> with <c>type: "nfe"</c>, <c>POST /v1/invoices/validate</c>,
/// <c>PUT /v1/invoices/{id}</c>). The <c>type</c> is sent for you.
/// </summary>
public sealed record NfeCreateParams
{
    [JsonPropertyOrder(-1)]
    public string Type => DocumentTypes.Nfe;

    public required string CompanyId { get; init; }
    public required NfeRecipient Recipient { get; init; }
    public required IReadOnlyList<NfeItem> Items { get; init; }
    public required IReadOnlyList<NfePayment> Payments { get; init; }

    /// <summary>Your own reference; look the note up with <c>Invoices.GetByExternalIdAsync</c>.</summary>
    public string? ExternalId { get; init; }

    /// <summary>Nature of the operation (default of the company, <c>Venda de mercadoria</c>).</summary>
    public string? NatOp { get; init; }

    public string? AdditionalInfo { get; init; }
    public decimal? Change { get; init; }

    /// <summary>Email the DANFE to the recipient on authorization.</summary>
    public bool? SendEmail { get; init; }

    /// <summary>Purpose, only <c>1</c> (normal).</summary>
    [JsonPropertyName("finNfe")]
    public int? FinNfe { get; init; }

    /// <summary>DANFE layout: <c>1</c> portrait, <c>2</c> landscape.</summary>
    [JsonPropertyName("tpImp")]
    public int? TpImp { get; init; }

    /// <summary>First run (<c>YYYY-MM-DD</c>) when scheduling; use with <see cref="Options"/>.</summary>
    public string? CompetenceDate { get; init; }

    /// <summary>Scheduling (<c>SCHEDULE</c> / <c>RECURRING</c>); omit to issue now.</summary>
    public NfeOptionsInput? Options { get; init; }

    /// <summary>Presence indicator: <c>1</c>, <c>2</c>, <c>3</c>, <c>4</c>, <c>5</c> or <c>9</c>. Default 1, or 2 with an <see cref="Intermediary"/>.</summary>
    [JsonPropertyName("indPres")]
    public int? IndPres { get; init; }

    /// <summary>The marketplace where the sale was made.</summary>
    public NfeIntermediary? Intermediary { get; init; }
}

/// <summary>The marketplace of an NF-e sale.</summary>
public sealed record NfeIntermediary
{
    /// <summary>CNPJ of the platform.</summary>
    public required string Cnpj { get; init; }

    /// <summary>The seller id on the platform (<c>idCadIntTran</c>).</summary>
    public required string Id { get; init; }
}

/// <summary>The body of an NFC-e (<c>type: "nfce"</c>). The <c>type</c> is sent for you.</summary>
public sealed record NfceCreateParams
{
    [JsonPropertyOrder(-1)]
    public string Type => DocumentTypes.Nfce;

    public required string CompanyId { get; init; }
    public required IReadOnlyList<NfeItem> Items { get; init; }
    public required IReadOnlyList<NfePayment> Payments { get; init; }

    /// <summary>The consumer; optional.</summary>
    public NfceRecipient? Recipient { get; init; }

    public string? ExternalId { get; init; }
    public string? AdditionalInfo { get; init; }
    public decimal? Change { get; init; }
    public bool? SendEmail { get; init; }

    /// <summary>Presence indicator: <c>1</c> in person (default), <c>4</c> delivery, <c>5</c> in person outside the establishment.</summary>
    [JsonPropertyName("indPres")]
    public int? IndPres { get; init; }

    /// <summary><c>offline</c> to issue in contingency; without it, Corvo goes offline by itself when the SEFAZ is unreachable.</summary>
    public string? Contingency { get; init; }
}

/// <summary>The answer of issuing an NF-e or NFC-e, or of sending a rejected one again.</summary>
public sealed record NfeAccepted
{
    public string Id { get; init; } = string.Empty;

    /// <summary><c>nfe</c> or <c>nfce</c>.</summary>
    public string Type { get; init; } = string.Empty;

    /// <summary>One of <see cref="NfeStatuses"/>.</summary>
    public string Status { get; init; } = string.Empty;

    /// <summary>True when the idempotency key (or the same body) was already used and the saved note came back.</summary>
    public bool? Replayed { get; init; }

    /// <summary>Only for an NFC-e issued offline (<c>201</c>): the key, QR Code and links to print right away.</summary>
    public string? AccessKey { get; init; }

    public string? QrCode { get; init; }
    public string? PdfUrl { get; init; }
    public string? XmlUrl { get; init; }

    /// <summary>MEI limit warnings, when there are any.</summary>
    public IReadOnlyList<MeiLimitWarning>? Warnings { get; init; }
}

/// <summary>
/// The answer of <c>Invoices.CreateNfeAsync</c>: an <see cref="NfeAccepted"/> to issue now, or a
/// <see cref="Schedule"/> (<c>Type == "nfe"</c>) when <see cref="NfeCreateParams.Options"/> schedules it. Exactly one is set.
/// </summary>
public sealed record NfeCreateResult
{
    public NfeAccepted? Accepted { get; init; }
    public Schedule? Schedule { get; init; }

    /// <summary>True when <see cref="Schedule"/> is set instead of <see cref="Accepted"/>.</summary>
    public bool IsSchedule => Schedule is not null;
}

/// <summary>A warning of a calculation or validation: <c>{ code, message }</c>.</summary>
public sealed record NfeWarning(string Code, string Message);

/// <summary>The Simples ICMS group of a calculated item. <c>PCredSN</c> and <c>VCredICMSSN</c> come with CSOSN 101.</summary>
public sealed record ProductIcmsSn
{
    public string Csosn { get; init; } = string.Empty;
    public string? PCredSN { get; init; }
    public string? VCredICMSSN { get; init; }
}

/// <summary>The approximate taxes of an item (Lei 12.741/2012), from the IBPT table.</summary>
public sealed record ApproximateTaxes
{
    public string Federal { get; init; } = string.Empty;
    public string State { get; init; } = string.Empty;
    public string Municipal { get; init; } = string.Empty;
    public string Total { get; init; } = string.Empty;
    public string Percent { get; init; } = string.Empty;
    public string Source { get; init; } = string.Empty;
    public string Version { get; init; } = string.Empty;
}

/// <summary>One item of a <see cref="ProductCalculation"/>. Amounts are decimal strings.</summary>
public sealed record ProductCalculationItem
{
    public int NItem { get; init; }
    public string VProd { get; init; } = string.Empty;
    public string? VTotTrib { get; init; }
    public ProductIcmsSn? IcmsSn { get; init; }
    public ApproximateTaxes? ApproximateTaxes { get; init; }

    /// <summary>The IBS/CBS group; <c>null</c> while the note does not require it.</summary>
    public JsonElement? IbsCbs { get; init; }

    public IReadOnlyList<NfeWarning> Warnings { get; init; } = Array.Empty<NfeWarning>();
}

/// <summary>The totals of a <see cref="ProductCalculation"/>.</summary>
public sealed record ProductCalculationTotals
{
    public string VProd { get; init; } = string.Empty;
    public string? VTotTrib { get; init; }
    public string? VTotTribPercent { get; init; }
    public string? VCredICMSSN { get; init; }
    public JsonElement? IbsCbs { get; init; }
}

/// <summary>
/// The tax preview of an NF-e or NFC-e (<c>POST /v1/invoices/calculate</c> with <c>type</c> <c>nfe</c> or
/// <c>nfce</c>). It is not the NFS-e <see cref="InvoiceCalculation"/>.
/// </summary>
public sealed record ProductCalculation
{
    public IReadOnlyList<ProductCalculationItem> Items { get; init; } = Array.Empty<ProductCalculationItem>();
    public ProductCalculationTotals Totals { get; init; } = new();
    public IReadOnlyList<NfeWarning> Warnings { get; init; } = Array.Empty<NfeWarning>();
}

/// <summary>Why an NF-e last failed.</summary>
public sealed record NfeError
{
    public string Code { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
    public string? Hint { get; init; }

    /// <summary><c>communication</c>, <c>validation</c> or <c>configuration</c>.</summary>
    public string Type { get; init; } = string.Empty;
}

/// <summary>The totals of an NF-e, as decimal strings.</summary>
public sealed record NfeTotals
{
    [JsonPropertyName("vProd")]
    public string VProd { get; init; } = string.Empty;

    [JsonPropertyName("vDesc")]
    public string VDesc { get; init; } = string.Empty;

    [JsonPropertyName("vFrete")]
    public string VFrete { get; init; } = string.Empty;

    [JsonPropertyName("vSeg")]
    public string VSeg { get; init; } = string.Empty;

    [JsonPropertyName("vOutro")]
    public string VOutro { get; init; } = string.Empty;

    /// <summary>Total of the note.</summary>
    [JsonPropertyName("vNF")]
    public string VNF { get; init; } = string.Empty;
}

/// <summary>An event of an NF-e: a cancellation or a correction letter (CC-e).</summary>
public sealed record NfeEvent
{
    public string Id { get; init; } = string.Empty;
    public string DocumentId { get; init; } = string.Empty;

    /// <summary><c>cancellation</c> or <c>correction</c>.</summary>
    public string Type { get; init; } = string.Empty;

    /// <summary><c>110111</c> (cancellation) or <c>110110</c> (correction letter).</summary>
    [JsonPropertyName("tpEvento")]
    public string TpEvento { get; init; } = string.Empty;

    /// <summary>Order of the letter (<c>nSeqEvento</c>).</summary>
    public int Sequence { get; init; }

    /// <summary><c>pending</c>, <c>pending_check</c>, <c>registered</c> or <c>rejected</c>.</summary>
    public string Status { get; init; } = string.Empty;

    /// <summary>The text of the justification or of the correction.</summary>
    public string? Text { get; init; }

    public string? Protocol { get; init; }

    [JsonPropertyName("cStat")]
    public string? CStat { get; init; }

    [JsonPropertyName("xMotivo")]
    public string? XMotivo { get; init; }

    public string CreatedAt { get; init; } = string.Empty;
    public string UpdatedAt { get; init; } = string.Empty;
}

/// <summary>An NF-e (model 55) or NFC-e (model 65), as <c>GET /v1/invoices/{id}</c> answers it.</summary>
public sealed record Nfe
{
    public string Id { get; init; } = string.Empty;

    /// <summary><c>nfe</c> or <c>nfce</c>.</summary>
    public string Type { get; init; } = string.Empty;

    /// <summary><c>55</c> or <c>65</c>.</summary>
    public int Model { get; init; }

    public string CompanyId { get; init; } = string.Empty;
    public string Environment { get; init; } = string.Empty;

    /// <summary>One of <see cref="NfeStatuses"/>.</summary>
    public string Status { get; init; } = string.Empty;

    /// <summary>One of <see cref="InvoiceStages"/>.</summary>
    public string Stage { get; init; } = string.Empty;

    public int? Series { get; init; }
    public int? Number { get; init; }
    public string? AccessKey { get; init; }
    public string? Protocol { get; init; }

    /// <summary>Status code of the SEFAZ.</summary>
    [JsonPropertyName("cStat")]
    public string? CStat { get; init; }

    /// <summary>Reason of the SEFAZ.</summary>
    [JsonPropertyName("xMotivo")]
    public string? XMotivo { get; init; }

    public string NatOp { get; init; } = string.Empty;
    public string? ExternalId { get; init; }
    public string? AdditionalInfo { get; init; }
    public int Attempt { get; init; }
    public string? IssuedAt { get; init; }
    public string? AuthorizedAt { get; init; }
    public string? CancelReason { get; init; }
    public string? CancelRequestedAt { get; init; }
    public string? NextCheckAt { get; init; }

    /// <summary>Only for an NFC-e: the QR Code of the consumer.</summary>
    public string? QrCode { get; init; }

    public string? UrlChave { get; init; }

    /// <summary>Emission type (<c>1</c> normal, <c>9</c> NFC-e in contingency).</summary>
    public int? EmissionType { get; init; }

    public string? ContingencyAt { get; init; }
    public string? ContingencyDeadlineAt { get; init; }
    public string? ContingencyReason { get; init; }

    public bool DocumentsReady { get; init; }
    public string? DocumentsReadyAt { get; init; }

    /// <summary><c>pending</c> or <c>ready</c>.</summary>
    public string DocumentsStatus { get; init; } = string.Empty;

    public string? EmailStatus { get; init; }
    public string? EmailSentAt { get; init; }
    public NfeError? LastError { get; init; }
    public NfeTotals Totals { get; init; } = new();

    /// <summary>The items as saved, passed through untouched.</summary>
    public JsonElement Items { get; init; }

    /// <summary>The payments as saved, passed through untouched.</summary>
    public JsonElement Payment { get; init; }

    /// <summary>The recipient as saved, passed through untouched.</summary>
    public JsonElement Recipient { get; init; }

    /// <summary>Cancellations and correction letters; present when the note has events.</summary>
    public IReadOnlyList<NfeEvent>? FiscalEvents { get; init; }

    public string CreatedAt { get; init; } = string.Empty;
    public string UpdatedAt { get; init; } = string.Empty;
}

/// <summary>
/// Any invoice, told apart by <see cref="Type"/>: <see cref="Nfse"/> for an NFS-e, <see cref="Nfe"/> for an
/// NF-e or NFC-e. Exactly one of the two is set.
/// </summary>
public sealed record InvoiceDocument
{
    /// <summary>One of <see cref="DocumentTypes"/> (<c>nfse</c>, <c>nfe</c> or <c>nfce</c>).</summary>
    public string Type { get; init; } = DocumentTypes.Nfse;

    public Invoice? Nfse { get; init; }
    public Nfe? Nfe { get; init; }

    /// <summary>True for an NFS-e.</summary>
    public bool IsNfse => Nfse is not null;
}

/// <summary>An item of <c>Invoices.ListAllAsync</c> (every type in one list).</summary>
public sealed record InvoiceSummary
{
    public string Id { get; init; } = string.Empty;

    /// <summary><c>nfse</c>, <c>nfe</c> or <c>nfce</c>.</summary>
    public string Type { get; init; } = string.Empty;

    public string CompanyId { get; init; } = string.Empty;
    public string Environment { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public string? ExternalId { get; init; }
    public string? AccessKey { get; init; }
    public int? Number { get; init; }

    /// <summary>Amount in BRL, as a decimal string.</summary>
    public string? Amount { get; init; }

    public string? IssuedAt { get; init; }
    public string CreatedAt { get; init; } = string.Empty;

    public string? CustomerName { get; init; }
    public string? Description { get; init; }
    public int? ItemCount { get; init; }
    public string? ScheduledFor { get; init; }
    public string? PortalFlag { get; init; }
    public string? ErrorCode { get; init; }
    public string? ErrorMessage { get; init; }
}

/// <summary>An entry of the history of an NF-e (<c>GET /v1/invoices/{id}/events</c> for an NF-e or NFC-e).</summary>
public sealed record NfeTimelineEntry
{
    public string At { get; init; } = string.Empty;

    /// <summary><c>status</c> (a change of state) or <c>event</c> (cancellation, correction).</summary>
    public string Kind { get; init; } = string.Empty;

    public string Status { get; init; } = string.Empty;
    public string? From { get; init; }
    public string? EventId { get; init; }
    public int? Sequence { get; init; }
    public string? Text { get; init; }

    [JsonPropertyName("tpEvento")]
    public string? TpEvento { get; init; }

    [JsonPropertyName("cStat")]
    public string? CStat { get; init; }

    [JsonPropertyName("xMotivo")]
    public string? XMotivo { get; init; }
}

/// <summary>The dry-run of <c>POST /v1/invoices/validate</c>: the note is valid.</summary>
public sealed record NfeValidation
{
    /// <summary>The key the next note would get; it changes at each call.</summary>
    public string AccessKeyPreview { get; init; } = string.Empty;

    public bool Valid { get; init; }

    /// <summary>The preview XML (without a real signature); only with <c>includeXml</c>.</summary>
    public string? Xml { get; init; }

    /// <summary>MEI limit warnings, when there are any.</summary>
    public IReadOnlyList<MeiLimitWarning>? Warnings { get; init; }
}

/// <summary>An item of <see cref="ProductCalculateParams"/>. Same as <see cref="NfeItem"/>, but the code, unit and description are optional.</summary>
public sealed record CalculateItem
{
    public required string Ncm { get; init; }
    public required string Cfop { get; init; }
    public required decimal Quantity { get; init; }
    public required decimal UnitPrice { get; init; }
    public string? Code { get; init; }
    public string? Description { get; init; }
    public string? Unit { get; init; }
    public string? Gtin { get; init; }
    public string? Cest { get; init; }
    public decimal? Discount { get; init; }
    public decimal? Freight { get; init; }
    public decimal? Insurance { get; init; }
    public decimal? Other { get; init; }

    /// <summary>Origin of the goods, 0 to 8.</summary>
    public int? Origin { get; init; }

    [JsonPropertyName("vTotTrib")]
    public decimal? VTotTrib { get; init; }

    public NfeItemTax? Tax { get; init; }
}

/// <summary>The recipient of a calculation; every field is optional.</summary>
public sealed record CalculateRecipient
{
    public string? TaxId { get; init; }
    public string? Name { get; init; }
    public string? State { get; init; }
    public string? Email { get; init; }
    public string? StateRegistration { get; init; }
    public int? IndIeDest { get; init; }
    public NfeAddress? Address { get; init; }
}

/// <summary>The body of <c>POST /v1/invoices/calculate</c> for an NF-e or NFC-e (<see cref="Type"/> is <c>nfe</c> or <c>nfce</c>).</summary>
public sealed record ProductCalculateParams
{
    /// <summary><c>nfe</c> or <c>nfce</c> (<see cref="DocumentTypes"/>).</summary>
    public required string Type { get; init; }

    public required string CompanyId { get; init; }
    public required IReadOnlyList<CalculateItem> Items { get; init; }
    public CalculateRecipient? Recipient { get; init; }
}

/// <summary>The body of <c>POST /v1/invoices/inutilizations</c>.</summary>
public sealed record NfeInutilizationParams
{
    /// <summary><c>nfe</c> or <c>nfce</c> (<see cref="DocumentTypes"/>).</summary>
    public required string Type { get; init; }

    public required string CompanyId { get; init; }
    public required int Series { get; init; }

    /// <summary>First number of the range (1 to 999999999).</summary>
    public required int Start { get; init; }

    /// <summary>Last number of the range; at most 1000 numbers per request.</summary>
    public required int End { get; init; }

    /// <summary>Why, 15 to 255 characters.</summary>
    public required string Justification { get; init; }
}

/// <summary>A request to void a range of numbers.</summary>
public sealed record NfeInutilization
{
    public string Id { get; init; } = string.Empty;
    public string CompanyId { get; init; } = string.Empty;
    public string Environment { get; init; } = string.Empty;

    /// <summary><c>55</c> or <c>65</c>.</summary>
    public int Model { get; init; }

    public int Series { get; init; }
    public int Start { get; init; }
    public int End { get; init; }
    public string Justification { get; init; } = string.Empty;

    /// <summary><c>pending</c>, <c>homologada</c> or <c>rejected</c>.</summary>
    public string Status { get; init; } = string.Empty;

    public string? Protocol { get; init; }

    [JsonPropertyName("cStat")]
    public string? CStat { get; init; }

    [JsonPropertyName("xMotivo")]
    public string? XMotivo { get; init; }

    /// <summary>True when the idempotency key was already used and the saved request came back.</summary>
    public bool? Replayed { get; init; }

    public string CreatedAt { get; init; } = string.Empty;
    public string UpdatedAt { get; init; } = string.Empty;
}

/// <summary>Filters for <c>GET /v1/invoices/inutilizations</c>.</summary>
public sealed record NfeInutilizationListParams
{
    /// <summary><c>nfe</c> or <c>nfce</c> (<see cref="DocumentTypes"/>).</summary>
    public required string Type { get; init; }

    public string? CompanyId { get; init; }

    /// <summary><c>pending</c>, <c>homologada</c> or <c>rejected</c>.</summary>
    public string? Status { get; init; }

    public int? Limit { get; init; }
    public string? Cursor { get; init; }
}

/// <summary>A range of numbers that were skipped (<c>GET /v1/invoices/number-gaps</c>).</summary>
public sealed record NfeNumberGap
{
    public string CompanyId { get; init; } = string.Empty;
    public int Series { get; init; }
    public int Start { get; init; }
    public int End { get; init; }
}

/// <summary>A state registration of the company known by the SEFAZ.</summary>
public sealed record NfeRegistration
{
    public string StateRegistration { get; init; } = string.Empty;
    public bool Enabled { get; init; }
}

/// <summary>Whether the company can issue NF-e, checked with the SEFAZ.</summary>
public sealed record NfeReadiness
{
    public string CompanyId { get; init; } = string.Empty;
    public bool Ready { get; init; }

    /// <summary>
    /// <c>ready</c>, <c>ie_suggested</c>, <c>ie_choose</c>, <c>no_registration</c>, <c>not_enabled</c>,
    /// <c>not_credentialed</c>, <c>ie_mismatch</c>, <c>unavailable</c>, <c>sefaz_rejected</c>,
    /// <c>no_certificate</c> or <c>company_incomplete</c>.
    /// </summary>
    public string Status { get; init; } = string.Empty;

    public string Message { get; init; } = string.Empty;
    public IReadOnlyList<string> Missing { get; init; } = Array.Empty<string>();
    public IReadOnlyList<NfeRegistration> Registrations { get; init; } = Array.Empty<NfeRegistration>();
    public string? StateRegistration { get; init; }
    public string? SuggestedStateRegistration { get; init; }
    public string? CheckedAt { get; init; }
    public string? SefazCStat { get; init; }
    public string? SefazReason { get; init; }
}

/// <summary>The NF-e settings of a company (<c>GET/PUT /v1/companies/{id}/nfe-settings</c>).</summary>
public sealed record NfeSettings
{
    public string CompanyId { get; init; } = string.Empty;
    public string? StateRegistration { get; init; }

    /// <summary>Tax regime code: <c>1</c> Simples Nacional, <c>4</c> MEI; null until known.</summary>
    public int? Crt { get; init; }

    public int DefaultSeries { get; init; }
    public int NfceDefaultSeries { get; init; }
    public string DefaultNatOp { get; init; } = string.Empty;
    public string DefaultCsosn { get; init; } = string.Empty;
    public int DefaultOrigin { get; init; }
    public string DefaultPisCst { get; init; } = string.Empty;
    public string DefaultCofinsCst { get; init; } = string.Empty;

    [JsonPropertyName("pCredSN")]
    public decimal? PCredSN { get; init; }

    /// <summary>Deprecated: ignored by the API.</summary>
    public bool NfceAutoOffline { get; init; }

    public string? EnabledAt { get; init; }
    public string? RegistrationWarning { get; init; }

    /// <summary>What the company still lacks to issue (<c>state_registration</c>, <c>crt</c>, <c>address_street</c>...). Empty means ready.</summary>
    public IReadOnlyList<string> Missing { get; init; } = Array.Empty<string>();

    public NfeReadiness? Readiness { get; init; }
}

/// <summary>Body of <c>PUT /v1/companies/{id}/nfe-settings</c>. Unset fields are kept; <see cref="PCredSN"/> accepts an explicit <c>null</c> to clear it.</summary>
public sealed record NfeSettingsUpdateParams
{
    /// <summary>IE of the company, digits only.</summary>
    public string? StateRegistration { get; init; }

    /// <summary><c>1</c> or <c>4</c>; it follows the tax regime of the company when omitted.</summary>
    public int? Crt { get; init; }

    public int? DefaultSeries { get; init; }
    public int? NfceDefaultSeries { get; init; }
    public string? DefaultNatOp { get; init; }

    /// <summary>One of <see cref="Csosn"/>.</summary>
    public string? DefaultCsosn { get; init; }

    public int? DefaultOrigin { get; init; }
    public string? DefaultPisCst { get; init; }
    public string? DefaultCofinsCst { get; init; }
    public Optional<decimal?> PCredSN { get; init; }

    /// <summary>Deprecated: ignored by the API.</summary>
    public bool? NfceAutoOffline { get; init; }

    internal JsonObject ToJson()
    {
        var body = new JsonObject();

        void Plain(string name, object? value)
        {
            if (value is not null)
            {
                body[name] = JsonSerializer.SerializeToNode(value, CorvoJson.Options);
            }
        }

        Plain("stateRegistration", StateRegistration);
        Plain("crt", Crt);
        Plain("defaultSeries", DefaultSeries);
        Plain("nfceDefaultSeries", NfceDefaultSeries);
        Plain("defaultNatOp", DefaultNatOp);
        Plain("defaultCsosn", DefaultCsosn);
        Plain("defaultOrigin", DefaultOrigin);
        Plain("defaultPisCst", DefaultPisCst);
        Plain("defaultCofinsCst", DefaultCofinsCst);
        Plain("nfceAutoOffline", NfceAutoOffline);
        if (PCredSN.IsSet)
        {
            body["pCredSN"] = PCredSN.Value is { } rate ? JsonValue.Create(rate) : null;
        }

        return body;
    }
}

/// <summary>The check of the DPS numbering with the government (<c>POST /v1/companies/{id}/dps-sequence/check</c>).</summary>
public sealed record DpsNumberingCheck
{
    public string Series { get; init; } = string.Empty;

    /// <summary>The next number Corvo would use.</summary>
    public long NextNumber { get; init; }

    /// <summary>The next number the check suggests.</summary>
    public long SuggestedNext { get; init; }

    public IReadOnlyList<long> UsedNumbers { get; init; } = Array.Empty<long>();

    /// <summary>True when the check could not see every number, so more may be in use.</summary>
    public bool MoreMayBeUsed { get; init; }

    public string? CheckedAt { get; init; }
}
