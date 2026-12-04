namespace HunarLink.Application.Features.Tracking.DTOs;

/// <summary>
/// The Job Tracking screen (wireframe w-track, FR-6 / UC-7): the job summary,
/// its three-step timeline, and which action (if any) the caller may take next.
/// </summary>
public class JobTrackingDto
{
    public Guid RequestId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Area { get; set; } = string.Empty;

    /// <summary>The assigned provider (used to open the chat).</summary>
    public Guid ProviderId { get; set; }

    /// <summary>Name of the other party: the provider for the requester, the requester for the provider.</summary>
    public string Counterparty { get; set; } = string.Empty;

    /// <summary>Credits agreed (the accepted bid's amount), held in escrow until completion is confirmed.</summary>
    public decimal Credits { get; set; }

    /// <summary>"Assigned" | "InProgress" | "Completed" | "Cancelled".</summary>
    public string Status { get; set; } = string.Empty;

    /// <summary>True when the provider has marked the work done and the requester hasn't confirmed yet.</summary>
    public bool AwaitingConfirmation { get; set; }

    /// <summary>"Requester" or "Provider": the caller's side of this job.</summary>
    public string ViewerRole { get; set; } = string.Empty;

    public DateTime? AssignedAtUtc { get; set; }
    public DateTime? StartedAtUtc { get; set; }
    public DateTime? CompletionRequestedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }

    /// <summary>Provider only: Assigned to InProgress.</summary>
    public bool CanStart { get; set; }

    /// <summary>Provider only: work is InProgress and not yet marked done.</summary>
    public bool CanMarkComplete { get; set; }

    /// <summary>Requester only: provider has marked done; confirming releases the credits.</summary>
    public bool CanConfirm { get; set; }

    /// <summary>Whether the caller may cancel this job right now (and get the held credits back to the requester).</summary>
    public bool CanCancel { get; set; }

    public DateTime? CancelledAtUtc { get; set; }

    /// <summary>"Requester" or "Provider": who cancelled. Null unless Cancelled.</summary>
    public string? CancelledBy { get; set; }

    public string? CancellationReason { get; set; }

    /// <summary>"Physical" or "Digital".</summary>
    public string ServiceMode { get; set; } = "Physical";

    /// <summary>Part of Credits the provider keeps if they arrive and the job does not go ahead.</summary>
    public decimal VisitCharge { get; set; }

    /// <summary>Requester only: the 4-digit code to give the provider when they arrive. Null for the provider.</summary>
    public string? ArrivalCode { get; set; }

    /// <summary>True for physical jobs that need the arrival code entered before work starts.</summary>
    public bool RequiresArrival { get; set; }

    public DateTime? ArrivedAtUtc { get; set; }

    /// <summary>Provider only: physical job, assigned, not yet arrived.</summary>
    public bool CanArrive { get; set; }

    /// <summary>Provider only: arrived (or digital), not yet marked complete, and no quote revision sent yet.</summary>
    public bool CanReviseQuote { get; set; }

    /// <summary>Requester only: a revised quote is waiting for an answer.</summary>
    public bool CanRespondToRevision { get; set; }

    /// <summary>The revised quote, if one was sent.</summary>
    public QuoteRevisionDto? Revision { get; set; }

    /// <summary>Set only on the confirm response when the provider's first job earned the cold-start bonus.</summary>
    public decimal? FirstJobBonusAwarded { get; set; }
}

/// <summary>A provider's revised quote after inspecting the job.</summary>
public class QuoteRevisionDto
{
    public decimal OriginalCredits { get; set; }
    public decimal RevisedCredits { get; set; }
    public string Reason { get; set; } = string.Empty;

    /// <summary>"Pending" | "Accepted" | "Rejected".</summary>
    public string Status { get; set; } = string.Empty;
    public DateTime RequestedAtUtc { get; set; }
}

/// <summary>Body of POST .../arrive.</summary>
public class ArriveDto
{
    public string Code { get; set; } = string.Empty;
}

/// <summary>Body of POST .../revise-quote.</summary>
public class ReviseQuoteDto
{
    public decimal NewAmount { get; set; }
    public string Reason { get; set; } = string.Empty;
}
