using System.Text.Json;
using System.Text.Json.Serialization;

namespace Corvo.Nfse;

/// <summary>The event types a webhook can subscribe to.</summary>
public static class WebhookEvents
{
    public const string InvoiceAuthorized = "nfse.invoice.authorized";
    public const string InvoiceRejected = "nfse.invoice.rejected";
    public const string InvoiceFailed = "nfse.invoice.failed";
    public const string InvoiceReconciliationRequired = "nfse.invoice.reconciliation_required";
    public const string InvoiceManualReview = "nfse.invoice.manual_review";
    public const string InvoiceDocumentsReady = "nfse.invoice.documents_ready";
    public const string InvoiceEmailSent = "nfse.invoice.email_sent";
    public const string InvoiceEmailFailed = "nfse.invoice.email_failed";
    public const string InvoiceFiscalDiscrepancy = "nfse.invoice.fiscal_discrepancy";
    public const string InvoiceCancelled = "nfse.invoice.cancelled";
    public const string InvoiceCancellationRejected = "nfse.invoice.cancellation_rejected";
    public const string InvoiceTakerRejected = "nfse.invoice.taker_rejected";

    public const string NfeAuthorized = "nfe.document.authorized";
    public const string NfeRejected = "nfe.document.rejected";
    public const string NfeDenied = "nfe.document.denied";
    public const string NfeFailed = "nfe.document.failed";
    public const string NfeReconciliationRequired = "nfe.document.reconciliation_required";
    public const string NfeManualReview = "nfe.document.manual_review";
    public const string NfeDocumentsReady = "nfe.document.documents_ready";
    public const string NfeEmailSent = "nfe.document.email_sent";
    public const string NfeEmailFailed = "nfe.document.email_failed";
    public const string NfeCancelled = "nfe.document.cancelled";
    public const string NfeCancellationRejected = "nfe.document.cancellation_rejected";
    public const string NfeCorrected = "nfe.document.corrected";
    public const string NfeInutilizationCompleted = "nfe.inutilization.completed";
    public const string NfeInutilizationRejected = "nfe.inutilization.rejected";
    public const string NfeContingencyEntered = "nfe.contingency.entered";
    public const string NfeContingencyExited = "nfe.contingency.exited";

    public const string NfceAuthorized = "nfce.document.authorized";
    public const string NfceRejected = "nfce.document.rejected";
    public const string NfceDenied = "nfce.document.denied";
    public const string NfceFailed = "nfce.document.failed";
    public const string NfceReconciliationRequired = "nfce.document.reconciliation_required";
    public const string NfceManualReview = "nfce.document.manual_review";
    public const string NfceDocumentsReady = "nfce.document.documents_ready";
    public const string NfceEmailSent = "nfce.document.email_sent";
    public const string NfceEmailFailed = "nfce.document.email_failed";
    public const string NfceCancelled = "nfce.document.cancelled";
    public const string NfceCancellationRejected = "nfce.document.cancellation_rejected";
    public const string NfceInutilizationCompleted = "nfce.inutilization.completed";
    public const string NfceInutilizationRejected = "nfce.inutilization.rejected";
    public const string NfceContingencyDeadlineNear = "nfce.contingency.deadline_near";

    /// <summary>Only sent by <c>Webhooks.TestAsync</c>; it cannot be subscribed.</summary>
    public const string WebhookTest = "webhook.test";

    /// <summary>The twelve NFS-e events. See <see cref="Nfe"/>, <see cref="Nfce"/> and <see cref="AllEvents"/> for the rest.</summary>
    public static IReadOnlyList<string> All { get; } = new[]
    {
        InvoiceAuthorized,
        InvoiceRejected,
        InvoiceFailed,
        InvoiceReconciliationRequired,
        InvoiceManualReview,
        InvoiceDocumentsReady,
        InvoiceEmailSent,
        InvoiceEmailFailed,
        InvoiceFiscalDiscrepancy,
        InvoiceCancelled,
        InvoiceCancellationRejected,
        InvoiceTakerRejected,
    };

    /// <summary>The NF-e events (<c>nfe.*</c>), including the correction letter, the inutilization and the contingency.</summary>
    public static IReadOnlyList<string> Nfe { get; } = new[]
    {
        NfeAuthorized,
        NfeRejected,
        NfeDenied,
        NfeFailed,
        NfeReconciliationRequired,
        NfeManualReview,
        NfeDocumentsReady,
        NfeEmailSent,
        NfeEmailFailed,
        NfeCancelled,
        NfeCancellationRejected,
        NfeCorrected,
        NfeInutilizationCompleted,
        NfeInutilizationRejected,
        NfeContingencyEntered,
        NfeContingencyExited,
    };

    /// <summary>The NFC-e events (<c>nfce.*</c>), including the inutilization and the contingency deadline.</summary>
    public static IReadOnlyList<string> Nfce { get; } = new[]
    {
        NfceAuthorized,
        NfceRejected,
        NfceDenied,
        NfceFailed,
        NfceReconciliationRequired,
        NfceManualReview,
        NfceDocumentsReady,
        NfceEmailSent,
        NfceEmailFailed,
        NfceCancelled,
        NfceCancellationRejected,
        NfceInutilizationCompleted,
        NfceInutilizationRejected,
        NfceContingencyDeadlineNear,
    };

    /// <summary>Every subscribable event: NFS-e, NF-e and NFC-e (42).</summary>
    public static IReadOnlyList<string> AllEvents { get; } = All.Concat(Nfe).Concat(Nfce).ToArray();
}

/// <summary>
/// The body of a webhook delivery. Deserialize it with <c>System.Text.Json</c> after
/// <see cref="CorvoWebhooks.VerifySignature(byte[], string, string)"/> accepts the raw bytes.
/// </summary>
public sealed record WebhookEvent
{
    [JsonPropertyName("id")]
    public string Id { get; init; } = string.Empty;

    /// <summary>One of <see cref="WebhookEvents"/>.</summary>
    [JsonPropertyName("type")]
    public string Type { get; init; } = string.Empty;

    /// <summary><c>test</c> or <c>live</c>.</summary>
    [JsonPropertyName("environment")]
    public string Environment { get; init; } = string.Empty;

    [JsonPropertyName("createdAt")]
    public string CreatedAt { get; init; } = string.Empty;

    /// <summary>The workspace where the event happened; absent only on events stored before contract 0.7.0.</summary>
    [JsonPropertyName("workspaceId")]
    public string? WorkspaceId { get; init; }

    [JsonPropertyName("data")]
    public JsonElement Data { get; init; }
}

/// <summary>A webhook subscription.</summary>
public sealed record Webhook
{
    public string Id { get; init; } = string.Empty;
    public string Url { get; init; } = string.Empty;
    public IReadOnlyList<string> Events { get; init; } = Array.Empty<string>();
    public bool Active { get; init; }

    /// <summary>
    /// <c>test</c> or <c>live</c>: a webhook created with an API key only receives that key's
    /// environment, and only a key of the same environment lists it.
    /// </summary>
    public string? Environment { get; init; }
    public string CreatedAt { get; init; } = string.Empty;
    public string UpdatedAt { get; init; } = string.Empty;
}

/// <summary>A webhook subscription with its signing secret (only returned on create).</summary>
public sealed record WebhookWithSecret
{
    public string Id { get; init; } = string.Empty;
    public string Url { get; init; } = string.Empty;
    public IReadOnlyList<string> Events { get; init; } = Array.Empty<string>();
    public bool Active { get; init; }
    public string? Environment { get; init; }
    public string CreatedAt { get; init; } = string.Empty;
    public string UpdatedAt { get; init; } = string.Empty;
    public string Secret { get; init; } = string.Empty;
}

/// <summary>
/// Body for <c>POST /v1/webhooks</c>. The URL must be public: addresses that resolve to private,
/// loopback, link-local, CGNAT, benchmarking, multicast or NAT64/6to4 ranges are refused when the
/// webhook is registered and when it is delivered.
/// </summary>
public sealed record WebhookCreateParams
{
    public required string Url { get; init; }
    public required IReadOnlyList<string> Events { get; init; }
}

/// <summary>Result of removing a webhook (<c>{ deleted }</c>).</summary>
public sealed record WebhookDeleteResult(bool Deleted);

/// <summary>Result of firing a test event: <c>{ sent: true }</c> or <c>{ sent: false, error, statusCode? }</c>.</summary>
public sealed record WebhookTestResult
{
    public bool Sent { get; init; }
    public string? Error { get; init; }
    public int? StatusCode { get; init; }
}

/// <summary>Result of retrying a delivery (<c>{ retried }</c>).</summary>
public sealed record WebhookRetryResult(bool Retried);

/// <summary>A single delivery attempt record.</summary>
public sealed record WebhookDelivery
{
    public string Id { get; init; } = string.Empty;
    public string TenantId { get; init; } = string.Empty;
    public string WebhookConfigId { get; init; } = string.Empty;
    public string EventType { get; init; } = string.Empty;

    /// <summary>The NFS-e the event is about; absent for NF-e events (see <see cref="DocumentId"/>).</summary>
    public string? InvoiceId { get; init; }

    /// <summary>The NF-e or NFC-e the event is about (<c>nfe.*</c> / <c>nfce.*</c> events).</summary>
    public string? DocumentId { get; init; }

    public string Environment { get; init; } = string.Empty;
    public string Url { get; init; } = string.Empty;
    /// <summary>
    /// Only on a delivery to your webhooks for an event of a workspace that uses your plan: that workspace.
    /// </summary>
    public string? WorkspaceId { get; init; }

    public IReadOnlyDictionary<string, JsonElement> Payload { get; init; } = new Dictionary<string, JsonElement>();
    public int? StatusCode { get; init; }
    public string? ResponseBody { get; init; }
    public string? ErrorMessage { get; init; }
    public string Status { get; init; } = string.Empty;
    public int? DurationMs { get; init; }
    public int RetryCount { get; init; }
    public string? NextRetryAt { get; init; }
    public string? LastError { get; init; }
    public string CreatedAt { get; init; } = string.Empty;
}

/// <summary>Delivery counters for a trailing window.</summary>
public sealed record WebhookDeliveryStats
{
    public int Total { get; init; }
    public int Sent { get; init; }
    public int Failed { get; init; }
    public int Pending { get; init; }
    public int Delayed { get; init; }
}

/// <summary>Filters for <c>GET /v1/webhooks/deliveries</c>.</summary>
public sealed record WebhookDeliveryListParams
{
    public int? Hours { get; init; }
    public string? Environment { get; init; }

    /// <summary>Only the deliveries of this NFS-e.</summary>
    public string? InvoiceId { get; init; }

    /// <summary>Only the deliveries of this NF-e or NFC-e.</summary>
    public string? DocumentId { get; init; }

    /// <summary>Only this event type, for example <c>nfe.document.authorized</c>.</summary>
    public string? EventType { get; init; }

    /// <summary><c>pending</c>, <c>sent</c>, <c>delayed</c>, <c>failed</c> or <c>manual_retry</c>.</summary>
    public string? Status { get; init; }

    public int? Limit { get; init; }
    public string? Cursor { get; init; }
}
