using System.Text.Json.Nodes;

namespace Corvo.Nfse;

/// <summary>A workspace that uses your plan: for example one for each client of your system.</summary>
public sealed record Workspace
{
    /// <summary>Send it with <see cref="CorvoClient.WithWorkspace"/> or <see cref="CorvoOptions.WorkspaceId"/>.</summary>
    public string Id { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    /// <summary>Your own reference.</summary>
    public string? ExternalId { get; init; }

    /// <summary>Notes per billing period; <c>null</c> = no limit.</summary>
    public int? MonthlyLimit { get; init; }

    /// <summary>Notes used in the current billing period.</summary>
    public int Used { get; init; }

    /// <summary>Notes left under <see cref="MonthlyLimit"/>; <c>null</c> without a limit.</summary>
    public int? Remaining { get; init; }

    public string CreatedAt { get; init; } = string.Empty;
}

/// <summary>Body for <c>POST /v1/workspaces</c>.</summary>
public sealed record WorkspaceCreateParams
{
    /// <summary>2 to 60 characters.</summary>
    public required string Name { get; init; }

    /// <summary>Your own reference (up to 100 characters), unique among the workspaces of your plan.</summary>
    public string? ExternalId { get; init; }

    /// <summary>Notes per billing period (1 to 999999); <c>null</c> = no limit.</summary>
    public int? MonthlyLimit { get; init; }
}

/// <summary>Body for <c>PATCH /v1/workspaces/{id}</c>. Unset fields are unchanged.</summary>
public sealed record WorkspaceUpdateParams
{
    public string? Name { get; init; }

    public string? ExternalId { get; init; }

    /// <summary>Unset keeps the limit; an explicit <c>null</c> removes it.</summary>
    public Optional<int?> MonthlyLimit { get; init; }

    internal JsonObject ToJson()
    {
        var body = new JsonObject();
        if (Name is not null)
        {
            body["name"] = Name;
        }

        if (ExternalId is not null)
        {
            body["externalId"] = ExternalId;
        }

        if (MonthlyLimit.IsSet)
        {
            body["monthlyLimit"] = MonthlyLimit.Value is { } limit ? JsonValue.Create(limit) : null;
        }

        return body;
    }
}

/// <summary>
/// Notes used in the billing period (<c>GET /v1/workspaces/usage</c>). With the key of a workspace that uses
/// another one, only its own numbers.
/// </summary>
public sealed record WorkspaceUsageReport
{
    public string PeriodStart { get; init; } = string.Empty;
    public string PeriodEnd { get; init; } = string.Empty;

    /// <summary>Notes of the plan in the period; <c>null</c> with the key of a workspace that uses another one.</summary>
    public int? Included { get; init; }

    /// <summary>Notes used in the period, all rows together.</summary>
    public int Used { get; init; }

    public int? Remaining { get; init; }

    public IReadOnlyList<WorkspaceUsageRow> Workspaces { get; init; } = Array.Empty<WorkspaceUsageRow>();
}

/// <summary>The notes of one workspace in a <see cref="WorkspaceUsageReport"/>.</summary>
public sealed record WorkspaceUsageRow
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string? ExternalId { get; init; }
    public int? MonthlyLimit { get; init; }
    public int Used { get; init; }
    public int? Remaining { get; init; }

    /// <summary>True for the workspace of the plan itself.</summary>
    public bool IsPrincipal { get; init; }
}

/// <summary>Error codes of workspaces. Treat <c>CorvoApiError.Code</c> as an open string.</summary>
public static class WorkspaceErrorCodes
{
    public const string LimitReached = "ERROR_WORKSPACE_LIMIT_REACHED";
    public const string NotFound = "ERROR_WORKSPACE_NOT_FOUND";
    public const string KeyNotAllowed = "ERROR_WORKSPACE_KEY_NOT_ALLOWED";
    public const string HeaderNotAllowed = "ERROR_WORKSPACE_HEADER_NOT_ALLOWED";
    public const string PlanRequired = "ERROR_WORKSPACE_PLAN_REQUIRED";
    public const string PlanShared = "ERROR_WORKSPACE_PLAN_SHARED";
    public const string ExternalIdTaken = "ERROR_WORKSPACE_EXTERNAL_ID_TAKEN";
    public const string PendingDeletion = "ERROR_WORKSPACE_PENDING_DELETION";
    public const string SharingUnavailable = "ERROR_WORKSPACE_SHARING_UNAVAILABLE";
    public const string AccountDeletionPending = "ERROR_ACCOUNT_DELETION_PENDING";
}
