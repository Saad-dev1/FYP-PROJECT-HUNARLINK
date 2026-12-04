namespace HunarLink.Domain.Enums;

/// <summary>State of the one revised quote a provider may send after inspecting a job on site.</summary>
public enum QuoteRevisionStatus
{
    Pending = 0,
    Accepted = 1,
    Rejected = 2
}
