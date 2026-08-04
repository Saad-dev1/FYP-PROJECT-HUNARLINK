namespace HunarLink.Application.Features.Jobs.DTOs;

/// <summary>
/// One row on the My Jobs screen (wireframe w-myjobs). <see cref="BidId"/> is
/// only set for "Bids sent" rows, where it drives the Withdraw action.
/// </summary>
public class JobItemDto
{
    public Guid RequestId { get; set; }
    public Guid? BidId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Counterparty { get; set; } = string.Empty;
    public decimal Credits { get; set; }

    /// <summary>Domain.Enums.ServiceRequestStatus name, or "Submitted" for a still-pending bid.</summary>
    public string Status { get; set; } = string.Empty;

    public bool CanWithdraw { get; set; }
}

/// <summary>The three tabs on the My Jobs screen (FR-4/FR-6, wireframe w-myjobs).</summary>
public class MyJobsDto
{
    public List<JobItemDto> Active { get; set; } = new();
    public List<JobItemDto> BidsSent { get; set; } = new();
    public List<JobItemDto> Completed { get; set; } = new();
}
